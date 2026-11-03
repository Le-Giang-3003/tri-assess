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
/// FR-FWK-01 · Tạo và sửa phần đầu của một khung đánh giá, và BR-21 (khung đã publish là chỉ đọc).
/// </summary>
/// <remarks>
/// BR-21 là quy tắc quan trọng nhất của cả module và nó được kiểm ở đây lần đầu: khung đã
/// <c>Published</c> không sửa được, vì kết quả của kỳ trước phải giải thích được bằng ĐÚNG bộ
/// ngưỡng đã dùng để ra nó. Mọi command ghi khác của FWK đi qua cùng một guard, nên các file test
/// sau chỉ kiểm lại nhánh BR-21 ở chỗ nào có đường ghi riêng.
/// </remarks>
public sealed class FrameworkManagementTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeCurrentUser _currentUser = new();

    public FrameworkManagementTests()
    {
        var pm = _db.AddUser("pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager);
        _currentUser.UserId = pm.Id;
        _currentUser.Roles = [RoleNames.ProgramManager];
    }

    private CreateFrameworkCommandHandler Create() => new(_db.Context, _currentUser);

    private UpdateFrameworkCommandHandler Update() =>
        new(_db.Context, new FrameworkEditGuard(_db.Context));

    private ListFrameworksQueryHandler List() => new(_db.Context);

    [Fact]
    public async Task Tao_khung_ra_phien_ban_1_o_Draft()
    {
        var framework = await Create().Handle(
            new CreateFrameworkCommand("SE-REVIEW-1", MilestoneTypes.ScopeReview, "Review 1", null, null),
            default);

        framework.Version.Should().Be(1, "khung mới luôn là phiên bản 1; bản sau tạo qua FR-FWK-05");
        framework.Status.Should().Be(FrameworkStatuses.Draft);
        framework.IsEditable.Should().BeTrue();
        framework.PublishedAt.Should().BeNull();
        framework.Claims.Should().BeEmpty("khung được tạo rỗng — không có bộ nhận định mặc định nào");
        framework.CreatedByUserId.Should().Be(_currentUser.UserId);
    }

    [Fact]
    public async Task Ma_khung_duoc_luu_chu_hoa()
    {
        // Mã là khoá nghiệp vụ. UNIQUE index trên SQL Server không phân biệt hoa thường, nên nếu
        // không chuẩn hoá thì lần kiểm trong code và ràng buộc database sẽ cho hai câu trả lời khác nhau.
        var framework = await Create().Handle(
            new CreateFrameworkCommand("  se-review-1  ", MilestoneTypes.ScopeReview, "Review 1", null, null),
            default);

        framework.Code.Should().Be("SE-REVIEW-1");
    }

    [Fact]
    public async Task Ma_khung_da_ton_tai_thi_bi_FRAMEWORK_CODE_VERSION_TAKEN()
    {
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1");

        var act = () => Create().Handle(
            new CreateFrameworkCommand("SE-REVIEW-1", MilestoneTypes.ScopeReview, "Review 1 lần hai", null, null),
            default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkCodeVersionTaken);
    }

    [Fact]
    public async Task Nguong_diem_tong_o_khung_khong_phai_DefenseCommittee_bi_tu_choi()
    {
        var act = () => Create().Handle(
            new CreateFrameworkCommand("SE-REVIEW-1", MilestoneTypes.ScopeReview, "Review 1", null, 7.5m),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkPassScoreThresholdNotAllowed);
    }

    [Fact]
    public async Task Nguong_diem_tong_o_khung_DefenseCommittee_duoc_ghi()
    {
        var framework = await Create().Handle(
            new CreateFrameworkCommand(
                "SE-DEFENSE-1.2", MilestoneTypes.DefenseCommittee, "Hội đồng 1.2", null, 5m),
            default);

        framework.PassScoreThreshold.Should().Be(5m);
        framework.AllowsScoreComponents.Should().BeTrue();
        framework.AllowsClaimCeilings.Should().BeFalse("Council 1.2 ra kết quả bằng điểm, không bằng mức trần");
    }

    [Fact]
    public async Task Khung_EligibilityCommittee_la_khung_duy_nhat_cho_phep_muc_tran()
    {
        var committee = await Create().Handle(
            new CreateFrameworkCommand(
                "SE-COMMITTEE-1.1", MilestoneTypes.EligibilityCommittee, "Hội đồng 1.1", null, null),
            default);

        committee.AllowsClaimCeilings.Should().BeTrue();
        committee.AllowsScoreComponents.Should().BeFalse();
    }

    [Fact]
    public async Task Sua_ten_va_van_ban_can_cu_cua_khung_Draft()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);

        var updated = await Update().Handle(
            new UpdateFrameworkCommand(framework.Id, "Review 1 — Fall 2026", "Syllabus SEP490", false, null, false),
            default);

        updated.Name.Should().Be("Review 1 — Fall 2026");
        updated.SourceDocument.Should().Be("Syllabus SEP490");
    }

    [Fact]
    public async Task Co_clearSourceDocument_thi_go_van_ban_can_cu()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Draft);

        await Update().Handle(
            new UpdateFrameworkCommand(framework.Id, null, "Syllabus SEP490", false, null, false), default);

        var updated = await Update().Handle(
            new UpdateFrameworkCommand(framework.Id, null, null, true, null, false), default);

        updated.SourceDocument.Should().BeNull("`null` nghĩa là không đổi, nên gỡ cần một cờ riêng");
    }

    [Fact]
    public async Task Khung_da_Published_thi_khong_sua_duoc_423_BR_21()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Published);

        var act = () => Update().Handle(
            new UpdateFrameworkCommand(framework.Id, "Tên mới", null, false, null, false), default);

        var error = await act.Should().ThrowAsync<LockedException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkNotEditable);
        error.Which.Detail.Should().Contain("BR-21", "thông điệp phải nêu mã quy tắc");
    }

    [Fact]
    public async Task Khung_da_Archived_cung_khong_sua_duoc()
    {
        var framework = _db.AddFramework(
            MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Archived);

        var act = () => Update().Handle(
            new UpdateFrameworkCommand(framework.Id, "Tên mới", null, false, null, false), default);

        var error = await act.Should().ThrowAsync<LockedException>();
        error.Which.Code.Should().Be(ErrorCodes.FrameworkNotEditable);
    }

    [Fact]
    public async Task Sua_khung_khong_ton_tai_thi_404()
    {
        var act = () => Update().Handle(
            new UpdateFrameworkCommand(9999, "Tên mới", null, false, null, false), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Danh_sach_khung_loc_theo_loai_moc_va_trang_thai()
    {
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", status: FrameworkStatuses.Published);
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1B", status: FrameworkStatuses.Draft);
        _db.AddFramework(MilestoneTypes.DesignReview, "SE-REVIEW-2", status: FrameworkStatuses.Published);

        var published = await List().Handle(
            new ListFrameworksQuery(null, MilestoneTypes.ScopeReview, FrameworkStatuses.Published), default);

        published.Items.Should().HaveCount(1);
        published.Items[0].Code.Should().Be("SE-REVIEW-1");
    }

    [Fact]
    public async Task Danh_sach_sap_moi_phien_ban_cua_mot_ma_lien_nhau_ban_moi_nhat_truoc()
    {
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 1, status: FrameworkStatuses.Published);
        _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1", version: 2, status: FrameworkStatuses.Draft);
        _db.AddFramework(MilestoneTypes.DesignReview, "SE-REVIEW-2", version: 1, status: FrameworkStatuses.Published);

        var page = await List().Handle(new ListFrameworksQuery(null, null, null), default);

        page.Items.Select(f => (f.Code, f.Version)).Should().Equal(
            ("SE-REVIEW-1", 2), ("SE-REVIEW-1", 1), ("SE-REVIEW-2", 1));
    }

    [Fact]
    public async Task Danh_sach_dem_so_moc_dang_dung_tung_phien_ban()
    {
        // Frontend dùng usedByRoundCount để ẩn nút xoá và để cảnh báo trước khi PM trỏ mốc sang
        // khung khác.
        var framework = _db.AddFramework(MilestoneTypes.ScopeReview, "SE-REVIEW-1");
        var term = _db.AddTerm();
        _db.AddRound(term.Id, MilestoneTypes.ScopeReview, 1, framework.Id);

        var page = await List().Handle(new ListFrameworksQuery(null, null, null), default);

        page.Items.Single().UsedByRoundCount.Should().Be(1);
    }

    public void Dispose() => _db.Dispose();
}
