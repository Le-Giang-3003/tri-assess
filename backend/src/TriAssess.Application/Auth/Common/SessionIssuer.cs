using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Models;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Auth.Common;

/// <summary>
/// Phát một phiên đăng nhập: tạo refresh token, phát access token, dựng <see cref="AuthSessionDto"/>.
/// </summary>
/// <remarks>
/// <para>
/// Ba command dùng chung lớp này — <c>SignInWithGoogle</c>, <c>SignInWithPassword</c> và
/// <c>RefreshSession</c>. Viết ba lần là bảo đảm sẽ lệch nhau ở thời hạn token hoặc ở
/// trạng thái privacy notice.
/// </para>
/// <para>
/// Phục vụ: FR-AUTH-01, FR-AUTH-02, FR-AUTH-04 · Quy tắc: BR-38 (trạng thái privacy notice).
/// </para>
/// </remarks>
public sealed class SessionIssuer(
    IApplicationDbContext db,
    IJwtTokenService jwtTokenService,
    ISecureTokenService secureTokenService,
    IPrivacyNoticeProvider privacyNoticeProvider,
    IDateTimeProvider clock,
    IOptions<AuthOptions> authOptions)
{
    private readonly AuthOptions _auth = authOptions.Value;

    /// <summary>
    /// Phát phiên mới cho <paramref name="user"/>.
    /// </summary>
    /// <param name="user">
    /// Tài khoản đã được xác thực và đã kiểm <c>IsActive</c>. Lớp này KHÔNG kiểm lại —
    /// việc đó thuộc handler, vì mỗi đường đăng nhập có mã lỗi khác nhau.
    /// </param>
    /// <param name="isFirstSignIn">Đi vào <c>user.isFirstSignIn</c> của response.</param>
    /// <param name="rotatedFrom">
    /// Token vừa bị xoay vòng, nếu đây là lần refresh. Được thu hồi và trỏ
    /// <c>ReplacedByTokenId</c> sang token mới — đó là cách phát hiện token bị dùng lại về sau.
    /// </param>
    /// <param name="cancellationToken">Token huỷ của request.</param>
    public async Task<AuthSessionDto> IssueAsync(
        User user,
        bool isFirstSignIn,
        RefreshToken? rotatedFrom,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var roles = await db.UserRoles
            .Where(ur => ur.UserId == user.Id)
            .Select(ur => ur.Role.Name)
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);

        // Refresh token phải được lưu trước để có Id — Id đó đi vào claim `sid` của access
        // token, nhờ vậy đăng xuất thu hồi đúng phiên hiện tại và đổi mật khẩu giữ lại được
        // phiên đang gọi.
        var refreshTokenValue = secureTokenService.GenerateToken();
        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = secureTokenService.HashToken(refreshTokenValue),
            CreatedAt = now,
            ExpiresAt = now.AddDays(_auth.RefreshTokenLifetimeDays),
        };

        db.RefreshTokens.Add(refreshToken);
        user.RegisterSuccessfulLogin(now);
        await db.SaveChangesAsync(cancellationToken);

        if (rotatedFrom is not null)
        {
            rotatedFrom.Revoke(now);
            rotatedFrom.ReplacedByTokenId = refreshToken.Id;
            await db.SaveChangesAsync(cancellationToken);
        }

        var accessToken = jwtTokenService.CreateAccessToken(
            user.Id, user.Email, user.FullName, roles, refreshToken.Id);

        var privacyNotice = await BuildPrivacyNoticeStateAsync(user.Id, cancellationToken);

        return new AuthSessionDto
        {
            AccessToken = accessToken.Value,
            ExpiresIn = accessToken.ExpiresInSeconds,
            AccessTokenExpiresAt = accessToken.ExpiresAtUtc,
            RefreshToken = refreshTokenValue,
            RefreshTokenExpiresAt = refreshToken.ExpiresAt,
            User = new UserSummaryDto
            {
                Id = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                Roles = roles,
                IsFirstSignIn = isFirstSignIn,
            },
            PrivacyNotice = privacyNotice,
        };
    }

    /// <summary>
    /// Dựng trạng thái privacy notice của một người dùng: phiên bản hiện hành, phiên bản họ đã
    /// xác nhận, và có cần xác nhận lại hay không (BR-38).
    /// </summary>
    public async Task<PrivacyNoticeStateDto> BuildPrivacyNoticeStateAsync(
        int userId,
        CancellationToken cancellationToken)
    {
        var notice = await privacyNoticeProvider.GetCurrentAsync(cancellationToken);

        var hasAcknowledgedCurrent = await privacyNoticeProvider
            .HasAcknowledgedAsync(userId, notice.Version, cancellationToken);

        // Phiên bản gần nhất người này từng xác nhận, để họ thấy mình đang ở đâu so với hiện hành.
        var lastAcknowledged = hasAcknowledgedCurrent
            ? notice.Version
            : await privacyNoticeProvider.GetLastAcknowledgedVersionAsync(userId, cancellationToken);

        return new PrivacyNoticeStateDto
        {
            CurrentVersion = notice.Version,
            AcknowledgedVersion = lastAcknowledged,
            AcknowledgementRequired = !hasAcknowledgedCurrent,
        };
    }
}
