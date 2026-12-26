using System.Security.Cryptography;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;
using TriAssess.Application.Users.Common;

namespace TriAssess.Application.Users.Commands;

/// <summary>
/// FR-USR-01 · Admin cấp lại mật khẩu cho người dùng quên mật khẩu — <c>docs/api/usr.md</c>
/// <c>POST /users/{id}/password/reset</c>.
/// </summary>
public sealed record ResetUserPasswordCommand(int UserId) : IRequest<UserPasswordResetResponse>;

/// <summary>Response của <see cref="ResetUserPasswordCommand"/>.</summary>
public sealed record UserPasswordResetResponse
{
    public required int UserId { get; init; }

    /// <summary>Mật khẩu mới, bản rõ. Chỉ trả ĐÚNG MỘT LẦN ở đây; database chỉ giữ hash.</summary>
    public required string TemporaryPassword { get; init; }

    public required int RevokedSessionCount { get; init; }
}

/// <summary>
/// FR-USR-01 · Sinh mật khẩu ngẫu nhiên cho tài khoản, mở khoá tạm, thu hồi mọi phiên và huỷ link đặt lại cũ
/// trong MỘT lần lưu.
/// </summary>
/// <remarks>
/// <para>
/// Chức năng nhóm thêm ngày 2026-12-26, SRS chưa có: <c>FR-AUTH-05</c> chỉ đặt lại qua email và chỉ cho tài
/// khoản đã có mật khẩu. Đường này dùng được cả cho tài khoản mới chỉ đăng nhập Google.
/// </para>
/// <para>
/// Máy chủ tự sinh mật khẩu thay vì nhận từ Admin, để không ai được cấp <c>abc1234567</c>. Admin không dùng
/// được cho CHÍNH MÌNH: tự đổi phải qua <c>FR-AUTH-03</c>, nơi bắt nhập mật khẩu hiện tại.
/// </para>
/// <para>Audit: dòng <c>Update</c> của interceptor ghi Admin và <c>PasswordSetAt</c>; hash được che.</para>
/// <para>Lỗi: OWN_PASSWORD_RESET_NOT_ALLOWED · CONFLICT · NOT_FOUND.</para>
/// </remarks>
public sealed class ResetUserPasswordCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IPasswordHasher passwordHasher,
    IDateTimeProvider clock,
    IOptions<AuthOptions> authOptions)
    : IRequestHandler<ResetUserPasswordCommand, UserPasswordResetResponse>
{
    // Bỏ I, O, l, o, 0, 1: mật khẩu này thường được đọc qua điện thoại hoặc chép tay.
    private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz";
    private const string Digits = "23456789";
    private const int DigitCount = 4;
    private const int MinLetterCount = 8;

    public async Task<UserPasswordResetResponse> Handle(
        ResetUserPasswordCommand request,
        CancellationToken cancellationToken)
    {
        if (request.UserId == currentUser.RequireUserId()) throw UserErrors.OwnPasswordResetNotAllowed();

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new NotFoundException("tài khoản", request.UserId);

        var now = clock.UtcNow;
        var password = Generate(authOptions.Value.PasswordMinLength);
        user.SetPassword(passwordHasher.Hash(password), now);

        await SignInRevoker.CancelPasswordResetLinksAsync(db, user.Id, now, cancellationToken);
        var revoked = await SignInRevoker.RevokeSessionsAsync(db, user.Id, now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return new UserPasswordResetResponse
        {
            UserId = user.Id,
            TemporaryPassword = password,
            RevokedSessionCount = revoked,
        };
    }

    /// <summary>Luôn đạt NFR-06: có cả chữ và số, không ngắn hơn cấu hình.</summary>
    private static string Generate(int minLength) =>
        RandomNumberGenerator.GetString(Letters, Math.Max(MinLetterCount, minLength - DigitCount))
        + RandomNumberGenerator.GetString(Digits, DigitCount);
}
