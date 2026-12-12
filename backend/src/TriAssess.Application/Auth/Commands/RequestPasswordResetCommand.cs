using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Auth.Commands;

/// <summary>FR-AUTH-05 · Yêu cầu link đặt lại mật khẩu. Độ ưu tiên <c>Should</c>.</summary>
public sealed record RequestPasswordResetCommand(string Email) : IRequest;

public sealed class RequestPasswordResetCommandValidator : AbstractValidator<RequestPasswordResetCommand>
{
    public RequestPasswordResetCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("email là bắt buộc.")
            .EmailAddress().WithMessage("email không đúng định dạng.");
    }
}

/// <summary>
/// FR-AUTH-05 · Sinh token đặt lại mật khẩu và gửi link qua email.
/// Các bước: tra tài khoản · chỉ gửi khi tài khoản tồn tại, đang hoạt động, ĐÃ CÓ mật khẩu và
/// chưa vượt hạn mức theo email · lưu SHA-256 của token với hạn 30 phút · gửi email.
/// </summary>
/// <remarks>
/// <para>
/// Endpoint LUÔN trả <c>202</c> bất kể email có tồn tại hay không — cùng lý do chống dò email
/// như FR-AUTH-04. Handler không ném lỗi khi không tìm thấy tài khoản; nó chỉ im lặng không gửi.
/// </para>
/// <para>
/// Chỉ gửi cho tài khoản ĐÃ CÓ mật khẩu: tài khoản chỉ dùng Google thì không có gì để đặt lại,
/// và gửi link cho họ là mời họ tạo một đường đăng nhập yếu hơn.
/// </para>
/// <para>
/// Token cũ chưa dùng của cùng tài khoản bị vô hiệu hoá trước khi phát token mới, để mỗi lần
/// yêu cầu chỉ có đúng một link còn hiệu lực.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED. Hạn mức theo email KHÔNG sinh lỗi — xem <c>HasExceededRateLimitAsync</c>.</para>
/// </remarks>
public sealed class RequestPasswordResetCommandHandler(
    IApplicationDbContext db,
    ISecureTokenService secureTokenService,
    IEmailSender emailSender,
    IDateTimeProvider clock,
    IOptions<AuthOptions> authOptions,
    IOptions<FrontendOptions> frontendOptions,
    ILogger<RequestPasswordResetCommandHandler> logger)
    : IRequestHandler<RequestPasswordResetCommand>
{
    private readonly AuthOptions _auth = authOptions.Value;
    private readonly FrontendOptions _frontend = frontendOptions.Value;

    public async Task Handle(RequestPasswordResetCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var now = clock.UtcNow;

        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

        if (user is null || !user.IsActive || !user.HasPassword)
        {
            logger.LogInformation(
                "FR-AUTH-05 bỏ qua yêu cầu đặt lại mật khẩu; lý do={Reason}",
                user is null ? "EmailNotFound" : !user.IsActive ? "AccountInactive" : "NoPasswordSet");
            return;
        }

        if (await HasExceededRateLimitAsync(user.Id, now, cancellationToken))
        {
            logger.LogWarning(
                "FR-AUTH-05 bỏ qua yêu cầu đặt lại mật khẩu; lý do=RateLimitPerEmail, UserId={UserId}",
                user.Id);
            return;
        }

        await InvalidateOutstandingTokensAsync(user.Id, now, cancellationToken);

        var tokenValue = secureTokenService.GenerateToken();
        var validFor = TimeSpan.FromMinutes(_auth.PasswordResetTokenLifetimeMinutes);

        db.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = secureTokenService.HashToken(tokenValue),
            CreatedAt = now,
            ExpiresAt = now.Add(validFor),
        });

        await db.SaveChangesAsync(cancellationToken);

        // Link trỏ tới route của FRONTEND, không tới endpoint của API — dựng từ `Frontend:BaseUrl`
        // để không phải khai lại origin lần thứ ba (xem <remarks> của FrontendOptions).
        var resetLink = _frontend.BuildPasswordResetLink(tokenValue);

        await emailSender.SendPasswordResetAsync(
            user.Email, user.FullName, resetLink, validFor, cancellationToken);
    }

    /// <summary>
    /// FR-AUTH-05 · Đã vượt <c>PasswordResetRequestsPerHourPerEmail</c> trong một giờ chưa.
    /// Đếm theo số token đã phát cho tài khoản, không theo IP — chống việc làm ngập hộp thư của
    /// một người cụ thể.
    /// </summary>
    /// <remarks>
    /// Vượt hạn mức thì IM LẶNG không gửi chứ KHÔNG trả <c>429</c>: bộ đếm này chỉ tồn tại cho
    /// tài khoản có thật, nên <c>429</c> theo email sẽ cho kẻ dò biết email đó tồn tại — đúng thứ
    /// mà việc luôn trả <c>202</c> đang che.
    /// </remarks>
    private async Task<bool> HasExceededRateLimitAsync(int userId, DateTime now, CancellationToken cancellationToken)
    {
        var since = now.AddHours(-1);

        var recentCount = await db.PasswordResetTokens
            .CountAsync(t => t.UserId == userId && t.CreatedAt >= since, cancellationToken);

        return recentCount >= _auth.PasswordResetRequestsPerHourPerEmail;
    }

    /// <summary>Vô hiệu hoá các token chưa dùng còn hiệu lực, để chỉ còn đúng một link dùng được.</summary>
    private async Task InvalidateOutstandingTokensAsync(
        int userId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var outstanding = await db.PasswordResetTokens
            .Where(t => t.UserId == userId && t.UsedAt == null && t.ExpiresAt > now)
            .ToListAsync(cancellationToken);

        foreach (var token in outstanding)
        {
            token.MarkUsed(now);
        }
    }
}
