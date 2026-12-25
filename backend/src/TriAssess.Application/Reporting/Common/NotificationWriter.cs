using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Reporting.Common;

/// <summary>
/// FR-RPT-04 · Đường GHI DUY NHẤT của thông báo trong ứng dụng.
/// </summary>
/// <remarks>
/// <para>
/// <b>Đừng tự <c>db.Notifications.Add(...)</c> ở handler.</b> Mọi thông báo đi qua đây vì ba tính
/// chất phải đúng ở MỌI sự kiện, và viết lại ở từng chỗ là bảo đảm sẽ lệch:
/// </para>
/// <list type="number">
/// <item>Một lỗi khi ghi thông báo KHÔNG được làm hỏng việc nghiệp vụ đã commit xong.</item>
/// <item><c>Type</c> phải thuộc danh mục đóng, nếu không CHECK constraint từ chối cả lần lưu.</item>
/// <item>Không gửi cho tài khoản đã vô hiệu hoá — họ không đăng nhập được để đọc.</item>
/// </list>
/// <para>
/// <b>Vì sao không ném.</b> Người gọi là <c>ScheduleNotifier</c> và <c>DecisionNotifier</c>, chạy SAU
/// <c>SaveChangesAsync</c> của command. Ném từ đây sẽ biến một lần công bố quyết định ĐÃ THÀNH CÔNG
/// thành một response 500, và người dùng sẽ thử lại một việc không thể làm lại. Lỗi được ghi log mức
/// <c>Error</c> — cùng cách <c>SmtpEmailSender</c> xử lý lỗi SMTP.
/// </para>
/// </remarks>
public sealed class NotificationWriter(
    IApplicationDbContext db,
    IDateTimeProvider clock,
    ILogger<NotificationWriter> logger)
{
    private const int TitleMaxLength = 200;

    /// <summary>
    /// Ghi một thông báo cho mỗi người nhận và lưu NGAY. Trả về số dòng đã ghi.
    /// </summary>
    /// <param name="userIds">
    /// Id người nhận. Trùng lặp được bỏ, nên người gọi gộp nhiều nguồn người nhận không cần tự lọc.
    /// </param>
    /// <param name="linkUrl">Đường dẫn tương đối của frontend, hoặc <c>null</c>.</param>
    public async Task<int> WriteAsync(
        IEnumerable<int> userIds,
        string type,
        string title,
        string? body,
        string? linkUrl,
        CancellationToken cancellationToken)
    {
        if (!NotificationTypes.IsValid(type))
        {
            // Lỗi của người lập trình, không phải của dữ liệu: chặn ở đây để CHECK constraint không
            // từ chối cả lần lưu và kéo theo những thông báo hợp lệ cùng lô.
            logger.LogError("Loại thông báo không hợp lệ: {Type}. Không ghi thông báo nào.", type);
            return 0;
        }

        var recipients = userIds.Distinct().ToList();
        if (recipients.Count == 0) return 0;

        try
        {
            var active = await db.Users
                .Where(u => recipients.Contains(u.Id) && u.IsActive)
                .Select(u => u.Id)
                .ToListAsync(cancellationToken);

            if (active.Count == 0) return 0;

            var now = clock.UtcNow;

            foreach (var userId in active)
            {
                db.Notifications.Add(new Notification
                {
                    UserId = userId,
                    Type = type,
                    Title = Truncate(title, TitleMaxLength),
                    Body = body is null ? null : Truncate(body, 1000),
                    LinkUrl = linkUrl is null ? null : Truncate(linkUrl, 500),
                    IsRead = false,
                    CreatedAt = now,
                });
            }

            await db.SaveChangesAsync(cancellationToken);

            return active.Count;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(
                ex, "Ghi thông báo {Type} cho {Count} người nhận lỗi.", type, recipients.Count);

            // Dọn ChangeTracker: người gọi còn lưu tiếp (ví dụ đếm thư đã gửi), và những dòng
            // thông báo ở trạng thái Added của lần hỏng sẽ đi theo lần lưu đó — bẫy #6 của §4.2.
            db.ChangeTracker.Clear();

            return 0;
        }
    }

    /// <summary>
    /// Như <see cref="WriteAsync"/> nhưng bỏ qua người ĐÃ nhận thông báo cùng <paramref name="type"/>
    /// và <paramref name="title"/> — dùng cho job quét lặp lại. Trả về những người vừa được ghi.
    /// </summary>
    /// <remarks>
    /// Chính bảng <c>Notifications</c> là dấu "đã gửi", nên job tự bù sau khởi động lại mà không cần
    /// cột hay bảng nào thêm (NFR-09). Vì vậy tiêu đề phải mang đủ thứ phân biệt hai lần nhắc khác
    /// nhau: tên mốc, và hạn khi hạn có thể đổi.
    /// </remarks>
    public async Task<IReadOnlyList<int>> WriteOnceAsync(
        IEnumerable<int> userIds,
        string type,
        string title,
        string? body,
        string? linkUrl,
        CancellationToken cancellationToken)
    {
        var remaining = await NotYetNotifiedAsync(userIds, type, title, cancellationToken);

        var written = await WriteAsync(remaining, type, title, body, linkUrl, cancellationToken);

        return written == 0 ? [] : remaining;
    }

    /// <summary>Mọi người trong danh sách đều đã có thông báo này — để job khỏi tính lại nội dung.</summary>
    public async Task<bool> AllNotifiedAsync(
        IEnumerable<int> userIds,
        string type,
        string title,
        CancellationToken cancellationToken) =>
        (await NotYetNotifiedAsync(userIds, type, title, cancellationToken)).Count == 0;

    private async Task<List<int>> NotYetNotifiedAsync(
        IEnumerable<int> userIds,
        string type,
        string title,
        CancellationToken cancellationToken)
    {
        var recipients = userIds.Distinct().ToList();
        var storedTitle = Truncate(title, TitleMaxLength);

        var notified = await db.Notifications
            .AsNoTracking()
            .Where(n => n.Type == type && n.Title == storedTitle && recipients.Contains(n.UserId))
            .Select(n => n.UserId)
            .ToListAsync(cancellationToken);

        return recipients.Except(notified).ToList();
    }

    /// <summary>
    /// Cắt cho vừa cột. Thà một tiêu đề bị cắt còn hơn cả lô thông báo bị từ chối vì một chuỗi dài.
    /// </summary>
    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..(maxLength - 1)] + "…";
}
