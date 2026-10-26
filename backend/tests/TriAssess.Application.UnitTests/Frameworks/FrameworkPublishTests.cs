using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Commands;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Application.Frameworks.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Frameworks;

/// <summary>
/// FR-FWK-04 · Kiểm trước và publish khung đánh giá.
/// </summary>
/// <remarks>
/// <para>
/// Publish là CỬA MỘT CHIỀU: BR-21 khoá khung thành chỉ đọc vĩnh viễn, và chỉ khung
/// <c>Published</c> mới gán được cho một mốc. Vì vậy mọi tiêu chí chấp nhận của FR-FWK-04 đều có
/// test riêng ở đây, và mỗi lý do có một <c>key</c> ổn định để frontend bắt theo.
/// </para>
/// <para>
/// Preflight và publish dùng CHUNG một bộ luật, nên cặp test cuối cùng kiểm đúng điều đó: một
/// khung mà preflight nói xanh thì publish được ngay, và một khung còn lý do thì publish trả về
/// đúng danh sách lý do đó.
/// </para>
/// </remarks>
public sealed class FrameworkPublishTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 26, 9, 30);

    public FrameworkPublishTests()
    {
        var pm = _db.AddUser("pm@fpt.edu.vn", "Người điều phối", roleId: RoleNames.Ids.ProgramManager);
        _currentUser.UserId = pm.Id;
    }

    private PublishFrameworkCommandHandler Publish() => new(_db.Context, _currentUser, _clock);

    private PreflightPublishFrameworkQueryHandler Preflight() =>
        new(new FrameworkPublishPreflight(_db.Context));

    /// <summary>Một khung Review ĐỦ ĐIỀU KIỆN publish: một nhận định Level, một nguồn ghi tay.</summary>
    private AssessmentFramework PublishableReviewFramework()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);

        _db.AddClaim(framework.Id, "R1-04", sources: ClaimSourcePillars.Internal);

        return framework;
    }

    // ── Preflight ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task Khung_du_dieu_kien_thi_preflight_xanh_va_khong_co_ly_do_nao()
    {
        var framework = PublishableReviewFramework();

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        result.CanPublish.Should().BeTrue();
        result.Blockers.Should().BeEmpty();
        result.Status.Should().Be(FrameworkStatuses.Draft);
    }

    [Fact]
    public async Task Khung_khong_co_nhan_dinh_nao_thi_bi_chan_CLAIMS_REQUIRED()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        result.CanPublish.Should().BeFalse();
        result.Blockers.Should().ContainSingle()
            .Which.Key.Should().Be(FrameworkPublishPreflight.BlockerKeys.ClaimsRequired);
    }

    [Fact]
    public async Task Nhan_dinh_khong_co_nguon_nao_thi_bi_chan_va_ly_do_neu_ro_ma_nhan_dinh()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);
        _db.AddClaim(framework.Id, "R1-04");

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        var blocker = result.Blockers.Should().ContainSingle().Subject;
        blocker.Key.Should().Be(FrameworkPublishPreflight.BlockerKeys.ClaimWithoutSource);
        blocker.ClaimCode.Should().Be("R1-04", "PM phải biết nhận định nào thiếu, không chỉ là có thiếu");
    }

    [Fact]
    public async Task Nhan_dinh_Number_thieu_nguong_thi_bi_chan_CLAIM_MISSING_THRESHOLD()
    {
        // Đây đúng là tình trạng của R2-05 và C4 trong bộ seed: ngưỡng chưa chốt (SRS §5.3 #4),
        // nên preflight liệt kê đúng hai ô đó cho PM.
        var framework = _db.AddFramework(
            MilestoneTypes.DesignReview, "SE-REVIEW-2", status: FrameworkStatuses.Draft);
        var claim = _db.AddClaim(
            framework.Id, "R2-05", ClaimValueTypes.Number,
            comparator: ClaimComparators.Lte, sources: ClaimSourcePillars.Internal);

        ClearThreshold(claim);

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        result.Blockers.Select(b => b.Key).Should().Contain(
            FrameworkPublishPreflight.BlockerKeys.ClaimMissingThreshold);
    }

    [Fact]
    public async Task Nhan_dinh_YesNo_thieu_toan_tu_thi_bi_chan_CLAIM_MISSING_COMPARATOR()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);
        var claim = _db.AddClaim(
            framework.Id, "R1-01", ClaimValueTypes.YesNo, sources: ClaimSourcePillars.Internal);

        claim.Comparator = null;
        _db.Context.SaveChanges();

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        result.Blockers.Select(b => b.Key).Should().Contain(
            FrameworkPublishPreflight.BlockerKeys.ClaimMissingComparator);
    }

    [Fact]
    public async Task Nhan_dinh_Level_khong_can_toan_tu_hay_nguong()
    {
        var framework = PublishableReviewFramework();

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        result.Blockers.Should().BeEmpty("nhận định Level chấm theo mức, không so số");
    }

    [Fact]
    public async Task Nguon_Derived_co_checkKey_khong_trong_danh_muc_thi_bi_chan()
    {
        // Đường này không đi qua lần kiểm của FR-FWK-02: dữ liệu có thể đến từ seeder hay từ một
        // lần sửa tay trong database.
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);
        var claim = _db.AddClaim(framework.Id, "R1-09", sources: ClaimSourcePillars.External);
        _db.AddDerivedSource(claim.Id, ClaimSourcePillars.Industry, "artifact.tags_present.review9");

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        result.Blockers.Select(b => b.Key).Should().Contain(
            FrameworkPublishPreflight.BlockerKeys.SourceCheckKeyUnknown);
    }

    [Fact]
    public async Task Nhan_dinh_Individual_co_nguon_AI_thi_bi_chan_o_publish_BR_22()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);
        var claim = _db.AddClaim(
            framework.Id, "R1-11", scope: ClaimScopes.Individual, sources: ClaimSourcePillars.External);
        _db.AddDerivedSource(claim.Id, ClaimSourcePillars.Industry, FrameworkCheckKeys.AiSrsProductMatch);

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        result.Blockers.Select(b => b.Key).Should().Contain(
            FrameworkPublishPreflight.BlockerKeys.ClaimIndividualWithAiSource);
    }

    [Fact]
    public async Task Khung_DefenseCommittee_khong_co_thanh_phan_diem_thi_bi_chan()
    {
        // FR-FWK-04 [v1.1]: khung DefenseCommittee ra kết quả bằng ma trận điểm, nên nó phải có
        // ít nhất một thành phần — và nó KHÔNG cần nhận định nào.
        var framework = _db.AddFramework(
            MilestoneTypes.DefenseCommittee, "SE-DEFENSE-1.2", status: FrameworkStatuses.Draft);

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        result.Blockers.Select(b => b.Key).Should().Equal(
            FrameworkPublishPreflight.BlockerKeys.ScoreComponentsRequired);
    }

    [Fact]
    public async Task Khung_DefenseCommittee_co_tong_trong_so_khac_100_thi_bi_chan()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.DefenseCommittee, "SE-DEFENSE-1.2", status: FrameworkStatuses.Draft);
        _db.AddScoreComponent(framework.Id, "SC1", weightPercent: 60m);
        _db.AddScoreComponent(framework.Id, "SC2", weightPercent: 30m);

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        var blocker = result.Blockers.Should().ContainSingle().Subject;
        blocker.Key.Should().Be(FrameworkPublishPreflight.BlockerKeys.ScoreComponentWeightSumInvalid);
        blocker.Message.Should().Contain("90", "thông điệp phải nói tổng hiện tại là bao nhiêu");
    }

    [Fact]
    public async Task Khung_DefenseCommittee_du_tong_100_thi_publish_duoc_ma_khong_can_nhan_dinh()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.DefenseCommittee, "SE-DEFENSE-1.2", status: FrameworkStatuses.Draft);
        _db.AddScoreComponent(framework.Id, "SC1", weightPercent: 60m);
        _db.AddScoreComponent(framework.Id, "SC2", weightPercent: 40m);

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        result.CanPublish.Should().BeTrue();
    }

    [Fact]
    public async Task Khung_khong_phai_DefenseCommittee_ma_co_thanh_phan_diem_thi_bi_chan()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);
        _db.AddClaim(framework.Id, "R1-04", sources: ClaimSourcePillars.Internal);
        _db.AddScoreComponent(framework.Id, "SC1");

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        result.Blockers.Select(b => b.Key).Should().Contain(
            FrameworkPublishPreflight.BlockerKeys.ScoreComponentsNotAllowed);
    }

    [Fact]
    public async Task Preflight_liet_ke_NHIEU_ly_do_mot_luc_chu_khong_dung_o_ly_do_dau_tien()
    {
        // Tiêu chí của FR-FWK-04 là LIỆT KÊ: một khung 25 nhận định mà mỗi lần chỉ biết một lỗi
        // thì PM phải bấm Publish 25 lần.
        var framework = _db.AddFramework(
            MilestoneTypes.DesignReview, "SE-REVIEW-2", status: FrameworkStatuses.Draft);
        var yesNo = _db.AddClaim(framework.Id, "R2-01", ClaimValueTypes.YesNo);
        var number = _db.AddClaim(framework.Id, "R2-05", ClaimValueTypes.Number);

        yesNo.Comparator = null;
        ClearThreshold(number);

        var result = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);

        result.Blockers.Should().HaveCountGreaterThan(2);
        result.Blockers.Select(b => b.ClaimCode).Should().Contain(["R2-01", "R2-05"]);
    }

    [Fact]
    public async Task Preflight_cua_khung_khong_ton_tai_thi_404()
    {
        var act = () => Preflight().Handle(new PreflightPublishFrameworkQuery(9999), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ── Publish ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Publish_ghi_nguoi_publish_va_thoi_diem_publish()
    {
        // FR-FWK-07 hiển thị hai dữ kiện này cho từng phiên bản, và CHECK constraint của bảng đòi
        // khung Published phải có cả hai.
        var framework = PublishableReviewFramework();

        var published = await Publish().Handle(new PublishFrameworkCommand(framework.Id), default);

        published.Status.Should().Be(FrameworkStatuses.Published);
        published.PublishedAt.Should().Be(_clock.UtcNow);
        published.PublishedByUserId.Should().Be(_currentUser.UserId);
        published.PublishedByName.Should().Be("Người điều phối");
        published.IsEditable.Should().BeFalse("BR-21: đã publish là chỉ đọc");
    }

    [Fact]
    public async Task Publish_khung_con_ly_do_thi_bi_FRAMEWORK_NOT_READY_TO_PUBLISH_kem_blockers()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);
        _db.AddClaim(framework.Id, "R1-04");

        var act = () => Publish().Handle(new PublishFrameworkCommand(framework.Id), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkNotReadyToPublish);
        error.Which.Extensions.Should().ContainKey("blockers");
    }

    [Fact]
    public async Task Publish_lan_hai_thi_bi_FRAMEWORK_ALREADY_PUBLISHED()
    {
        // Không âm thầm ghi đè PublishedByUserId: nó là dữ kiện truy vết mà FR-FWK-07 hiển thị.
        var framework = PublishableReviewFramework();
        await Publish().Handle(new PublishFrameworkCommand(framework.Id), default);

        var act = () => Publish().Handle(new PublishFrameworkCommand(framework.Id), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkAlreadyPublished);
    }

    [Fact]
    public async Task Publish_khung_khong_ton_tai_thi_404()
    {
        var act = () => Publish().Handle(new PublishFrameworkCommand(9999), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Preflight_xanh_thi_publish_chac_chan_xanh()
    {
        // Hai đường dùng chung một bộ luật — đây là test khoá lại tính chất đó.
        var framework = PublishableReviewFramework();

        var preflight = await Preflight().Handle(new PreflightPublishFrameworkQuery(framework.Id), default);
        preflight.CanPublish.Should().BeTrue();

        var act = () => Publish().Handle(new PublishFrameworkCommand(framework.Id), default);

        await act.Should().NotThrowAsync();
    }

    /// <summary>
    /// Bỏ trống ngưỡng của một nhận định đã dựng sẵn — đúng tình trạng của R2-05 và C4 trong bộ
    /// seed (SRS §5.3 #4). Phải sửa entity rồi lưu, vì tham số <c>threshold: null</c> của
    /// <c>AddClaim</c> mang nghĩa "dùng giá trị mặc định hợp lệ", không phải "để trống".
    /// </summary>
    private void ClearThreshold(ClaimDefinition claim)
    {
        claim.Threshold = null;
        _db.Context.SaveChanges();
    }

    public void Dispose() => _db.Dispose();
}
