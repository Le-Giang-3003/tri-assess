namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Gửi email. Đứng sau interface để đổi nhà cung cấp mà không đụng handler, và để test không
/// gửi thư thật.
/// </summary>
/// <remarks>
/// Giai đoạn này implementation ghi nội dung ra log thay vì gửi SMTP — FR-AUTH-05 ở độ ưu tiên
/// <c>Should</c> và cấu hình SMTP chưa có. Luồng nghiệp vụ vẫn đúng: token đặt lại mật khẩu vẫn
/// được sinh, lưu hash và hết hạn sau 30 phút.
/// </remarks>
public interface IEmailSender
{
    Task SendPasswordResetAsync(
        string toEmail,
        string toFullName,
        string resetLink,
        TimeSpan validFor,
        CancellationToken cancellationToken);
}
