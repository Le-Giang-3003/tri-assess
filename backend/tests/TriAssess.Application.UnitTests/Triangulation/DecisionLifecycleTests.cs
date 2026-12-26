using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Queries;
using TriAssess.Application.Triangulation.Commands;
using TriAssess.Application.Triangulation.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Triangulation;

/// <summary>
/// Vòng đời quyết định mốc: nháp → gửi duyệt → ký → công bố → theo dõi hạn sửa
/// (FR-TRI-06…10, SRS §3.12.2 và §3.12.4).
/// </summary>
/// <remarks>
/// <para>
/// Test ở tầng HANDLER chứ không chỉ ở hàm thuần, vì bốn quy tắc dưới đây chỉ nghiệm thu được khi
/// có dữ liệu thật: <b>BR-28</b> so kết luận với gợi ý đọc từ database · <b>BR-32</b> chặn gửi
/// duyệt khi còn nhận định bắt buộc chưa chốt · <b>BR-09</b> đếm chữ ký theo danh sách hội đồng
/// thật · <b>BR-30</b> hạ kết luận hiệu lực của nhóm VÀ mọi sinh viên.
/// </para>
/// </remarks>
public sealed class DecisionLifecycleTests
{
    /// <summary>Nháp đã tạo, hội đồng đã có — tiền đề của mọi test dưới đây.</summary>
    private static async Task<(TriangulationFixture Fixture, int DecisionId)> DraftAsync(
        string? ceiling = CeilingOutcomes.PassWithRevisions)
    {
        var fixture = new TriangulationFixture();
        var session = fixture.WithSession();

        fixture.WithSealedSubmission();
        fixture.WithClaimResult("TC3", ceiling);

        fixture.AsChair();

        var draft = await fixture.CreateDraft().Handle(
            new CreateDecisionDraftCommand(session.Id), CancellationToken.None);

        return (fixture, draft.Id);
    }

    // ── FR-TRI-06 · Tạo nháp ─────────────────────────────────────────────────────

    [Fact]
    public async Task Nhap_duoc_tao_voi_goi_y_da_tinh_san_va_khung_da_chep()
    {
        var (fixture, decisionId) = await DraftAsync();
        using var _ = fixture;

        var decision = await fixture.Db.Context.MilestoneDecisions
            .SingleAsync(d => d.Id == decisionId);

        Assert.Equal(DecisionStatuses.Draft, decision.Status);

        // Gợi ý là hệ quả của các nhận định đã chốt (FR-TRI-05), không phải dữ liệu người gửi.
        Assert.Equal(CeilingOutcomes.PassWithRevisions, decision.SuggestedOutcome);

        // Khung và phiên bản được CHÉP tại lúc tạo nháp (FR-FWK-07): quyết định phải giải thích
        // được bằng đúng bộ ngưỡng đã dùng, kể cả khi khung về sau được Archived.
        Assert.Equal(fixture.Framework.Id, decision.FrameworkId);
        Assert.Equal(fixture.Framework.Version, decision.FrameworkVersion);

        // Nháp KHÔNG chọn kết luận nào: điền sẵn bằng gợi ý sẽ làm hội đồng bấm qua mà không đọc,
        // và cả cơ chế BR-28 mất ý nghĩa.
        Assert.Null(decision.FinalOutcome);
    }

    [Fact]
    public async Task Nhap_dien_san_ket_luan_goi_y_cho_tung_sinh_vien()
    {
        var (fixture, decisionId) = await DraftAsync();
        using var _ = fixture;

        var outcomes = await fixture.Db.Context.DecisionStudentOutcomes
            .Where(o => o.DecisionId == decisionId)
            .ToListAsync();

        // Hai thành viên nhóm, cả hai chịu mức trần cấp nhóm (BR-35).
        Assert.Equal(2, outcomes.Count);
        Assert.All(outcomes, o =>
            Assert.Equal(CeilingOutcomes.PassWithRevisions, o.SuggestedOutcome));
    }

    [Fact]
    public async Task Mot_nhom_chi_co_MOT_quyet_dinh_cho_moi_moc()
    {
        var (fixture, _) = await DraftAsync();
        using var _2 = fixture;

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.CreateDraft().Handle(
                new CreateDecisionDraftCommand(fixture.Session!.Id), CancellationToken.None));

