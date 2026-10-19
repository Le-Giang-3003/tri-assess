using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;

namespace TriAssess.Application.Auth.Commands;

/// <summary>FR-AUTH-02 · Xoay vòng refresh token và phát access token mới.</summary>
/// <param name="RefreshToken">Refresh token còn hiệu lực và CHƯA bị xoay vòng.</param>
public sealed record RefreshSessionCommand(string RefreshToken) : IRequest<AuthSessionDto>;

public sealed class RefreshSessionCommandValidator : AbstractValidator<RefreshSessionCommand>
{
    public RefreshSessionCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().WithMessage("refreshToken là bắt buộc.");
    }
}

/// <summary>
/// FR-AUTH-02 · Đổi refresh token cũ lấy phiên mới.
/// Các bước: tra token theo SHA-256 · phát hiện token đã bị xoay vòng mà vẫn được dùng lại
/// (thu hồi CẢ CHUỖI) · kiểm token còn dùng được · kiểm tài khoản còn hoạt động · phát phiên mới
/// và thu hồi token cũ.
/// </summary>
/// <remarks>
/// <para>
/// Phát hiện dùng lại token là yêu cầu bắt buộc của FR-AUTH-02. Một token đã có
/// <c>ReplacedByTokenId</c> mà vẫn được gửi lên nghĩa là có HAI bên đang giữ cùng một token —
/// dấu hiệu token bị đánh cắp. Khi đó thu hồi toàn bộ chuỗi của tài khoản, không chỉ token đó.
/// </para>
/// <para>
/// Hệ quả cho frontend: KHÔNG gọi endpoint này song song nhiều lần. Lần thứ hai sẽ nhận
/// <c>REFRESH_TOKEN_REUSED</c> và người dùng bị đẩy ra ngoài. Dùng một hàng đợi cho refresh.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · REFRESH_TOKEN_INVALID · REFRESH_TOKEN_REUSED · ACCOUNT_INACTIVE.</para>
/// </remarks>
public sealed class RefreshSessionCommandHandler(
    IApplicationDbContext db,
    ISecureTokenService secureTokenService,
    SessionIssuer sessionIssuer,
    IDateTimeProvider clock,
    ILogger<RefreshSessionCommandHandler> logger)
    : IRequestHandler<RefreshSessionCommand, AuthSessionDto>
{
    public async Task<AuthSessionDto> Handle(
        RefreshSessionCommand request,
        CancellationToken cancellationToken)
    {
        var tokenHash = secureTokenService.HashToken(request.RefreshToken);

        var token = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken)
            ?? throw AuthErrors.RefreshTokenInvalid("TokenNotFound");

        if (token.IsRotated)
        {
            await RevokeWholeChainAsync(token.UserId, cancellationToken);

            logger.LogWarning(
                "FR-AUTH-02 phát hiện refresh token dùng lại cho UserId={UserId}; đã thu hồi toàn bộ chuỗi",
                token.UserId);

            throw AuthErrors.RefreshTokenReused(token.UserId);
        }

        var now = clock.UtcNow;
        if (!token.IsUsable(now))
        {
            throw AuthErrors.RefreshTokenInvalid(
                token.IsRevoked ? "TokenRevoked" : "TokenExpired");
        }

        // Tài khoản có thể đã bị vô hiệu hoá SAU khi token được phát.
        if (!token.User.IsActive)
        {
            throw AuthErrors.AccountInactive(token.UserId);
        }

        return await sessionIssuer.IssueAsync(
            token.User, isFirstSignIn: false, rotatedFrom: token, cancellationToken);
    }

    /// <summary>
    /// Thu hồi MỌI refresh token chưa thu hồi của một tài khoản. Gọi khi phát hiện token bị
    /// dùng lại — lúc đó không biết bên nào là người thật, nên cắt hết và buộc đăng nhập lại.
    /// </summary>
    private async Task RevokeWholeChainAsync(int userId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var activeTokens = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var activeToken in activeTokens)
        {
            activeToken.Revoke(now);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
