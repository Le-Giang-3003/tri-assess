using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;

namespace TriAssess.Application.Auth.Commands;

/// <summary>FR-AUTH-05 · Đặt lại mật khẩu bằng token trong email. Độ ưu tiên <c>Should</c>.</summary>
public sealed record ResetPasswordCommand(string Token, string NewPassword) : IRequest;

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator(IOptions<AuthOptions> authOptions)
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("token là bắt buộc.");
        RuleFor(x => x.NewPassword).MustMeetPasswordPolicy(authOptions.Value.PasswordMinLength);
    }
}

/// <summary>
/// FR-AUTH-05 · Đổi mật khẩu bằng token một lần.
/// Các bước: tra token theo SHA-256 · kiểm chưa dùng và chưa hết hạn · đặt mật khẩu mới ·
/// đánh dấu token đã dùng · thu hồi MỌI refresh token của tài khoản.
/// </summary>
/// <remarks>
/// <para>
/// ĐÂY LÀ CHỖ THỨ HAI MÀ THÔNG ĐIỆP LỖI PHẢI MƠ HỒ CÓ CHỦ Ý. Ba nguyên nhân — token không tồn
/// tại, đã hết hạn, đã dùng — đều trả <c>400 RESET_TOKEN_INVALID</c>: nói rõ "đã dùng" cho biết
/// token đó từng tồn tại. Lý do chính xác đi vào <c>InternalReason</c> và chỉ ra log.
/// </para>
/// <para>
/// Thu hồi TOÀN BỘ phiên, khác với FR-AUTH-03 vốn giữ lại phiên đang gọi: ở đây không có phiên
/// nào đáng tin, vì người đặt lại mật khẩu có thể đang xử lý một vụ chiếm tài khoản.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · RESET_TOKEN_INVALID.</para>
/// </remarks>
public sealed class ResetPasswordCommandHandler(
    IApplicationDbContext db,
    ISecureTokenService secureTokenService,
    IPasswordHasher passwordHasher,
    IDateTimeProvider clock,
    ILogger<ResetPasswordCommandHandler> logger)
    : IRequestHandler<ResetPasswordCommand>
{
    public async Task Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var tokenHash = secureTokenService.HashToken(request.Token);
        var now = clock.UtcNow;

        var resetToken = await db.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (resetToken is null)
        {
            throw AuthErrors.ResetTokenInvalid("TokenNotFound");
        }

        if (!resetToken.IsUsable(now))
        {
            throw AuthErrors.ResetTokenInvalid(
                resetToken.UsedAt.HasValue ? "TokenAlreadyUsed" : "TokenExpired");
        }

        // Tài khoản có thể đã bị vô hiệu hoá sau khi link được gửi. Dùng cùng mã lỗi để không
        // cho biết tài khoản đó tồn tại và ở trạng thái nào.
        if (!resetToken.User.IsActive)
        {
            throw AuthErrors.ResetTokenInvalid("AccountInactive");
        }

        resetToken.User.SetPassword(passwordHasher.Hash(request.NewPassword), now);
        resetToken.MarkUsed(now);

        await RevokeAllSessionsAsync(resetToken.UserId, now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("FR-AUTH-05 đã đặt lại mật khẩu cho UserId={UserId}", resetToken.UserId);
    }

    /// <summary>Thu hồi mọi refresh token của tài khoản — không giữ lại phiên nào.</summary>
    private async Task RevokeAllSessionsAsync(int userId, DateTime now, CancellationToken cancellationToken)
    {
        var tokens = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.Revoke(now);
        }
    }
}
