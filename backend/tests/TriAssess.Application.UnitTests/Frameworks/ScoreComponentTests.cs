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
/// FR-FWK-01 [v1.1] · Ma trận điểm của khung <c>DefenseCommittee</c> (Council 1.2).
/// </summary>
/// <remarks>
/// <para>
/// Hai cơ chế ra kết quả KHÔNG BAO GIỜ trộn vào một khung: khung <c>EligibilityCommittee</c> dùng
/// mức trần của nhận định, khung <c>DefenseCommittee</c> dùng ma trận điểm. Test đầu tiên ở đây ép
/// đúng ranh giới đó.
/// </para>
/// <para>
/// ⚠ Bộ thành phần cụ thể chưa có văn bản nào quy định (SRS §5.4 #3), nên không có test nào ở đây
/// khoá một bộ giá trị cố định — chỉ khoá LUẬT: tổng trọng số bằng 100, và điểm sàn không lớn hơn
/// điểm tối đa.
/// </para>
/// </remarks>
public sealed class ScoreComponentTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeCurrentUser _currentUser = new();

    public ScoreComponentTests()
    {
        var pm = _db.AddUser("pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager);
        _currentUser.UserId = pm.Id;
    }

    private ReplaceScoreComponentsCommandHandler Replace() =>
        new(_db.Context, new FrameworkEditGuard(_db.Context));

    private GetScoreComponentsQueryHandler Get() => new(_db.Context);

    private AssessmentFramework DefenseFramework(string status = FrameworkStatuses.Draft) =>
        _db.AddFramework(MilestoneTypes.DefenseCommittee, "SE-DEFENSE-1.2", status: status);

    [Fact]
    public async Task Khai_thanh_phan_diem_o_khung_khong_phai_DefenseCommittee_bi_tu_choi()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.EligibilityCommittee, "SE-COMMITTEE-1.1", status: FrameworkStatuses.Draft);

        var act = () => Replace().Handle(
            new ReplaceScoreComponentsCommand(framework.Id, [FrameworkInputs.ScoreComponent()]), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.ScoreComponentsNotAllowed);
    }

    [Fact]
    public async Task Tong_trong_so_khac_100_thi_bi_SCORE_COMPONENT_WEIGHT_SUM_INVALID()
    {
        var framework = DefenseFramework();

        var act = () => Replace().Handle(
            new ReplaceScoreComponentsCommand(
                framework.Id,
                [
                    FrameworkInputs.ScoreComponent("SC1", weightPercent: 60m),
                    FrameworkInputs.ScoreComponent("SC2", weightPercent: 30m),
                ]),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.ScoreComponentWeightSumInvalid);
        error.Which.Detail.Should().Contain("90", "thông điệp phải nói tổng hiện tại là bao nhiêu");
    }

    [Fact]
    public async Task Tong_trong_so_bang_100_thi_duoc_ghi()
    {
        var framework = DefenseFramework();

        var result = await Replace().Handle(
            new ReplaceScoreComponentsCommand(
                framework.Id,
                [
                    FrameworkInputs.ScoreComponent("PRESENT", weightPercent: 25m, passFloor: 4m),
                    FrameworkInputs.ScoreComponent("DEMO", weightPercent: 40m),
                    FrameworkInputs.ScoreComponent(
                        "QA", weightPercent: 35m, scoreScope: ScoreComponentScopes.Individual),
                ]),
            default);

        result.TotalWeightPercent.Should().Be(100m);
        result.Components.Select(c => c.Code).Should().Equal("PRESENT", "DEMO", "QA");
        result.Components[0].PassFloor.Should().Be(4m);
        result.Components[2].ScoreScope.Should().Be(ScoreComponentScopes.Individual);
        result.IsEditable.Should().BeTrue();
    }

    [Fact]
    public async Task Bo_trong_displayOrder_thi_xep_theo_dung_thu_tu_trong_request()
    {
        var framework = DefenseFramework();

        var result = await Replace().Handle(
            new ReplaceScoreComponentsCommand(
                framework.Id,
                [
                    FrameworkInputs.ScoreComponent("C", weightPercent: 50m),
                    FrameworkInputs.ScoreComponent("A", weightPercent: 50m),
                ]),
            default);

        result.Components.Select(c => c.Code).Should().Equal("C", "A");
        result.Components.Select(c => c.DisplayOrder).Should().Equal(1, 2);
    }

    [Fact]
    public async Task Thay_bo_gop_theo_ma_nen_thanh_phan_khong_doi_giu_nguyen_id()
    {
        // DefenseScores của module TRI sẽ trỏ tới ScoreComponents.Id, nên xoá-rồi-thêm làm mọi
        // điểm đã nhập mất chỗ neo. Giữ đúng cách gộp ngay từ đầu để lúc TRI lên không phải sửa.
        var framework = DefenseFramework();

        var first = await Replace().Handle(
            new ReplaceScoreComponentsCommand(
                framework.Id,
                [
                    FrameworkInputs.ScoreComponent("SC1", weightPercent: 50m),
                    FrameworkInputs.ScoreComponent("SC2", weightPercent: 50m),
                ]),
            default);

        var sc1Id = first.Components.Single(c => c.Code == "SC1").Id;

        var second = await Replace().Handle(
            new ReplaceScoreComponentsCommand(
                framework.Id,
                [
                    FrameworkInputs.ScoreComponent("SC1", weightPercent: 70m),
                    FrameworkInputs.ScoreComponent("SC3", weightPercent: 30m),
                ]),
            default);

        second.Components.Single(c => c.Code == "SC1").Id.Should().Be(sc1Id, "thành phần đã có thì được SỬA");
        second.Components.Should().NotContain(c => c.Code == "SC2", "thành phần không còn trong request bị xoá");
        second.Components.Should().Contain(c => c.Code == "SC3");
    }

    [Fact]
    public async Task Bo_rong_duoc_phep_khi_khung_con_Draft()
    {
        var framework = DefenseFramework();
        _db.AddScoreComponent(framework.Id, "SC1");

        var result = await Replace().Handle(
            new ReplaceScoreComponentsCommand(framework.Id, []), default);

        result.Components.Should().BeEmpty("PM xoá hết để khai lại; nó chỉ làm khung không publish được");
        result.TotalWeightPercent.Should().Be(0m);
    }

    [Fact]
    public async Task Khung_da_Published_thi_khong_sua_ma_tran_diem_423_BR_21()
    {
        var framework = DefenseFramework(FrameworkStatuses.Published);

        var act = () => Replace().Handle(
            new ReplaceScoreComponentsCommand(framework.Id, [FrameworkInputs.ScoreComponent()]), default);

        var error = await act.Should().ThrowAsync<LockedException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkNotEditable);
    }

    [Fact]
    public async Task Doc_ma_tran_diem_cua_khung_khong_phai_DefenseCommittee_tra_bo_rong_chu_khong_loi()
    {
        // Frontend đọc allowsScoreComponents của khung để biết có hiện tab này không; endpoint
        // này không phải chỗ báo lỗi phân loại khung.
        var framework = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1");

        var result = await Get().Handle(new GetScoreComponentsQuery(framework.Id), default);

        result.Components.Should().BeEmpty();
        result.PassScoreThreshold.Should().BeNull();
    }

    [Fact]
    public async Task Doc_ma_tran_diem_tra_kem_nguong_diem_tong_cua_khung()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.DefenseCommittee, "SE-DEFENSE-1.2", status: FrameworkStatuses.Draft);
        _db.Context.AssessmentFrameworks.Single(f => f.Id == framework.Id).PassScoreThreshold = 5m;
        _db.Context.SaveChanges();
        _db.AddScoreComponent(framework.Id, "SC1");

        var result = await Get().Handle(new GetScoreComponentsQuery(framework.Id), default);

        result.PassScoreThreshold.Should().Be(5m);
    }

    [Fact]
    public async Task Doc_ma_tran_diem_cua_khung_khong_ton_tai_thi_404()
    {
        var act = () => Get().Handle(new GetScoreComponentsQuery(9999), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    public void Dispose() => _db.Dispose();
}
