using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Domain;

/// <summary>
/// NFR-06 · Logic khoá tạm sau nhiều lần đăng nhập sai. Thuần Domain, không cần database.
/// </summary>
public sealed class UserLockoutTests
{
    private static readonly DateTime Now = new(2026, 10, 19, 10, 0, 0, DateTimeKind.Utc);
    private const int MaxAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private static User NewUser() => new() { Email = "a@fpt.edu.vn", FullName = "A" };

    [Fact]
    public void Sai_duoi_nguong_thi_chi_tang_bo_dem_khong_khoa()
    {
        var user = NewUser();

        for (var i = 0; i < MaxAttempts - 1; i++)
        {
            user.RegisterFailedLogin(Now, MaxAttempts, LockoutDuration);
        }

        user.FailedLoginCount.Should().Be(MaxAttempts - 1);
        user.LockoutEndAt.Should().BeNull();
        user.IsLockedOut(Now).Should().BeFalse();
    }

    [Fact]
    public void Sai_dung_nguong_thi_khoa_tam_dung_thoi_luong_va_dat_lai_bo_dem()
    {
        var user = NewUser();

        for (var i = 0; i < MaxAttempts; i++)
        {
            user.RegisterFailedLogin(Now, MaxAttempts, LockoutDuration);
        }

        user.LockoutEndAt.Should().Be(Now.Add(LockoutDuration));
        user.IsLockedOut(Now).Should().BeTrue();

        // Đặt lại bộ đếm để sau khi hết khoá, người dùng lại có đủ 5 lần thử.
        user.FailedLoginCount.Should().Be(0);
    }

    [Fact]
    public void Het_thoi_gian_khoa_thi_khong_con_bi_khoa()
    {
        var user = NewUser();

        for (var i = 0; i < MaxAttempts; i++)
        {
            user.RegisterFailedLogin(Now, MaxAttempts, LockoutDuration);
        }

        user.IsLockedOut(Now.Add(LockoutDuration)).Should().BeFalse();
        user.IsLockedOut(Now.Add(LockoutDuration).AddSeconds(1)).Should().BeFalse();
        user.IsLockedOut(Now.Add(LockoutDuration).AddSeconds(-1)).Should().BeTrue();
    }

    [Fact]
    public void Dang_nhap_thanh_cong_thi_xoa_khoa_va_dat_lai_bo_dem()
    {
        var user = NewUser();
        user.RegisterFailedLogin(Now, MaxAttempts, LockoutDuration);
        user.RegisterFailedLogin(Now, MaxAttempts, LockoutDuration);

        user.RegisterSuccessfulLogin(Now);

        user.FailedLoginCount.Should().Be(0);
        user.LockoutEndAt.Should().BeNull();
        user.LastLoginAt.Should().Be(Now);
    }

    [Fact]
    public void Dat_mat_khau_moi_thi_xoa_khoa_tam()
    {
        var user = NewUser();
        for (var i = 0; i < MaxAttempts; i++)
        {
            user.RegisterFailedLogin(Now, MaxAttempts, LockoutDuration);
        }

        user.SetPassword("hash-moi", Now);

        user.HasPassword.Should().BeTrue();
        user.PasswordSetAt.Should().Be(Now);
        user.LockoutEndAt.Should().BeNull();
        user.FailedLoginCount.Should().Be(0);
    }
}

/// <summary>FR-AUTH-01 · Gắn <c>GoogleSubjectId</c> ở lần đăng nhập đầu.</summary>
public sealed class UserGoogleLinkingTests
{
    [Fact]
    public void Lan_dau_thi_luu_sub_va_bao_la_lan_dau()
    {
        var user = new User { Email = "a@fpt.edu.vn", FullName = "A" };

        var isFirstSignIn = user.LinkGoogleSubject("google-sub-123");

        isFirstSignIn.Should().BeTrue();
        user.GoogleSubjectId.Should().Be("google-sub-123");
        user.IsGoogleLinked.Should().BeTrue();
    }

    [Fact]
    public void Lan_sau_thi_khong_ghi_de_sub_da_co()
    {
        var user = new User
        {
            Email = "a@fpt.edu.vn",
            FullName = "A",
            GoogleSubjectId = "google-sub-cu",
        };

        var isFirstSignIn = user.LinkGoogleSubject("google-sub-moi");

        isFirstSignIn.Should().BeFalse();

        // Không ghi đè: `sub` là định danh bất biến, đổi nó nghĩa là tài khoản bị chiếm.
        user.GoogleSubjectId.Should().Be("google-sub-cu");
    }
}

/// <summary>FR-AUTH-02 · Vòng đời của refresh token.</summary>
public sealed class RefreshTokenTests
{
    private static readonly DateTime Now = new(2026, 10, 19, 10, 0, 0, DateTimeKind.Utc);

    private static RefreshToken NewToken(DateTime expiresAt) =>
        new() { UserId = 1, TokenHash = new string('a', 64), CreatedAt = Now, ExpiresAt = expiresAt };

    [Fact]
    public void Token_con_han_va_chua_thu_hoi_thi_dung_duoc()
    {
        var token = NewToken(Now.AddDays(7));

        token.IsUsable(Now).Should().BeTrue();
        token.IsRevoked.Should().BeFalse();
        token.IsRotated.Should().BeFalse();
    }

    [Fact]
    public void Token_het_han_thi_khong_dung_duoc()
    {
        var token = NewToken(Now.AddDays(7));

        token.IsUsable(Now.AddDays(7)).Should().BeFalse();
        token.IsUsable(Now.AddDays(8)).Should().BeFalse();
    }

    [Fact]
    public void Thu_hoi_la_idempotent_khong_doi_thoi_diem_lan_dau()
    {
        var token = NewToken(Now.AddDays(7));

        token.Revoke(Now);
        var firstRevokedAt = token.RevokedAt;

        token.Revoke(Now.AddHours(1));

        token.RevokedAt.Should().Be(firstRevokedAt);
        token.IsUsable(Now).Should().BeFalse();
    }

    [Fact]
    public void Token_da_bi_xoay_vong_thi_IsRotated_la_true()
    {
        var token = NewToken(Now.AddDays(7));
        token.ReplacedByTokenId = 99;

        token.IsRotated.Should().BeTrue();
    }
}
