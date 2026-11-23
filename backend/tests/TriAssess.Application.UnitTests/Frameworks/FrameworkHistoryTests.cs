using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Commands;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Application.Frameworks.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Frameworks;

/// <summary>
/// FR-FWK-07 · Lịch sử phiên bản tiêu chí: liệt kê phiên bản, so sánh hai phiên bản, và xem phiên
/// bản nào đã được dùng ở đâu.
/// </summary>
/// <remarks>
/// <para>
/// FR-FWK-07 trả lời hai yêu cầu của Review 1 (<i>"lịch sử tiêu chí"</i>, <i>"chú ý sync dữ liệu
/// giữa các rev"</i>) và là điều kiện để phiếu v1.1 giữ được câu <i>"each decision records the
/// version it used"</i>. Nó cũng vá một lỗ hổng thật: PM sửa được
/// <c>AssessmentRounds.FrameworkId</c> khi mốc còn <c>Draft</c>, nên nếu quyết định không tự lưu
/// phiên bản thì truy vết sẽ trỏ sai về sau.
/// </para>
/// <para>
/// Phép so sánh phải nói ĐÚNG CỘT NÀO đổi, không chỉ nói "nhận định này khác" — đó là tiêu chí
/// chấp nhận gọi tên từng cột: ngưỡng, dung sai, mức trần, cờ trọng yếu, nguồn, <c>CheckKey</c>.
/// </para>
/// </remarks>
public sealed class FrameworkHistoryTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 26, 8, 15);

    public FrameworkHistoryTests()
    {
        var pm = _db.AddUser("pm@fpt.edu.vn", "Người điều phối", roleId: RoleNames.Ids.ProgramManager);
        _currentUser.UserId = pm.Id;
    }

    private GetFrameworkHistoryQueryHandler History() => new(_db.Context);
    private GetFrameworkDiffQueryHandler Diff() => new(_db.Context);
    private GetFrameworkUsagesQueryHandler Usages() => new(_db.Context);
    private PublishFrameworkCommandHandler Publish() => new(_db.Context, _currentUser, _clock);
    private CreateFrameworkVersionCommandHandler CreateVersion() => new(_db.Context, _currentUser);

    // ── Lịch sử ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Lich_su_liet_ke_moi_phien_ban_theo_thu_tu_tang_dan()
    {
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 2, status: FrameworkStatuses.Draft);
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 1);
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 3, status: FrameworkStatuses.Archived);

        var history = await History().Handle(new GetFrameworkHistoryQuery("SE-REVIEW-1"), default);

        history.Code.Should().Be("SE-REVIEW-1");
        history.Versions.Select(v => v.Version).Should().Equal(1, 2, 3);
    }

    [Fact]
    public async Task Lich_su_tra_ma_khung_dung_du_URL_viet_chu_thuong()
    {
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1");

        var history = await History().Handle(new GetFrameworkHistoryQuery("se-review-1"), default);

        history.Code.Should().Be("SE-REVIEW-1");
        history.Versions.Should().ContainSingle();
    }

    [Fact]
    public async Task Lich_su_neu_nguoi_publish_va_thoi_diem_publish_cua_tung_phien_ban()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);
        _db.AddClaim(framework.Id, "R1-04", sources: ClaimSourcePillars.Internal);
        await Publish().Handle(new PublishFrameworkCommand(framework.Id), default);

        var history = await History().Handle(new GetFrameworkHistoryQuery("SE-REVIEW-1"), default);

        var version = history.Versions.Should().ContainSingle().Subject;
        version.PublishedByUserId.Should().Be(_currentUser.UserId);
        version.PublishedByName.Should().Be("Người điều phối");
        version.PublishedAt.Should().Be(_clock.UtcNow);
        version.ClaimCount.Should().Be(1);
    }

    [Fact]
    public async Task Lich_su_hien_chuoi_ke_thua_qua_supersedesFrameworkId()
    {
        var first = await PublishedFrameworkWithClaimAsync();
        var second = await CreateVersion().Handle(
            new CreateFrameworkVersionCommand(first.Id, null, null), default);

        var history = await History().Handle(new GetFrameworkHistoryQuery("SE-REVIEW-1"), default);

        history.Versions[0].SupersedesFrameworkId.Should().BeNull("bản đầu không thay thế gì");
        history.Versions[1].SupersedesFrameworkId.Should().Be(first.Id);
        history.Versions[1].Id.Should().Be(second.Framework.Id);
    }

    [Fact]
    public async Task Lich_su_cua_ma_khung_khong_ton_tai_thi_404()
    {
        var act = () => History().Handle(new GetFrameworkHistoryQuery("SE-KHONG-CO"), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ── So sánh ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task So_sanh_liet_ke_nhan_dinh_them_va_bo()
    {
        var (from, to) = TwoVersions();
        _db.AddClaim(from.Id, "TC1", sources: ClaimSourcePillars.Internal);
        _db.AddClaim(from.Id, "TC2", sources: ClaimSourcePillars.Internal);
        _db.AddClaim(to.Id, "TC1", sources: ClaimSourcePillars.Internal);
        _db.AddClaim(to.Id, "TC3", sources: ClaimSourcePillars.Internal);

        var diff = await Diff().Handle(new GetFrameworkDiffQuery(from.Id, to.Id), default);

        diff.AddedClaims.Select(c => c.Code).Should().Equal("TC3");
        diff.RemovedClaims.Select(c => c.Code).Should().Equal("TC2");
        diff.ChangedClaims.Should().BeEmpty("TC1 giống nhau ở hai bản");
    }

    [Fact]
    public async Task So_sanh_chi_ro_COT_NAO_doi_o_nhan_dinh_co_o_ca_hai_ban()
    {
        var (from, to) = TwoVersions();
        _db.AddClaim(
            from.Id, "B1", ClaimValueTypes.Number, threshold: 0.75m, tolerance: 0.05m,
            sources: ClaimSourcePillars.Internal);
        _db.AddClaim(
            to.Id, "B1", ClaimValueTypes.Number, threshold: 0.8m, tolerance: 0.1m, isCritical: true,
            sources: ClaimSourcePillars.Internal);

        var diff = await Diff().Handle(new GetFrameworkDiffQuery(from.Id, to.Id), default);

        var changed = diff.ChangedClaims.Should().ContainSingle().Subject;
        changed.Code.Should().Be("B1");

        changed.Changes.Should().Contain(c => c.Field == "threshold" && c.From == "0.75" && c.To == "0.8");
        changed.Changes.Should().Contain(c => c.Field == "tolerance" && c.From == "0.05" && c.To == "0.1");
        changed.Changes.Should().Contain(c => c.Field == "isCritical" && c.From == "false" && c.To == "true");
    }

    [Fact]
    public async Task So_sanh_chi_ro_muc_tran_doi()
    {
        var (from, to) = TwoVersions(MilestoneTypes.EligibilityCommittee);
        _db.AddClaim(
            from.Id, "A1", ClaimValueTypes.YesNo, ceilingOnNotMet: CeilingOutcomes.Redo,
            sources: ClaimSourcePillars.External);
        _db.AddClaim(
            to.Id, "A1", ClaimValueTypes.YesNo, ceilingOnNotMet: CeilingOutcomes.RetakeDefense2,
            sources: ClaimSourcePillars.External);

        var diff = await Diff().Handle(new GetFrameworkDiffQuery(from.Id, to.Id), default);

        diff.ChangedClaims.Single().Changes.Should().Contain(
            c => c.Field == "ceilingOnNotMet" && c.From == "Redo" && c.To == "RetakeDefense2",
            "đây đúng là thay đổi mà SRS §5.4 #2 đang chờ GVHD chốt");
    }

    [Fact]
    public async Task So_sanh_chi_ro_nguon_va_CheckKey_doi()
    {
        var (from, to) = TwoVersions();
        var fromClaim = _db.AddClaim(from.Id, "C4", sources: ClaimSourcePillars.Internal);
        var toClaim = _db.AddClaim(to.Id, "C4", sources: ClaimSourcePillars.Internal);

        _db.AddDerivedSource(fromClaim.Id, ClaimSourcePillars.Industry, FrameworkCheckKeys.MetricCommitShare);
        _db.AddDerivedSource(toClaim.Id, ClaimSourcePillars.Industry, FrameworkCheckKeys.MetricActiveWeeks);

        var diff = await Diff().Handle(new GetFrameworkDiffQuery(from.Id, to.Id), default);

        diff.ChangedClaims.Single().Changes.Should().Contain(
            c => c.Field == "sources.Industry.checkKey"
                 && c.From == FrameworkCheckKeys.MetricCommitShare
                 && c.To == FrameworkCheckKeys.MetricActiveWeeks);
    }

    [Fact]
    public async Task Them_hay_bo_han_mot_tru_hien_thanh_mot_dong_gon()
    {
        var (from, to) = TwoVersions();
        _db.AddClaim(from.Id, "R2-05", sources: ClaimSourcePillars.Internal);
        var toClaim = _db.AddClaim(to.Id, "R2-05", sources: ClaimSourcePillars.Internal);
        _db.AddDerivedSource(toClaim.Id, ClaimSourcePillars.Industry, FrameworkCheckKeys.MetricCommitShare);

        var diff = await Diff().Handle(new GetFrameworkDiffQuery(from.Id, to.Id), default);

        diff.ChangedClaims.Single().Changes.Should().Contain(
            c => c.Field == "sources.Industry" && c.From == null && c.To == "Derived:commit_share",
            "một dòng gọn đọc dễ hơn năm dòng từ-null-sang-giá-trị");
    }

    [Fact]
    public async Task So_sanh_sap_lai_hai_phia_theo_phien_ban_nen_doi_chieu_hai_chieu_cho_cung_ket_qua()
    {
        var (from, to) = TwoVersions();
        _db.AddClaim(from.Id, "TC1", sources: ClaimSourcePillars.Internal);
        _db.AddClaim(to.Id, "TC2", sources: ClaimSourcePillars.Internal);

        var forward = await Diff().Handle(new GetFrameworkDiffQuery(from.Id, to.Id), default);
        var backward = await Diff().Handle(new GetFrameworkDiffQuery(to.Id, from.Id), default);

        forward.From.Version.Should().Be(1);
        forward.To.Version.Should().Be(2);
        backward.From.Version.Should().Be(1, "`from` luôn là phiên bản cũ hơn");
        backward.AddedClaims.Select(c => c.Code).Should().Equal(forward.AddedClaims.Select(c => c.Code));
    }

    [Fact]
    public async Task So_sanh_khung_voi_chinh_no_thi_bi_FRAMEWORK_DIFF_SAME_VERSION()
    {
        var framework = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1");

        var act = () => Diff().Handle(new GetFrameworkDiffQuery(framework.Id, framework.Id), default);

        var error = await act.Should().ThrowAsync<BadRequestException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkDiffSameVersion);
    }

    [Fact]
    public async Task So_sanh_hai_ma_khac_nhau_thi_bi_FRAMEWORK_DIFF_CODE_MISMATCH()
    {
        // FR-FWK-07 so các PHIÊN BẢN của cùng một mã. "Thêm 25, bỏ 12" giữa hai bộ tiêu chí khác
        // nhau không nói lên điều gì.
        var review = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1");
        var committee = _db.AddFramework(MilestoneTypes.EligibilityCommittee, "SE-COMMITTEE-1.1");

        var act = () => Diff().Handle(new GetFrameworkDiffQuery(review.Id, committee.Id), default);

        var error = await act.Should().ThrowAsync<BadRequestException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkDiffCodeMismatch);
    }

    [Fact]
    public async Task So_sanh_chi_ro_ma_tran_diem_doi()
    {
        var (from, to) = TwoVersions(MilestoneTypes.DefenseCommittee);
        _db.AddScoreComponent(from.Id, "SC1", weightPercent: 60m);
        _db.AddScoreComponent(to.Id, "SC1", weightPercent: 50m);

        var diff = await Diff().Handle(new GetFrameworkDiffQuery(from.Id, to.Id), default);

        diff.FrameworkChanges.Should().Contain(
            c => c.Field == "scoreComponents.SC1.weightPercent" && c.From == "60" && c.To == "50");
    }

    // ── Đã dùng ở đâu ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Usages_liet_ke_moc_dang_tro_toi_phien_ban_nay()
    {
        var framework = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1");
        var term = _db.AddTerm("FA26");
        var round = _db.AddRound(term.Id, MilestoneTypes.ScopeReview, 1, framework.Id);

        var usages = await Usages().Handle(new GetFrameworkUsagesQuery(framework.Id), default);

        usages.Code.Should().Be("SE-REVIEW-1");
        var usedRound = usages.Rounds.Should().ContainSingle().Subject;
        usedRound.RoundId.Should().Be(round.Id);
        usedRound.TermCode.Should().Be("FA26");
    }

    [Fact]
    public async Task Usages_khong_ai_dung_thi_rong_nhung_KHONG_bao_la_chua_hien_thuc()
    {
        // Field decisionsNotAvailableYet được giữ trong hợp đồng sau khi TRI lên (SCR-19 không
        // phải sửa cùng lúc với backend), nhưng nay luôn false: rỗng nghĩa là THẬT SỰ chưa có
        // quyết định nào.
        var framework = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1");

        var usages = await Usages().Handle(new GetFrameworkUsagesQuery(framework.Id), default);

        usages.Decisions.Should().BeEmpty();
        usages.DecisionsNotAvailableYet.Should().BeFalse();
    }

    [Fact]
    public async Task Usages_chi_dem_quyet_dinh_da_CONG_BO()
    {
        var framework = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1");
        var term = _db.AddTerm("FA26");
        var round = _db.AddRound(term.Id, MilestoneTypes.ScopeReview, 1, framework.Id);
        var published = _db.AddTeam(term.Id, "FA26SE010");
        var pending = _db.AddTeam(term.Id, "FA26SE011");
        var lecturer = _db.AddLecturer("usages-gvhd@fpt.edu.vn");

        AddDecision(published.Id, round.Id, framework.Id, lecturer.UserId, DecisionStatuses.Published);
        AddDecision(pending.Id, round.Id, framework.Id, lecturer.UserId, DecisionStatuses.PendingApproval);

        var usages = await Usages().Handle(new GetFrameworkUsagesQuery(framework.Id), default);

        // Một quyết định còn chờ duyệt vẫn sửa được sang khung khác, nên nó chưa là bằng chứng
        // rằng phiên bản này ĐÃ ĐƯỢC DÙNG — nửa còn lại của tiêu chí truy vết FR-FWK-07.
        var used = usages.Decisions.Should().ContainSingle().Subject;

        used.TeamId.Should().Be(published.Id);
        used.TeamProjectCode.Should().Be("FA26SE010");
        used.FrameworkVersion.Should().Be(framework.Version);
    }

    /// <summary>Ghi thẳng một quyết định: ở đây nó chỉ là TIỀN ĐỀ, không phải thứ được nghiệm thu.</summary>
    private void AddDecision(
        int teamId, int roundId, int frameworkId, int lecturerId, string status)
    {
        var published = status == DecisionStatuses.Published;

        _db.Context.MilestoneDecisions.Add(new MilestoneDecision
        {
            TeamId = teamId,
            RoundId = roundId,
            FrameworkId = frameworkId,
            FrameworkVersion = 1,
            Status = status,
            PreparedByLecturerId = lecturerId,
            PublishedByLecturerId = published ? lecturerId : null,
            PublishedAt = published ? _clock.UtcNow.AddDays(-1) : null,
            CreatedAt = _clock.UtcNow,
            UpdatedAt = _clock.UtcNow,
        });

        _db.Context.SaveChanges();
    }

    [Fact]
    public async Task Usages_cua_khung_khong_ton_tai_thi_404()
    {
        var act = () => Usages().Handle(new GetFrameworkUsagesQuery(9999), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    /// <summary>Hai phiên bản của CÙNG một mã khung, bản 1 và bản 2.</summary>
    private (AssessmentFramework From, AssessmentFramework To) TwoVersions(
        string milestoneType = MilestoneTypes.ScopeReview)
    {
        var from = _db.AddFramework(milestoneType, "SE-X", version: 1);
        var to = _db.AddFramework(milestoneType, "SE-X", version: 2, status: FrameworkStatuses.Draft);

        return (from, to);
    }

    private async Task<AssessmentFramework> PublishedFrameworkWithClaimAsync()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);
        _db.AddClaim(framework.Id, "R1-04", sources: ClaimSourcePillars.Internal);
        await Publish().Handle(new PublishFrameworkCommand(framework.Id), default);

        return framework;
    }

    public void Dispose() => _db.Dispose();
}
