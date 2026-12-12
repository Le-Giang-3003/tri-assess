namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Gửi email. Đứng sau interface để đổi nhà cung cấp mà không đụng handler, và để test không
/// gửi thư thật.
/// </summary>
/// <remarks>
/// Có hai implementation, chọn theo cấu hình: khai <c>Email:SmtpHost</c> thì gửi thật qua SMTP
/// (<c>SmtpEmailSender</c>), để trống thì ghi nội dung ra log (<c>LoggingEmailSender</c>) — đủ cho
/// máy dev, luồng nghiệp vụ vẫn đúng và test được.
/// <para>
/// <b>Không implementation nào ném lỗi khi gửi thất bại.</b> Chỗ gọi không cần try/catch, và cũng
/// KHÔNG được coi việc gọi xong là bằng chứng thư đã tới. Lý do ở <c>SmtpEmailSender</c>.
/// </para>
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
    /// Khi FR-RPT-04 lên, thông báo trong ứng dụng dùng chung dữ liệu này; hợp đồng ở đây
    /// không đổi.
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

    /// <summary>
    /// FR-TRI-09 · Thông báo quyết định của một mốc đã được công bố.
    /// </summary>
    /// <remarks>
    /// Chỉ gửi SAU khi công bố (BR-23): trước đó sinh viên không được biết gì về kết luận, nên
    /// một thư "quyết định đang chờ duyệt" sẽ là một lần rò rỉ.
    /// </remarks>
    /// <param name="toEmail">Người nhận.</param>
    /// <param name="toFullName">Tên người nhận.</param>
    /// <param name="roundName">Tên mốc.</param>
    /// <param name="projectCode">Mã nhóm.</param>
    /// <param name="outcome">Kết luận của nhóm; <c>null</c> ở mốc không ra kết luận.</param>
    /// <param name="revisionDueAt">Hạn sửa; <c>null</c> khi kết luận không cần sửa gì.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    Task SendDecisionPublishedAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        string? outcome,
        DateTime? revisionDueAt,
        CancellationToken cancellationToken);

    /// <summary>
    /// FR-TRI-10 · Thông báo kết quả theo dõi hạn sửa cho nhóm và hội đồng.
    /// </summary>
    /// <remarks>
    /// Thư này là cách duy nhất nhóm biết kết luận hiệu lực của họ vừa bị hạ xuống <c>Redo</c>
    /// (BR-30) — job chạy tự động vào đúng hạn, không có ai bấm nút nào.
    /// </remarks>
    /// <param name="toEmail">Người nhận.</param>
    /// <param name="toFullName">Tên người nhận.</param>
    /// <param name="roundName">Tên mốc.</param>
    /// <param name="projectCode">Mã nhóm.</param>
    /// <param name="followUpResult"><c>Completed</c> hoặc <c>Failed</c>.</param>
    /// <param name="effectiveOutcome">Kết luận đang có hiệu lực sau khi theo dõi.</param>
    /// <param name="pendingItemCodes">Mục bắt buộc chưa xác minh; rỗng khi đã xong hết.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    Task SendRevisionFollowUpAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        string followUpResult,
        string? effectiveOutcome,
        IReadOnlyCollection<string> pendingItemCodes,
        CancellationToken cancellationToken);

    /// <summary>
    /// FR-TRI-14 · Thông báo hạng mục đã được chuyển sang mốc bảo vệ lần hai.
    /// </summary>
    /// <param name="toEmail">Người nhận.</param>
    /// <param name="toFullName">Tên người nhận.</param>
    /// <param name="targetRoundName">Tên mốc Council 2.</param>
    /// <param name="projectCode">Mã nhóm.</param>
    /// <param name="itemCodes">Mã các hạng mục phải làm lại.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    Task SendCarryOverTransferredAsync(
        string toEmail,
        string toFullName,
        string targetRoundName,
        string projectCode,
        IReadOnlyCollection<string> itemCodes,
        CancellationToken cancellationToken);

    /// <summary>
    /// BR-29 · Cảnh báo Program Manager khi một quyết định được công bố MUỘN hơn hạn của mốc.
    /// </summary>
    /// <remarks>
    /// Cảnh báo chứ không chặn: công bố muộn vẫn phải công bố được — chặn nó sẽ để nhóm vĩnh viễn
    /// không biết kết luận của mình. Thư này là cách PM biết để xử lý phần hành chính.
    /// </remarks>
    /// <param name="toEmail">Người nhận (Program Manager).</param>
    /// <param name="toFullName">Tên người nhận.</param>
    /// <param name="roundName">Tên mốc.</param>
    /// <param name="projectCode">Mã nhóm.</param>
    /// <param name="allowedHours">Hạn công bố của mốc, theo giờ.</param>
    /// <param name="actualHours">Số giờ thực tế từ lúc gửi duyệt tới lúc công bố.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    Task SendDecisionPublicationOverdueAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        int allowedHours,
        double actualHours,
        CancellationToken cancellationToken);
}
