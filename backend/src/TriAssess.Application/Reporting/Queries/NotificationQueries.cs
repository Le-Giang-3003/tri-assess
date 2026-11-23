using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Models;
using TriAssess.Application.Reporting.Common;

namespace TriAssess.Application.Reporting.Queries;

/// <summary>
/// FR-RPT-04 · Thông báo trong ứng dụng CỦA CHÍNH người đang đăng nhập, mới nhất trước.
/// </summary>
/// <param name="UnreadOnly"><c>true</c> = chỉ thông báo chưa đọc.</param>
public sealed record ListMyNotificationsQuery(bool UnreadOnly, int Page, int PageSize)
    : IRequest<PagedResult<NotificationDto>>;

internal sealed class ListMyNotificationsQueryValidator : AbstractValidator<ListMyNotificationsQuery>
{
    public ListMyNotificationsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("`page` phải lớn hơn 0.");
        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, Paging.MaxPageSize)
            .WithMessage($"`pageSize` phải trong khoảng 1–{Paging.MaxPageSize}.");
    }
}

/// <summary>
/// FR-RPT-04 · Đọc thông báo của chính mình.
/// </summary>
/// <remarks>
/// <para>
/// <b>Không có lớp 2 của NFR-05, và đó là đúng.</b> Phân quyền ở đây là <c>+self</c>: điều kiện lọc
/// <c>UserId == currentUser</c> CHÍNH LÀ phép kiểm, nên không có đường nào đọc được thông báo của
/// người khác — kể cả khi biết id. Một assignment guard ở đây sẽ không kiểm thêm được gì.
/// </para>
/// <para>
/// Mọi role đọc được: thông báo của <c>FR-RPT-04</c> đi tới cả sinh viên, GVHD, thành viên hội đồng
/// và PM, nên <c>[Authorize]</c> trần ở controller là đúng mức.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED.</para>
/// </remarks>
public sealed class ListMyNotificationsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<ListMyNotificationsQuery, PagedResult<NotificationDto>>
{
    public async Task<PagedResult<NotificationDto>> Handle(
        ListMyNotificationsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var query = db.Notifications.Where(n => n.UserId == userId);

        if (request.UnreadOnly) query = query.Where(n => !n.IsRead);

        return await query
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                Type = n.Type,
                Title = n.Title,
                Body = n.Body,
                LinkUrl = n.LinkUrl,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt,
                ReadAt = n.ReadAt,
            })
            .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);
    }
}

/// <summary>
/// FR-RPT-04 · Số thông báo chưa đọc của chính mình — cho chỉ số trên chuông ở mọi màn hình.
/// </summary>
/// <remarks>
/// Tách khỏi <see cref="ListMyNotificationsQuery"/> vì frontend gọi nó ở MỌI màn hình, trong khi
/// danh sách chỉ mở khi người dùng bấm chuông. Gộp hai thứ vào một endpoint buộc mọi màn hình phải
/// tải cả một trang thông báo chỉ để lấy một con số.
/// </remarks>
public sealed record GetMyUnreadNotificationCountQuery : IRequest<UnreadNotificationCountDto>;

/// <inheritdoc cref="GetMyUnreadNotificationCountQuery"/>
public sealed class GetMyUnreadNotificationCountQueryHandler(
    IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetMyUnreadNotificationCountQuery, UnreadNotificationCountDto>
{
    public async Task<UnreadNotificationCountDto> Handle(
        GetMyUnreadNotificationCountQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var unread = await db.Notifications
            .CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);

        return new UnreadNotificationCountDto { Unread = unread };
    }
}
