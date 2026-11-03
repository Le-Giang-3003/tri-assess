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

    /// <summary>
    /// FR-SCH-10 · Thông báo lịch review cho MỘT người — thành viên hội đồng hoặc thành viên nhóm.
    /// </summary>
    /// <remarks>
    /// Tiêu chí chấp nhận của FR-SCH-10 là <i>"thông báo cho MỌI thành viên hội đồng và MỌI thành
    /// viên nhóm"</i>, nên hàm này được gọi một lần cho từng người, không gửi một thư gộp: mỗi
    /// người cần biết giờ của chính lượt mình dự, và với giảng viên là vai của họ.
    /// <para>
    /// Dùng cả cho FR-SCH-12 (xếp lại một lượt): cùng một nội dung, khác <paramref name="changeNote"/>.
    /// </para>
    /// </remarks>
    /// <param name="role">
    /// Vai của người nhận: <c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c> · <c>TeamLeader</c> ·
    /// <c>TeamMember</c>.
    /// </param>
    /// <param name="roomCode"><c>null</c> = chưa có phòng. Không phải lỗi (BR-16).</param>
    /// <param name="changeNote"><c>null</c> ở lần công bố đầu; có giá trị khi lịch bị đổi.</param>
    Task SendReviewScheduleAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        string role,
        DateTime startAtUtc,
        string? roomCode,
        string? changeNote,
        CancellationToken cancellationToken);

    /// <summary>
    /// FR-SCH-13 · Thông báo thay thành viên hội đồng cho người cũ, người mới và các nhóm liên quan.
    /// </summary>
    /// <remarks>
    /// Lý do thay người được đưa vào thư vì FR-SCH-13 bắt buộc có lý do, và người bị thay ra có
    /// quyền biết lý do đó — nó cũng đã nằm trong <c>AuditLogs</c>.
    /// </remarks>
    Task SendCouncilMemberReplacedAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string councilCode,
        string councilRole,
        string reason,
        CancellationToken cancellationToken);
}
