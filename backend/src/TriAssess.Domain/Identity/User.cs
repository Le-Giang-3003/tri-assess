using TriAssess.Domain.Common;

namespace TriAssess.Domain.Identity;

/// <summary>
/// Tài khoản đăng nhập. KHÔNG giữ dữ liệu nghiệp vụ — hồ sơ sinh viên ở <see cref="Student"/>,
/// hồ sơ giảng viên ở <see cref="Lecturer"/>.
/// Khoá nghiệp vụ: <see cref="Email"/>.
/// </summary>
/// <remarks>
/// Phục vụ: FR-AUTH-01…05, FR-USR-01 · Quy tắc: BR-06 (chỉ sinh ra từ import),
/// BR-15 (Google là đường chính), BR-20 (chỉ tài khoản đã import và đang hoạt động đăng nhập được).
/// </remarks>
public class User : IAuditable
{
    public int Id { get; set; }

    /// <summary>Email Google của trường. Là khoá nghiệp vụ khi import, nên không sửa qua API.</summary>
    public string Email { get; set; } = null!;

    /// <summary>
    /// Claim <c>sub</c> của Google, lưu ở lần đăng nhập đầu. Các lần sau khớp theo cột này,
    /// KHÔNG khớp theo email — email Workspace có thể bị đổi hoặc cấp lại cho người khác (FR-AUTH-01).
    /// </summary>
    public string? GoogleSubjectId { get; set; }

    public string FullName { get; set; } = null!;

    /// <summary><c>null</c> = chưa đặt mật khẩu dự phòng. Hash bằng PasswordHasher của ASP.NET Core (NFR-06).</summary>
    public string? PasswordHash { get; set; }

    public DateTime? PasswordSetAt { get; set; }

    /// <summary>Số lần đăng nhập sai LIÊN TIẾP bằng mật khẩu. Đăng nhập thành công đặt lại về 0.</summary>
    public int FailedLoginCount { get; set; }

    /// <summary>Khác <c>null</c> và còn ở tương lai nghĩa là đang bị khoá tạm (NFR-06).</summary>
    public DateTime? LockoutEndAt { get; set; }

    /// <summary>Vô hiệu hoá thay vì xoá — FR-USR-01 cấm xoá cứng.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public Student? Student { get; set; }
    public Lecturer? Lecturer { get; set; }

    /// <summary>Đã đặt mật khẩu dự phòng hay chưa. Quyết định <c>currentPassword</c> ở FR-AUTH-03 có bắt buộc không.</summary>
    public bool HasPassword => !string.IsNullOrEmpty(PasswordHash);

    /// <summary>Đã từng đăng nhập Google hay chưa.</summary>
    public bool IsGoogleLinked => !string.IsNullOrEmpty(GoogleSubjectId);

    /// <summary>Đang bị khoá tạm tại thời điểm <paramref name="utcNow"/> hay không.</summary>
    public bool IsLockedOut(DateTime utcNow) => LockoutEndAt.HasValue && LockoutEndAt.Value > utcNow;

    /// <summary>
    /// Gắn <c>sub</c> của Google vào tài khoản ở lần đăng nhập đầu tiên.
    /// Trả về <c>true</c> nếu đây là lần đầu — dùng cho <c>isFirstSignIn</c> của FR-AUTH-01.
    /// </summary>
    public bool LinkGoogleSubject(string googleSubjectId)
    {
        if (IsGoogleLinked) return false;
        GoogleSubjectId = googleSubjectId;
        return true;
    }

    /// <summary>
    /// Ghi nhận một lần đăng nhập mật khẩu SAI. Đủ <paramref name="maxFailedAttempts"/> lần
    /// thì khoá tạm <paramref name="lockoutDuration"/> (NFR-06: 5 lần sai → khoá 15 phút).
    /// </summary>
    public void RegisterFailedLogin(DateTime utcNow, int maxFailedAttempts, TimeSpan lockoutDuration)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= maxFailedAttempts)
        {
            LockoutEndAt = utcNow.Add(lockoutDuration);
            FailedLoginCount = 0;
        }
    }

    /// <summary>Ghi nhận đăng nhập thành công: đặt lại bộ đếm sai, xoá khoá tạm, cập nhật thời điểm.</summary>
    public void RegisterSuccessfulLogin(DateTime utcNow)
    {
        FailedLoginCount = 0;
        LockoutEndAt = null;
        LastLoginAt = utcNow;
    }

    /// <summary>Đặt hoặc đổi mật khẩu dự phòng (FR-AUTH-03, FR-AUTH-05).</summary>
    public void SetPassword(string passwordHash, DateTime utcNow)
    {
        PasswordHash = passwordHash;
        PasswordSetAt = utcNow;
        FailedLoginCount = 0;
        LockoutEndAt = null;
    }
}
