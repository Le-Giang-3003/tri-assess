using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Infrastructure.Email;

/// <summary>
/// Ghi email ra log thay vì gửi thật.
/// </summary>
/// <remarks>
/// <para>
/// Dùng khi <c>Email:SmtpHost</c> để trống — mặc định ở máy dev. Luồng nghiệp vụ vẫn đúng và
/// test được: token vẫn được sinh, lưu hash và hết hạn sau 30 phút; chỉ việc chuyển phát là
/// chưa thật.
/// </para>
/// <para>
/// KHÔNG dùng lớp này ở Production: nó ghi LINK ĐẶT LẠI MẬT KHẨU vào log, và log không phải nơi
/// an toàn để giữ thứ đó. Khai <c>Email:SmtpHost</c> thì DI tự chuyển sang
/// <see cref="SmtpEmailSender"/>.
/// </para>
/// </remarks>
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendPasswordResetAsync(
        string toEmail,
        string toFullName,
        string resetLink,
        TimeSpan validFor,
        CancellationToken cancellationToken)
    {
        logger.LogWarning(
            "[EMAIL CHƯA GỬI THẬT] Đặt lại mật khẩu cho {ToFullName} <{ToEmail}>. "
            + "Hiệu lực {ValidForMinutes} phút. Link: {ResetLink}",
            toFullName, toEmail, (int)validFor.TotalMinutes, resetLink);

        return Task.CompletedTask;
    }

    public Task SendRegistrationBaselineSetAsync(
        string toEmail,
        string toFullName,
        string projectCode,
        string versionLabel,
        CancellationToken cancellationToken)
    {
        // LogInformation, không LogWarning: khác với link đặt lại mật khẩu, thư này không chứa gì
        // bí mật — nó chỉ nói rằng phạm vi của nhóm đã đóng.
        logger.LogInformation(
            "[EMAIL CHƯA GỬI THẬT] Phiếu đăng ký của nhóm {ProjectCode} đã được chốt baseline ở "
            + "bản {VersionLabel}. Người nhận: {ToFullName} <{ToEmail}>",
            projectCode, versionLabel, toFullName, toEmail);

        return Task.CompletedTask;
    }

    public Task SendReviewScheduleAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        string role,
        DateTime startAtUtc,
        string? roomCode,
        string? changeNote,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[EMAIL CHƯA GỬI THẬT] Lịch {RoundName}: nhóm {ProjectCode}, vai {Role}, "
            + "{StartAt:yyyy-MM-dd HH:mm} UTC, phòng {RoomCode}. {ChangeNote} "
            + "Người nhận: {ToFullName} <{ToEmail}>",
            roundName, projectCode, role, startAtUtc, roomCode ?? "(chưa có)",
            changeNote ?? string.Empty, toFullName, toEmail);

        return Task.CompletedTask;
    }

    public Task SendCouncilMemberReplacedAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string councilCode,
        string councilRole,
        string reason,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[EMAIL CHƯA GỬI THẬT] Thay thành viên hội đồng {CouncilCode} ({CouncilRole}) của "
            + "{RoundName}. Lý do: {Reason}. Người nhận: {ToFullName} <{ToEmail}>",
            councilCode, councilRole, roundName, reason, toFullName, toEmail);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SendDecisionPublishedAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        string? outcome,
        DateTime? revisionDueAt,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[EMAIL CHƯA GỬI THẬT] Công bố quyết định {RoundName} của nhóm {ProjectCode}: "
            + "{Outcome}. Hạn sửa: {RevisionDueAt}. Người nhận: {ToFullName} <{ToEmail}>",
            roundName,
            projectCode,
            outcome ?? "(không có kết luận)",
            revisionDueAt,
            toFullName,
            toEmail);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SendRevisionFollowUpAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        string followUpResult,
        string? effectiveOutcome,
        IReadOnlyCollection<string> pendingItemCodes,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[EMAIL CHƯA GỬI THẬT] Theo dõi hạn sửa {RoundName} của nhóm {ProjectCode}: "
            + "{FollowUpResult}, kết luận hiệu lực {EffectiveOutcome}. Mục chưa xong: "
            + "{PendingItemCodes}. Người nhận: {ToFullName} <{ToEmail}>",
            roundName,
            projectCode,
            followUpResult,
            effectiveOutcome ?? "(không có)",
            string.Join(", ", pendingItemCodes),
            toFullName,
            toEmail);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SendCarryOverTransferredAsync(
        string toEmail,
        string toFullName,
        string targetRoundName,
        string projectCode,
        IReadOnlyCollection<string> itemCodes,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[EMAIL CHƯA GỬI THẬT] Chuyển hạng mục {ItemCodes} của nhóm {ProjectCode} sang "
            + "{TargetRoundName}. Người nhận: {ToFullName} <{ToEmail}>",
            string.Join(", ", itemCodes),
            projectCode,
            targetRoundName,
            toFullName,
            toEmail);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SendDecisionPublicationOverdueAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        int allowedHours,
        double actualHours,
        CancellationToken cancellationToken)
    {
        logger.LogWarning(
            "[EMAIL CHƯA GỬI THẬT] Quyết định {RoundName} của nhóm {ProjectCode} công bố muộn: "
            + "{ActualHours:0.#} giờ so với hạn {AllowedHours} giờ (BR-29). Người nhận: "
            + "{ToFullName} <{ToEmail}>",
            roundName,
            projectCode,
            actualHours,
            allowedHours,
            toFullName,
            toEmail);

        return Task.CompletedTask;
    }
}
