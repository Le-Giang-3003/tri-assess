using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Infrastructure.Email;

/// <summary>
/// Cấu hình SMTP, bind từ section <c>Email</c>.
/// </summary>
/// <remarks>
/// <c>SmtpHost</c> trống thì hệ thống dùng <see cref="LoggingEmailSender"/> — xem
/// <c>DependencyInjection</c>. Nhờ vậy máy dev không cần SMTP mà luồng nghiệp vụ vẫn chạy đủ.
/// </remarks>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>Host SMTP. Để trống thì KHÔNG gửi thật, chỉ ghi ra log.</summary>
    public string? SmtpHost { get; set; }

    /// <summary>
    /// Cổng SMTP. 587 là submission có STARTTLS — mặc định đúng cho Gmail và hầu hết nhà cung cấp.
    /// 465 là SMTPS; <see cref="UseTls"/> nhận ra cả hai nên không phải khai thêm gì.
    /// </summary>
    public int SmtpPort { get; set; } = 587;

    /// <summary>
    /// Bật TLS. <c>true</c> thì dùng <see cref="SecureSocketOptions.Auto"/> — MailKit tự chọn
    /// SMTPS ở cổng 465 và STARTTLS ở 587, nên một cờ là đủ cho cả hai cổng của Gmail.
    /// </summary>
    /// <remarks>
    /// Chỉ đặt <c>false</c> với SMTP server GIẢ ở máy mình (Mailpit) hoặc relay nội bộ không có
    /// TLS. Đặt <c>false</c> khi gửi ra Internet là gửi mật khẩu SMTP dưới dạng chữ thường.
    /// </remarks>
    public bool UseTls { get; set; } = true;

    /// <summary>Tài khoản SMTP. Để trống thì gửi không xác thực (relay nội bộ, SMTP giả).</summary>
    public string? UserName { get; set; }

    /// <summary>
    /// Mật khẩu SMTP — với Gmail là <b>mật khẩu ứng dụng</b> 16 ký tự, không phải mật khẩu
    /// đăng nhập. Cách lấy: xem section <c>Email</c> của <c>appsettings.Example.json</c>.
    /// </summary>
    /// <remarks>
    /// <b>Là secret</b> — chỉ đặt ở <c>appsettings.Development.json</c> hoặc biến môi trường,
    /// không bao giờ ở <c>appsettings.json</c> (NFR-08).
    /// </remarks>
    public string? Password { get; set; }

    /// <summary>
    /// Địa chỉ người gửi. Bắt buộc khi đã khai <see cref="SmtpHost"/>.
    /// </summary>
    /// <remarks>
    /// Gmail chỉ cho gửi từ chính địa chỉ của tài khoản đã xác thực (hoặc một alias đã khai
    /// "Send mail as"); khác đi thì nó đổi người gửi về địa chỉ thật, không báo lỗi.
    /// </remarks>
    public string? FromAddress { get; set; }

    /// <summary>Tên hiện ở ô người gửi.</summary>
    public string FromDisplayName { get; set; } = "TriAssess";

    /// <summary>Timeout mỗi lần gửi, giây — NFR-10.</summary>
    public int TimeoutSeconds { get; set; } = 10;
}

