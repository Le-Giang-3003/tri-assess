using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.Triangulation;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Module TRI qua HOST THẬT — <c>docs/api/tri.md</c> (FR-TRI-02…14).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ nghiệm thu <c>NFR-05</c></b> cho module này, và TRI có nhiều chủ sở hữu nhất:
/// thành viên hội đồng ghi, GVHD và Program Manager đọc, leader trả lời mục cần xử lý, sinh viên
/// chỉ thấy quyết định đã công bố (BR-23). Lớp 1 (role) chạy ở middleware nên CHỈ kiểm được ở đây.
/// </para>
/// <para>
/// <b>BR-28 cũng được nghiệm thu ở đây</b> dưới dạng HỢP ĐỒNG API: mã lỗi
/// <c>OUTCOME_BETTER_THAN_SUGGESTED</c> là thứ frontend bắt, và SRS §3.12 yêu cầu backend ép quy
/// tắc. Vòng đời đầy đủ của quyết định được nghiệm thu ở <c>DecisionLifecycleTests</c>, nơi đồng
/// hồ điều khiển được.
/// </para>
/// <para>
/// Hai job nền của TRI bị TẮT trong host test (<c>Triangulation:JobsEnabled=false</c>): chúng ghi
/// theo chu kỳ nên để chúng chạy sẽ làm dữ liệu đổi dưới chân test.
/// </para>
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class TriEndpointTests(ApiTestFixture fixture)
{
    private TriAssessApiFactory Factory => fixture.Factory;

    private async Task<(HttpClient Client, User User)> LecturerAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"tri-lec-{suffix}@fpt.edu.vn",
            roleId: RoleNames.Ids.Lecturer,
            acknowledgePrivacyNotice: true);

        await Factory.AddLecturerProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    private async Task<(HttpClient Client, User User)> StudentAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"tri-stu-{suffix}@fpt.edu.vn",
            roleId: RoleNames.Ids.Student,
            acknowledgePrivacyNotice: true);

        await Factory.AddStudentProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    private async Task<(HttpClient Client, User User)> ProgramManagerAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"tri-pm-{suffix}@fpt.edu.vn",
            roleId: RoleNames.Ids.ProgramManager,
            acknowledgePrivacyNotice: true);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    /// <summary>
    /// Một nhóm có lượt review ở mốc Hội đồng 1.1, hội đồng một người (Chủ tịch), đã khoá đánh giá.
    /// </summary>
    private async Task<TriScenario> ScenarioAsync(string suffix)
    {
        var (leaderClient, leader) = await StudentAsync($"{suffix}-leader");
        var (supervisorClient, supervisor) = await LecturerAsync($"{suffix}-sup");
        var (chairClient, chair) = await LecturerAsync($"{suffix}-chair");

        var term = await Factory.CreateTermAsync($"T{suffix}");

        var framework = await Factory.CreateFrameworkAsync(
            MilestoneTypes.EligibilityCommittee, $"SE-TRI-{suffix}");

        var round = await Factory.CreateRoundAsync(
            term.Id,
            MilestoneTypes.EligibilityCommittee,
            frameworkId: framework.Id,
            status: RoundStatuses.Reviewing);

        var team = await Factory.CreateTeamAsync(term.Id, $"FA26TR{suffix}", leader.Id);
        await Factory.AddTeamSupervisorAsync(team.Id, supervisor.Id);

        var sessionId = await CreateSessionAsync(round.Id, team.Id, chair.Id);

        return new TriScenario(
            round, framework.Id, team, sessionId, leaderClient, supervisorClient, chairClient, chair);
    }

    /// <summary>
    /// Dựng hội đồng, council slot và lượt review ĐÃ KHOÁ ĐÁNH GIÁ, ghi thẳng qua DbContext.
    /// </summary>
    /// <remarks>
    /// Đi qua API của SCH và OBS sẽ cần cả một chuỗi: đăng ký lịch rảnh → chạy xếp lịch → áp dụng
    /// → công bố → mở buổi → khoá đánh giá. Chuỗi đó đã được nghiệm thu ở
    /// <c>SchEndpointTests</c> và <c>ObsEndpointTests</c>; ở đây nó chỉ là TIỀN ĐỀ.
    /// </remarks>
    private async Task<int> CreateSessionAsync(int roundId, int teamId, int chairUserId)
    {
        var slots = await Factory.CreateTimeSlotsAsync(roundId, dayCount: 1);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var council = new Council
        {
            RoundId = roundId,
            Code = $"C-TRI-{roundId}",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        db.Councils.Add(council);
        await db.SaveChangesAsync();

        db.CouncilMembers.Add(new CouncilMember
        {
            CouncilId = council.Id,
            LecturerId = chairUserId,
            CouncilRole = CouncilRoles.Chair,
        });

        var councilSlot = new CouncilSlot
        {
            CouncilId = council.Id,
            TimeSlotId = slots[0].Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        db.CouncilSlots.Add(councilSlot);
        await db.SaveChangesAsync();

        var session = new ReviewSession
        {
            RoundId = roundId,
            CouncilSlotId = councilSlot.Id,
            TeamId = teamId,
            Position = 1,
            Status = ReviewSessionStatuses.InProgress,
            JudgmentLockedAt = DateTime.UtcNow.AddHours(-1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        db.ReviewSessions.Add(session);
        await db.SaveChangesAsync();

        return session.Id;
    }

    private sealed record TriScenario(
        AssessmentRound Round,
        int FrameworkId,
        Team Team,
        int SessionId,
        HttpClient Leader,
        HttpClient Supervisor,
        HttpClient Chair,
        User ChairUser);

    // ── FR-TRI-03 · Ma trận truy vết ─────────────────────────────────────────────

    [Fact]
    public async Task Thanh_vien_hoi_dong_doc_duoc_ma_tran_truy_vet()
    {
        var s = await ScenarioAsync("matrix");

        var response = await s.Chair.GetAsync(
            $"/api/v1/review-sessions/{s.SessionId}/triangulation-matrix");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var dto = await response.ReadAsync<JsonElement>();

        Assert.Equal(s.Team.Id, dto.GetProperty("teamId").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(dto.GetProperty("algorithmVersion").GetString()));

        // Lượt đã khoá đánh giá nên cột Industry KHÔNG bị che (BR-31).
        Assert.False(dto.GetProperty("industryMasked").GetBoolean());
    }

    [Fact]
    public async Task GVHD_cua_nhom_cung_doc_duoc_ma_tran()
    {
        var s = await ScenarioAsync("matrix-sup");

        var response = await s.Supervisor.GetAsync(
            $"/api/v1/review-sessions/{s.SessionId}/triangulation-matrix");

        // GVHD đọc được và KHÔNG chịu BR-31: trụ Internal của họ đã đóng ở niêm phong (BR-40).
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("triangulation-matrix")]
    [InlineData("claim-results")]
    public async Task Sinh_vien_khong_doc_duoc_ma_tran_va_ket_qua_nhan_dinh(string resource)
    {
        var s = await ScenarioAsync($"stu-{resource}");
        var url = $"/api/v1/review-sessions/{s.SessionId}/{resource}";

        // SCR-42, BR-23 · kể cả trưởng nhóm của chính nhóm đó.
        var denied = await s.Leader.GetAsync(url);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(ErrorCodes.ForbiddenRole, (await denied.ReadProblemAsync()).Code);

        Assert.Equal(HttpStatusCode.OK, (await s.Chair.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await s.Supervisor.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task PM_doc_duoc_ma_tran_nhung_cot_Internal_bi_che()
    {
        var s = await ScenarioAsync("matrix-pm");
        var (pm, _) = await ProgramManagerAsync("matrix-pm");

        var response = await pm.GetAsync(
            $"/api/v1/review-sessions/{s.SessionId}/triangulation-matrix");

        // FR-TRI-03 cho PM đọc ma trận; SCR-35 không cấp cho họ đánh giá của GVHD và điểm OGA.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await response.ReadAsync<JsonElement>()).GetProperty("internalMasked").GetBoolean());
    }

    [Fact]
    public async Task Nguoi_khong_lien_quan_khong_doc_duoc_ma_tran()
    {
        var s = await ScenarioAsync("matrix-deny");
        var (outsider, _) = await LecturerAsync("matrix-outsider");

        var response = await outsider.GetAsync(
            $"/api/v1/review-sessions/{s.SessionId}/triangulation-matrix");

        // 404 chứ không 403: id là số tuần tự, đoán được (CLAUDE.md §3.5).
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ── FR-TRI-05 · Gợi ý kết luận ───────────────────────────────────────────────

    [Fact]
    public async Task Goi_y_ket_luan_chi_danh_cho_thanh_vien_hoi_dong()
    {
        var s = await ScenarioAsync("suggest");

        var allowed = await s.Chair.GetAsync(
            $"/api/v1/review-sessions/{s.SessionId}/suggested-outcome");

        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);

        var dto = await allowed.ReadAsync<JsonElement>();

        // Mốc Hội đồng 1.1 ra kết luận bằng mức trần, nên BR-32 CHẶN việc gửi duyệt khi còn nhận
        // định bắt buộc chưa chốt (ở Review 1/2 thì chỉ là cảnh báo).
        Assert.True(dto.GetProperty("unsettledBlocksApproval").GetBoolean());

        // GVHD KHÔNG đọc được: gợi ý nói trước kết quả của nhóm (FR-TRI-05 cột Actor là CNC).
        var denied = await s.Supervisor.GetAsync(
            $"/api/v1/review-sessions/{s.SessionId}/suggested-outcome");

        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(ErrorCodes.ForbiddenAssignment, (await denied.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Sinh_vien_KHONG_doc_duoc_goi_y_ket_luan()
    {
        var s = await ScenarioAsync("suggest-role");

        var response = await s.Leader.GetAsync(
            $"/api/v1/review-sessions/{s.SessionId}/suggested-outcome");

        // Lớp 1 của NFR-05: chỉ `Lecturer` tới được handler.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ErrorCodes.ForbiddenRole, (await response.ReadProblemAsync()).Code);
    }

    // ── FR-TRI-06 · Quyết định ───────────────────────────────────────────────────

    [Fact]
    public async Task Hoi_dong_tao_duoc_nhap_quyet_dinh_va_nhan_201()
    {
        var s = await ScenarioAsync("draft");

        var response = await s.Chair.PostAsync(
            $"/api/v1/review-sessions/{s.SessionId}/decision", content: null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var dto = await response.ReadAsync<JsonElement>();

        Assert.Equal(DecisionStatuses.Draft, dto.GetProperty("status").GetString());

        // Khung và phiên bản được chép tại lúc tạo nháp (FR-FWK-07).
        Assert.True(dto.GetProperty("frameworkVersion").GetInt32() >= 1);

        // Số thành viên hội đồng là mẫu số của BR-09.
        Assert.Equal(1, dto.GetProperty("councilMemberCount").GetInt32());
    }

    [Fact]
    public async Task GVHD_KHONG_tao_duoc_nhap_quyet_dinh()
    {
        var s = await ScenarioAsync("draft-deny");

        var response = await s.Supervisor.PostAsync(
            $"/api/v1/review-sessions/{s.SessionId}/decision", content: null);

        // FR-TRI-06 cột Actor chỉ ghi CNC: soạn quyết định là việc của hội đồng.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ErrorCodes.ForbiddenAssignment, (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Mot_nhom_chi_co_MOT_quyet_dinh_cho_moi_moc()
    {
        var s = await ScenarioAsync("draft-dup");

        await s.Chair.PostAsync($"/api/v1/review-sessions/{s.SessionId}/decision", null);

        var again = await s.Chair.PostAsync(
            $"/api/v1/review-sessions/{s.SessionId}/decision", null);

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(ErrorCodes.DecisionAlreadyExists, (await again.ReadProblemAsync()).Code);
    }

    // ── BR-28 · Hợp đồng API của quy tắc quan trọng nhất ────────────────────────

    [Fact]
    public async Task BR_28_tra_ve_ma_rieng_khi_hoi_dong_chon_ket_luan_tot_hon_goi_y()
    {
        var s = await ScenarioAsync("br28");

        var created = await s.Chair.PostAsync(
            $"/api/v1/review-sessions/{s.SessionId}/decision", null);

        var decisionId = (await created.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();

        await SeedCeilingClaimAsync(
            s.FrameworkId, s.Team.Id, s.Round.Id, "TC3", MilestoneOutcomes.RetakeDefense2);

        var response = await s.Chair.PatchAsJsonAsync(
            $"/api/v1/decisions/{decisionId}",
            new { finalOutcome = MilestoneOutcomes.Pass, outcomeNote = "nhóm làm tốt" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        // Mã riêng chứ không BUSINESS_RULE_VIOLATED chung: frontend phải hiện được đúng mức trần
        // nào đang chặn (SRS §3.12: "enforced by the backend").
        var problem = await response.ReadProblemAsync();
        Assert.Equal(ErrorCodes.OutcomeBetterThanSuggested, problem.Code);
    }

    [Fact]
    public async Task Chon_ket_luan_XAU_HON_goi_y_ma_khong_co_ly_do_bi_chan()
    {
        var s = await ScenarioAsync("note");

        var created = await s.Chair.PostAsync(
            $"/api/v1/review-sessions/{s.SessionId}/decision", null);

        var decisionId = (await created.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();

        await SeedCeilingClaimAsync(
            s.FrameworkId, s.Team.Id, s.Round.Id, "TC5", MilestoneOutcomes.PassWithRevisions);

        var response = await s.Chair.PatchAsJsonAsync(
            $"/api/v1/decisions/{decisionId}",
            new { finalOutcome = MilestoneOutcomes.Redo });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            ErrorCodes.OutcomeNoteRequired, (await response.ReadProblemAsync()).Code);
    }

    /// <summary>
    /// Seed một nhận định đã chốt có mức trần — tiền đề THẬT của BR-28.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Không đặt <c>SuggestedOutcome</c> bằng tay.</b> Handler sửa nháp đọc LẠI gợi ý từ dữ
    /// liệu hiện tại (xem <c>UpdateDecisionDraftCommandHandler</c>): quan sát có thể đã đổi từ lúc
    /// tạo nháp, và BR-28 phải so với gợi ý ĐANG đúng. Một giá trị ghi tay vào cột đó sẽ bị lần
    /// sửa kế tiếp ghi đè — nên tiền đề phải là một <c>ClaimResult</c> thật.
    /// </para>
    /// <para>
    /// Dựng chuỗi này qua API cần cả OBS lẫn job tính lại; phép tính gợi ý được nghiệm thu ở
    /// <c>OutcomeRulesTests</c>, nên ở đây nó chỉ là TIỀN ĐỀ của hợp đồng mã lỗi.
    /// </para>
    /// </remarks>
    private async Task SeedCeilingClaimAsync(
        int frameworkId,
        int teamId,
        int roundId,
        string claimCode,
        string ceiling)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var claim = new Domain.Framework.ClaimDefinition
        {
            FrameworkId = frameworkId,
            Code = claimCode,
            Category = Domain.Framework.ClaimCategories.Criterion,
            Title = $"Nhận định {claimCode}",
            ValueType = Domain.Framework.ClaimValueTypes.Level,
            Scope = Domain.Framework.ClaimScopes.Team,
            ConsequenceScope = Domain.Framework.ClaimConsequenceScopes.Team,
            Tolerance = 0m,
            CeilingOnFail = ceiling,
            CeilingOnNeedsRevision = ceiling,
            SortOrder = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        db.ClaimDefinitions.Add(claim);
        await db.SaveChangesAsync();

        db.ClaimResults.Add(new ClaimResult
        {
            TeamId = teamId,
            RoundId = roundId,
            ClaimDefinitionId = claim.Id,
            Status = ClaimResultStatuses.Consistent,
            SourceCount = 1,
            FinalValue = Domain.Framework.ClaimValueCoding.LevelFail,
            FinalValueSource = Domain.Framework.ClaimSourcePillars.External,
            Verdict = ClaimVerdicts.NotMet,
            Ceiling = ceiling,
            ComputedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });

        await db.SaveChangesAsync();
    }

    // ── FR-TRI-09, FR-TRI-13 · Tải tệp của quyết định ────────────────────────────

    [Fact]
    public async Task Tai_bien_ban_tra_tep_Word_cho_hoi_dong_va_404_cho_nguoi_ngoai()
    {
        var s = await ScenarioAsync("minutes-file");
        var created = await s.Chair.PostAsync($"/api/v1/review-sessions/{s.SessionId}/decision", null);
        var url = $"/api/v1/decisions/{(await created.ReadAsync<JsonElement>()).GetProperty("id").GetInt32()}";

        var allowed = await s.Chair.GetAsync($"{url}/minutes-document/file");

        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.Equal(
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            allowed.Content.Headers.ContentType!.MediaType);

        // docx là một tệp ZIP nên bắt đầu bằng PK, không bọc envelope JSON.
        Assert.Equal("PK"u8.ToArray(), (await allowed.Content.ReadAsByteArrayAsync())[..2]);

        // Chưa công bố thì sinh viên không được biết là đã có quyết định (BR-23).
        Assert.Equal(
            HttpStatusCode.NotFound, (await s.Leader.GetAsync($"{url}/minutes-document/file")).StatusCode);

        var (outsider, _) = await LecturerAsync("minutes-file-outsider");
        Assert.Equal(
            HttpStatusCode.NotFound, (await outsider.GetAsync($"{url}/minutes-document/file")).StatusCode);
    }

    [Fact]
    public async Task Phieu_diem_chi_tai_duoc_sau_khi_cong_bo()
    {
        var s = await ScenarioAsync("score-file");
        var created = await s.Chair.PostAsync($"/api/v1/review-sessions/{s.SessionId}/decision", null);
        var id = (await created.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();

        var response = await s.Chair.GetAsync($"/api/v1/decisions/{id}/score-sheet/file");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(ErrorCodes.DecisionStatusInvalid, (await response.ReadProblemAsync()).Code);
    }

    // ── FR-TRI-04 · Chốt xung đột ────────────────────────────────────────────────

    [Fact]
    public async Task Ket_qua_khong_ton_tai_tra_404_khi_chot_xung_dot()
    {
        var s = await ScenarioAsync("resolve-404");

        var response = await s.Chair.PostAsJsonAsync(
            "/api/v1/claim-results/999999/resolve",
            new { rowVersion = 1, level = "Pass", note = "đã đối chiếu minh chứng" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Chot_xung_dot_thieu_ghi_chu_bi_validator_chan()
    {
        var s = await ScenarioAsync("resolve-note");

        var response = await s.Chair.PostAsJsonAsync(
            "/api/v1/claim-results/1/resolve",
            new { rowVersion = 1, level = "Pass", note = "" });

        // Ghi chú BẮT BUỘC (FR-TRI-04): cặp giá trị trước/sau mà không có lý do thì không giải
        // thích được gì cho dữ liệu nghiên cứu.
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ErrorCodes.ValidationFailed, (await response.ReadProblemAsync()).Code);
    }

    // ── FR-TRI-13 · Ma trận điểm chỉ ở mốc score matrix ─────────────────────────

    [Fact]
    public async Task Moc_muc_tran_KHONG_nhan_diem_bao_ve()
    {
        var s = await ScenarioAsync("score-mode");

        var response = await s.Chair.GetAsync(
            $"/api/v1/review-sessions/{s.SessionId}/defense-scores");

        // Hai cơ chế không bao giờ trộn vào một mốc: mức trần nhận định và ma trận điểm trả lời
        // hai câu hỏi khác nhau (FR-TRI-13, MSG-TRI-04).
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            ErrorCodes.OutcomeModeNotScoreMatrix, (await response.ReadProblemAsync()).Code);
    }

    // ── FR-TRI-14 · Chuyển sang Council 2 ───────────────────────────────────────

    [Fact]
    public async Task Chi_Program_Manager_xem_duoc_danh_sach_ung_vien_Council_2()
    {
        var s = await ScenarioAsync("carry-role");

        var denied = await s.Chair.GetAsync(
            $"/api/v1/rounds/{s.Round.Id}/carry-over-candidates");

        // FR-TRI-14 cột Actor ghi PM: chuyển hạng mục là quyết định vận hành của chương trình.
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(ErrorCodes.ForbiddenRole, (await denied.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Moc_khong_phai_Council_2_thi_khong_nhan_hang_muc_chuyen_sang()
    {
        var s = await ScenarioAsync("carry-mode");
        var (pm, _) = await ProgramManagerAsync("carry-mode");

        var response = await pm.GetAsync($"/api/v1/rounds/{s.Round.Id}/carry-over-candidates");

        // Council 2 là mốc DUY NHẤT đánh giá lại hạng mục đã trượt, và nó đọc tiêu chí từ khung
        // của mốc nguồn chứ không có tiêu chí riêng.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            ErrorCodes.RoundNotSecondDefense, (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Hoi_dong_doc_duoc_danh_sach_hang_muc_da_chuyen()
    {
        var s = await ScenarioAsync("carry-list");

        var response = await s.Chair.GetAsync($"/api/v1/rounds/{s.Round.Id}/carry-overs");

        // Hội đồng của mốc Council 2 phải đọc được để biết họ đánh giá lại những gì (FR-TRI-14).
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await response.ReadAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, items.ValueKind);
    }

    // ── FR-USR-02 · Cấu hình hệ thống (đi cùng module AI) ───────────────────────

    [Fact]
    public async Task Chi_Admin_doc_va_sua_duoc_khoa_cau_hinh()
    {
        var (pm, _) = await ProgramManagerAsync("settings");

        var denied = await pm.GetAsync("/api/v1/settings");

        // FR-USR-02 cột Actor ghi ADM.
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(ErrorCodes.ForbiddenRole, (await denied.ReadProblemAsync()).Code);

        var adminUser = await Factory.CreateUserAsync(
            "tri-settings-admin@fpt.edu.vn",
            roleId: RoleNames.Ids.Admin,
            acknowledgePrivacyNotice: true);

        var admin = await Factory.CreateAuthenticatedClientAsync(adminUser.Id);

        var listed = await admin.GetAsync("/api/v1/settings");
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);

        var keys = await listed.ReadAsync<JsonElement>();
        Assert.NotEmpty(keys.EnumerateArray());
    }

    [Fact]
    public async Task Khoa_cau_hinh_ngoai_danh_muc_tra_404()
    {
        var adminUser = await Factory.CreateUserAsync(
            "tri-settings-404@fpt.edu.vn",
            roleId: RoleNames.Ids.Admin,
            acknowledgePrivacyNotice: true);

        var admin = await Factory.CreateAuthenticatedClientAsync(adminUser.Id);

        var response = await admin.GetAsync("/api/v1/settings/khong.ton.tai");

        // Danh mục khoá là ĐÓNG: không có endpoint tạo khoá mới, vì một khoá gõ sai sẽ sống mãi
        // trong bảng mà không code nào đọc nó.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Gia_tri_sai_dang_cua_khoa_bi_chan_voi_ma_rieng()
    {
        var adminUser = await Factory.CreateUserAsync(
            "tri-settings-invalid@fpt.edu.vn",
            roleId: RoleNames.Ids.Admin,
            acknowledgePrivacyNotice: true);

        var admin = await Factory.CreateAuthenticatedClientAsync(adminUser.Id);

        var response = await admin.PutAsJsonAsync(
            "/api/v1/settings/ai.enabled", new { value = "co-le-vay" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            ErrorCodes.SettingValueInvalid, (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Gia_tri_duoc_CHUAN_HOA_truoc_khi_luu()
    {
        var adminUser = await Factory.CreateUserAsync(
            "tri-settings-normalise@fpt.edu.vn",
            roleId: RoleNames.Ids.Admin,
            acknowledgePrivacyNotice: true);

        var admin = await Factory.CreateAuthenticatedClientAsync(adminUser.Id);

        var response = await admin.PutAsJsonAsync(
            "/api/v1/settings/ai.enabled", new { value = "TRUE" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var dto = await response.ReadAsync<JsonElement>();

        // `True`, `true` và `TRUE` đều hợp lệ từ phía người gọi, nhưng chỉ MỘT dạng được lưu — nếu
        // không thì code đọc khoá phải so chuỗi theo nhiều cách.
        Assert.Equal("true", dto.GetProperty("value").GetString());
        Assert.True(dto.GetProperty("isStored").GetBoolean());
    }

    // ── Ba tiêu chí của module khác mà TRI MỞ ĐƯỢC ───────────────────────────────

    /// <summary>
    /// Dựng một <c>MilestoneDecisions</c> ở trạng thái cho trước, ghi thẳng qua DbContext.
    /// </summary>
    /// <remarks>
    /// Đi qua API (soạn nháp → gửi duyệt → ký → công bố) đã được nghiệm thu ở
    /// <c>DecisionLifecycleTests</c>; ở đây quyết định chỉ là TIỀN ĐỀ cho ba tiêu chí nằm ở
    /// module khác.
    /// </remarks>
    private async Task<int> SeedDecisionAsync(
        TriScenario s, string status, bool published = false)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var decision = new MilestoneDecision
        {
            TeamId = s.Team.Id,
            RoundId = s.Round.Id,
            FrameworkId = s.FrameworkId,
            FrameworkVersion = 1,
            Status = status,
            PreparedByLecturerId = s.ChairUser.Id,
            PublishedAt = published ? DateTime.UtcNow.AddMinutes(-5) : null,
            PublishedByLecturerId = published ? s.ChairUser.Id : null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        db.MilestoneDecisions.Add(decision);
        await db.SaveChangesAsync();

        return decision.Id;
    }

    [Fact]
    public async Task FR_SCH_12_khong_huy_duoc_luot_khi_quyet_dinh_da_cong_bo()
    {
        var s = await ScenarioAsync("cancel-locked");
        await SeedDecisionAsync(s, DecisionStatuses.Published, published: true);

        var (pm, _) = await ProgramManagerAsync("cancel-locked");

        var response = await pm.PostAsJsonAsync(
            $"/api/v1/review-sessions/{s.SessionId}/cancel",
            new { reason = "Nhóm xin hoãn." });

        // Lượt vẫn đang InProgress nên SESSION_ALREADY_COMPLETED KHÔNG đúng; cái đã khoá là
        // quyết định, nên mã lỗi phải nói đúng cái đó (backend/CLAUDE.md §3.2).
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            ErrorCodes.SessionDecisionAlreadyApproved,
            (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task FR_SCH_12_quyet_dinh_con_nhap_thi_van_huy_duoc_luot()
    {
        var s = await ScenarioAsync("cancel-draft");
        await SeedDecisionAsync(s, DecisionStatuses.Draft);

        var (pm, _) = await ProgramManagerAsync("cancel-draft");

        var response = await pm.PostAsJsonAsync(
            $"/api/v1/review-sessions/{s.SessionId}/cancel",
            new { reason = "Nhóm xin hoãn." });

        // Quyết định còn Draft chưa ràng buộc ai, nên phép kiểm mới KHÔNG được chặn thêm case nào
        // mà FR-SCH-12 vẫn cho phép.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task FR_FWK_07_usages_tra_ve_quyet_dinh_da_cong_bo_thay_vi_rong()
    {
        var s = await ScenarioAsync("usages");
        var decisionId = await SeedDecisionAsync(s, DecisionStatuses.Published, published: true);

        var (pm, _) = await ProgramManagerAsync("usages");

        var response = await pm.GetAsync($"/api/v1/frameworks/{s.FrameworkId}/usages");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var dto = await response.ReadAsync<JsonElement>();

        // Cờ này là hợp đồng với SCR-19: nó phân biệt "backend chưa làm" với "chưa có quyết định
        // nào". TRI đã lên nên nó phải là false, kể cả khi danh sách rỗng.
        Assert.False(dto.GetProperty("decisionsNotAvailableYet").GetBoolean());

        var decisions = dto.GetProperty("decisions").EnumerateArray().ToList();

        Assert.Single(decisions);
        Assert.Equal(decisionId, decisions[0].GetProperty("decisionId").GetInt32());
        Assert.Equal(s.Team.ProjectCode, decisions[0].GetProperty("teamProjectCode").GetString());
    }

    [Fact]
    public async Task FR_FWK_07_quyet_dinh_chua_cong_bo_khong_tinh_la_da_dung_khung()
    {
        var s = await ScenarioAsync("usages-draft");
        await SeedDecisionAsync(s, DecisionStatuses.PendingApproval);

        var (pm, _) = await ProgramManagerAsync("usages-draft");

        var response = await pm.GetAsync($"/api/v1/frameworks/{s.FrameworkId}/usages");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var dto = await response.ReadAsync<JsonElement>();

        // Một quyết định đang chờ duyệt có thể còn bị sửa sang khung khác, nên nó chưa là bằng
        // chứng rằng phiên bản này ĐÃ ĐƯỢC DÙNG.
        Assert.Empty(dto.GetProperty("decisions").EnumerateArray());
        Assert.False(dto.GetProperty("decisionsNotAvailableYet").GetBoolean());
    }
}
