using TriAssess.Application.Common.Options;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Academic.Queries;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.UnitTests.Academic;

/// <summary>
/// FR-ACD-04 · Cấu hình mốc đánh giá: loại mốc, khung, vai hội đồng, tài liệu bắt buộc.
/// </summary>
/// <remarks>
/// Trọng tâm là luật ghép mốc với khung — <b>khung phải <c>Published</c> và CÙNG loại mốc</b>
/// (BR-21) — và trường hợp riêng của mốc <c>SecondDefense</c>, mốc duy nhất KHÔNG có khung mà có
/// mốc nguồn (SRS §5.5.1).
/// </remarks>
public sealed class RoundConfigurationTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private CreateRoundCommandHandler Create() => new(_db.Context, TestOptions.Academic());
    private UpdateRoundCommandHandler Update() => new(_db.Context);
    private ReplaceRoundCouncilRolesCommandHandler ReplaceRoles() => new(_db.Context);
    private ReplaceRoundRequiredArtifactTypesCommandHandler ReplaceTags() => new(_db.Context);
    private ListRoundsQueryHandler List() => new(_db.Context);
    private GetRoundRequiredArtifactTypesQueryHandler GetTags() => new(_db.Context);

    private static CreateRoundCommand NewRound(
        int termId,
        string milestoneType = MilestoneTypes.ScopeReview,
        int sequence = 1,
        int? frameworkId = null,
        int? sourceRoundId = null,
        IReadOnlyList<string>? requiredArtifactTypes = null) =>
        new(termId,
            milestoneType,
            $"Mốc {sequence}",
            sequence,
            null, frameworkId, sourceRoundId,
            null, null, null, null, null, null, null,
            requiredArtifactTypes);

    // ── Mặc định theo loại mốc (SRS §5.5.3) ───────────────────────────────────────

    [Theory]
    [InlineData(MilestoneTypes.ScopeReview, OutcomeModes.None, ReviewerPolicies.Free, 1)]
    [InlineData(MilestoneTypes.DesignReview, OutcomeModes.None, ReviewerPolicies.KeepAtLeastOne, 1)]
    [InlineData(MilestoneTypes.EligibilityCommittee, OutcomeModes.ClaimCeiling, ReviewerPolicies.AllNew, 1)]
    [InlineData(MilestoneTypes.DefenseCommittee, OutcomeModes.ScoreMatrix, ReviewerPolicies.Free, 3)]
    public async Task Moc_moi_nhan_mac_dinh_theo_loai_moc(
        string milestoneType,
        string expectedOutcomeMode,
        string expectedReviewerPolicy,
        int expectedCouncilRoleCount)
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework(milestoneType);

        var round = await Create().Handle(
            NewRound(term.Id, milestoneType, frameworkId: framework.Id), default);

        round.OutcomeMode.Should().Be(expectedOutcomeMode);
        round.ReviewerPolicy.Should().Be(expectedReviewerPolicy);
        round.Status.Should().Be(RoundStatuses.Draft);
        round.IsConfigurable.Should().BeTrue();

        round.CouncilRoles.Should().HaveCount(expectedCouncilRoleCount,
            "mốc không có vai hội đồng nào sẽ bị chặn ngay ở Draft → SlotRegistration");

        round.RequiredTeamSlots.Should().Be(new AcademicOptions().RequiredTeamSlots);
        round.TeamsPerCouncilSlot.Should().Be(new AcademicOptions().TeamsPerCouncilSlot);
        round.DecisionPublishHours.Should().Be(new AcademicOptions().DecisionPublishHours);
    }

    /// <summary>BR-09 · Thành phần hội đồng mặc định của CẢ năm loại mốc.</summary>
    [Theory]
    [InlineData(MilestoneTypes.ScopeReview, 0, 0, 2)]
    [InlineData(MilestoneTypes.DesignReview, 0, 0, 2)]
    [InlineData(MilestoneTypes.EligibilityCommittee, 0, 0, 3)]
    [InlineData(MilestoneTypes.DefenseCommittee, 1, 1, 3)]
    [InlineData(MilestoneTypes.SecondDefense, 1, 1, 3)]
    public async Task Hoi_dong_mac_dinh_dung_BR_09(
        string milestoneType, int chairs, int secretaries, int reviewers)
    {
        var term = _db.AddTerm();
        int? frameworkId = null, sourceRoundId = null;

        // Council 2 không có khung riêng: nó khai mốc nguồn.
        if (milestoneType == MilestoneTypes.SecondDefense)
        {
            sourceRoundId = _db.AddRound(term.Id, MilestoneTypes.EligibilityCommittee, sequence: 1,
                frameworkId: _db.AddFramework(MilestoneTypes.EligibilityCommittee).Id).Id;
        }
        else
        {
            frameworkId = _db.AddFramework(milestoneType).Id;
        }

        var round = await Create().Handle(
            NewRound(term.Id, milestoneType, sequence: 2, frameworkId, sourceRoundId), default);

        int CountOf(string role) => round.CouncilRoles.SingleOrDefault(r => r.CouncilRole == role)?.MemberCount ?? 0;

        (CountOf(CouncilRoles.Chair), CountOf(CouncilRoles.Secretary), CountOf(CouncilRoles.Reviewer))
            .Should().Be((chairs, secretaries, reviewers));
    }

    [Fact]
    public async Task Gia_tri_PM_gui_len_ghi_de_mac_dinh()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();

        var command = new CreateRoundCommand(
            term.Id, MilestoneTypes.ScopeReview, "Review 1", 1,
            OutcomeModes.ClaimCeiling, framework.Id, null,
            new DateTime(2026, 10, 1, 17, 0, 0, DateTimeKind.Utc),
            FinalizeCutoffHours: 24,
            RequiredTeamSlots: 8,
            TeamsPerCouncilSlot: 2,
            MaxSessionsPerLecturer: 5,
            ReviewerPolicy: ReviewerPolicies.AllNew,
            DecisionPublishHours: 72,
            RequiredArtifactTypes: null);

        var round = await Create().Handle(command, default);

        round.OutcomeMode.Should().Be(OutcomeModes.ClaimCeiling);
        round.RequiredTeamSlots.Should().Be(8);
        round.TeamsPerCouncilSlot.Should().Be(2);
        round.MaxSessionsPerLecturer.Should().Be(5);
        round.ReviewerPolicy.Should().Be(ReviewerPolicies.AllNew);
        round.DecisionPublishHours.Should().Be(72);
        round.FinalizeCutoffHours.Should().Be(24);
    }

    // ── Luật ghép mốc với khung (BR-21) ─────────────────────────────────────────

    [Fact]
    public async Task Khung_con_Draft_thi_khong_gan_duoc_cho_moc()
    {
        var term = _db.AddTerm();
        var draft = _db.AddFramework(status: FrameworkStatuses.Draft);

        var act = () => Create().Handle(NewRound(term.Id, frameworkId: draft.Id), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkNotPublished);
    }

    [Fact]
    public async Task Khung_khac_loai_moc_thi_bi_tu_choi()
    {
        var term = _db.AddTerm();
        var designFramework = _db.AddFramework(MilestoneTypes.DesignReview);

        var act = () => Create().Handle(
            NewRound(term.Id, MilestoneTypes.ScopeReview, frameworkId: designFramework.Id), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkMilestoneTypeMismatch);
    }

    [Fact]
    public async Task Moc_thuong_khong_co_frameworkId_thi_bi_VALIDATION_FAILED()
    {
        var term = _db.AddTerm();

        var act = () => Create().Handle(NewRound(term.Id), default);

        var error = await act.Should().ThrowAsync<AppValidationException>();
        error.Which.Errors.Should().ContainKey("frameworkId");
    }

    [Fact]
    public async Task Khung_khong_ton_tai_thi_NOT_FOUND()
    {
        var term = _db.AddTerm();

        var act = () => Create().Handle(NewRound(term.Id, frameworkId: 404), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ── Mốc SecondDefense: không khung, có mốc nguồn (SRS §5.5.1) ────────────────

    [Fact]
    public async Task Moc_SecondDefense_phai_tro_toi_mot_moc_binding_cung_ky()
    {
        var term = _db.AddTerm();
        var defenseFramework = _db.AddFramework(MilestoneTypes.DefenseCommittee);
        var binding = _db.AddRound(term.Id, MilestoneTypes.DefenseCommittee, 1, defenseFramework.Id);

        var round = await Create().Handle(
            NewRound(term.Id, MilestoneTypes.SecondDefense, 2, sourceRoundId: binding.Id), default);

        round.Framework.Should().BeNull("mốc SecondDefense kế thừa tiêu chí từ mốc nguồn");
        round.SourceRoundId.Should().Be(binding.Id);
        round.OutcomeMode.Should().Be(OutcomeModes.ScoreMatrix);
    }

    [Fact]
    public async Task Moc_SecondDefense_gui_frameworkId_thi_bi_tu_choi()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework(MilestoneTypes.DefenseCommittee);
        var binding = _db.AddRound(term.Id, MilestoneTypes.DefenseCommittee, 1, framework.Id);

        var act = () => Create().Handle(
            NewRound(term.Id, MilestoneTypes.SecondDefense, 2, framework.Id, binding.Id), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkNotAllowedForSecondDefense);
    }

    [Fact]
    public async Task Moc_SecondDefense_thieu_sourceRoundId_thi_bi_tu_choi()
    {
        var term = _db.AddTerm();

        var act = () => Create().Handle(
            NewRound(term.Id, MilestoneTypes.SecondDefense, 2), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.SourceRoundRequired);
    }

    [Fact]
    public async Task Moc_nguon_phai_la_moc_binding_Review_1_khong_duoc()
    {
        var term = _db.AddTerm();
        var scopeFramework = _db.AddFramework(MilestoneTypes.ScopeReview);

        // Review 1 có OutcomeMode = None nên nó không ra kết luận, tức không có hạng mục nào để
        // chuyển sang Council 2.
        var advisory = _db.AddRound(term.Id, MilestoneTypes.ScopeReview, 1, scopeFramework.Id);

        var act = () => Create().Handle(
            NewRound(term.Id, MilestoneTypes.SecondDefense, 2, sourceRoundId: advisory.Id), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.SourceRoundNotBinding);
    }

    [Fact]
    public async Task Moc_nguon_thuoc_ky_khac_thi_bi_tu_choi()
    {
        var thisTerm = _db.AddTerm("FA26");
        var otherTerm = _db.AddTerm("SP26");
        var framework = _db.AddFramework(MilestoneTypes.DefenseCommittee);
        var foreignBinding = _db.AddRound(otherTerm.Id, MilestoneTypes.DefenseCommittee, 1, framework.Id);

        var act = () => Create().Handle(
            NewRound(thisTerm.Id, MilestoneTypes.SecondDefense, 2, sourceRoundId: foreignBinding.Id),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.SourceRoundNotInSameTerm);
    }

    [Fact]
    public async Task Moc_thuong_gui_sourceRoundId_thi_bi_tu_choi()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework(MilestoneTypes.DefenseCommittee);
        var binding = _db.AddRound(term.Id, MilestoneTypes.DefenseCommittee, 1, framework.Id);
        var scopeFramework = _db.AddFramework(MilestoneTypes.ScopeReview);

        var act = () => Create().Handle(
            NewRound(term.Id, MilestoneTypes.ScopeReview, 2, scopeFramework.Id, binding.Id), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.SourceRoundNotAllowed);
    }

    // ── Thứ tự mốc là khoá nghiệp vụ ────────────────────────────────────────────

    [Fact]
    public async Task Thu_tu_moc_da_dung_trong_ky_thi_bi_ROUND_SEQUENCE_TAKEN()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        _db.AddRound(term.Id, frameworkId: framework.Id, sequence: 1);

        var act = () => Create().Handle(NewRound(term.Id, frameworkId: framework.Id), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.RoundSequenceTaken);
    }

    [Fact]
    public async Task Hai_ky_dung_cung_thu_tu_moc_thi_khong_sao()
    {
        var first = _db.AddTerm("FA26");
        var second = _db.AddTerm("SP27");
        var framework = _db.AddFramework();

        await Create().Handle(NewRound(first.Id, frameworkId: framework.Id), default);
        await Create().Handle(NewRound(second.Id, frameworkId: framework.Id), default);

        (await _db.Context.AssessmentRounds.CountAsync(r => r.Sequence == 1)).Should().Be(2);
    }

    [Fact]
    public async Task Doi_thu_tu_sang_cho_da_co_moc_khac_thi_bi_tu_choi()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        _db.AddRound(term.Id, frameworkId: framework.Id, sequence: 1);
        var second = _db.AddRound(term.Id, frameworkId: framework.Id, sequence: 2);

        var act = () => Update().Handle(
            new UpdateRoundCommand(second.Id, null, 1, null, null, null, null, false,
                null, null, null, null, false, null, null),
            default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.RoundSequenceTaken);
    }

    // ── Chỉ sửa được khi Draft / SlotRegistration ───────────────────────────────

    [Theory]
    [InlineData(RoundStatuses.Draft)]
    [InlineData(RoundStatuses.SlotRegistration)]
    public async Task Moc_con_Draft_hoac_SlotRegistration_thi_sua_duoc(string status)
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id, status: status);

        var updated = await Update().Handle(
            new UpdateRoundCommand(round.Id, "Tên mới", null, null, null, null, null, false,
                null, null, null, null, false, null, null),
            default);

        updated.Name.Should().Be("Tên mới");
    }

    [Theory]
    [InlineData(RoundStatuses.Scheduling, ErrorCodes.RoundNotConfigurable)]
    [InlineData(RoundStatuses.Submission, ErrorCodes.RoundNotConfigurable)]
    [InlineData(RoundStatuses.Reviewing, ErrorCodes.RoundNotConfigurable)]
    [InlineData(RoundStatuses.Closed, ErrorCodes.RoundClosed)]
    public async Task Moc_da_qua_SlotRegistration_thi_khong_sua_cau_hinh_duoc(
        string status,
        string expectedCode)
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id, status: status);

        var act = () => Update().Handle(
            new UpdateRoundCommand(round.Id, "Tên mới", null, null, null, null, null, false,
                null, null, null, null, false, null, null),
            default);

        var error = await act.Should().ThrowAsync<AppException>();
        error.Which.Code.Should().Be(expectedCode, "mốc Closed là chỉ đọc nên nó có mã lỗi RIÊNG");
    }

    [Fact]
    public async Task Go_han_dang_ky_slot_can_co_co_clearSlotRegistrationDeadline()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(
            term.Id,
            frameworkId: framework.Id,
            slotRegistrationDeadline: new DateTime(2026, 10, 1, 17, 0, 0, DateTimeKind.Utc));

        var untouched = await Update().Handle(
            new UpdateRoundCommand(round.Id, "Tên mới", null, null, null, null, null, false,
                null, null, null, null, false, null, null),
            default);

        untouched.SlotRegistrationDeadline.Should().NotBeNull("null nghĩa là KHÔNG ĐỔI");

        var cleared = await Update().Handle(
            new UpdateRoundCommand(round.Id, null, null, null, null, null, null, true,
                null, null, null, null, false, null, null),
            default);

        cleared.SlotRegistrationDeadline.Should().BeNull();
    }

    // ── Thành phần hội đồng (BR-09) ─────────────────────────────────────────────

    [Fact]
    public async Task Thay_thanh_phan_hoi_dong_gop_theo_vai_va_xoa_vai_khong_con()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework(MilestoneTypes.EligibilityCommittee);
        var round = _db.AddRound(term.Id, MilestoneTypes.EligibilityCommittee, 1, framework.Id);

        var updated = await ReplaceRoles().Handle(
            new ReplaceRoundCouncilRolesCommand(round.Id,
            [
                new CouncilRoleInput(CouncilRoles.Chair, 1),
                new CouncilRoleInput(CouncilRoles.Reviewer, 2),
            ]),
            default);

        updated.CouncilRoles.Should().HaveCount(2);
        updated.CouncilRoles.Single(r => r.CouncilRole == CouncilRoles.Reviewer).MemberCount.Should().Be(2);
        updated.CouncilRoles.Should().NotContain(r => r.CouncilRole == CouncilRoles.Secretary);
    }

    [Fact]
    public async Task Thay_thanh_phan_hoi_dong_cua_moc_da_Closed_thi_bi_423()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id, status: RoundStatuses.Closed);

        var act = () => ReplaceRoles().Handle(
            new ReplaceRoundCouncilRolesCommand(round.Id, [new CouncilRoleInput(CouncilRoles.Chair, 1)]),
            default);

        var error = await act.Should().ThrowAsync<LockedException>();
        error.Which.Code.Should().Be(ErrorCodes.RoundClosed);
    }

    // ── Tài liệu bắt buộc (FR-ACD-04 [v1.1]) ───────────────────────────────────

    [Fact]
    public async Task Khai_tai_lieu_bat_buoc_bang_tag_dang_hoat_dong()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id);

        var updated = await ReplaceTags().Handle(
            new ReplaceRoundRequiredArtifactTypesCommand(round.Id,
                [ArtifactTypeCodes.Slide, ArtifactTypeCodes.Report3]),
            default);

        updated.RequiredArtifactTypes.Should().BeEquivalentTo(
            [ArtifactTypeCodes.Slide, ArtifactTypeCodes.Report3]);
    }

    [Fact]
    public async Task Tag_da_bi_vo_hieu_hoa_thi_khong_chon_lam_tai_lieu_bat_buoc_duoc()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id);

        var tag = await _db.Context.ArtifactTypes.FirstAsync(a => a.Code == ArtifactTypeCodes.DemoVideo);
        tag.IsActive = false;
        await _db.Context.SaveChangesAsync();

        var act = () => ReplaceTags().Handle(
            new ReplaceRoundRequiredArtifactTypesCommand(round.Id, [ArtifactTypeCodes.DemoVideo]),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.ArtifactTypeInactive);
    }

    [Fact]
    public async Task Tag_khong_ton_tai_va_tag_bi_vo_hieu_hoa_la_HAI_ma_loi_khac_nhau()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id);

        var act = () => ReplaceTags().Handle(
            new ReplaceRoundRequiredArtifactTypesCommand(round.Id, ["KHONG-TON-TAI"]), default);

        var error = await act.Should().ThrowAsync<NotFoundException>();
        error.Which.Code.Should().Be(ErrorCodes.NotFound);
    }

    [Fact]
    public async Task Tap_tai_lieu_bat_buoc_rong_la_hop_le()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id);

        await ReplaceTags().Handle(
            new ReplaceRoundRequiredArtifactTypesCommand(round.Id, [ArtifactTypeCodes.Slide]), default);

        var cleared = await ReplaceTags().Handle(
            new ReplaceRoundRequiredArtifactTypesCommand(round.Id, []), default);

        cleared.RequiredArtifactTypes.Should().BeEmpty(
            "mốc không bắt buộc tài liệu nào là một cấu hình có thật");
    }

    [Fact]
    public async Task Truy_van_tai_lieu_bat_buoc_tra_ca_tap_dang_chon_va_danh_muc_de_chon()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id);

        await ReplaceTags().Handle(
            new ReplaceRoundRequiredArtifactTypesCommand(round.Id, [ArtifactTypeCodes.Slide]), default);

        var result = await GetTags().Handle(new GetRoundRequiredArtifactTypesQuery(round.Id), default);

        result.Required.Select(t => t.Code).Should().Equal([ArtifactTypeCodes.Slide]);
        result.Available.Should().HaveCount(ArtifactTypeCodes.Seed.Count);
        result.IsConfigurable.Should().BeTrue();
    }

    // ── Danh sách mốc ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Danh_sach_moc_tra_theo_dung_thu_tu_Sequence()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        _db.AddRound(term.Id, frameworkId: framework.Id, sequence: 3);
        _db.AddRound(term.Id, frameworkId: framework.Id, sequence: 1);
        _db.AddRound(term.Id, frameworkId: framework.Id, sequence: 2);

        var rounds = await List().Handle(new ListRoundsQuery(term.Id, null), default);

        rounds.Select(r => r.Sequence).Should().Equal([1, 2, 3]);
    }

    [Fact]
    public async Task Danh_sach_moc_cua_ky_khong_ton_tai_thi_NOT_FOUND()
    {
        var act = () => List().Handle(new ListRoundsQuery(404, null), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    public void Dispose() => _db.Dispose();
}
