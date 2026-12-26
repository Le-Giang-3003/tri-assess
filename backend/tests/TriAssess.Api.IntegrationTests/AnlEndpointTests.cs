using System.Net;
using System.Text.Json;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Module ANL qua HOST THẬT — <c>docs/api/anl.md</c> (FR-ANL-01…04).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ nghiệm thu <c>NFR-05</c></b> cho module này, và ANL là module DUY NHẤT có cả ba
/// lớp: role (lớp 1, chạy ở middleware qua <c>[Authorize(Roles = …)]</c>), phân công (lớp 2), và
/// <i>đánh giá của lượt đã khoá chưa</i> (lớp 3, BR-31). Lớp 1 chỉ kiểm được ở đây — test gọi
/// handler trực tiếp sẽ bỏ qua đúng phần đó. Lớp 3 cần dựng cả hội đồng và điều khiển mốc khoá
/// nên nó được nghiệm thu ở <c>TeamAnalyticsAccessTests</c>.
/// </para>
/// <para>
/// Hai job nền bị TẮT trong host test (<c>Analytics:JobsEnabled=false</c> ở
/// <c>TriAssessApiFactory</c>): chúng gọi GitHub thật qua mạng. Nghiệp vụ của chúng được nghiệm
/// thu ở <c>RepositorySyncTests</c> và <c>AnalyticsSnapshotTests</c>, nơi client GitHub là một
/// fake và đồng hồ điều khiển được.
/// </para>
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class AnlEndpointTests(ApiTestFixture fixture)
{
    private TriAssessApiFactory Factory => fixture.Factory;

    private async Task<(HttpClient Client, User User)> StudentAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"anl-stu-{suffix}@fpt.edu.vn", roleId: RoleNames.Ids.Student,
            acknowledgePrivacyNotice: true);

        await Factory.AddStudentProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    private async Task<(HttpClient Client, User User)> LecturerAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"anl-lec-{suffix}@fpt.edu.vn", roleId: RoleNames.Ids.Lecturer,
            acknowledgePrivacyNotice: true);

        await Factory.AddLecturerProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    private async Task<HttpClient> ProgramManagerAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"anl-pm-{suffix}@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager,
            acknowledgePrivacyNotice: true);

        return await Factory.CreateAuthenticatedClientAsync(user.Id);
    }

    /// <summary>Một nhóm có leader và GVHD, một mốc ở <c>Submission</c>.</summary>
    private async Task<AnlScenario> ScenarioAsync(string suffix)
    {
        var (leaderClient, leader) = await StudentAsync($"{suffix}-leader");
        var (supervisorClient, supervisor) = await LecturerAsync($"{suffix}-sup");

        var term = await Factory.CreateTermAsync($"N{suffix}");

        var framework = await Factory.CreateFrameworkAsync(
            MilestoneTypes.EligibilityCommittee, $"SE-ANL-{suffix}");

        var round = await Factory.CreateRoundAsync(
            term.Id,
            MilestoneTypes.EligibilityCommittee,
            frameworkId: framework.Id,
            status: RoundStatuses.Submission);

        var team = await Factory.CreateTeamAsync(term.Id, $"FA26AN{suffix}", leader.Id);
        await Factory.AddTeamSupervisorAsync(team.Id, supervisor.Id);

        return new AnlScenario(round, team, leaderClient, leader, supervisorClient, supervisor);
    }

    private sealed record AnlScenario(
        AssessmentRound Round,
        Team Team,
        HttpClient Leader,
        User LeaderUser,
        HttpClient Supervisor,
        User SupervisorUser);

    // ── FR-ANL-03 · danh mục metric ─────────────────────────────────────────────

    [Fact]
    public async Task Danh_muc_metric_mo_cho_moi_nguoi_dang_nhap()
    {
        var (student, _) = await StudentAsync("metrics-read");

        var response = await student.GetAsync("/api/v1/metric-definitions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var definitions = await response.ReadAsync<JsonElement>();

        // Định nghĩa của số đo không phải giá trị của một nhóm, nên BR-31 không áp — và che nó sẽ
        // làm nhóm không phản biện được con số trước hội đồng.
        definitions.GetArrayLength().Should().Be(MetricCatalog.Seed.Count);
    }

    [Fact]
    public async Task Danh_muc_metric_tra_cong_thuc_don_vi_va_huong_tot()
    {
        var (student, _) = await StudentAsync("metrics-shape");

        var definitions = await (await student.GetAsync("/api/v1/metric-definitions"))
            .ReadAsync<JsonElement>();

        var first = definitions[0];

        first.GetProperty("description").GetString().Should().NotBeNullOrWhiteSpace();
        first.GetProperty("provider").GetString().Should().NotBeNullOrWhiteSpace();
        first.TryGetProperty("higherIsBetter", out _).Should().BeTrue();
        first.TryGetProperty("feedsClaimCodes", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Danh_muc_metric_tu_choi_nguoi_chua_dang_nhap()
    {
        using var anonymous = Factory.CreateClient();

        var response = await anonymous.GetAsync("/api/v1/metric-definitions");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── FR-ANL-03 · dashboard ───────────────────────────────────────────────────

    [Fact]
    public async Task GVHD_cua_nhom_xem_duoc_dashboard()
    {
        var s = await ScenarioAsync("dash-sup");

        var response = await s.Supervisor.GetAsync($"/api/v1/teams/{s.Team.Id}/analytics");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.ReadAsync<JsonElement>();

        // Nhóm chưa khai repository: dashboard VẪN trả về, với repositoryFullName = null. Đó là
        // trạng thái nhóm phải nhìn thấy để biết mình còn thiếu bước gì (FR-EVD-07).
        dto.GetProperty("teamId").GetInt32().Should().Be(s.Team.Id);
        dto.GetProperty("repositoryFullName").ValueKind.Should().Be(JsonValueKind.Null);
        dto.GetProperty("contributingCommitCount").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task Thanh_vien_nhom_xem_duoc_dashboard_cua_nhom_minh()
    {
        var s = await ScenarioAsync("dash-mem");

        var response = await s.Leader.GetAsync($"/api/v1/teams/{s.Team.Id}/analytics");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Sinh_vien_ngoai_nhom_nhan_404_o_dashboard()
    {
        var s = await ScenarioAsync("dash-out");
        var (outsider, _) = await StudentAsync("dash-outsider");

        var response = await outsider.GetAsync($"/api/v1/teams/{s.Team.Id}/analytics");

        // 404 chứ không 403: id là số tuần tự nên không ai được dò sự tồn tại của nhóm khác.
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Program_manager_xem_duoc_dashboard_cua_moi_nhom()
    {
        var s = await ScenarioAsync("dash-pm");
        var pm = await ProgramManagerAsync("dash");

        var response = await pm.GetAsync($"/api/v1/teams/{s.Team.Id}/analytics");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GVHD_cua_nhom_khac_nhan_404_o_dashboard()
    {
        var s = await ScenarioAsync("dash-other");
        var (other, _) = await LecturerAsync("dash-foreign");

        var response = await other.GetAsync($"/api/v1/teams/{s.Team.Id}/analytics");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── FR-ANL-01 · đồng bộ theo yêu cầu ────────────────────────────────────────

    [Fact]
    public async Task Admin_bi_chan_o_LOP_1_khi_bam_dong_bo()
    {
        var s = await ScenarioAsync("sync-adm");
        var user = await Factory.CreateUserAsync(
            "anl-admin-sync@fpt.edu.vn", roleId: RoleNames.Ids.Admin, acknowledgePrivacyNotice: true);
        var admin = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var response = await admin.PostAsync(
            $"/api/v1/teams/{s.Team.Id}/repository/sync", content: null);

        // Lớp 1 — `[Authorize(Roles = …)]`. Đây là phần mà chỉ test qua host thật kiểm được: gọi
        // handler trực tiếp sẽ bỏ qua middleware.
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Leader_qua_duoc_ca_hai_lop_con_sinh_vien_nhom_khac_thi_khong()
    {
        var s = await ScenarioAsync("sync-stu");
        var (other, _) = await StudentAsync("sync-stu-other");
        var url = $"/api/v1/teams/{s.Team.Id}/repository/sync";

        // Nhóm chưa khai repository, nên 409 này nghĩa là leader đã qua hết phần kiểm quyền.
        var allowed = await s.Leader.PostAsync(url, content: null);
        allowed.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await allowed.ReadProblemAsync()).Code.Should().Be(ErrorCodes.RepositoryNotRegistered);

        var denied = await other.PostAsync(url, content: null);
        denied.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await denied.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task GVHD_cua_nhom_khac_bi_chan_o_LOP_2_khi_bam_dong_bo()
    {
        var s = await ScenarioAsync("sync-other");
        var (other, _) = await LecturerAsync("sync-foreign");

        var response = await other.PostAsync(
            $"/api/v1/teams/{s.Team.Id}/repository/sync", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Lớp 2 có mã RIÊNG: đúng role, sai phân công. Gộp hai mã sẽ làm frontend không phân biệt
        // được "bạn không có quyền này" với "bạn không phụ trách nhóm này".
        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task GVHD_bam_dong_bo_khi_nhom_chua_khai_repository_nhan_ma_rieng()
    {
        var s = await ScenarioAsync("sync-norepo");

        var response = await s.Supervisor.PostAsync(
            $"/api/v1/teams/{s.Team.Id}/repository/sync", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.RepositoryNotRegistered);
    }

    // ── FR-ANL-02 · snapshot ────────────────────────────────────────────────────

    [Fact]
    public async Task Bo_chua_niem_phong_thi_snapshot_tra_ma_rieng_chu_khong_404()
    {
        var s = await ScenarioAsync("snap-draft");

        var submission = await Factory.CreateSubmissionAsync(
            s.Team.Id, s.Round.Id, SubmissionStatuses.Draft);

        var response = await s.Supervisor.GetAsync(
            $"/api/v1/submissions/{submission.Id}/analytics-snapshot");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.AnalyticsSnapshotNotAvailable);
    }

    [Fact]
    public async Task Bo_minh_chung_khong_ton_tai_tra_404()
    {
        var s = await ScenarioAsync("snap-404");

        var response = await s.Supervisor.GetAsync("/api/v1/submissions/999999/analytics-snapshot");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Sinh_vien_ngoai_nhom_nhan_404_o_snapshot()
    {
        var s = await ScenarioAsync("snap-out");
        var (outsider, _) = await StudentAsync("snap-outsider");

        var submission = await Factory.CreateSubmissionAsync(
            s.Team.Id, s.Round.Id, SubmissionStatuses.Draft);

        var response = await outsider.GetAsync(
            $"/api/v1/submissions/{submission.Id}/analytics-snapshot");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── FR-ANL-04 · cảnh báo sớm ────────────────────────────────────────────────

    [Fact]
    public async Task GVHD_doc_duoc_canh_bao_som_va_biet_khung_nao_duoc_tra()
    {
        var s = await ScenarioAsync("warn-sup");

        var response = await s.Supervisor.GetAsync(
            $"/api/v1/teams/{s.Team.Id}/early-warnings?roundId={s.Round.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.ReadAsync<JsonElement>();

        dto.GetProperty("roundId").GetInt32().Should().Be(s.Round.Id);

        // Khung chưa khai ngưỡng nào thì KHÔNG cảnh báo nào chạy (NFR-21), nhưng người đọc vẫn
        // phải biết khung nào đã được tra — rỗng vì chưa cấu hình khác hẳn rỗng vì nhóm đang ổn.
        dto.GetProperty("evaluatedAgainstFrameworkCode").GetString().Should().NotBeNull();
        dto.GetProperty("warnings").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task Canh_bao_som_voi_moc_khong_ton_tai_tra_404()
    {
        var s = await ScenarioAsync("warn-404");

        var response = await s.Supervisor.GetAsync(
            $"/api/v1/teams/{s.Team.Id}/early-warnings?roundId=999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Sinh_vien_ngoai_nhom_nhan_404_o_canh_bao_som()
    {
        var s = await ScenarioAsync("warn-out");
        var (outsider, _) = await StudentAsync("warn-outsider");

        var response = await outsider.GetAsync(
            $"/api/v1/teams/{s.Team.Id}/early-warnings?roundId={s.Round.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
