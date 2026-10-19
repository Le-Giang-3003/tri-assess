using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;

namespace TriAssess.Application.Auth.Commands;

/// <summary>
/// FR-AUTH-03 · Đặt hoặc đổi mật khẩu dự phòng, SAU KHI đã đăng nhập. Độ ưu tiên <c>Should</c>.
/// </summary>
/// <param name="CurrentPassword">
/// Bắt buộc khi tài khoản ĐÃ có mật khẩu. Lần đặt đầu tiên để <c>null</c>.
/// </param>
/// <param name="NewPassword">Theo chính sách NFR-06: ≥ 10 ký tự, có cả chữ và số.</param>
public sealed record SetPasswordCommand(string? CurrentPassword, string NewPassword) : IRequest;

public sealed class SetPasswordCommandValidator : AbstractValidator<SetPasswordCommand>
{
    public SetPasswordCommandValidator(IOptions<AuthOptions> authOptions)
    {
        RuleFor(x => x.NewPassword).MustMeetPasswordPolicy(authOptions.Value.PasswordMinLength);

        RuleFor(x => x.NewPassword)
            .NotEqual(x => x.CurrentPassword)
            .When(x => !string.IsNullOrEmpty(x.CurrentPassword))
            .WithMessage("Mật khẩu mới phải khác mật khẩu hiện tại.");
    }
}

/// <summary>
/// FR-AUTH-03 · Đặt hoặc đổi mật khẩu dự phòng của chính người gọi.
/// Các bước: tra tài khoản · nếu đã có mật khẩu thì bắt buộc và kiểm <c>currentPassword</c> ·
/// hash mật khẩu mới · thu hồi mọi phiên KHÁC.
/// </summary>
/// <remarks>
/// <para>
/// Đổi mật khẩu thu hồi các phiên khác nhưng GIỮ LẠI phiên đang gọi (nhận biết qua claim
/// <c>sid</c>), để người dùng không bị đẩy ra ngoài ngay sau khi đổi.
/// </para>
/// <para>Quy tắc: NFR-06 · hash bằng PasswordHasher của ASP.NET Core, không tự cài thuật toán.</para>
/// <para>Lỗi: VALIDATION_FAILED · CURRENT_PASSWORD_REQUIRED · INVALID_CREDENTIALS.</para>
/// </remarks>
public sealed class SetPasswordCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IPasswordHasher passwordHasher,
    IDateTimeProvider clock)
    : IRequestHandler<SetPasswordCommand>
{
    public async Task Handle(SetPasswordCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var now = clock.UtcNow;

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("tài khoản", userId);

        if (user.HasPassword)
        {
            if (string.IsNullOrEmpty(request.CurrentPassword))
            {
                throw AuthErrors.CurrentPasswordRequired();
            }

            if (!passwordHasher.Verify(user.PasswordHash!, request.CurrentPassword))
            {
                throw AuthErrors.CurrentPasswordIncorrect();
            }
        }

        user.SetPassword(passwordHasher.Hash(request.NewPassword), now);

        await RevokeOtherSessionsAsync(userId, currentUser.SessionTokenId, now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Thu hồi mọi refresh token của tài khoản TRỪ token của phiên đang gọi.
    /// </summary>
    private async Task RevokeOtherSessionsAsync(
        int userId,
        int? keepTokenId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var tokens = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.Id != keepTokenId)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.Revoke(now);
        }
    }
}
