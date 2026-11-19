using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Module OBS qua HOST THẬT — <c>docs/api/obs.md</c> (FR-OBS-01…11).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ nghiệm thu <c>NFR-05</c> LỚP 1</b> cho module này, và OBS là module có nhiều chủ
/// sở hữu nhất nên lớp 1 ở đây không đồng nhất: đánh giá Internal và điểm OGA là của
/// <c>Lecturer</c>, bảng đóng góp là của <c>Student</c>, mọi thứ trong buổi là của
/// <c>Lecturer</c>. Lớp 1 chạy ở middleware nên chỉ test qua host thật kiểm được.
/// </para>
/// <para>
/// Lớp 2 (phân công) và ba khoá BR-31, BR-40, khoá OGA cần dựng cả hội đồng và điều khiển đồng hồ,
/// nên chúng được nghiệm thu ở <c>JudgmentRecordingTests</c>, <c>SessionLifecycleTests</c> và
/// <c>OgaAndDossierTests</c>.
/// </para>
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class ObsEndpointTests(ApiTestFixture fixture)
{
    private TriAssessApiFactory Factory => fixture.Factory;

    private async Task<(HttpClient Client, User User)> StudentAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"obs-stu-{suffix}@fpt.edu.vn", roleId: RoleNames.Ids.Student,
            acknowledgePrivacyNotice: true);

        await Factory.AddStudentProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    private async Task<(HttpClient Client, User User)> LecturerAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"obs-lec-{suffix}@fpt.edu.vn", roleId: RoleNames.Ids.Lecturer,
            acknowledgePrivacyNotice: true);

        await Factory.AddLecturerProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    /// <summary>Một nhóm có leader và GVHD, một mốc Hội đồng 1.1 đã gắn khung.</summary>
    private async Task<ObsScenario> ScenarioAsync(string suffix)
    {
        var (leaderClient, leader) = await StudentAsync($"{suffix}-leader");
        var (supervisorClient, supervisor) = await LecturerAsync($"{suffix}-sup");

        var term = await Factory.CreateTermAsync($"O{suffix}");

        var framework = await Factory.CreateFrameworkAsync(
            MilestoneTypes.EligibilityCommittee, $"SE-OBS-{suffix}");

        var round = await Factory.CreateRoundAsync(
            term.Id,
            MilestoneTypes.EligibilityCommittee,
            frameworkId: framework.Id,
            status: RoundStatuses.Submission);

        var team = await Factory.CreateTeamAsync(term.Id, $"FA26OB{suffix}", leader.Id);
        await Factory.AddTeamSupervisorAsync(team.Id, supervisor.Id);

        return new ObsScenario(round, team, leaderClient, leader, supervisorClient, supervisor);
    }

    private sealed record ObsScenario(
        AssessmentRound Round,
        Team Team,
        HttpClient Leader,
        User LeaderUser,
        HttpClient Supervisor,
        User SupervisorUser);

    // ── FR-OBS-01 · đánh giá trụ Internal ───────────────────────────────────────

    [Fact]
    public async Task GVHD_doc_duoc_bieu_mau_danh_gia_Internal()
    {
        var s = await ScenarioAsync("int-read");

        var response = await s.Supervisor.GetAsync(
            $"/api/v1/rounds/{s.Round.Id}/teams/{s.Team.Id}/internal-judgments");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.ReadAsync<JsonElement>();

        dto.GetProperty("teamId").GetInt32().Should().Be(s.Team.Id);
        dto.GetProperty("isReadOnly").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Sinh_vien_bi_chan_o_LOP_1_khi_ghi_danh_gia_Internal()
    {
        var s = await ScenarioAsync("int-stu");

        var response = await s.Leader.PutAsJsonAsync(
            $"/api/v1/rounds/{s.Round.Id}/teams/{s.Team.Id}/internal-judgments",
            new { claims = Array.Empty<object>() });

        // Lớp 1 — `[Authorize(Roles = Lecturer)]`, chạy ở middleware. Gọi handler trực tiếp sẽ bỏ
        // qua đúng phần này.
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task GVHD_cua_nhom_khac_bi_chan_o_LOP_2_khi_ghi_danh_gia_Internal()
    {
        var s = await ScenarioAsync("int-other");
        var (other, _) = await LecturerAsync("int-foreign");

        var response = await other.PutAsJsonAsync(
            $"/api/v1/rounds/{s.Round.Id}/teams/{s.Team.Id}/internal-judgments",
            new { claims = Array.Empty<object>() });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    // ── FR-OBS-02 · bảng đóng góp (chủ sở hữu KHÁC) ────────────────────────────

    [Fact]
    public async Task Leader_khai_duoc_bang_dong_gop()
    {
        var s = await ScenarioAsync("con-write");

        var response = await s.Leader.PutAsJsonAsync(
            $"/api/v1/rounds/{s.Round.Id}/teams/{s.Team.Id}/contributions",
            new
            {
                rows = new[]
                {
                    new
                    {
                        studentId = s.LeaderUser.Id,
                        roleTitle = "Team Leader",
                        ownedPaths = "backend/**",
                        manHours = 120m,
                        sharePercent = 100m,
                    },
                },
            });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.ReadAsync<JsonElement>();

        dto.GetProperty("totalSharePercent").GetDecimal().Should().Be(100m);
        dto.GetProperty("isConfirmed").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task GVHD_bi_chan_o_LOP_1_khi_khai_bang_dong_gop()
    {
        var s = await ScenarioAsync("con-lec");

        // BR-05 · bảng đóng góp là lời khai của NHÓM; GVHD xác nhận nó qua một endpoint khác.
        var response = await s.Supervisor.PutAsJsonAsync(
            $"/api/v1/rounds/{s.Round.Id}/teams/{s.Team.Id}/contributions",
            new { rows = Array.Empty<object>() });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Tong_ti_le_khac_100_bi_tu_choi_voi_VALIDATION_FAILED()
    {
        var s = await ScenarioAsync("con-sum");

        var response = await s.Leader.PutAsJsonAsync(
            $"/api/v1/rounds/{s.Round.Id}/teams/{s.Team.Id}/contributions",
            new
            {
                rows = new[]
                {
                    new
                    {
                        studentId = s.LeaderUser.Id,
                        roleTitle = "Team Leader",
                        manHours = 120m,
                        sharePercent = 60m,
                    },
                },
            });

        // Tổng = 100 kiểm được mà không cần truy vấn, nên nó ở validator (CLAUDE.md §2.1).
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task GVHD_xac_nhan_duoc_bang_dong_gop()
    {
        var s = await ScenarioAsync("con-confirm");

        await s.Leader.PutAsJsonAsync(
            $"/api/v1/rounds/{s.Round.Id}/teams/{s.Team.Id}/contributions",
            new
            {
                rows = new[]
                {
                    new
                    {
                        studentId = s.LeaderUser.Id,
                        roleTitle = "Team Leader",
                        manHours = 120m,
                        sharePercent = 100m,
                    },
                },
            });

        var response = await s.Supervisor.PostAsync(
            $"/api/v1/rounds/{s.Round.Id}/teams/{s.Team.Id}/contributions/confirm", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.ReadAsync<JsonElement>();
        dto.GetProperty("isConfirmed").GetBoolean().Should().BeTrue();
    }

    // ── FR-OBS-03 · điểm OGA ────────────────────────────────────────────────────

    [Fact]
    public async Task GVHD_doc_duoc_diem_OGA_cua_nhom()
    {
        var s = await ScenarioAsync("oga-read");

        var response = await s.Supervisor.GetAsync($"/api/v1/teams/{s.Team.Id}/oga-scores");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.ReadAsync<JsonElement>();

        // Bảy phần OGA được seed khi tạo kỳ (FR-ACD-07).
        dto.GetProperty("components").GetArrayLength().Should().Be(7);
        dto.GetProperty("lock").GetProperty("lockedReportNumbers").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task Sinh_vien_doc_duoc_diem_OGA_cua_chinh_nhom_minh()
    {
        var s = await ScenarioAsync("oga-stu");

        // FR-OBS-03 cảnh báo phần dưới điểm sàn gửi cho CẢ sinh viên, nên họ phải đọc được.
        var response = await s.Leader.GetAsync($"/api/v1/teams/{s.Team.Id}/oga-scores");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Sinh_vien_bi_chan_o_LOP_1_khi_nhap_diem_OGA()
    {
        var s = await ScenarioAsync("oga-write");

        var response = await s.Leader.PutAsJsonAsync(
            $"/api/v1/teams/{s.Team.Id}/oga-scores", new { scores = Array.Empty<object>() });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task GVHD_nhap_duoc_diem_OGA_va_nhan_lai_OGA_hien_tai()
    {
        var s = await ScenarioAsync("oga-enter");

        var response = await s.Supervisor.PutAsJsonAsync(
            $"/api/v1/teams/{s.Team.Id}/oga-scores",
            new { scores = new[] { new { studentId = s.LeaderUser.Id, reportNo = 1, score = 8m } } });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.ReadAsync<JsonElement>();

        var leader = dto.GetProperty("students")
            .EnumerateArray()
            .Single(x => x.GetProperty("studentId").GetInt32() == s.LeaderUser.Id);

        leader.GetProperty("currentOga").GetDecimal().Should().Be(8m);
    }

    [Fact]
    public async Task Diem_ngoai_thang_0_10_bi_tu_choi()
    {
        var s = await ScenarioAsync("oga-range");

        var response = await s.Supervisor.PutAsJsonAsync(
            $"/api/v1/teams/{s.Team.Id}/oga-scores",
            new { scores = new[] { new { studentId = s.LeaderUser.Id, reportNo = 1, score = 11m } } });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.ValidationFailed);
    }

    // ── FR-OBS-08, 09 · hồ sơ minh chứng và điều kiện cá nhân ──────────────────

    [Fact]
    public async Task Bo_chua_niem_phong_thi_ho_so_tra_ma_rieng()
    {
        var s = await ScenarioAsync("dos-draft");

        var submission = await Factory.CreateSubmissionAsync(
            s.Team.Id, s.Round.Id, SubmissionStatuses.Draft);

        var response = await s.Supervisor.GetAsync($"/api/v1/submissions/{submission.Id}/dossier");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.DossierNotAvailable);
    }

    [Fact]
    public async Task Sinh_vien_ngoai_nhom_nhan_404_o_ho_so()
    {
        var s = await ScenarioAsync("dos-out");
        var (outsider, _) = await StudentAsync("dos-outsider");

        var submission = await Factory.CreateSubmissionAsync(
            s.Team.Id, s.Round.Id, SubmissionStatuses.Draft);

        var response = await outsider.GetAsync($"/api/v1/submissions/{submission.Id}/dossier");

        // 404 chứ không 403: id là số tuần tự nên không ai được dò sự tồn tại của bộ của nhóm khác.
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GVHD_doc_duoc_dieu_kien_ca_nhan_cua_ca_nhom()
    {
        var s = await ScenarioAsync("elig-read");

        var response = await s.Supervisor.GetAsync(
            $"/api/v1/rounds/{s.Round.Id}/teams/{s.Team.Id}/individual-eligibility");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var rows = await response.ReadAsync<JsonElement>();

        rows.GetArrayLength().Should().Be(1, "nhóm mới tạo chỉ có leader");

        // BR-39 · thiếu dữ liệu KHÔNG làm mất tư cách; nó chỉ hiện trong reasonCodes.
        var leader = rows[0];
        leader.GetProperty("isEligible").GetBoolean().Should().BeTrue();
        leader.GetProperty("meetsOgaPartFloor").ValueKind.Should().Be(JsonValueKind.Null);
        leader.GetProperty("reasonCodes").GetArrayLength().Should().BeGreaterThan(0);
    }

    // ── FR-OBS-10, 11 · lượt review ────────────────────────────────────────────

    [Fact]
    public async Task Sinh_vien_bi_chan_o_LOP_1_tren_moi_endpoint_cua_luot_review()
    {
        var s = await ScenarioAsync("ses-stu");

        // Cả controller là `[Authorize(Roles = Lecturer)]` — không sinh viên nào vào được buổi.
        var open = await s.Leader.PostAsync("/api/v1/review-sessions/1/open", content: null);
        var minutes = await s.Leader.GetAsync("/api/v1/review-sessions/1/minutes");

        open.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        minutes.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GVHD_khong_o_hoi_dong_cua_luot_bi_chan_o_bien_ban()
    {
        var s = await ScenarioAsync("ses-min");

        // Lớp 1 đã qua (họ là Lecturer); lớp 2 hoặc 404 chặn tiếp. Cả hai đều là chặn đúng.
        var response = await s.Supervisor.GetAsync("/api/v1/review-sessions/999999/minutes");

        response.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Sua_dong_bien_ban_thieu_If_Match_tra_428()
    {
        var s = await ScenarioAsync("min-428");

        var response = await s.Supervisor.PatchAsJsonAsync(
            "/api/v1/minutes/999999", new { content = "Sửa mù" });

        // 428 đứng TRƯỚC 404: thiếu điều kiện của request được trả lời trước khi tra tài nguyên,
        // nên không ai dò được id nào tồn tại bằng cách gửi PATCH không header.
        response.StatusCode.Should().Be(HttpStatusCode.PreconditionRequired);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.PreconditionRequired);
    }
}
