using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Commands;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Frameworks;

/// <summary>
/// FR-FWK-05 · Tạo phiên bản mới từ một khung đã có.
/// </summary>
/// <remarks>
/// Đây là ĐƯỜNG DUY NHẤT để đổi tiêu chí sau khi đã publish, nên <b>sao chép phải SÂU</b>: nếu
/// phiên bản mới chỉ trỏ lại nhận định của bản cũ thì sửa một ngưỡng ở bản mới sẽ đổi luôn bản cũ
/// — đúng thứ BR-21 tồn tại để chặn. Hai test ở giữa file kiểm đúng tính chất đó, bằng cách sửa
/// bản mới rồi đọc lại bản cũ.
/// </remarks>
public sealed class FrameworkVersionTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 26);

    public FrameworkVersionTests()
    {
        var pm = _db.AddUser("pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager);
        _currentUser.UserId = pm.Id;
    }

    private CreateFrameworkVersionCommandHandler CreateVersion() => new(_db.Context, _currentUser);
    private PublishFrameworkCommandHandler Publish() => new(_db.Context, _currentUser, _clock);

    private UpdateClaimCommandHandler UpdateClaim() =>
        new(_db.Context, new FrameworkEditGuard(_db.Context));

    /// <summary>Một khung Hội đồng 1.1 đã publish, có một nhận định đủ nguồn và neo tiêu chuẩn.</summary>
    private async Task<AssessmentFramework> PublishedCommitteeFrameworkAsync()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.EligibilityCommittee, "SE-COMMITTEE-1.1", status: FrameworkStatuses.Draft);

        var claim = _db.AddClaim(
            framework.Id, "B1", ClaimValueTypes.Number,
            threshold: 0.75m, tolerance: 0.05m,
            ceilingOnNotMet: CeilingOutcomes.RetakeDefense2,
            sources: ClaimSourcePillars.External);

        _db.AddDerivedSource(claim.Id, ClaimSourcePillars.Industry, FrameworkCheckKeys.MetricCommitShare);

        _db.Context.ClaimStandardRefs.Add(new ClaimStandardRef
        {
            ClaimDefinitionId = claim.Id,
            Standard = "Syllabus SEP490 ID 14085",
            Reference = "less than 75% of use cases",
        });

        _db.Context.SaveChanges();

        await Publish().Handle(new PublishFrameworkCommand(framework.Id), default);

        return framework;
    }

    [Fact]
    public async Task Phien_ban_moi_la_max_cong_1_va_ve_Draft()
    {
        var source = await PublishedCommitteeFrameworkAsync();

        var result = await CreateVersion().Handle(
            new CreateFrameworkVersionCommand(source.Id, null, null), default);

        result.Framework.Code.Should().Be("SE-COMMITTEE-1.1", "mã giữ nguyên — chuỗi phiên bản bám vào nó");
        result.Framework.Version.Should().Be(2);
        result.Framework.Status.Should().Be(FrameworkStatuses.Draft);
        result.Framework.PublishedAt.Should().BeNull();
        result.SourceFrameworkId.Should().Be(source.Id);
    }

    [Fact]
    public async Task Phien_ban_moi_tro_supersedesFrameworkId_ve_ban_nguon()
    {
        // Chuỗi kế thừa mà FR-FWK-07 hiển thị.
        var source = await PublishedCommitteeFrameworkAsync();

        var result = await CreateVersion().Handle(
            new CreateFrameworkVersionCommand(source.Id, null, null), default);

        result.Framework.SupersedesFrameworkId.Should().Be(source.Id);
    }

    [Fact]
    public async Task Phien_ban_moi_sao_chep_SAU_ca_nhan_dinh_nguon_va_neo_tieu_chuan()
    {
        var source = await PublishedCommitteeFrameworkAsync();

        var result = await CreateVersion().Handle(
            new CreateFrameworkVersionCommand(source.Id, null, null), default);

        result.CopiedClaimCount.Should().Be(1);
        result.CopiedSourceCount.Should().Be(2);
        result.CopiedStandardRefCount.Should().Be(1);

        var claim = result.Framework.Claims.Should().ContainSingle().Subject;
        claim.Code.Should().Be("B1");
        claim.Threshold.Should().Be(0.75m);
        claim.Tolerance.Should().Be(0.05m);
        claim.CeilingOnNotMet.Should().Be(CeilingOutcomes.RetakeDefense2);
        claim.Sources.Should().HaveCount(2);
        claim.StandardRefs.Should().ContainSingle();
    }

    [Fact]
    public async Task Nhan_dinh_cua_ban_moi_la_DONG_KHAC_chu_khong_tro_lai_ban_cu()
    {
        var source = await PublishedCommitteeFrameworkAsync();

        var result = await CreateVersion().Handle(
            new CreateFrameworkVersionCommand(source.Id, null, null), default);

        var sourceClaimId = _db.Context.ClaimDefinitions
            .Single(c => c.FrameworkId == source.Id).Id;

        result.Framework.Claims[0].Id.Should().NotBe(sourceClaimId);
    }

    [Fact]
    public async Task Sua_nguong_o_ban_moi_KHONG_lam_doi_ban_da_publish_BR_21()
    {
        // Đây là lý do tồn tại của cả FR-FWK-05: kết quả của kỳ trước phải giải thích được bằng
        // đúng bộ ngưỡng đã dùng để ra nó, trong khi kỳ sau dùng bộ mới.
        var source = await PublishedCommitteeFrameworkAsync();

        var result = await CreateVersion().Handle(
            new CreateFrameworkVersionCommand(source.Id, null, null), default);

        await UpdateClaim().Handle(
            new UpdateClaimCommand(
                result.Framework.Claims[0].Id,
                FrameworkInputs.Claim(
                    "B1",
                    ClaimValueTypes.Number,
                    threshold: 0.8m,
                    ceilingOnNotMet: CeilingOutcomes.RetakeDefense2)),
            default);

        var oldThreshold = await _db.Context.ClaimDefinitions
            .Where(c => c.FrameworkId == source.Id && c.Code == "B1")
            .Select(c => c.Threshold)
            .SingleAsync();

        oldThreshold.Should().Be(0.75m, "bản đã publish không bao giờ đổi theo bản mới");
    }

    [Fact]
    public async Task Ten_va_van_ban_can_cu_nhan_duoc_tu_request()
    {
        var source = await PublishedCommitteeFrameworkAsync();

        var result = await CreateVersion().Handle(
            new CreateFrameworkVersionCommand(source.Id, "Hội đồng 1.1 — Spring 2027", "Syllabus mới"),
            default);

        result.Framework.Name.Should().Be("Hội đồng 1.1 — Spring 2027");
        result.Framework.SourceDocument.Should().Be("Syllabus mới");
    }

    [Fact]
    public async Task Bo_trong_ten_thi_giu_nguyen_ten_cua_ban_nguon()
    {
        var source = await PublishedCommitteeFrameworkAsync();
        var sourceName = _db.Context.AssessmentFrameworks.Single(f => f.Id == source.Id).Name;

        var result = await CreateVersion().Handle(
            new CreateFrameworkVersionCommand(source.Id, null, null), default);

        result.Framework.Name.Should().Be(sourceName);
    }

    [Fact]
    public async Task Da_co_mot_ban_Draft_cung_ma_thi_bi_FRAMEWORK_DRAFT_VERSION_EXISTS()
    {
        // Hai bản nháp cùng mã là hai nguồn đúng cạnh nhau, và chuỗi kế thừa của FR-FWK-07 sẽ
        // phân nhánh mà không ai đọc được.
        var source = await PublishedCommitteeFrameworkAsync();
        await CreateVersion().Handle(new CreateFrameworkVersionCommand(source.Id, null, null), default);

        var act = () => CreateVersion().Handle(
            new CreateFrameworkVersionCommand(source.Id, null, null), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkDraftVersionExists);
    }

    [Fact]
    public async Task Tao_phien_ban_tu_mot_ban_Draft_cung_bi_chan_boi_chinh_ban_do()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);

        var act = () => CreateVersion().Handle(
            new CreateFrameworkVersionCommand(framework.Id, null, null), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkDraftVersionExists);
    }

    [Fact]
    public async Task Phien_ban_moi_sao_chep_ca_ma_tran_diem()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.DefenseCommittee, "SE-DEFENSE-1.2", status: FrameworkStatuses.Draft);
        _db.AddScoreComponent(framework.Id, "SC1", weightPercent: 60m, passFloor: 4m);
        _db.AddScoreComponent(framework.Id, "SC2", weightPercent: 40m);
        await Publish().Handle(new PublishFrameworkCommand(framework.Id), default);

        var result = await CreateVersion().Handle(
            new CreateFrameworkVersionCommand(framework.Id, null, null), default);

        result.CopiedScoreComponentCount.Should().Be(2);
        result.Framework.ScoreComponents.Select(s => s.Code).Should().Equal("SC1", "SC2");
        result.Framework.ScoreComponents[0].PassFloor.Should().Be(4m);
    }

    [Fact]
    public async Task Tao_phien_ban_tu_khung_khong_ton_tai_thi_404()
    {
        var act = () => CreateVersion().Handle(new CreateFrameworkVersionCommand(9999, null, null), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    public void Dispose() => _db.Dispose();
}