        Assert.Equal(ErrorCodes.DecisionAlreadyExists, error.Code);
    }

    [Fact]
    public async Task Nguoi_ngoai_hoi_dong_khong_tao_duoc_nhap()
    {
        var fixture = new TriangulationFixture();
        using var _ = fixture;

        var session = fixture.WithSession();

        // GVHD của nhóm KHÔNG soạn quyết định: FR-TRI-06 cột Actor chỉ ghi CNC.
        fixture.AsSupervisor();

        await Assert.ThrowsAnyAsync<AppException>(() =>
            fixture.CreateDraft().Handle(
                new CreateDecisionDraftCommand(session.Id), CancellationToken.None));
    }

    // ── BR-28 · Hội đồng không chọn kết luận tốt hơn gợi ý ──────────────────────

    [Fact]
    public async Task BR_28_chan_ket_luan_tot_hon_goi_y_o_tang_handler()
    {
        var (fixture, decisionId) = await DraftAsync(CeilingOutcomes.RetakeDefense2);
        using var _ = fixture;

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.UpdateDraft().Handle(
                new UpdateDecisionDraftCommand(
                    decisionId, MilestoneOutcomes.Pass, "nhóm làm tốt", null, []),
                CancellationToken.None));

        Assert.Equal(ErrorCodes.OutcomeBetterThanSuggested, error.Code);

        // Thông điệp nói đúng nhận định nào đang chặn.
        Assert.Contains("TC3", error.Detail);
    }

    [Fact]
    public async Task Hoi_dong_chon_ket_luan_BANG_goi_y_thi_duoc_luu()
    {
        var (fixture, decisionId) = await DraftAsync(CeilingOutcomes.RetakeDefense2);
        using var _ = fixture;

        var updated = await fixture.UpdateDraft().Handle(
            new UpdateDecisionDraftCommand(
                decisionId, MilestoneOutcomes.RetakeDefense2, null, null, []),
            CancellationToken.None);

        Assert.Equal(MilestoneOutcomes.RetakeDefense2, updated.FinalOutcome);
    }

    [Fact]
    public async Task PassWithRevisions_thieu_han_sua_hoac_muc_bat_buoc_thi_bi_chan()
    {
        var (fixture, decisionId) = await DraftAsync();
        using var _ = fixture;

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.UpdateDraft().Handle(
                new UpdateDecisionDraftCommand(
                    decisionId, MilestoneOutcomes.PassWithRevisions, null, null, []),
                CancellationToken.None));

        Assert.Equal(ErrorCodes.RevisionPlanRequired, error.Code);
    }

    [Fact]
    public async Task BR_35_chan_ket_luan_sinh_vien_tot_hon_ket_luan_nhom()
    {
        // Không nhận định nào hạ kết luận → gợi ý của cả nhóm và của từng sinh viên là Pass. Hội
        // đồng TỰ siết kết luận nhóm xuống RetakeDefense2 kèm lý do (BR-28 cho phép siết), rồi để
        // một sinh viên ở Pass. Lúc đó chỉ BR-35 bị vi phạm, không phải BR-28 — nhờ vậy test này
        // nghiệm thu đúng một quy tắc.
        var (fixture, decisionId) = await DraftAsync(ceiling: null);
        using var _ = fixture;

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.UpdateDraft().Handle(
                new UpdateDecisionDraftCommand(
                    decisionId,
                    MilestoneOutcomes.RetakeDefense2,
                    "bản demo không chạy được trên máy của hội đồng",
                    null,
                    [new StudentOutcomeInput(fixture.Leader.UserId, MilestoneOutcomes.Pass, null)]),
                CancellationToken.None));

        Assert.Equal(ErrorCodes.StudentOutcomeBetterThanTeam, error.Code);
    }

    [Fact]
    public async Task BR_28_duoc_kiem_TRUOC_BR_35_khi_ca_hai_bi_vi_pham()
    {
        // Gợi ý của sinh viên là RetakeDefense2 (kế thừa mức trần cấp nhóm), nên chọn Pass vi phạm
        // CẢ BR-28 và BR-35. Thứ tự kiểm quyết định mã lỗi mà frontend nhận, nên nó phải cố định.
        var (fixture, decisionId) = await DraftAsync(CeilingOutcomes.RetakeDefense2);
        using var _ = fixture;

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.UpdateDraft().Handle(
                new UpdateDecisionDraftCommand(
                    decisionId,
                    MilestoneOutcomes.RetakeDefense2,
                    null,
                    null,
                    [new StudentOutcomeInput(fixture.Leader.UserId, MilestoneOutcomes.Pass, null)]),
                CancellationToken.None));

        Assert.Equal(ErrorCodes.OutcomeBetterThanSuggested, error.Code);
    }

    // ── BR-32 · Nhận định bắt buộc chưa chốt chặn việc gửi duyệt ────────────────

    [Fact]
    public async Task BR_32_chan_gui_duyet_khi_con_nhan_dinh_bat_buoc_dang_Conflict()
    {
        var fixture = new TriangulationFixture();
        using var _ = fixture;

        var session = fixture.WithSession();
        fixture.WithSealedSubmission();
        fixture.WithClaimResult("TC3", CeilingOutcomes.RetakeDefense2);

        // Một nhận định ĐIỀU KIỆN còn xung đột: hội đồng phải chốt nó trước (FR-TRI-04).
        fixture.WithClaimResult(
            "C1", null, status: ClaimResultStatuses.Conflict, category: ClaimCategories.Condition);

        fixture.AsChair();

        var draft = await fixture.CreateDraft().Handle(
            new CreateDecisionDraftCommand(session.Id), CancellationToken.None);

        await fixture.UpdateDraft().Handle(
            new UpdateDecisionDraftCommand(
                draft.Id,
                MilestoneOutcomes.RetakeDefense2,
                null,
                null,
                [
                    new StudentOutcomeInput(
                        fixture.Leader.UserId, MilestoneOutcomes.RetakeDefense2, null),
                    new StudentOutcomeInput(
                        fixture.Member.UserId, MilestoneOutcomes.RetakeDefense2, null),
                ]),
            CancellationToken.None);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.Submit().Handle(
                new SubmitDecisionForApprovalCommand(draft.Id), CancellationToken.None));

        Assert.Equal(ErrorCodes.MandatoryClaimsUnsettled, error.Code);
        Assert.Contains("C1", error.Detail);
    }

    [Fact]
    public async Task Nhan_dinh_TIEU_CHI_chua_chot_KHONG_chan_gui_duyet()
    {
        var fixture = new TriangulationFixture();
        using var _ = fixture;

        var session = fixture.WithSession();
        fixture.WithSealedSubmission();
        fixture.WithClaimResult("TC3", CeilingOutcomes.RetakeDefense2);

        // BR-32 chỉ kiểm nhận định ĐIỀU KIỆN: một tiêu chí chưa chốt làm kết luận kém chính xác,
        // không làm nó vô nghĩa.
        fixture.WithClaimResult(
            "TC7", null, status: ClaimResultStatuses.Conflict, category: ClaimCategories.Criterion);

        fixture.AsChair();

        var draft = await fixture.CreateDraft().Handle(
            new CreateDecisionDraftCommand(session.Id), CancellationToken.None);

        await fixture.UpdateDraft().Handle(
            new UpdateDecisionDraftCommand(
                draft.Id,
                MilestoneOutcomes.RetakeDefense2,
                null,
                null,
                [
                    new StudentOutcomeInput(
                        fixture.Leader.UserId, MilestoneOutcomes.RetakeDefense2, null),
                    new StudentOutcomeInput(
                        fixture.Member.UserId, MilestoneOutcomes.RetakeDefense2, null),
                ]),
            CancellationToken.None);

        var submitted = await fixture.Submit().Handle(
            new SubmitDecisionForApprovalCommand(draft.Id), CancellationToken.None);

        Assert.Equal(DecisionStatuses.PendingApproval, submitted.Status);
        Assert.NotNull(submitted.SubmittedForApprovalAt);
    }

    [Fact]
    public async Task Thieu_ket_luan_cua_mot_sinh_vien_thi_khong_gui_duyet_duoc()
    {
        var (fixture, decisionId) = await DraftAsync(CeilingOutcomes.RetakeDefense2);
        using var _ = fixture;

        await fixture.UpdateDraft().Handle(
            new UpdateDecisionDraftCommand(
                decisionId,
                MilestoneOutcomes.RetakeDefense2,
                null,
                null,
                [new StudentOutcomeInput(
                    fixture.Leader.UserId, MilestoneOutcomes.RetakeDefense2, null)]),
            CancellationToken.None);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.Submit().Handle(
                new SubmitDecisionForApprovalCommand(decisionId), CancellationToken.None));

        Assert.Equal(ErrorCodes.StudentOutcomesIncomplete, error.Code);
    }

    // ── BR-09 · Duyệt khi MỌI thành viên hội đồng đã ký ─────────────────────────

    /// <summary>Quyết định đã gửi duyệt, với kết luận hợp lệ cho cả nhóm và hai sinh viên.</summary>
    private static async Task<(TriangulationFixture Fixture, int DecisionId)> SubmittedAsync()
    {
        var (fixture, decisionId) = await DraftAsync(CeilingOutcomes.RetakeDefense2);

        await fixture.UpdateDraft().Handle(
            new UpdateDecisionDraftCommand(
                decisionId,
                MilestoneOutcomes.RetakeDefense2,
                null,
                null,
                [
                    new StudentOutcomeInput(
                        fixture.Leader.UserId, MilestoneOutcomes.RetakeDefense2, null),
                    new StudentOutcomeInput(
                        fixture.Member.UserId, MilestoneOutcomes.RetakeDefense2, null),
                ]),
            CancellationToken.None);

        await fixture.Submit().Handle(
            new SubmitDecisionForApprovalCommand(decisionId), CancellationToken.None);

        return (fixture, decisionId);
    }

    [Fact]
    public async Task Mot_chu_ky_chua_du_de_duyet_khi_hoi_dong_co_hai_nguoi()
    {
        var (fixture, decisionId) = await SubmittedAsync();
        using var _ = fixture;

        var afterChair = await fixture.AsChair().Sign().Handle(
            new SignDecisionCommand(decisionId, Approve: true, Comment: null),
            CancellationToken.None);

        // BR-09 · Approved khi MỌI thành viên duyệt — không phải khi Chủ tịch duyệt.
        Assert.Equal(DecisionStatuses.PendingApproval, afterChair.Status);
        Assert.Equal(2, afterChair.CouncilMemberCount);
        Assert.Single(afterChair.Approvals);
    }

    [Fact]
    public async Task Du_moi_chu_ky_thi_quyet_dinh_thanh_Approved()
    {
        var (fixture, decisionId) = await SubmittedAsync();
        using var _ = fixture;

        await fixture.AsChair().Sign().Handle(
            new SignDecisionCommand(decisionId, true, null), CancellationToken.None);

        var approved = await fixture.AsReviewer().Sign().Handle(
            new SignDecisionCommand(decisionId, true, null), CancellationToken.None);

        Assert.Equal(DecisionStatuses.Approved, approved.Status);
        Assert.NotNull(approved.ApprovedAt);
    }

    [Fact]
    public async Task Ky_hai_lan_bi_chan()
    {
        var (fixture, decisionId) = await SubmittedAsync();
        using var _ = fixture;

        await fixture.AsChair().Sign().Handle(
            new SignDecisionCommand(decisionId, true, null), CancellationToken.None);

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.AsChair().Sign().Handle(
                new SignDecisionCommand(decisionId, true, null), CancellationToken.None));

        Assert.Equal(ErrorCodes.DecisionAlreadySigned, error.Code);
    }

    [Fact]
    public async Task Tu_choi_phai_co_nhan_xet()
    {
        var (fixture, decisionId) = await SubmittedAsync();
        using var _ = fixture;

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.AsReviewer().Sign().Handle(
                new SignDecisionCommand(decisionId, Approve: false, Comment: null),
                CancellationToken.None));

        Assert.Equal(ErrorCodes.RejectionCommentRequired, error.Code);
    }

    [Fact]
    public async Task Tu_choi_XOA_SACH_chu_ky_va_tra_quyet_dinh_ve_nhap()
    {
        var (fixture, decisionId) = await SubmittedAsync();
        using var _ = fixture;

        await fixture.AsChair().Sign().Handle(
            new SignDecisionCommand(decisionId, true, null), CancellationToken.None);

        var rejected = await fixture.AsReviewer().Sign().Handle(
            new SignDecisionCommand(decisionId, false, "biên bản chưa nêu lỗi show-stopper"),
            CancellationToken.None);

        Assert.Equal(DecisionStatuses.Draft, rejected.Status);
        Assert.Null(rejected.SubmittedForApprovalAt);

        // Một chữ ký là chữ ký trên MỘT nội dung: giữ lại chữ ký của Chủ tịch sau khi hội đồng sửa
        // nội dung nghĩa là hệ thống nói họ đã duyệt thứ họ chưa từng đọc (BR-09). Chỉ còn lại
        // chính dòng từ chối, để hội đồng biết phải sửa gì.
        var remaining = Assert.Single(rejected.Approvals);
        Assert.Equal(DecisionApprovalDecisions.Rejected, remaining.Decision);
        Assert.Equal(fixture.Reviewer.UserId, remaining.LecturerId);
    }

    [Fact]
    public async Task Gui_duyet_lai_xoa_chu_ky_DUYET_nhung_GIU_nhan_xet_tu_choi()
    {
        var (fixture, decisionId) = await SubmittedAsync();
        using var _ = fixture;

        await fixture.AsChair().Sign().Handle(
            new SignDecisionCommand(decisionId, true, null), CancellationToken.None);

        await fixture.AsReviewer().Sign().Handle(
            new SignDecisionCommand(decisionId, false, "cần sửa biên bản"), CancellationToken.None);

        var resubmitted = await fixture.AsChair().Submit().Handle(
            new SubmitDecisionForApprovalCommand(decisionId), CancellationToken.None);

        Assert.Equal(DecisionStatuses.PendingApproval, resubmitted.Status);

        // Chữ ký duyệt của Chủ tịch đã bị xoá (nội dung đã đổi), nhưng biên bản vì sao quyết định
        // từng bị bác thì còn — nếu không, sau một vòng từ chối → sửa → gửi lại sẽ không còn dấu vết.
        var kept = Assert.Single(resubmitted.Approvals);
        Assert.Equal(DecisionApprovalDecisions.Rejected, kept.Decision);
        Assert.Equal("cần sửa biên bản", kept.Comment);
    }

    [Fact]
    public async Task Nguoi_tung_tu_choi_van_ky_duyet_duoc_va_chi_Approved_moi_duoc_dem_cho_BR_09()
    {
        var (fixture, decisionId) = await SubmittedAsync();
        using var _ = fixture;

        await fixture.AsReviewer().Sign().Handle(
            new SignDecisionCommand(decisionId, false, "cần sửa biên bản"), CancellationToken.None);

        await fixture.AsChair().Submit().Handle(
            new SubmitDecisionForApprovalCommand(decisionId), CancellationToken.None);

        // Dòng Rejected còn lại KHÔNG phải một chữ ký: Chủ tịch ký xong mà quyết định vẫn chờ.
        var afterChair = await fixture.AsChair().Sign().Handle(
            new SignDecisionCommand(decisionId, true, null), CancellationToken.None);
        Assert.Equal(DecisionStatuses.PendingApproval, afterChair.Status);

        // Người từng từ chối nay đồng ý: dòng cũ đổi tại chỗ (khoá duy nhất), không ném "đã ký".
        var afterReviewer = await fixture.AsReviewer().Sign().Handle(
            new SignDecisionCommand(decisionId, true, null), CancellationToken.None);

        Assert.Equal(DecisionStatuses.Approved, afterReviewer.Status);
        Assert.All(afterReviewer.Approvals, a => Assert.Equal(DecisionApprovalDecisions.Approved, a.Decision));
    }

    // ── FR-TRI-09 · Công bố ──────────────────────────────────────────────────────

    /// <summary>Quyết định đã được mọi thành viên duyệt.</summary>
    private static async Task<(TriangulationFixture Fixture, int DecisionId)> ApprovedAsync()
    {
        var (fixture, decisionId) = await SubmittedAsync();

        await fixture.AsChair().Sign().Handle(
            new SignDecisionCommand(decisionId, true, null), CancellationToken.None);

        await fixture.AsReviewer().Sign().Handle(
            new SignDecisionCommand(decisionId, true, null), CancellationToken.None);

        return (fixture, decisionId);
    }

    [Fact]
    public async Task Cong_bo_dat_ket_luan_hieu_luc_va_thong_bao_cho_nhom()
    {
        var (fixture, decisionId) = await ApprovedAsync();
        using var _ = fixture;

        var published = await fixture.AsChair().PublishDecision().Handle(
            new PublishDecisionCommand(decisionId), CancellationToken.None);

        Assert.Equal(DecisionStatuses.Published, published.Status);
        Assert.NotNull(published.PublishedAt);

        // Kết luận HIỆU LỰC bằng kết luận hội đồng chọn tại lúc công bố; về sau chỉ job FR-TRI-10
        // đổi nó (BR-30).
        Assert.Equal(MilestoneOutcomes.RetakeDefense2, published.EffectiveOutcome);
        Assert.All(
            published.StudentOutcomes,
            o => Assert.Equal(MilestoneOutcomes.RetakeDefense2, o.EffectiveOutcome));

        // Cả hai thành viên nhóm nhận thư (FR-TRI-09).
        Assert.Equal(2, fixture.Email.DecisionPublishedNotices.Count);

        // FR-RPT-04 · Link phải là route của frontend.
        var notices = await fixture.Db.Context.Notifications.AsNoTracking().ToListAsync();
        Assert.NotEmpty(notices);
        Assert.All(notices, n => Assert.Equal("/team/results", n.LinkUrl));
    }

    /// <summary>
    /// Nháp Pass của một mốc Council 2: mốc đó không có khung riêng, nên không ai chấm được gì.
    /// </summary>
    private static async Task<(TriangulationFixture Fixture, int DecisionId)> SecondDefenseDraftAsync(
        string outcomeMode)
    {
        var fixture = new TriangulationFixture(MilestoneTypes.DefenseCommittee, OutcomeModes.ScoreMatrix);
        fixture.WithScoreComponent("P1");

        var round = fixture.Db.AddRound(
            fixture.Term.Id,
            MilestoneTypes.SecondDefense,
            sequence: 4,
            sourceRoundId: fixture.Round.Id,
            status: RoundStatuses.Reviewing);
        round.OutcomeMode = outcomeMode;

        var council = fixture.Db.AddCouncil(
            round.Id,
            "C-TRI-02",
            null,
            (fixture.Chair.UserId, CouncilRoles.Chair),
            (fixture.Reviewer.UserId, CouncilRoles.Reviewer));
        var slot = fixture.Db.AddTimeSlots(round.Id, dayCount: 1, slotsPerDay: 1)[0];
        var session = fixture.Db.AddReviewSession(
            round.Id, fixture.Db.AddCouncilSlot(council.Id, slot.Id).Id, fixture.Team.Id);
        await fixture.Db.Context.SaveChangesAsync();

        fixture.AsChair();

        var draft = await fixture.CreateDraft().Handle(
            new CreateDecisionDraftCommand(session.Id), CancellationToken.None);

        await fixture.UpdateDraft().Handle(
            new UpdateDecisionDraftCommand(
                draft.Id,
                MilestoneOutcomes.Pass,
                null,
                null,
                [
                    new StudentOutcomeInput(fixture.Leader.UserId, MilestoneOutcomes.Pass, null),
                    new StudentOutcomeInput(fixture.Member.UserId, MilestoneOutcomes.Pass, null),
                ]),
            CancellationToken.None);

        return (fixture, draft.Id);
    }

    [Theory]
    [InlineData(OutcomeModes.ScoreMatrix)]
    [InlineData(OutcomeModes.ClaimCeiling)]
    public async Task Council_2_khong_co_tieu_chi_thi_khong_gui_duyet_duoc(string outcomeMode)
    {
        var (fixture, decisionId) = await SecondDefenseDraftAsync(outcomeMode);
        using var _ = fixture;

        // Trước đây "không có ô nào để thiếu" được đọc thành "đã chấm đủ", nên Council 2 công bố
        // được Pass mà chưa ai chấm điểm.
        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.Submit().Handle(
                new SubmitDecisionForApprovalCommand(decisionId), CancellationToken.None));

        Assert.Equal(ErrorCodes.RoundCriteriaNotConfigured, error.Code);
    }

    [Fact]
    public async Task Council_2_da_duyet_tu_truoc_cung_khong_cong_bo_duoc_khi_khong_co_tieu_chi()
    {
        var (fixture, decisionId) = await SecondDefenseDraftAsync(OutcomeModes.ScoreMatrix);
        using var _ = fixture;

        // Quyết định đã qua bước gửi duyệt trước khi có phép chặn ở đó.
        var decision = await fixture.Db.Context.MilestoneDecisions.SingleAsync(d => d.Id == decisionId);
        decision.Status = DecisionStatuses.Approved;
        await fixture.Db.Context.SaveChangesAsync();

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.PublishDecision().Handle(
                new PublishDecisionCommand(decisionId), CancellationToken.None));

        Assert.Equal(ErrorCodes.RoundCriteriaNotConfigured, error.Code);
    }

    [Fact]
    public async Task Cong_bo_khi_chua_duoc_duyet_bi_chan()
    {
        var (fixture, decisionId) = await SubmittedAsync();
        using var _ = fixture;

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.AsChair().PublishDecision().Handle(
                new PublishDecisionCommand(decisionId), CancellationToken.None));

        Assert.Equal(ErrorCodes.DecisionStatusInvalid, error.Code);
    }

    [Fact]
    public async Task Quyet_dinh_da_cong_bo_la_CHI_DOC()
    {
        var (fixture, decisionId) = await ApprovedAsync();
        using var _ = fixture;

        await fixture.AsChair().PublishDecision().Handle(
            new PublishDecisionCommand(decisionId), CancellationToken.None);

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.UpdateDraft().Handle(
                new UpdateDecisionDraftCommand(
                    decisionId, MilestoneOutcomes.Redo, "đổi ý", null, []),
                CancellationToken.None));

        Assert.Equal(ErrorCodes.DecisionNotEditable, error.Code);
    }

    [Fact]
    public async Task BR_29_cong_bo_muon_van_thanh_cong_nhung_canh_bao_Program_Manager()
    {
        var (fixture, decisionId) = await ApprovedAsync();
        using var _ = fixture;

        // Mốc cho 48 giờ (AcademicDefaults.DecisionPublishHours); đẩy đồng hồ qua hạn đó.
        fixture.Clock.Advance(TimeSpan.FromHours(72));

        var published = await fixture.AsChair().PublishDecision().Handle(
            new PublishDecisionCommand(decisionId), CancellationToken.None);

        // Cảnh báo chứ KHÔNG chặn: chặn sẽ để nhóm vĩnh viễn không biết kết luận của mình.
        Assert.Equal(DecisionStatuses.Published, published.Status);
        Assert.True(published.PublishedLate);
        Assert.NotEmpty(fixture.Email.OverdueNotices);
    }

    [Fact]
    public async Task Cong_bo_dung_han_thi_khong_canh_bao()
    {
        var (fixture, decisionId) = await ApprovedAsync();
        using var _ = fixture;

        var published = await fixture.AsChair().PublishDecision().Handle(
            new PublishDecisionCommand(decisionId), CancellationToken.None);

        Assert.False(published.PublishedLate);
        Assert.Empty(fixture.Email.OverdueNotices);
    }

    // ── BR-23 · Sinh viên chỉ thấy quyết định đã công bố ───────────────────────

    [Fact]
    public async Task Sinh_vien_khong_doc_duoc_quyet_dinh_chua_cong_bo()
    {
        var (fixture, _) = await DraftAsync();
        using var _2 = fixture;

        // 404 chứ không 403: biết rằng "đang có một quyết định nhưng bạn chưa được xem" đã là một
        // phần thông tin về kết quả (BR-23).
        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.AsLeader().GetDecision().Handle(
                new GetDecisionQuery(fixture.Session!.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Sinh_vien_doc_duoc_quyet_dinh_SAU_khi_cong_bo()
    {
        var (fixture, decisionId) = await ApprovedAsync();
        using var _ = fixture;

        await fixture.AsChair().PublishDecision().Handle(
            new PublishDecisionCommand(decisionId), CancellationToken.None);

        var decision = await fixture.AsLeader().GetDecision().Handle(
            new GetDecisionQuery(fixture.Session!.Id), CancellationToken.None);

        Assert.Equal(DecisionStatuses.Published, decision.Status);
    }

    [Fact]
    public async Task Sinh_vien_chi_thay_ket_luan_cua_CHINH_minh()
    {
        var (fixture, _, _) = await PublishedWithRevisionsAsync();
        using var _2 = fixture;
        var query = new GetDecisionQuery(fixture.Session!.Id);

        // SCR-57 · "own outcome": không ai trong nhóm đọc được kết luận của bạn mình, kể cả trưởng nhóm.
        var byLeader = await fixture.AsLeader().GetDecision().Handle(query, CancellationToken.None);
        Assert.Equal(fixture.Leader.UserId, Assert.Single(byLeader.StudentOutcomes).StudentId);

        var byMember = await fixture.AsMember().GetDecision().Handle(query, CancellationToken.None);
        Assert.Equal(fixture.Member.UserId, Assert.Single(byMember.StudentOutcomes).StudentId);

        // Kết luận và mục cần xử lý của NHÓM thì cả nhóm vẫn đọc đủ.
        Assert.Equal(MilestoneOutcomes.PassWithRevisions, byMember.FinalOutcome);
        Assert.Single(byMember.ActionItems);

        // GVHD và hội đồng đọc đủ cả nhóm.
        var bySupervisor = await fixture.AsSupervisor().GetDecision().Handle(query, CancellationToken.None);
        var byChair = await fixture.AsChair().GetDecision().Handle(query, CancellationToken.None);
        Assert.Equal(2, bySupervisor.StudentOutcomes.Count);
        Assert.Equal(2, byChair.StudentOutcomes.Count);
    }

    [Fact]
    public async Task Nguoi_ngoai_nhom_khong_doc_duoc_quyet_dinh()
    {
        var (fixture, decisionId) = await ApprovedAsync();
        using var _ = fixture;

        await fixture.AsChair().PublishDecision().Handle(
            new PublishDecisionCommand(decisionId), CancellationToken.None);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.AsOutsider().GetDecision().Handle(
                new GetDecisionQuery(fixture.Session!.Id), CancellationToken.None));
    }

    // ── FR-TRI-10 và BR-30 · Theo dõi hạn sửa ───────────────────────────────────

    /// <summary>Quyết định đã công bố với kết luận <c>PassWithRevisions</c> và một mục bắt buộc.</summary>
    private static async Task<(TriangulationFixture Fixture, int DecisionId, int ActionItemId)>
        PublishedWithRevisionsAsync()
    {
        var (fixture, decisionId) = await DraftAsync();

        var item = await fixture.CreateActionItem().Handle(
            new CreateActionItemCommand(
                decisionId,
                ActionItemPriorities.Mandatory,
                "Bổ sung kịch bản kiểm thử cho UC-03",
                null,
                null,
                null),
            CancellationToken.None);

        var dueAt = fixture.Clock.UtcNow.AddDays(7);

        await fixture.UpdateDraft().Handle(
            new UpdateDecisionDraftCommand(
                decisionId,
                MilestoneOutcomes.PassWithRevisions,
                null,
                dueAt,
                [
                    new StudentOutcomeInput(
                        fixture.Leader.UserId, MilestoneOutcomes.PassWithRevisions, null),
                    new StudentOutcomeInput(
                        fixture.Member.UserId, MilestoneOutcomes.PassWithRevisions, null),
                ]),
            CancellationToken.None);

        await fixture.Submit().Handle(
            new SubmitDecisionForApprovalCommand(decisionId), CancellationToken.None);

        await fixture.AsChair().Sign().Handle(
            new SignDecisionCommand(decisionId, true, null), CancellationToken.None);

        await fixture.AsReviewer().Sign().Handle(
            new SignDecisionCommand(decisionId, true, null), CancellationToken.None);

        await fixture.AsChair().PublishDecision().Handle(
            new PublishDecisionCommand(decisionId), CancellationToken.None);

        return (fixture, decisionId, item.Id);
    }

    [Fact]
    public async Task BR_30_qua_han_ma_con_muc_bat_buoc_chua_xac_minh_thi_ket_luan_hieu_luc_thanh_Redo()
    {
        var (fixture, decisionId, _) = await PublishedWithRevisionsAsync();
        using var _2 = fixture;

        fixture.Clock.Advance(TimeSpan.FromDays(8));

        var processed = await fixture.FollowUp().FollowUpAsync(decisionId, CancellationToken.None);

        Assert.True(processed);

        var decision = await fixture.Db.Context.MilestoneDecisions
            .AsNoTracking()
            .SingleAsync(d => d.Id == decisionId);

        Assert.Equal(RevisionFollowUpResults.Failed, decision.FollowUpResult);
        Assert.Equal(MilestoneOutcomes.Redo, decision.EffectiveOutcome);

        // Kết luận hội đồng ĐÃ CHỌN không bị sửa: quyết định đã công bố là bản ghi không được đổi.
        Assert.Equal(MilestoneOutcomes.PassWithRevisions, decision.FinalOutcome);

        // BR-35 vẫn áp: mọi sinh viên cũng xuống Redo, nếu không thì kết luận của họ tốt hơn của
        // nhóm.
        var studentOutcomes = await fixture.Db.Context.DecisionStudentOutcomes
            .AsNoTracking()
            .Where(o => o.DecisionId == decisionId)
            .ToListAsync();

        Assert.All(studentOutcomes, o => Assert.Equal(MilestoneOutcomes.Redo, o.EffectiveOutcome));

        // Nhóm VÀ hội đồng đều được thông báo (FR-TRI-10).
        Assert.NotEmpty(fixture.Email.RevisionFollowUpNotices);
    }

    [Fact]
    public async Task Moi_muc_bat_buoc_da_xac_minh_thi_theo_doi_la_Completed()
    {
        var (fixture, decisionId, actionItemId) = await PublishedWithRevisionsAsync();
        using var _2 = fixture;

        await fixture.AsLeader().RespondToActionItem().Handle(
            new RespondToActionItemCommand(actionItemId, "Đã bổ sung 12 ca kiểm thử.", null),
            CancellationToken.None);

        await fixture.AsReviewer().VerifyActionItem().Handle(
            new VerifyActionItemCommand(actionItemId, Verify: true, Note: null),
            CancellationToken.None);

        fixture.Clock.Advance(TimeSpan.FromDays(8));

        await fixture.FollowUp().FollowUpAsync(decisionId, CancellationToken.None);

        var decision = await fixture.Db.Context.MilestoneDecisions
            .AsNoTracking()
            .SingleAsync(d => d.Id == decisionId);

        Assert.Equal(RevisionFollowUpResults.Completed, decision.FollowUpResult);

        // Kết luận hiệu lực giữ nguyên: nhóm đã sửa xong.
        Assert.Equal(MilestoneOutcomes.PassWithRevisions, decision.EffectiveOutcome);
    }

    [Fact]
    public async Task Theo_doi_chi_chay_MOT_lan_cho_moi_quyet_dinh()
    {
        var (fixture, decisionId, _) = await PublishedWithRevisionsAsync();
        using var _2 = fixture;

        fixture.Clock.Advance(TimeSpan.FromDays(8));

        Assert.True(await fixture.FollowUp().FollowUpAsync(decisionId, CancellationToken.None));

        // `FollowUpResult` là cờ idempotent: job chạy lại sau khi khởi động lại không xử lý hai lần.
        Assert.False(await fixture.FollowUp().FollowUpAsync(decisionId, CancellationToken.None));
    }

    [Fact]
    public async Task Chua_toi_han_thi_job_khong_xu_ly()
    {
        var (fixture, _, _) = await PublishedWithRevisionsAsync();
        using var _2 = fixture;

        var processed = await fixture.FollowUp().RunAsync(CancellationToken.None);

        Assert.Equal(0, processed);
    }

    // ── FR-TRI-11, FR-TRI-12 · Mục cần xử lý ────────────────────────────────────

    [Fact]
    public async Task Chi_LEADER_tra_loi_duoc_muc_can_xu_ly()
    {
        var (fixture, _, actionItemId) = await PublishedWithRevisionsAsync();
        using var _2 = fixture;

        // BR-05 · Một trả lời là lời của cả nhóm, nên nó phải có một người chịu trách nhiệm.
        await Assert.ThrowsAnyAsync<AppException>(() =>
            fixture.AsMember().RespondToActionItem().Handle(
                new RespondToActionItemCommand(actionItemId, "tôi đã sửa", null),
                CancellationToken.None));

        var responded = await fixture.AsLeader().RespondToActionItem().Handle(
            new RespondToActionItemCommand(actionItemId, "Đã bổ sung 12 ca kiểm thử.", null),
            CancellationToken.None);

        Assert.Equal(ActionItemStatuses.Submitted, responded.Status);
        Assert.Equal(fixture.Leader.UserId, responded.RespondedByUserId);
    }

    [Fact]
    public async Task Minh_chung_dinh_kem_phai_la_tai_lieu_cua_chinh_nhom()
    {
        var (fixture, _, actionItemId) = await PublishedWithRevisionsAsync();
        using var _2 = fixture;

        var otherTeam = fixture.Db.AddTeam(fixture.Term.Id, "TRI-KHAC");
        var foreign = fixture.Db.AddArtifact(
            fixture.Db.AddSubmission(otherTeam.Id, fixture.Round.Id).Id, fixture.Leader.UserId);

        // Id tuần tự, đoán được: đính được tài liệu của nhóm khác là đọc được nó qua đường tải của mục.
        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.AsLeader().RespondToActionItem().Handle(
                new RespondToActionItemCommand(actionItemId, "xem file", foreign.Id),
                CancellationToken.None));

        var own = fixture.Db.AddArtifact(fixture.Submission!.Id, fixture.Leader.UserId);

        var responded = await fixture.AsLeader().RespondToActionItem().Handle(
            new RespondToActionItemCommand(actionItemId, "xem file", own.Id), CancellationToken.None);

        Assert.Equal(own.Id, responded.ResponseArtifactId);
    }

    [Fact]
    public async Task Hoi_dong_mo_duoc_minh_chung_dinh_kem_nam_o_bo_nhap_cua_moc_sau()
    {
        var (fixture, _, actionItemId) = await PublishedWithRevisionsAsync();
        using var _2 = fixture;

        var nextRound = fixture.Db.AddRound(
            fixture.Term.Id, MilestoneTypes.DefenseCommittee, sequence: 9, frameworkId: fixture.Framework.Id);
        var artifact = fixture.Db.AddArtifact(
            fixture.Db.AddSubmission(fixture.Team.Id, nextRound.Id).Id, fixture.Leader.UserId);

        var store = new FakeArtifactStore();
        artifact.StorageKey = (await store.SaveAsync(
            new MemoryStream("%PDF-1.7"u8.ToArray()), ".pdf", CancellationToken.None)).StorageKey;
        artifact.Sha256 = null;
        await fixture.Db.Context.SaveChangesAsync();

        DownloadResponseArtifactQueryHandler Download() => new(
            fixture.Db.Context, fixture.Access(), new ArtifactFileReader(fixture.Db.Context, store));
        var query = new DownloadResponseArtifactQuery(actionItemId);

        // Chưa ai trả lời thì chưa có gì để mở.
        fixture.AsReviewer();
        await Assert.ThrowsAsync<NotFoundException>(() => Download().Handle(query, default));

        await fixture.AsLeader().RespondToActionItem().Handle(
            new RespondToActionItemCommand(actionItemId, "bản sửa", artifact.Id), CancellationToken.None);

        fixture.AsReviewer();
        await using var opened = (await Download().Handle(query, default)).Content;
        Assert.NotEqual(-1, opened.ReadByte());

        fixture.AsOutsider();
        await Assert.ThrowsAsync<NotFoundException>(() => Download().Handle(query, default));

        // SCR-53 · PM không phụ trách nhóm không mở được tài liệu của nhóm qua đường này.
        fixture.AsProgramManager();
        var denied = await Assert.ThrowsAsync<ForbiddenException>(() => Download().Handle(query, default));
        Assert.Equal(ErrorCodes.ForbiddenAssignment, denied.Code);

        fixture.AsSupervisor().CurrentUser.Roles = [RoleNames.ProgramManager, RoleNames.Lecturer];
        await using var bySupervisor = (await Download().Handle(query, default)).Content;
        Assert.NotEqual(-1, bySupervisor.ReadByte());
    }

    [Fact]
    public async Task Tra_loi_sau_HAN_bi_chan()
    {
        var (fixture, _, actionItemId) = await PublishedWithRevisionsAsync();
        using var _2 = fixture;

        fixture.Clock.Advance(TimeSpan.FromDays(8));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.AsLeader().RespondToActionItem().Handle(
                new RespondToActionItemCommand(actionItemId, "sửa muộn", null),
                CancellationToken.None));

        Assert.Equal(ErrorCodes.ActionItemPastDue, error.Code);
    }

    [Fact]
    public async Task Tu_choi_mot_tra_loi_PHAI_co_ghi_chu_va_nhom_gui_lai_duoc()
    {
        var (fixture, _, actionItemId) = await PublishedWithRevisionsAsync();
        using var _2 = fixture;

        await fixture.AsLeader().RespondToActionItem().Handle(
            new RespondToActionItemCommand(actionItemId, "đã sửa", null), CancellationToken.None);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.AsReviewer().VerifyActionItem().Handle(
                new VerifyActionItemCommand(actionItemId, Verify: false, Note: null),
                CancellationToken.None));

        Assert.Equal(ErrorCodes.VerificationNoteRequired, error.Code);

        var rejected = await fixture.AsReviewer().VerifyActionItem().Handle(
            new VerifyActionItemCommand(actionItemId, false, "chưa phủ luồng ngoại lệ"),
            CancellationToken.None);

        Assert.Equal(ActionItemStatuses.Rejected, rejected.Status);

        // Một lần từ chối KHÔNG phải bản án: nhóm gửi lại được nếu còn hạn, nếu không thì ghi chú
        // bắt buộc của người từ chối trở nên vô nghĩa.
        var resubmitted = await fixture.AsLeader().RespondToActionItem().Handle(
            new RespondToActionItemCommand(actionItemId, "đã thêm luồng ngoại lệ", null),
            CancellationToken.None);

        Assert.Equal(ActionItemStatuses.Submitted, resubmitted.Status);

        // Dấu vết của lần xác minh trước bị xoá: nó nói về một trả lời khác.
        Assert.Null(resubmitted.VerificationNote);
    }

    [Fact]
    public async Task Xac_minh_khi_chua_co_tra_loi_bi_chan()
    {
        var (fixture, _, actionItemId) = await PublishedWithRevisionsAsync();
        using var _2 = fixture;

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.AsReviewer().VerifyActionItem().Handle(
                new VerifyActionItemCommand(actionItemId, true, null), CancellationToken.None));

        Assert.Equal(ErrorCodes.ActionItemNotSubmitted, error.Code);
    }
}
