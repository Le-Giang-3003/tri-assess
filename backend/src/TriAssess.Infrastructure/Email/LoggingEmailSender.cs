using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Infrastructure.Email;

/// <summary>
/// Ghi email ra log thay vì gửi thật.
/// </summary>
/// <remarks>
/// <para>
/// Dùng tạm cho giai đoạn này: FR-AUTH-05 ở độ ưu tiên <c>Should</c> và cấu hình SMTP của
/// chương trình chưa có. Luồng nghiệp vụ vẫn đúng và test được — token vẫn được sinh, lưu hash
/// và hết hạn sau 30 phút; chỉ việc chuyển phát là chưa thật.
/// </para>
/// <para>
/// Khi có SMTP thì thêm một implementation mới của <see cref="IEmailSender"/> và đổi đăng ký
/// trong DI. KHÔNG dùng lớp này ở Production: nó ghi LINK ĐẶT LẠI MẬT KHẨU vào log, và log
/// không phải nơi an toàn để giữ thứ đó.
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
}
