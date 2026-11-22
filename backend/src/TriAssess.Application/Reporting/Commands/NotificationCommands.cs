using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Reporting.Common;

namespace TriAssess.Application.Reporting.Commands;

/// <summary>
/// FR-RPT-04 · Đánh dấu một thông báo của chính mình là đã đọc.
/// </summary>
public sealed record MarkNotificationReadCommand(int NotificationId) : IRequest<NotificationDto>;

/// <summary>
/// FR-RPT-04 · Tìm thông báo TRONG phạm vi của người gọi rồi đặt <c>IsRead</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Trả 404 chứ không 403 khi thông báo thuộc người khác</b> (CLAUDE.md §3.5): id là số tuần tự,
/// nên một 403 ở đây cho người gọi biết thông báo đó TỒN TẠI. Điều kiện <c>UserId</c> nằm ngay trong
/// mệnh đề tìm kiếm, nên hai trường hợp "không có" và "của người khác" ra cùng một đường.
/// </para>
/// <para>
/// <b>Idempotent.</b> Đánh dấu một thông báo đã đọc lần hai không đổi <c>ReadAt</c> và vẫn trả 200:
/// frontend gửi lệnh này khi người dùng bấm vào thông báo, và một lần bấm đôi không phải lỗi.
/// </para>
/// <para>Lỗi: NOT_FOUND.</para>
/// </remarks>
public sealed class MarkNotificationReadCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<MarkNotificationReadCommand, NotificationDto>
{
    public async Task<NotificationDto> Handle(
        MarkNotificationReadCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var notification = await db.Notifications
            .FirstOrDefaultAsync(
                n => n.Id == request.NotificationId && n.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("thông báo", request.NotificationId);

        notification.MarkRead(clock.UtcNow);

        await db.SaveChangesAsync(cancellationToken);

        return new NotificationDto
        {
            Id = notification.Id,
            Type = notification.Type,
            Title = notification.Title,
            Body = notification.Body,
            LinkUrl = notification.LinkUrl,
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt,
            ReadAt = notification.ReadAt,
        };
    }
}

/// <summary>
/// FR-RPT-04 · Đánh dấu TẤT CẢ thông báo chưa đọc của chính mình là đã đọc.
/// </summary>
public sealed record MarkAllNotificationsReadCommand : IRequest<MarkAllNotificationsReadResult>;

/// <summary>Số thông báo vừa được đánh dấu đã đọc.</summary>
public sealed record MarkAllNotificationsReadResult(int MarkedRead);

/// <summary>
/// FR-RPT-04 · "Đánh dấu tất cả đã đọc" — một lệnh, không phải N lần gọi lệnh đơn.
/// </summary>
/// <remarks>
/// <para>
/// Có lệnh riêng vì người dùng bỏ qua cả chuông là chuyện thường, và để frontend làm việc đó bằng
/// vòng lặp gọi <see cref="MarkNotificationReadCommand"/> thì một người có 200 thông báo chưa đọc sẽ
/// bắn 200 request.
/// </para>
/// <para>
/// <b>Dùng vòng lặp trên entity đã nạp, KHÔNG dùng <c>ExecuteUpdate</c></b>: <c>NFR-13</c> yêu cầu mọi
/// thay đổi dữ liệu đi qua <c>AuditLogInterceptor</c>, và <c>ExecuteUpdate</c> đi thẳng xuống SQL nên
/// interceptor không thấy. Số dòng mỗi lần là số thông báo chưa đọc của MỘT người, nên chi phí nạp
/// chúng lên là chấp nhận được.
/// </para>
/// </remarks>
public sealed class MarkAllNotificationsReadCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<MarkAllNotificationsReadCommand, MarkAllNotificationsReadResult>
{
    public async Task<MarkAllNotificationsReadResult> Handle(
        MarkAllNotificationsReadCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var unread = await db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        if (unread.Count == 0) return new MarkAllNotificationsReadResult(0);

        var now = clock.UtcNow;

        foreach (var notification in unread) notification.MarkRead(now);

        await db.SaveChangesAsync(cancellationToken);

        return new MarkAllNotificationsReadResult(unread.Count);
    }
}
