using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Application.Users.Common;

/// <summary>Cắt đường vào cũ của một tài khoản khi Admin đổi email hoặc cấp lại mật khẩu. Người gọi tự lưu.</summary>
public static class SignInRevoker
{
    /// <summary>Huỷ link đặt lại mật khẩu đã gửi mà chưa dùng.</summary>
    public static async Task CancelPasswordResetLinksAsync(
        IApplicationDbContext db, int userId, DateTime now, CancellationToken cancellationToken)
    {
        var links = await db.PasswordResetTokens
            .Where(t => t.UserId == userId && t.UsedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var link in links) link.MarkUsed(now);
    }

    /// <returns>Số phiên vừa bị thu hồi.</returns>
    public static async Task<int> RevokeSessionsAsync(
        IApplicationDbContext db, int userId, DateTime now, CancellationToken cancellationToken)
    {
        var sessions = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions) session.Revoke(now);
        return sessions.Count;
    }
}
