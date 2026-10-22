using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Users.Commands;

/// <summary>
/// FR-USR-01 · Vô hiệu hoá (<paramref name="IsActive"/> = <c>false</c>) hoặc kích hoạt lại một tài
/// khoản — api doc §4.1.5.
/// </summary>
public sealed record SetUserActiveCommand(int UserId, bool IsActive) : IRequest<UserActivationResponse>;

/// <summary>Response của <see cref="SetUserActiveCommand"/> — api doc §4.1.5.</summary>
public sealed record UserActivationResponse
{
    public required int UserId { get; init; }

    /// <summary>Trạng thái SAU thao tác.</summary>
    public required bool IsActive { get; init; }

    /// <summary>Số phiên vừa bị thu hồi; <c>0</c> ở kích hoạt và khi gọi lại.</summary>
    public required int RevokedSessionCount { get; init; }

    /// <summary>Phân công còn hiệu lực — khác rỗng thì ADM báo PM thay người (FR-SCH-13). Hiện luôn rỗng.</summary>
    public required AssignmentsDto ActiveAssignments { get; init; }
}

/// <summary>
/// FR-USR-01 · Đổi trạng thái hoạt động của một tài khoản. IDEMPOTENT.
/// Vô hiệu hoá: chặn Admin cuối cùng · đặt <c>IsActive = false</c> · thu hồi mọi refresh token ·
/// trả các phân công còn hiệu lực. Kích hoạt lại: chỉ đặt <c>IsActive = true</c>.
/// </summary>
/// <remarks>
/// <para>
/// Không xoá cứng (FR-USR-01). Người có phân công VẪN vô hiệu hoá được — ADM có thể đang khẩn cấp
/// thu hồi một tài khoản bị lộ; response liệt kê phân công để PM thay người.
/// </para>
/// <para>
/// Vô hiệu hoá chạy trong MỘT transaction <c>Serializable</c> cùng lần kiểm "còn Admin khác" — cùng
/// lý do với <see cref="RevokeRoleCommandHandler"/>. Đổi trạng thái và thu hồi phiên nằm trong một lần
/// lưu: không có lúc nào tài khoản đã bị vô hiệu hoá mà phiên cũ vẫn refresh được.
/// </para>
/// <para>Lỗi: LAST_ACTIVE_ADMIN · NOT_FOUND · CONFLICT.</para>
/// </remarks>
public sealed class SetUserActiveCommandHandler(
    IApplicationDbContext db,
    IDateTimeProvider clock,
    IAssignmentGuard assignmentGuard)
    : IRequestHandler<SetUserActiveCommand, UserActivationResponse>
{
    public async Task<UserActivationResponse> Handle(SetUserActiveCommand request, CancellationToken cancellationToken)
    {
        var exists = await db.Users.AnyAsync(u => u.Id == request.UserId, cancellationToken);
        if (!exists) throw new NotFoundException("tài khoản", request.UserId);

        var revokedSessionCount = request.IsActive
            ? await ActivateAsync(request.UserId, cancellationToken)
            : await db.ExecuteInTransactionAsync(
                ct => DeactivateAsync(request.UserId, ct),
                IsolationLevel.Serializable,
                cancellationToken);

        return new UserActivationResponse
        {
            UserId = request.UserId,
            IsActive = request.IsActive,
            RevokedSessionCount = revokedSessionCount,

            // Khác rỗng thì ADM báo PM thay người (FR-SCH-13). Đọc SAU khi vô hiệu hoá có chủ ý:
            // phân công KHÔNG bị xoá theo tài khoản, nên danh sách này chính là việc còn phải làm.
            ActiveAssignments = await assignmentGuard.GetAssignmentsAsync(request.UserId, cancellationToken),
        };
    }

    private async Task<int> ActivateAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstAsync(u => u.Id == userId, cancellationToken);
        if (user.IsActive) return 0;

        user.IsActive = true;
        await db.SaveChangesAsync(cancellationToken);
        return 0;
    }

    /// <returns>Số refresh token vừa thu hồi.</returns>
    private async Task<int> DeactivateAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstAsync(u => u.Id == userId, cancellationToken);
        if (!user.IsActive) return 0;

        var isAdmin = await db.UserRoles
            .AnyAsync(ur => ur.UserId == userId && ur.RoleId == RoleNames.Ids.Admin, cancellationToken);

        if (isAdmin)
        {
            await UserRoleRules.EnsureAnotherActiveAdminAsync(db, userId, cancellationToken);
        }

        var now = clock.UtcNow;
        user.IsActive = false;

        var sessions = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            session.Revoke(now);
        }

        await db.SaveChangesAsync(cancellationToken);
        return sessions.Count;
    }
}
