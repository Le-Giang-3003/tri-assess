using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Module AI qua HOST THẬT — <c>docs/api/ai.md</c> (FR-AI-01…05).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ nghiệm thu <c>NFR-05</c></b> cho module này. Lớp 1 (role) chạy ở middleware qua
/// <c>[Authorize(Roles = …)]</c> nên CHỈ kiểm được ở đây — test gọi handler trực tiếp sẽ bỏ qua
/// đúng phần đó. Lớp 2 (phân công) trả <c>404</c> thay vì <c>403</c> vì id là số tuần tự, đoán
/// được. Lớp 3 (BR-31) được nghiệm thu ở unit test, nơi mốc khoá đánh giá điều khiển được.
/// </para>
/// <para>
/// Nhà cung cấp LLM được thay bằng <see cref="StubAiAssessmentClient"/>: client thật gọi mạng và
/// tiêu token thật.
/// </para>
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class AiEndpointTests(ApiTestFixture fixture)
{
    private TriAssessApiFactory Factory => fixture.Factory;

    private StubAiAssessmentClient AiClient =>
        Factory.Services.GetRequiredService<StubAiAssessmentClient>();

    private async Task<(HttpClient Client, User User)> LecturerAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"ai-lec-{suffix}@fpt.edu.vn",
            roleId: RoleNames.Ids.Lecturer,
            acknowledgePrivacyNotice: true);

        await Factory.AddLecturerProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    private async Task<(HttpClient Client, User User)> StudentAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"ai-stu-{suffix}@fpt.edu.vn",
            roleId: RoleNames.Ids.Student,
            acknowledgePrivacyNotice: true);

        await Factory.AddStudentProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    private async Task<HttpClient> AdminAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"ai-adm-{suffix}@fpt.edu.vn",
            roleId: RoleNames.Ids.Admin,
            acknowledgePrivacyNotice: true);

        return await Factory.CreateAuthenticatedClientAsync(user.Id);
    }

    /// <summary>Một nhóm có GVHD và một bộ minh chứng đã niêm phong.</summary>
    private async Task<AiScenario> ScenarioAsync(string suffix, bool sealSubmission = true)
    {
        var (leaderClient, leader) = await StudentAsync($"{suffix}-leader");
        var (supervisorClient, supervisor) = await LecturerAsync($"{suffix}-sup");

        var term = await Factory.CreateTermAsync($"A{suffix}");

        var framework = await Factory.CreateFrameworkAsync(
            MilestoneTypes.EligibilityCommittee, $"SE-AI-{suffix}");

        var round = await Factory.CreateRoundAsync(
            term.Id,
            MilestoneTypes.EligibilityCommittee,
            frameworkId: framework.Id,
            status: RoundStatuses.Submission);

        var team = await Factory.CreateTeamAsync(term.Id, $"FA26AI{suffix}", leader.Id);
        await Factory.AddTeamSupervisorAsync(team.Id, supervisor.Id);

        var submission = await Factory.CreateSubmissionAsync(team.Id, round.Id);

        if (sealSubmission) await SealAsync(submission.Id);

        AiClient.Reset();

        return new AiScenario(
            term, round, team, submission, leaderClient, supervisorClient, supervisor);
    }

    /// <summary>Niêm phong bộ minh chứng — tiền đề của BR-14.</summary>
    private async Task SealAsync(int submissionId)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var submission = await db.Submissions.SingleAsync(s => s.Id == submissionId);
        submission.Status = SubmissionStatuses.Sealed;
        submission.SealedAt = DateTime.UtcNow.AddHours(-1);
        submission.CommitSha = "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678";

        await db.SaveChangesAsync();
    }

    private sealed record AiScenario(
        Term Term,
        AssessmentRound Round,
        Team Team,
        Submission Submission,
        HttpClient Leader,
        HttpClient Supervisor,
        User SupervisorUser);

    // ── NFR-05 lớp 1 · Role ──────────────────────────────────────────────────────

    [Fact]
    public async Task Sinh_vien_KHONG_kich_hoat_duoc_lan_chay_AI()
    {
        var s = await ScenarioAsync("role");

        var response = await s.Leader.PostAsJsonAsync(
            $"/api/v1/submissions/{s.Submission.Id}/ai-runs", new { forceRerun = false });

        // Lớp 1 của NFR-05 chạy ở middleware: FR-AI-01 cột Actor chỉ ghi SUP và CNC.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var problem = await response.ReadProblemAsync();
        Assert.Equal(ErrorCodes.ForbiddenRole, problem.Code);
    }

    [Fact]
    public async Task Chi_Admin_doc_duoc_cau_hinh_AI_cua_ky()
    {
        var s = await ScenarioAsync("adm");

        var denied = await s.Supervisor.GetAsync($"/api/v1/terms/{s.Term.Id}/ai-settings");

        // FR-AI-05 cột Actor ghi ADM: bật AI là quyết định về việc gửi dữ liệu ra dịch vụ ngoài,
        // không phải một tham số học vụ.
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(ErrorCodes.ForbiddenRole, (await denied.ReadProblemAsync()).Code);

        var admin = await AdminAsync("adm");
        var allowed = await admin.GetAsync($"/api/v1/terms/{s.Term.Id}/ai-settings");

        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task Sinh_vien_KHONG_xac_nhan_duoc_nhan_xet_cua_AI()
    {
        var s = await ScenarioAsync("finding-role");

        var response = await s.Leader.PostAsJsonAsync(
            "/api/v1/ai-findings/1/confirm", new { note = (string?)null });

        // FR-AI-04 cột Actor: SUP, và CNC sau khi khoá. Sinh viên không bao giờ xét nhận xét của AI.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ErrorCodes.ForbiddenRole, (await response.ReadProblemAsync()).Code);
    }

    // ── NFR-05 lớp 2 · Phân công ─────────────────────────────────────────────────

    [Fact]
    public async Task GVHD_cua_nhom_KHAC_khong_thay_bo_minh_chung_ton_tai()
    {
        var s = await ScenarioAsync("assign");
        var (otherSupervisor, _) = await LecturerAsync("assign-other");

        var response = await otherSupervisor.PostAsJsonAsync(
            $"/api/v1/submissions/{s.Submission.Id}/ai-runs", new { forceRerun = false });

        // 404 chứ không 403: id là số tuần tự, đoán được, nên người không liên quan không được
        // phép biết bộ minh chứng tồn tại (CLAUDE.md §3.5).
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GVHD_cua_nhom_doc_duoc_danh_sach_lan_chay()
    {
        var s = await ScenarioAsync("list");

        var response = await s.Supervisor.GetAsync(
            $"/api/v1/submissions/{s.Submission.Id}/ai-runs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var runs = await response.ReadAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, runs.ValueKind);
    }

    // ── BR-14 · Chỉ chạy trên bộ đã niêm phong ──────────────────────────────────

    [Fact]
    public async Task Bo_minh_chung_CHUA_niem_phong_thi_khong_chay_duoc()
    {
        var s = await ScenarioAsync("unsealed", sealSubmission: false);

        var response = await s.Supervisor.PostAsJsonAsync(
            $"/api/v1/submissions/{s.Submission.Id}/ai-runs", new { forceRerun = false });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        // Mã riêng, không dùng lại SUBMISSION_NOT_SEALED của OBS: ở đó niêm phong chặn việc mở
        // buổi hội đồng, ở đây nó chặn AI đọc một bộ tài liệu còn đang đổi.
        Assert.Equal(
            ErrorCodes.AiSubmissionNotSealed, (await response.ReadProblemAsync()).Code);
    }

    // ── FR-AI-05 và BR-34 · Công tắc AI của kỳ ──────────────────────────────────

    [Fact]
    public async Task AI_tat_cho_ky_thi_khong_chay_duoc_va_ma_loi_noi_dung_ly_do()
    {
        var s = await ScenarioAsync("off");
        var admin = await AdminAsync("off");

        var updated = await admin.PutAsJsonAsync(
            $"/api/v1/terms/{s.Term.Id}/ai-settings", new { aiEnabled = false });

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        var response = await s.Supervisor.PostAsJsonAsync(
            $"/api/v1/submissions/{s.Submission.Id}/ai-runs", new { forceRerun = false });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        // Tắt là một QUYẾT ĐỊNH của Admin; chưa nối nhà cung cấp là một việc chưa làm của người
        // vận hành. Hai nguyên nhân thì hai mã (CLAUDE.md §3.2).
        Assert.Equal(ErrorCodes.AiDisabledForTerm, (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Cau_hinh_AI_tra_ve_hai_danh_sach_du_lieu_cua_FR_AI_05()
    {
        var s = await ScenarioAsync("data-lists");
        var admin = await AdminAsync("data-lists");

        var response = await admin.GetAsync($"/api/v1/terms/{s.Term.Id}/ai-settings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var dto = await response.ReadAsync<JsonElement>();

        // FR-AI-05 yêu cầu hiện "dữ liệu nào được gửi tới nhà cung cấp"; hai danh sách chứ không
        // một, vì thứ người dùng cần biết nhất là thứ KHÔNG bị gửi (NFR-26).
        Assert.NotEmpty(dto.GetProperty("dataSentToProvider").EnumerateArray());
        Assert.NotEmpty(dto.GetProperty("dataNeverSent").EnumerateArray());
        Assert.False(string.IsNullOrWhiteSpace(dto.GetProperty("promptVersion").GetString()));
    }

    // ── FR-AI-01 · Khung không khai kiểm AI nào ─────────────────────────────────

    [Fact]
    public async Task Khung_khong_khai_kiem_AI_nao_thi_bao_ro_thay_vi_tra_run_rong()
    {
        var s = await ScenarioAsync("no-checks");

        var response = await s.Supervisor.PostAsJsonAsync(
            $"/api/v1/submissions/{s.Submission.Id}/ai-runs", new { forceRerun = false });

        // Khung của scenario chưa khai nhận định nào có nguồn `ai.*`. Trả một run Succeeded rỗng
        // sẽ làm người bấm nút không hiểu vì sao không có gì xảy ra.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            ErrorCodes.AiNoChecksInFramework, (await response.ReadProblemAsync()).Code);
    }

    // ── Mã lỗi 404 ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task Lan_chay_khong_ton_tai_tra_404()
    {
        var s = await ScenarioAsync("missing");

        var response = await s.Supervisor.GetAsync("/api/v1/ai-runs/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Nhan_xet_khong_ton_tai_tra_404_khi_xac_nhan()
    {
        var s = await ScenarioAsync("finding-missing");

        var response = await s.Supervisor.PostAsJsonAsync(
            "/api/v1/ai-findings/999999/confirm", new { note = (string?)null });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
