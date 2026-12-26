using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Academic.Queries;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Observations;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.Academic;

/// <summary>
/// FR-ACD-01 · Quản lý kỳ học, và FR-ACD-07 phần SEED bảy phần OGA khi tạo kỳ.
/// </summary>
/// <remarks>
/// Trọng tâm là ba thứ mà làm sai sẽ hỏng âm thầm: mã kỳ là khoá nghiệp vụ nên không được trùng,
/// hạn chốt baseline phải nằm trong kỳ (BR-25), và kỳ mới phải có đủ bảy phần OGA — thiếu chúng
/// thì GVHD không nhập được điểm quá trình.
/// </remarks>
public sealed class TermManagementTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private CreateTermCommandHandler Create() => new(_db.Context);
    private UpdateTermCommandHandler Update() => new(_db.Context);
    private DeleteTermCommandHandler Delete() => new(_db.Context);
    private ListTermsQueryHandler List() => new(_db.Context);

    private static CreateTermCommand NewTerm(
        string code = "FA26",
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        DateTime? baselineDeadline = null,
        string? status = null) =>
        new(code,
            $"Kỳ {code}",
            startDate ?? new DateOnly(2026, 9, 1),
            endDate ?? new DateOnly(2026, 12, 31),
            baselineDeadline,
            status);

    [Fact]
    public async Task Tao_ky_thi_seed_bay_phan_OGA_cua_syllabus_voi_tong_trong_so_100()
    {
        var term = await Create().Handle(NewTerm(), default);

        var components = await _db.Context.OgaComponents
            .Where(c => c.TermId == term.Id)
            .OrderBy(c => c.ReportNo)
            .ToListAsync();

        components.Should().HaveCount(7, "FR-ACD-07: seed từ syllabus");
        components.Sum(c => c.WeightPercent).Should().Be(100m);
        components.Select(c => c.ReportNo).Should().Equal([1, 2, 3, 4, 5, 6, 7]);
        components.Should().OnlyContain(c => c.MinPartScore == OgaSyllabus.DefaultMinPartScore);

        // Trọng số đúng theo Database Design §8.4 — syllabus ghi 4, 8, 16, 18, 18, 4, 32.
        components.Select(c => c.WeightPercent).Should().Equal([4m, 8m, 16m, 18m, 18m, 4m, 32m]);
    }

    [Fact]
    public async Task Ma_ky_duoc_luu_chu_hoa_va_khong_duoc_trung()
    {
        var created = await Create().Handle(NewTerm("fa26"), default);
        created.Code.Should().Be("FA26", "mã kỳ là khoá nghiệp vụ nên được chuẩn hoá về chữ hoa");

        var act = () => Create().Handle(NewTerm("FA26"), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.TermCodeTaken);
    }

    [Fact]
    public async Task Tao_ky_khoi_tao_AiEnabled_tu_setting_ai_enabled()
    {
        _db.AddSystemSetting(SystemSettingKeys.AiEnabled, "false");

        var term = await Create().Handle(NewTerm(), default);

        term.AiEnabled.Should().BeFalse("api doc §4.2: aiEnabled khởi tạo từ setting ai.enabled");
    }

    [Fact]
    public async Task Khong_co_setting_ai_enabled_thi_ky_moi_bat_AI()
    {
        var term = await Create().Handle(NewTerm(), default);

        term.AiEnabled.Should().BeTrue("default của cột trong database là 1");
    }

    [Fact]
    public async Task Han_chot_baseline_ngoai_khoang_ky_bi_tu_choi()
    {
        var command = NewTerm(
            startDate: new DateOnly(2026, 9, 1),
            endDate: new DateOnly(2026, 12, 31),
            baselineDeadline: new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc));

        var act = () => Create().Handle(command, default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.BaselineDeadlineOutsideTerm);
    }

    [Fact]
    public async Task Ky_khong_khai_ngay_van_dat_duoc_han_baseline_va_dung_dau_danh_sach()
    {
        _db.AddTerm("FA28", startDate: new DateOnly(2028, 9, 1), endDate: new DateOnly(2028, 12, 31));
        var deadline = new DateTime(2027, 3, 11, 0, 0, 0, DateTimeKind.Utc);

        var term = await Create().Handle(
            new CreateTermCommand("SP27", "Spring 2027", null, null, null, null), default);
        var updated = await Update().Handle(
            new UpdateTermCommand(term.Id, null, null, null, deadline, false, null), default);

        updated.StartDate.Should().BeNull();
        updated.EndDate.Should().BeNull();
        updated.BaselineDeadline.Should().Be(deadline);

        var all = await List().Handle(new ListTermsQuery(null, null), default);
        all.Items.Select(t => t.Code).Should().Equal(["SP27", "FA28"], "mặc định là kỳ mới tạo trước");
    }

    [Fact]
    public async Task PM_gia_han_duoc_han_chot_baseline()
    {
        var term = await Create().Handle(
            NewTerm(baselineDeadline: new DateTime(2026, 10, 12, 0, 0, 0, DateTimeKind.Utc)), default);

        var extended = new DateTime(2026, 10, 26, 0, 0, 0, DateTimeKind.Utc);

        var updated = await Update().Handle(
            new UpdateTermCommand(term.Id, null, null, null, extended, false, null), default);

        updated.BaselineDeadline.Should().Be(extended, "FR-ACD-01 [v1.1]: PM đặt và gia hạn");
    }

    [Fact]
    public async Task Go_han_chot_baseline_can_co_clearBaselineDeadline()
    {
        var term = await Create().Handle(
            NewTerm(baselineDeadline: new DateTime(2026, 10, 12, 0, 0, 0, DateTimeKind.Utc)), default);

        // null nghĩa là KHÔNG ĐỔI, không phải "gỡ".
        var untouched = await Update().Handle(
            new UpdateTermCommand(term.Id, "Tên mới", null, null, null, false, null), default);

        untouched.BaselineDeadline.Should().NotBeNull();

        var cleared = await Update().Handle(
            new UpdateTermCommand(term.Id, null, null, null, null, true, null), default);

        cleared.BaselineDeadline.Should().BeNull();
    }

    [Fact]
    public async Task Rut_ngan_ky_lam_han_baseline_roi_ra_ngoai_thi_tu_choi_nguyen_khoi()
    {
        var term = await Create().Handle(
            NewTerm(baselineDeadline: new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc)), default);

        var act = () => Update().Handle(
            new UpdateTermCommand(term.Id, null, null, new DateOnly(2026, 11, 30), null, false, null),
            default);

        await act.Should().ThrowAsync<BusinessRuleException>();

        // Quan trọng: KHÔNG được âm thầm gỡ hạn baseline rồi rút ngắn kỳ.
        var reloaded = await _db.Context.Terms.AsNoTracking().FirstAsync(t => t.Id == term.Id);
        reloaded.EndDate.Should().Be(new DateOnly(2026, 12, 31));
        reloaded.BaselineDeadline.Should().NotBeNull();
    }

    [Fact]
    public async Task Sua_ky_de_ngay_ket_thuc_khong_sau_ngay_bat_dau_thi_bi_VALIDATION_FAILED()
    {
        var term = await Create().Handle(NewTerm(), default);

        var act = () => Update().Handle(
            new UpdateTermCommand(term.Id, null, null, new DateOnly(2026, 8, 1), null, false, null),
            default);

        var error = await act.Should().ThrowAsync<AppValidationException>();
        error.Which.Errors.Should().ContainKey("endDate");
    }

    [Fact]
    public async Task Xoa_ky_chua_co_nhom_thi_xoa_luon_chuoi_moc_va_bo_phan_OGA()
    {
        var term = await Create().Handle(NewTerm(), default);
        var framework = _db.AddFramework();
        _db.AddRound(term.Id, frameworkId: framework.Id);

        await Delete().Handle(new DeleteTermCommand(term.Id), default);

        (await _db.Context.Terms.CountAsync(t => t.Id == term.Id)).Should().Be(0);
        (await _db.Context.AssessmentRounds.CountAsync(r => r.TermId == term.Id)).Should().Be(0);
        (await _db.Context.OgaComponents.CountAsync(c => c.TermId == term.Id)).Should().Be(0);

        // Khung KHÔNG bị xoá theo: BR-21 yêu cầu phiên bản khung còn truy ngược được.
        (await _db.Context.AssessmentFrameworks.CountAsync(f => f.Id == framework.Id)).Should().Be(1);
    }

    [Fact]
    public async Task Xoa_ky_da_co_nhom_thi_bi_TERM_HAS_TEAMS()
    {
        var term = _db.AddTerm();
        var student = _db.AddStudent("leader@fpt.edu.vn");
        _db.AddTeam(term.Id, leaderStudentId: student.UserId);

        var act = () => Delete().Handle(new DeleteTermCommand(term.Id), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.TermHasTeams);
    }

    [Fact]
    public async Task Xoa_ky_khong_ton_tai_thi_NOT_FOUND()
    {
        var act = () => Delete().Handle(new DeleteTermCommand(404), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Danh_sach_ky_loc_theo_trang_thai_va_sap_ky_moi_nhat_truoc()
    {
        _db.AddTerm("SP26", startDate: new DateOnly(2026, 1, 5), endDate: new DateOnly(2026, 4, 30),
            status: TermStatuses.Closed);
        _db.AddTerm("SU26", startDate: new DateOnly(2026, 5, 4), endDate: new DateOnly(2026, 8, 31));
        _db.AddTerm("FA26", startDate: new DateOnly(2026, 9, 1), endDate: new DateOnly(2026, 12, 31));

        var all = await List().Handle(new ListTermsQuery(null, null), default);
        all.Items.Select(t => t.Code).Should().Equal(["FA26", "SU26", "SP26"]);

        var active = await List().Handle(new ListTermsQuery(null, TermStatuses.Active), default);
        active.Items.Select(t => t.Code).Should().Equal(["FA26", "SU26"]);

        var found = await List().Handle(new ListTermsQuery("SP", null), default);
        found.Items.Select(t => t.Code).Should().Equal(["SP26"]);
    }

    [Fact]
    public async Task Danh_sach_ky_dem_so_nhom_va_so_moc()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        _db.AddRound(term.Id, frameworkId: framework.Id);
        var student = _db.AddStudent("member@fpt.edu.vn");
        _db.AddTeam(term.Id, leaderStudentId: student.UserId);

        var page = await List().Handle(new ListTermsQuery(null, null), default);

        page.Items.Should().ContainSingle();
        page.Items[0].TeamCount.Should().Be(1);
        page.Items[0].RoundCount.Should().Be(1);
    }

    public void Dispose() => _db.Dispose();
}
