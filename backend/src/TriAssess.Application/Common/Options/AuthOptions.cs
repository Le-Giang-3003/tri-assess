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
    /// FR-AUTH-05 · Hạn mức <c>/auth/password/forgot</c> tính theo một IP trong một giờ (api doc §3.7).
    /// </summary>
    public int PasswordResetRequestsPerHourPerIp { get; set; } = 20;

    /// <summary>
    /// FR-AUTH-04 · Hạn mức <c>/auth/login</c> tính theo một IP trong một phút (api doc §3.5).
    /// </summary>
    /// <remarks>
    /// Để rộng có chủ ý: cả campus có thể đi ra Internet qua MỘT địa chỉ NAT, nên một ngưỡng chặt
    /// sẽ khoá cả trường trong tuần review. Chống dò mật khẩu của TỪNG tài khoản là việc của khoá
    /// tạm (NFR-06); hạn mức này chỉ chặn việc rải thử trên nhiều tài khoản từ một máy.
    /// </remarks>
    public int LoginRequestsPerMinutePerIp { get; set; } = 30;

    /// <summary>
    /// Khuôn link đặt lại mật khẩu gửi trong email. <c>{token}</c> được thay bằng token thật.
    /// Trỏ tới route của frontend, không phải endpoint của API.
    /// </summary>
    public string PasswordResetLinkTemplate { get; set; } = "https://localhost:5173/auth/reset-password?token={token}";
}
