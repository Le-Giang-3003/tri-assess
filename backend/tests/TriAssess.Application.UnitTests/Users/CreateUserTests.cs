using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Application.Users.Commands;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Users;

/// <summary>
/// FR-USR-01 · Tạo tay một tài khoản vận hành (<c>POST /users</c>) — ngoại lệ hẹp của BR-06.
/// </summary>
/// <remarks>
/// Trọng tâm là HAI thứ: phạm vi của ngoại lệ không được rộng ra (chỉ Admin và ProgramManager,
/// và ProgramManager vẫn phải có hồ sơ giảng viên — đúng luật mà <c>GrantRoleCommand</c> ép),
/// và hai khoá nghiệp vụ không bị trùng.
/// </remarks>
public sealed class CreateUserTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 12, 12, 9);
    private readonly FakePasswordHasher _hasher = new();

    private CreateUserCommandHandler Handler() => new(
        _db.Context,
        new UserDetailReader(_db.Context, new AssignmentGuard(_db.Context)),
        _hasher,
        _clock);

    private static CreateUserCommand Command(
        string email = "moi@fpt.edu.vn",
        string fullName = "Người mới",
        string? password = null,
        string? role = null,
        string? lecturerCode = null,
        string? department = null) =>
        new(email, fullName, password, role, lecturerCode, department);

    // ── Tạo được ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Tao_tai_khoan_khong_role_thi_chi_co_dong_Users_va_khong_co_role_nao()
    {
        var result = await Handler().Handle(Command(), default);

        result.Email.Should().Be("moi@fpt.edu.vn");
        result.Roles.Should().BeEmpty();

        var saved = await _db.Context.Users.AsNoTracking().SingleAsync(u => u.Id == result.Id);
        saved.PasswordHash.Should().BeNull("để trống mật khẩu thì tài khoản đăng nhập bằng Google (BR-15)");
        saved.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Khai_mat_khau_thi_hash_chu_khong_luu_ban_ro()
    {
        var result = await Handler().Handle(Command(password: "MatKhau2026"), default);

        var saved = await _db.Context.Users.AsNoTracking().SingleAsync(u => u.Id == result.Id);
        saved.PasswordHash.Should().NotBeNull().And.NotBe("MatKhau2026");
        _hasher.Verify(saved.PasswordHash!, "MatKhau2026").Should().BeTrue();
        saved.PasswordSetAt.Should().Be(_clock.UtcNow);
    }

    [Fact]
    public async Task Tao_ProgramManager_kem_ma_giang_vien_thi_co_ca_ho_so_va_role_trong_mot_lan_luu()
    {
        var result = await Handler().Handle(
            Command(role: RoleNames.ProgramManager, lecturerCode: "GV-001", department: "SE"),
            default);

        result.Roles.Select(r => r.Name).Should().Equal([RoleNames.ProgramManager]);

        var lecturer = await _db.Context.Lecturers.AsNoTracking().SingleAsync(l => l.UserId == result.Id);
        lecturer.LecturerCode.Should().Be("GV-001");
        lecturer.Department.Should().Be("SE");
    }

    [Fact]
    public async Task Tao_Admin_khong_can_ho_so_giang_vien()
    {
        var result = await Handler().Handle(Command(role: RoleNames.Admin), default);

        result.Roles.Select(r => r.Name).Should().Equal([RoleNames.Admin]);
        (await _db.Context.Lecturers.AsNoTracking().AnyAsync(l => l.UserId == result.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Email_va_ho_ten_duoc_cat_khoang_trang_hai_dau()
    {
        var result = await Handler().Handle(Command(email: "  co.khoang@fpt.edu.vn  ", fullName: " Tên  "), default);

        result.Email.Should().Be("co.khoang@fpt.edu.vn");
        result.FullName.Should().Be("Tên");
    }

    // ── Bị chặn ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Tao_ProgramManager_ma_khong_khai_ma_giang_vien_thi_bi_chan()
    {
        var act = () => Handler().Handle(Command(role: RoleNames.ProgramManager), default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.ProgramManagerRequiresLecturer);
    }

    [Fact]
    public async Task Email_da_co_tai_khoan_thi_bi_chan_va_khong_tao_them_dong_nao()
    {
        _db.AddUser("da.co@fpt.edu.vn");

        var act = () => Handler().Handle(Command(email: "da.co@fpt.edu.vn"), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.UserEmailTaken);

        _db.Context.ChangeTracker.Clear();
        (await _db.Context.Users.AsNoTracking().CountAsync(u => u.Email == "da.co@fpt.edu.vn")).Should().Be(1);
    }

    [Fact]
    public async Task Ma_giang_vien_da_co_nguoi_giu_thi_bi_chan_va_khong_tao_tai_khoan()
    {
        var owner = _db.AddUser("cu@fpt.edu.vn", roleId: RoleNames.Ids.Lecturer);
        _db.Context.Lecturers.Add(new Lecturer { UserId = owner.Id, LecturerCode = "GV-001" });
        await _db.Context.SaveChangesAsync();

        var act = () => Handler().Handle(Command(lecturerCode: "GV-001"), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.LecturerCodeTaken);

        _db.Context.ChangeTracker.Clear();
        (await _db.Context.Users.AsNoTracking().AnyAsync(u => u.Email == "moi@fpt.edu.vn")).Should().BeFalse();
    }

    // ── Validator: phạm vi của ngoại lệ BR-06 ───────────────────────────────────

    [Theory]
    [InlineData(RoleNames.Lecturer)]
    [InlineData(RoleNames.Student)]
    [InlineData("Supervisor")]
    public void Role_ngoai_hai_role_van_hanh_thi_validator_tu_choi(string role)
    {
        var result = Validator().Validate(Command(role: role, lecturerCode: "GV-002"));

        result.IsValid.Should().BeFalse("Lecturer và Student chỉ do import gán (BR-06)");
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.ProgramManager)]
    public void Hai_role_van_hanh_thi_validator_cho_qua(string role)
    {
        Validator().Validate(Command(role: role, lecturerCode: "GV-002")).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("ngan1")]        // dưới 10 ký tự
    [InlineData("khongcoso")]    // không có chữ số
    [InlineData("1234567890")]   // không có chữ
    public void Mat_khau_khong_dat_NFR_06_thi_validator_tu_choi(string password)
    {
        Validator().Validate(Command(password: password)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Khong_khai_mat_khau_thi_validator_cho_qua()
    {
        Validator().Validate(Command()).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("khong-phai-email")]
    public void Email_sai_dinh_dang_thi_validator_tu_choi(string email)
    {
        Validator().Validate(Command(email: email)).IsValid.Should().BeFalse();
    }

    private static CreateUserCommandValidator Validator() =>
        new(Microsoft.Extensions.Options.Options.Create(new Application.Common.Options.AuthOptions()));

    public void Dispose() => _db.Dispose();
}
