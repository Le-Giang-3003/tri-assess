using Microsoft.EntityFrameworkCore;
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
/// FR-FWK-01 và FR-FWK-02 · Nhận định và nguồn bằng chứng của nó, cùng BR-22.
/// </summary>
/// <remarks>
/// <para>
/// <b>BR-22 là chỗ dễ làm sai nhất của module.</b> Nó cấm nguồn Industry <i>AI</i> cho nhận định
/// <c>Individual</c>, KHÔNG cấm cả trụ Industry: A1 của khung 1.1 là nhận định cá nhân và vẫn dùng
/// metric <c>owned_path_commit_share</c>. Chặn cả trụ sẽ làm nhận định trung tâm về liêm chính
/// học thuật mất trụ thứ ba. Hai test ở đây khoá đúng ranh giới đó lại.
/// </para>
/// <para>
/// Tiêu chí <i>"mức trần chỉ có ở khung EligibilityCommittee"</i> của FR-FWK-04 cũng được ép ngay
/// lúc GHI, không chỉ lúc publish — để PM thấy sai ngay thay vì sau khi đã khai cả bộ.
/// </para>
/// </remarks>
public sealed class ClaimManagementTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeCurrentUser _currentUser = new();

    public ClaimManagementTests()
    {
        var pm = _db.AddUser("pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager);
        _currentUser.UserId = pm.Id;
    }

    private FrameworkEditGuard Guard() => new(_db.Context);
    private CreateClaimCommandHandler CreateClaim() => new(_db.Context, Guard());
    private UpdateClaimCommandHandler UpdateClaim() => new(_db.Context, Guard());
    private DeleteClaimCommandHandler DeleteClaim() => new(_db.Context, Guard());
    private ReplaceClaimSourcesCommandHandler ReplaceSources() => new(_db.Context, Guard());
    private ReplaceClaimStandardRefsCommandHandler ReplaceStandardRefs() => new(_db.Context, Guard());
    private ListClaimsQueryHandler ListClaims() => new(_db.Context);

    private AssessmentFramework DraftFramework(string milestoneType = MilestoneTypes.ScopeReview) =>
        _db.AddFramework(milestoneType, $"SE-{milestoneType}", status: FrameworkStatuses.Draft);

    // ── FR-FWK-01 · Nhận định ───────────────────────────────────────────────────

    [Fact]
    public async Task Tao_nhan_dinh_kem_ca_tap_nguon_trong_mot_request()
    {
        var framework = DraftFramework();

        var claim = await CreateClaim().Handle(
            new CreateClaimCommand(
                framework.Id,
                FrameworkInputs.Claim("R1-04"),
                [FrameworkInputs.Manual(ClaimSourcePillars.Internal), FrameworkInputs.Manual(ClaimSourcePillars.External)]),
            default);

        claim.Code.Should().Be("R1-04");
        claim.Sources.Select(s => s.Source).Should().Equal(
            ClaimSourcePillars.External, ClaimSourcePillars.Internal);
    }

    [Fact]
    public async Task Khong_gui_sortOrder_thi_nhan_dinh_xep_xuong_cuoi_khung()
    {
        var framework = DraftFramework();
        _db.AddClaim(framework.Id, "TC1", sortOrder: 1, sources: ClaimSourcePillars.Internal);
        _db.AddClaim(framework.Id, "TC2", sortOrder: 2, sources: ClaimSourcePillars.Internal);

        var claim = await CreateClaim().Handle(
            new CreateClaimCommand(framework.Id, FrameworkInputs.Claim("TC3"), [FrameworkInputs.Manual()]),
            default);

        claim.SortOrder.Should().Be(3);
    }

    [Fact]
    public async Task Ma_nhan_dinh_trung_trong_cung_khung_thi_bi_CLAIM_CODE_TAKEN()
    {
        var framework = DraftFramework();
        _db.AddClaim(framework.Id, "TC1", sources: ClaimSourcePillars.Internal);

        var act = () => CreateClaim().Handle(
            new CreateClaimCommand(framework.Id, FrameworkInputs.Claim("TC1"), [FrameworkInputs.Manual()]),
            default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.ClaimCodeTaken);
    }

    [Fact]
    public async Task Cung_mot_ma_nhan_dinh_o_hai_khung_khac_nhau_thi_duoc()
    {
        // Khoá nghiệp vụ là (khung, mã). Hai phiên bản khung cùng có TC3 chính là thứ FR-FWK-07
        // so sánh với nhau.
        var first = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-A", status: FrameworkStatuses.Draft);
        var second = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-B", status: FrameworkStatuses.Draft);

        await CreateClaim().Handle(
            new CreateClaimCommand(first.Id, FrameworkInputs.Claim("TC3"), [FrameworkInputs.Manual()]), default);

        var act = () => CreateClaim().Handle(
            new CreateClaimCommand(second.Id, FrameworkInputs.Claim("TC3"), [FrameworkInputs.Manual()]), default);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Khung_da_Published_thi_khong_them_nhan_dinh_423_BR_21()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Published);

        var act = () => CreateClaim().Handle(
            new CreateClaimCommand(framework.Id, FrameworkInputs.Claim("TC1"), [FrameworkInputs.Manual()]),
            default);

        var error = await act.Should().ThrowAsync<LockedException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkNotEditable);
    }

    [Fact]
    public async Task Muc_tran_chi_khai_duoc_o_khung_EligibilityCommittee()
    {
        // FR-FWK-04. Mốc Review có OutcomeMode = None nên mức trần ở đó là dữ liệu không ai đọc.
        var reviewFramework = DraftFramework(MilestoneTypes.ScopeReview);

        var act = () => CreateClaim().Handle(
            new CreateClaimCommand(
                reviewFramework.Id,
                FrameworkInputs.Claim("R1-01", ClaimValueTypes.YesNo, ceilingOnNotMet: CeilingOutcomes.Redo),
                [FrameworkInputs.Manual()]),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.ClaimCeilingNotAllowed);
    }

    [Fact]
    public async Task Muc_tran_o_khung_EligibilityCommittee_duoc_ghi()
    {
        var framework = DraftFramework(MilestoneTypes.EligibilityCommittee);

        var claim = await CreateClaim().Handle(
            new CreateClaimCommand(
                framework.Id,
                FrameworkInputs.Claim("A2", ClaimValueTypes.YesNo, ceilingOnNotMet: CeilingOutcomes.Redo),
                [FrameworkInputs.Manual(ClaimSourcePillars.External)]),
            default);

        claim.CeilingOnNotMet.Should().Be(CeilingOutcomes.Redo);
    }

    [Fact]
    public async Task Sua_nhan_dinh_thay_ca_dinh_nghia_nhung_giu_nguyen_tap_nguon()
    {
        // PUT ở đây chỉ thay định nghĩa; nguồn có endpoint riêng (FR-FWK-02). Nhờ vậy sửa một
        // ngưỡng không vô tình xoá cả tập nguồn vì người gọi quên gửi lại.
        var framework = DraftFramework(MilestoneTypes.EligibilityCommittee);
        var claim = _db.AddClaim(
            framework.Id, "B1", ClaimValueTypes.Number, threshold: 0.75m,
            sources: [ClaimSourcePillars.Internal, ClaimSourcePillars.External]);

        var updated = await UpdateClaim().Handle(
            new UpdateClaimCommand(
                claim.Id,
                FrameworkInputs.Claim("B1", ClaimValueTypes.Number, threshold: 0.8m, tolerance: 0.05m)),
            default);

        updated.Threshold.Should().Be(0.8m);
        updated.Tolerance.Should().Be(0.05m);
        updated.Sources.Should().HaveCount(2, "tập nguồn không bị ảnh hưởng");
    }

    [Fact]
    public async Task Doi_ma_nhan_dinh_sang_ma_da_dung_thi_bi_CLAIM_CODE_TAKEN()
    {
        var framework = DraftFramework();
        _db.AddClaim(framework.Id, "TC1", sources: ClaimSourcePillars.Internal);
        var second = _db.AddClaim(framework.Id, "TC2", sources: ClaimSourcePillars.Internal);

        var act = () => UpdateClaim().Handle(
            new UpdateClaimCommand(second.Id, FrameworkInputs.Claim("TC1")), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.ClaimCodeTaken);
    }

    [Fact]
    public async Task Giu_nguyen_ma_cua_chinh_no_thi_sua_duoc()
    {
        var framework = DraftFramework();
        var claim = _db.AddClaim(framework.Id, "TC1", sources: ClaimSourcePillars.Internal);

        var updated = await UpdateClaim().Handle(
            new UpdateClaimCommand(claim.Id, FrameworkInputs.Claim("TC1", title: "Tiêu đề mới")), default);

        updated.Title.Should().Be("Tiêu đề mới");
    }

    [Fact]
    public async Task Xoa_nhan_dinh_thi_nguon_va_neo_tieu_chuan_di_theo()
    {
        var framework = DraftFramework();
        var claim = _db.AddClaim(
            framework.Id, "TC1", sources: [ClaimSourcePillars.Internal, ClaimSourcePillars.External]);

        await ReplaceStandardRefs().Handle(
            new ReplaceClaimStandardRefsCommand(
                claim.Id, [new ClaimStandardRefInput("UML 2.5.1", "§11", null)]),
            default);

        await DeleteClaim().Handle(new DeleteClaimCommand(claim.Id), default);

        _db.Context.ClaimDefinitions.Should().BeEmpty();
        (await _db.Context.ClaimSources.CountAsync()).Should().Be(0, "cascade xoá nguồn theo");
        (await _db.Context.ClaimStandardRefs.CountAsync()).Should().Be(0, "cascade xoá neo theo");
    }

    [Fact]
    public async Task Xoa_nhan_dinh_cua_khung_da_Published_thi_bi_chan()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Published);
        var claim = _db.AddClaim(framework.Id, "TC1", sources: ClaimSourcePillars.Internal);

        var act = () => DeleteClaim().Handle(new DeleteClaimCommand(claim.Id), default);

        var error = await act.Should().ThrowAsync<LockedException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkNotEditable);
    }

    [Fact]
    public async Task Danh_sach_nhan_dinh_theo_dung_thu_tu_hien_thi()
    {
        var framework = DraftFramework();
        _db.AddClaim(framework.Id, "TC2", sortOrder: 2, sources: ClaimSourcePillars.Internal);
        _db.AddClaim(framework.Id, "TC1", sortOrder: 1, sources: ClaimSourcePillars.Internal);
        _db.AddClaim(framework.Id, "TC3", sortOrder: 3, sources: ClaimSourcePillars.Internal);

        var claims = await ListClaims().Handle(new ListClaimsQuery(framework.Id), default);

        claims.Select(c => c.Code).Should().Equal("TC1", "TC2", "TC3");
    }

    [Fact]
    public async Task Danh_sach_nhan_dinh_cua_khung_khong_ton_tai_thi_404()
    {
        var act = () => ListClaims().Handle(new ListClaimsQuery(9999), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ── FR-FWK-02 · Nguồn bằng chứng ────────────────────────────────────────────

    [Fact]
    public async Task Thay_tap_nguon_gop_theo_tru_khong_xoa_sach_roi_them_lai()
    {
        var framework = DraftFramework();
        var claim = _db.AddClaim(
            framework.Id, "TC1", sources: [ClaimSourcePillars.Internal, ClaimSourcePillars.External]);

        var updated = await ReplaceSources().Handle(
            new ReplaceClaimSourcesCommand(
                claim.Id,
                [
                    FrameworkInputs.Manual(ClaimSourcePillars.Internal, inputHint: "Bảng đóng góp"),
                    FrameworkInputs.Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.MetricCommitShare),
                ]),
            default);

        updated.Sources.Select(s => s.Source).Should().Equal(
            ClaimSourcePillars.Industry, ClaimSourcePillars.Internal);

        updated.Sources.Single(s => s.Source == ClaimSourcePillars.Internal)
            .InputHint.Should().Be("Bảng đóng góp", "trụ đã có thì được SỬA");

        updated.Sources.Should().NotContain(
            s => s.Source == ClaimSourcePillars.External, "trụ không còn trong request thì bị xoá");
    }

    [Fact]
    public async Task Tap_nguon_rong_duoc_phep_vi_nhan_dinh_dang_soan_chua_biet_ai_xac_minh()
    {
        var framework = DraftFramework();
        var claim = _db.AddClaim(framework.Id, "TC1", sources: ClaimSourcePillars.Internal);

        var updated = await ReplaceSources().Handle(
            new ReplaceClaimSourcesCommand(claim.Id, []), default);

        updated.Sources.Should().BeEmpty("nó chỉ làm khung không publish được, không phải lỗi lúc ghi");
    }

    [Fact]
    public async Task Nguon_Derived_khong_co_checkKey_thi_bi_CLAIM_SOURCE_CHECK_KEY_REQUIRED()
    {
        var framework = DraftFramework();
        var claim = _db.AddClaim(framework.Id, "TC1", sources: ClaimSourcePillars.Internal);

        var act = () => ReplaceSources().Handle(
            new ReplaceClaimSourcesCommand(
                claim.Id, [FrameworkInputs.Derived(ClaimSourcePillars.Industry, checkKey: null)]),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.ClaimSourceCheckKeyRequired);
    }

    [Fact]
    public async Task CheckKey_khong_co_trong_danh_muc_thi_bi_CLAIM_SOURCE_CHECK_KEY_UNKNOWN()
    {
        // FR-FWK-02. Một key không có phép tính phía sau sẽ khai được rồi âm thầm không sinh quan
        // sát nào — nhận định đứng ở Pending mà không ai biết tại sao.
        var framework = DraftFramework();
        var claim = _db.AddClaim(framework.Id, "TC1", sources: ClaimSourcePillars.Internal);

        var act = () => ReplaceSources().Handle(
            new ReplaceClaimSourcesCommand(
                claim.Id, [FrameworkInputs.Derived(ClaimSourcePillars.Industry, "commit_shre")]),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.ClaimSourceCheckKeyUnknown);
        error.Which.Extensions.Should().ContainKey("knownCheckKeys", "frontend cần danh sách để hiện ô chọn");
    }

    [Fact]
    public async Task Nhan_dinh_Individual_khong_duoc_nguon_Industry_AI_BR_22()
    {
        var framework = DraftFramework();
        var claim = _db.AddClaim(
            framework.Id, "R1-11", scope: ClaimScopes.Individual, sources: ClaimSourcePillars.External);

        var act = () => ReplaceSources().Handle(
            new ReplaceClaimSourcesCommand(
                claim.Id,
                [FrameworkInputs.Derived(ClaimSourcePillars.Industry, FrameworkCheckKeys.AiSrsProductMatch)]),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.ClaimSourceAiNotAllowedForIndividual);
        error.Which.Detail.Should().Contain("BR-22");
    }

    [Fact]
    public async Task Nhan_dinh_Individual_VAN_duoc_nguon_Industry_metric_BR_22()
    {
        // Ranh giới của BR-22: nó cấm AI, không cấm Analytics. A1 của khung 1.1 chính là trường
        // hợp này — nhận định cá nhân dùng metric owned_path_commit_share.
        var framework = DraftFramework(MilestoneTypes.EligibilityCommittee);
        var claim = _db.AddClaim(
            framework.Id, "A1", ClaimValueTypes.YesNo, ClaimScopes.Individual,
            ceilingOnNotMet: CeilingOutcomes.Redo, sources: ClaimSourcePillars.External);

        var updated = await ReplaceSources().Handle(
            new ReplaceClaimSourcesCommand(
                claim.Id,
                [
                    FrameworkInputs.Manual(ClaimSourcePillars.External),
                    FrameworkInputs.Derived(
                        ClaimSourcePillars.Industry, FrameworkCheckKeys.MetricOwnedPathCommitShare),
                ]),
            default);

        updated.Sources.Should().HaveCount(2);
    }

    [Fact]
    public async Task Doi_scope_sang_Individual_khi_dang_co_nguon_AI_thi_bi_chan()
    {
        // Đây là đường mà lần kiểm lúc ghi nguồn KHÔNG bắt được: nguồn không đổi, chỉ scope đổi.
        // Không kiểm lại ở lệnh sửa nhận định thì vi phạm BR-22 chỉ lộ ra ở lần publish.
        var framework = DraftFramework();
        var claim = _db.AddClaim(framework.Id, "TC3", sources: ClaimSourcePillars.Internal);
        _db.AddDerivedSource(claim.Id, ClaimSourcePillars.Industry, FrameworkCheckKeys.AiSrsProductMatch);

        var act = () => UpdateClaim().Handle(
            new UpdateClaimCommand(claim.Id, FrameworkInputs.Claim("TC3", scope: ClaimScopes.Individual)),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.ClaimSourceAiNotAllowedForIndividual);
    }

    // ── FR-FWK-03 · Neo tiêu chuẩn ──────────────────────────────────────────────

    [Fact]
    public async Task Thay_tap_neo_tieu_chuan_gop_theo_khoa_nghiep_vu()
    {
        var framework = DraftFramework();
        var claim = _db.AddClaim(framework.Id, "R2-12", sources: ClaimSourcePillars.Internal);

        await ReplaceStandardRefs().Handle(
            new ReplaceClaimStandardRefsCommand(
                claim.Id,
                [
                    new ClaimStandardRefInput("UML 2.5.1", "Toàn bộ ký hiệu", null),
                    new ClaimStandardRefInput("Hướng dẫn v1.3", "§09", null),
                ]),
            default);

        var firstRefId = _db.Context.ClaimStandardRefs
            .Single(r => r.Standard == "UML 2.5.1").Id;

        var updated = await ReplaceStandardRefs().Handle(
            new ReplaceClaimStandardRefsCommand(
                claim.Id,
                [new ClaimStandardRefInput("UML 2.5.1", "Toàn bộ ký hiệu", "Ghi chú mới")]),
            default);

        updated.StandardRefs.Should().HaveCount(1);
        updated.StandardRefs[0].Note.Should().Be("Ghi chú mới");
        updated.StandardRefs[0].Id.Should().Be(
            firstRefId, "dòng đã có thì được SỬA, nên id của nó không đổi và danh sách không nhảy lại");
    }

    [Fact]
    public async Task Neo_tieu_chuan_o_khung_da_Published_thi_bi_chan()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Published);
        var claim = _db.AddClaim(framework.Id, "TC1", sources: ClaimSourcePillars.Internal);

        var act = () => ReplaceStandardRefs().Handle(
            new ReplaceClaimStandardRefsCommand(
                claim.Id, [new ClaimStandardRefInput("UML 2.5.1", "§11", null)]),
            default);

        var error = await act.Should().ThrowAsync<LockedException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkNotEditable);
    }

    public void Dispose() => _db.Dispose();
}
