using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Application.Users.Commands;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Users;

/// <summary>FR-USR-01 · Admin sửa thông tin của một tài khoản bất kỳ (<c>PUT /users/{id}</c>).</summary>
public sealed class UpdateUserTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 12, 26, 9);
    private readonly FakeCurrentUser _currentUser = new();

    private UpdateUserCommandHandler Handler() => new(
        _db.Context,
        new UserDetailReader(_db.Context, new AssignmentGuard(_db.Context)),
        _currentUser,
        _clock);

    private static UpdateUserCommand Command(
        int userId,
        string email,
        string fullName = "Tên Mới",
        string? studentCode = null,
        string? major = null,
        string? cohort = null,
        string? gitHubUsername = null,
        string? lecturerCode = null,
        string? department = null) =>
        new(userId, email, fullName, studentCode, major, cohort, gitHubUsername, lecturerCode, department);

    private User Read(int userId) => _db.Context.Users.AsNoTracking()
        .Include(u => u.Student).Include(u => u.Lecturer).Single(u => u.Id == userId);

    /// <summary>Gắn Google, một phiên và một link đặt lại mật khẩu còn hiệu lực cho tài khoản.</summary>
    private void GiveSignIn(int userId)
    {
        _db.Context.Users.Single(u => u.Id == userId).GoogleSubjectId = "sub-" + userId;
        _db.Context.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId, TokenHash = "rt-" + userId, CreatedAt = _clock.UtcNow, ExpiresAt = _clock.UtcNow.AddDays(1),
        });
        _db.Context.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = userId, TokenHash = "pr-" + userId, CreatedAt = _clock.UtcNow, ExpiresAt = _clock.UtcNow.AddHours(1),
        });
        _db.Context.SaveChanges();
    }

    private bool HasLiveSession(int userId) =>
        _db.Context.RefreshTokens.AsNoTracking().Any(t => t.UserId == userId && t.RevokedAt == null);

    [Fact]
    public async Task Sua_duoc_moi_thong_tin_cua_sinh_vien()
    {
        var student = _db.AddStudent("cu@fpt.edu.vn", "SE000001");

        var result = await Handler().Handle(
            Command(student.UserId, " moi@fpt.edu.vn ", " Tên Mới ", "SE000002", "SE", "K18", "New-Name"), default);

        result.Email.Should().Be("moi@fpt.edu.vn");
        result.FullName.Should().Be("Tên Mới");
        var saved = Read(student.UserId).Student!;
        (saved.StudentCode, saved.Major, saved.Cohort, saved.GitHubUsername)
            .Should().Be(("SE000002", "SE", "K18", "new-name"));
    }

    [Fact]
    public async Task Sua_duoc_moi_thong_tin_cua_giang_vien_va_de_trong_bo_mon_la_xoa()
    {
        var lecturer = _db.AddLecturer("gv@fpt.edu.vn", "GV01");
        lecturer.Department = "SE";
        _db.Context.SaveChanges();

        await Handler().Handle(Command(lecturer.UserId, "gv@fpt.edu.vn", lecturerCode: "GV02"), default);

        var saved = Read(lecturer.UserId).Lecturer!;
        saved.LecturerCode.Should().Be("GV02");
        saved.Department.Should().BeNull();
    }

    [Fact]
    public async Task Doi_email_thi_go_Google_thu_hoi_phien_va_huy_link_dat_lai_mat_khau()
    {
        var user = _db.AddUser("cu@fpt.edu.vn");
        GiveSignIn(user.Id);

        await Handler().Handle(Command(user.Id, "moi@fpt.edu.vn"), default);

        Read(user.Id).GoogleSubjectId.Should().BeNull("giữ lại thì Google cũ vẫn vào được, email mới bị từ chối");
        HasLiveSession(user.Id).Should().BeFalse();
        _db.Context.PasswordResetTokens.AsNoTracking().Single(t => t.UserId == user.Id).UsedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Khong_doi_email_hoac_chi_doi_hoa_thuong_thi_giu_nguyen_dang_nhap()
    {
        var user = _db.AddUser("giu@fpt.edu.vn");
        GiveSignIn(user.Id);

        await Handler().Handle(Command(user.Id, "Giu@fpt.edu.vn"), default);

        Read(user.Id).GoogleSubjectId.Should().NotBeNull();
        HasLiveSession(user.Id).Should().BeTrue();
    }

    [Fact]
    public async Task Admin_doi_email_cua_chinh_minh_thi_khong_bi_dang_xuat()
    {
        var admin = _db.AddUser("admin@fpt.edu.vn", roleId: RoleNames.Ids.Admin);
        GiveSignIn(admin.Id);
        _currentUser.UserId = admin.Id;

        await Handler().Handle(Command(admin.Id, "admin-moi@fpt.edu.vn"), default);

        HasLiveSession(admin.Id).Should().BeTrue("gõ sai email thì vẫn còn phiên để sửa lại");
    }

    [Theory]
    [InlineData("trung@fpt.edu.vn", "SE000001", null, ErrorCodes.UserEmailTaken)]
    [InlineData("TRUNG@fpt.edu.vn", "SE000001", null, ErrorCodes.UserEmailTaken)]
    [InlineData("a@fpt.edu.vn", "SE000009", null, ErrorCodes.StudentCodeTaken)]
    [InlineData("a@fpt.edu.vn", "SE000001", "Da-Co", ErrorCodes.GitHubUsernameTaken)]
    public async Task Trung_khoa_cua_nguoi_khac_thi_bi_chan_va_khong_ghi_gi(
        string email, string studentCode, string? gitHubUsername, string expectedCode)
    {
        var other = _db.AddStudent("trung@fpt.edu.vn", "SE000009");
        other.GitHubUsername = "da-co";
        var student = _db.AddStudent("a@fpt.edu.vn", "SE000001", "Tên Cũ");
        _db.Context.SaveChanges();

        var act = () => Handler().Handle(
            Command(student.UserId, email, studentCode: studentCode, gitHubUsername: gitHubUsername), default);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be(expectedCode);
        Read(student.UserId).FullName.Should().Be("Tên Cũ");
    }

    [Fact]
    public async Task Trung_ma_giang_vien_thi_bi_chan()
    {
        _db.AddLecturer("gv1@fpt.edu.vn", "GV01");
        var lecturer = _db.AddLecturer("gv2@fpt.edu.vn", "GV02");

        var act = () => Handler().Handle(Command(lecturer.UserId, "gv2@fpt.edu.vn", lecturerCode: "GV01"), default);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be(ErrorCodes.LecturerCodeTaken);
    }

    [Fact]
    public async Task Field_khong_hop_voi_ho_so_thi_VALIDATION_FAILED()
    {
        var plain = _db.AddUser("khong-ho-so@fpt.edu.vn");
        var student = _db.AddStudent("sv@fpt.edu.vn", "SE000001");
        student.GitHubUsername = "dang-giu";
        _db.Context.SaveChanges();

        var addProfile = () => Handler().Handle(
            Command(plain.Id, "khong-ho-so@fpt.edu.vn", studentCode: "SE1", lecturerCode: "GV1"), default);
        var clearKeys = () => Handler().Handle(Command(student.UserId, "sv@fpt.edu.vn"), default);

        (await addProfile.Should().ThrowAsync<AppValidationException>())
            .Which.Errors!.Keys.Should().BeEquivalentTo(["studentCode", "lecturerCode"]);
        (await clearKeys.Should().ThrowAsync<AppValidationException>())
            .Which.Errors!.Keys.Should().BeEquivalentTo(["studentCode", "gitHubUsername"]);
    }

    [Fact]
    public async Task Tai_khoan_khong_ton_tai_thi_NOT_FOUND()
    {
        var act = () => Handler().Handle(Command(9999, "x@fpt.edu.vn"), default);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData("khong-phai-email", "Tên", null, false)]
    [InlineData("a@fpt.edu.vn", "", null, false)]
    [InlineData("a@fpt.edu.vn", "Tên", "-sai-", false)]
    [InlineData("a@fpt.edu.vn", "Tên", "dung-1", true)]
    public void Validator_kiem_dinh_dang(string email, string fullName, string? gitHubUsername, bool valid) =>
        new UpdateUserCommandValidator()
            .Validate(Command(1, email, fullName, gitHubUsername: gitHubUsername)).IsValid.Should().Be(valid);

    public void Dispose() => _db.Dispose();
}
