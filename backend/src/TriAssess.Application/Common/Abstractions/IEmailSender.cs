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

    /// <summary>
    /// FR-REG-05 · Thông báo cho một thành viên nhóm rằng phiếu đăng ký đã được chốt baseline.
    /// </summary>
    /// <remarks>
    /// Tiêu chí chấp nhận của FR-REG-05 có ba phần, và "thông báo cho nhóm" là một trong ba. Nó
    /// nằm ở đây — chứ không chờ module RPT — vì từ lúc chốt baseline, phạm vi của nhóm đóng
    /// lại: nhóm không tạo được phiên bản phiếu nào nữa (BR-25). Biết điều đó muộn là điều đắt
    /// nhất có thể xảy ra với một nhóm đang định sửa phạm vi.
    /// <para>
    /// Hiện thực hiện tại ghi ra log (xem <c>LoggingEmailSender</c>). Khi FR-RPT-04 lên, thông
    /// báo trong ứng dụng dùng chung dữ liệu này; hợp đồng ở đây không đổi.
    /// </para>
    /// </remarks>
    Task SendRegistrationBaselineSetAsync(
        string toEmail,
        string toFullName,
        string projectCode,
        string versionLabel,
        CancellationToken cancellationToken);
}
