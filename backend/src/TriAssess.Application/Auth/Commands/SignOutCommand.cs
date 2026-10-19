using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Application.Auth.Commands;

/// <summary>FR-AUTH-06 · Đăng xuất: thu hồi refresh token.</summary>
/// <param name="RefreshToken">
/// Token cụ thể cần thu hồi. Để <c>null</c> thì thu hồi token của PHIÊN ĐANG GỌI,
/// nhận biết qua claim <c>sid</c> của access token.
/// </param>
/// <param name="AllSessions">
/// <c>true</c> thu hồi MỌI refresh token của người dùng — phục vụ nút
/// "đăng xuất khỏi mọi thiết bị".
/// </param>
public sealed record SignOutCommand(string? RefreshToken, bool AllSessions) : IRequest;

/// <summary>
/// FR-AUTH-06 · Thu hồi refresh token của phiên hiện tại, hoặc của mọi phiên.
/// </summary>
/// <remarks>
/// <para>
/// IDEMPOTENT có chủ ý: gọi lại khi token đã bị thu hồi vẫn trả về thành công. Đăng xuất là
/// thao tác người dùng bấm khi mạng không ổn định, nên nó không được báo lỗi vì đã thành công
/// từ lần trước.
/// </para>
/// <para>
/// Access token KHÔNG bị vô hiệu hoá ngay — nó là JWT tự chứa và hết hạn sau tối đa 15 phút.
/// Frontend phải tự xoá token khỏi bộ nhớ; đây chính là lý do thời hạn access token để 15 phút
/// chứ không dài hơn.
/// </para>
/// <para>Không có mã lỗi riêng. Chỉ UNAUTHENTICATED khi access token không hợp lệ.</para>
/// </remarks>
public sealed class SignOutCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    ISecureTokenService secureTokenService,
    IDateTimeProvider clock)
    : IRequestHandler<SignOutCommand>
{
    public async Task Handle(SignOutCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var now = clock.UtcNow;

        var query = db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null);

        if (request.AllSessions)
        {
            // Thu hồi hết, không lọc thêm.
        }
        else if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var tokenHash = secureTokenService.HashToken(request.RefreshToken);
            query = query.Where(t => t.TokenHash == tokenHash);
        }
        else if (currentUser.SessionTokenId is { } sessionTokenId)
        {
            query = query.Where(t => t.Id == sessionTokenId);
        }
        else
        {
            // Access token không mang claim `sid` và request không gửi token: không biết thu hồi
            // cái nào. Không ném lỗi — frontend vẫn xoá token phía nó và access token sẽ tự hết hạn.
            return;
        }

        var tokens = await query.ToListAsync(cancellationToken);
        if (tokens.Count == 0) return;

        foreach (var token in tokens)
        {
            token.Revoke(now);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
