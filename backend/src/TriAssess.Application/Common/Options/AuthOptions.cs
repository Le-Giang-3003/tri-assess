namespace TriAssess.Application.Common.Options;

/// <summary>
/// Các ngưỡng của module AUTH, bind từ section <c>Auth</c> của cấu hình.
/// </summary>
/// <remarks>
/// Giá trị mặc định ở đây là con số mà SRS §3.2.1 và NFR-06 yêu cầu. Đặt thành cấu hình chứ
/// không hằng số trong code vì NFR-21 cấm hard-code ngưỡng — và vì test cần đổi chúng để
/// kiểm hết hạn mà không phải chờ thật.
/// </remarks>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    /// <summary>FR-AUTH-02 · Access token sống 15 phút.</summary>
    public int AccessTokenLifetimeMinutes { get; set; } = 15;

    /// <summary>FR-AUTH-02 · Refresh token sống 7 ngày.</summary>
    public int RefreshTokenLifetimeDays { get; set; } = 7;

    /// <summary>FR-AUTH-01 · <c>state</c> của luồng OAuth hết hiệu lực sau 10 phút.</summary>
    public int OAuthStateLifetimeMinutes { get; set; } = 10;

    /// <summary>NFR-06 · Sai bao nhiêu lần thì khoá tạm.</summary>
    public int MaxFailedLoginAttempts { get; set; } = 5;

    /// <summary>NFR-06 · Khoá tạm bao lâu.</summary>
    public int LockoutMinutes { get; set; } = 15;

    /// <summary>NFR-06 · Mật khẩu tối thiểu 10 ký tự, phải có cả chữ và số.</summary>
    public int PasswordMinLength { get; set; } = 10;

    /// <summary>FR-AUTH-05 · Link đặt lại mật khẩu hiệu lực 30 phút, dùng một lần.</summary>
    public int PasswordResetTokenLifetimeMinutes { get; set; } = 30;

    /// <summary>FR-AUTH-05 · Hạn mức yêu cầu đặt lại mật khẩu, tính theo một email trong một giờ.</summary>
    public int PasswordResetRequestsPerHourPerEmail { get; set; } = 5;

    /// <summary>
    /// Khuôn link đặt lại mật khẩu gửi trong email. <c>{token}</c> được thay bằng token thật.
    /// Trỏ tới route của frontend, không phải endpoint của API.
    /// </summary>
    public string PasswordResetLinkTemplate { get; set; } = "https://localhost:5173/auth/reset-password?token={token}";
}