/// <summary>
/// Gửi email thật qua SMTP bằng MailKit — hiện thực của <see cref="IEmailSender"/> dùng khi đã
/// khai <c>Email:SmtpHost</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Lỗi gửi thư KHÔNG ném ra ngoài</b>, chỉ ghi log mức Error. Hai lý do, cả hai đều là yêu cầu:
/// </para>
/// <list type="bullet">
/// <item>
/// FR-AUTH-05 luôn trả <c>202</c> để không cho kẻ dò biết email nào tồn tại. Nếu lỗi gửi thư
/// làm request thành <c>500</c>, thì chỉ email CÓ THẬT mới gây <c>500</c> — đúng cái oracle mà
/// việc luôn trả <c>202</c> đang che.
/// </item>
/// <item>
/// FR-SCH-10 và FR-REG-05 gửi thư SAU khi dữ liệu đã commit. Ném lỗi lúc đó không rollback được
/// gì, chỉ làm người dùng tưởng việc đã thất bại và bấm lại.
/// </item>
/// </list>
/// <para>
/// Vì vậy <see cref="SendAsync"/> bắt MỌI exception trừ huỷ request — bắt hẹp theo từng loại lỗi
/// của MailKit chỉ để lại khe cho một loại chưa nghĩ tới làm sập một request lẽ ra phải thành công.
/// </para>
/// <para>
/// Hệ quả phải biết: một đợt SMTP chết là một đợt thư mất, không có hàng đợi gửi lại. Khi
/// FR-RPT-04 lên (thông báo trong ứng dụng) thì người dùng còn một đường thứ hai để biết.
/// </para>
/// </remarks>
public sealed class SmtpEmailSender(
    IOptions<EmailOptions> options,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly EmailOptions _options = options.Value;

    public Task SendPasswordResetAsync(
        string toEmail,
        string toFullName,
        string resetLink,
        TimeSpan validFor,
        CancellationToken cancellationToken)
        => SendAsync(
            toEmail,
            toFullName,
            "TriAssess · Đặt lại mật khẩu",
            $"""
             Xin chào {toFullName},

             Có một yêu cầu đặt lại mật khẩu cho tài khoản {toEmail}. Mở link dưới đây để đặt mật khẩu mới:

             {resetLink}

             Link hiệu lực {(int)validFor.TotalMinutes} phút và chỉ dùng được MỘT lần.

             Nếu bạn không yêu cầu việc này thì bỏ qua thư này — mật khẩu hiện tại không đổi.
             """,
            cancellationToken);

    public Task SendRegistrationBaselineSetAsync(
        string toEmail,
        string toFullName,
        string projectCode,
        string versionLabel,
        CancellationToken cancellationToken)
        => SendAsync(
            toEmail,
            toFullName,
            $"TriAssess · Phiếu đăng ký {projectCode} đã chốt baseline",
            $"""
             Xin chào {toFullName},

             Phiếu đăng ký của nhóm {projectCode} đã được chốt baseline ở bản {versionLabel}.

             Từ lúc này nhóm KHÔNG tạo được phiên bản phiếu mới nữa; mọi thay đổi phạm vi phải đi
             qua quy trình điều chỉnh và cần lý do.
             """,
            cancellationToken);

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
        => SendAsync(
            toEmail,
            toFullName,
            changeNote is null
                ? $"TriAssess · Lịch {roundName} của nhóm {projectCode}"
                : $"TriAssess · ĐỔI lịch {roundName} của nhóm {projectCode}",
            $"""
             Xin chào {toFullName},

             Lượt {roundName} của nhóm {projectCode}:

             - Thời gian: {startAtUtc:yyyy-MM-dd HH:mm} UTC
             - Phòng: {roomCode ?? "chưa có"}
             - Vai của bạn: {role}
             {(changeNote is null ? string.Empty : $"\n Lý do đổi lịch: {changeNote}\n")}
             """,
            cancellationToken);

    public Task SendCouncilMemberReplacedAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string councilCode,
        string councilRole,
        string reason,
        CancellationToken cancellationToken)
        => SendAsync(
            toEmail,
            toFullName,
            $"TriAssess · Thay thành viên hội đồng {councilCode}",
            $"""
             Xin chào {toFullName},

             Hội đồng {councilCode} của {roundName} đã có thay đổi ở vai {councilRole}.

             Lý do: {reason}
             """,
            cancellationToken);

    /// <inheritdoc />
    public Task SendDecisionPublishedAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        string? outcome,
        DateTime? revisionDueAt,
        CancellationToken cancellationToken)
        => SendAsync(
            toEmail,
            toFullName,
            $"TriAssess · Kết quả {roundName} của nhóm {projectCode}",
            $"""
             Xin chào {toFullName},

             Hội đồng đã công bố quyết định của {roundName} cho nhóm {projectCode}.

             Kết luận: {outcome ?? "mốc này không ra kết luận đạt / không đạt"}
             {(revisionDueAt is { } due
                 ? $"Hạn hoàn thành các mục bắt buộc: {due:yyyy-MM-dd HH:mm} UTC"
                 : "Không có hạn chỉnh sửa nào.")}

             Xem chi tiết biên bản và các mục cần xử lý trên TriAssess.
             """,
            cancellationToken);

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
        => SendAsync(
            toEmail,
            toFullName,
            $"TriAssess · Theo dõi hạn sửa {roundName} của nhóm {projectCode}",
            $"""
             Xin chào {toFullName},

             Hệ thống đã chạy theo dõi hạn sửa của {roundName} cho nhóm {projectCode}.

             Kết quả theo dõi: {followUpResult}
             Kết luận đang có hiệu lực: {effectiveOutcome ?? "không có"}
             {(pendingItemCodes.Count > 0
                 ? $"Mục bắt buộc chưa được xác minh: {string.Join(", ", pendingItemCodes)}"
                 : "Mọi mục bắt buộc đã được xác minh.")}
             """,
            cancellationToken);

    /// <inheritdoc />
    public Task SendCarryOverTransferredAsync(
        string toEmail,
        string toFullName,
        string targetRoundName,
        string projectCode,
        IReadOnlyCollection<string> itemCodes,
        CancellationToken cancellationToken)
        => SendAsync(
            toEmail,
            toFullName,
            $"TriAssess · Hạng mục chuyển sang {targetRoundName}",
            $"""
             Xin chào {toFullName},

             Các hạng mục sau của nhóm {projectCode} đã được chuyển sang {targetRoundName}:

             {string.Join(", ", itemCodes)}

             Hội đồng của mốc đó chỉ đánh giá lại đúng các hạng mục này, theo tiêu chí của mốc
             nguồn. Nhóm đăng ký slot và được xếp lịch như các nhóm khác.
             """,
            cancellationToken);

    /// <inheritdoc />
    public Task SendDecisionPublicationOverdueAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        int allowedHours,
        double actualHours,
        CancellationToken cancellationToken)
        => SendAsync(
            toEmail,
            toFullName,
            $"TriAssess · Công bố muộn: {roundName} của nhóm {projectCode}",
            $"""
             Xin chào {toFullName},

             Quyết định của {roundName} cho nhóm {projectCode} được công bố sau
             {actualHours:0.#} giờ, vượt hạn {allowedHours} giờ của mốc (BR-29).

             Quyết định vẫn có hiệu lực; thư này để bạn xử lý phần hành chính.
             """,
            cancellationToken);

    /// <summary>
    /// Gửi một thư: kết nối, xác thực nếu có tài khoản, gửi, ngắt kết nối.
    /// </summary>
    /// <remarks>
    /// Mỗi lần gửi mở một kết nối riêng. Giữ một <see cref="SmtpClient"/> dùng lại thì nhanh hơn,
    /// nhưng nó không an toàn khi gọi song song và server đóng kết nối rỗi sau vài phút — bốn loại
    /// thư của hệ thống đều là thư lẻ, không gửi loạt, nên đổi đó không đáng.
    /// </remarks>
    private async Task SendAsync(
        string toEmail,
        string toFullName,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        try
        {
            var message = new MimeMessage
            {
                Subject = subject,
                Body = new TextPart("plain") { Text = body },
            };

            // `!`: lớp này chỉ được đăng ký khi Email:SmtpHost có giá trị, và option validator
            // bắt buộc FromAddress đi kèm — app không khởi động nếu thiếu (xem DependencyInjection).
            message.From.Add(new MailboxAddress(_options.FromDisplayName, _options.FromAddress!));
            message.To.Add(new MailboxAddress(toFullName, toEmail));

            using var client = new SmtpClient { Timeout = _options.TimeoutSeconds * 1000 };

            // Auto: SMTPS ở cổng 465, STARTTLS ở 587 — không phải khai cổng nào dùng cách nào.
            await client.ConnectAsync(
                _options.SmtpHost!,
                _options.SmtpPort,
                _options.UseTls ? SecureSocketOptions.Auto : SecureSocketOptions.None,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(_options.UserName))
            {
                await client.AuthenticateAsync(
                    _options.UserName, _options.Password ?? string.Empty, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(quit: true, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Xem <remarks> của lớp: KHÔNG ném ra ngoài. Không ghi `body` vào log — thư đặt lại
            // mật khẩu chứa link đặt lại, và log không phải nơi an toàn để giữ thứ đó.
            logger.LogError(
                ex,
                "Không gửi được email {Subject} tới {ToEmail}",
                subject, toEmail);
        }
    }
}
