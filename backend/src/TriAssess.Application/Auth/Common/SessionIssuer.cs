using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Models;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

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
    ICurrentUser currentUser,
    IOptions<AuthOptions> authOptions)
{
    private readonly AuthOptions _auth = authOptions.Value;

    /// <summary>Số lần thử lại khi đăng nhập xung đột với một lần sai song song (NFR-06).</summary>
    private const int MaxLoginConcurrencyAttempts = 5;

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
    /// Khác <c>null</c> thì KHÔNG tính là một lần đăng nhập: không đặt lại bộ đếm sai, không xoá
    /// khoá tạm, không đổi <c>LastLoginAt</c>, không ghi audit <c>Login</c>.
    /// </param>
    /// <param name="cancellationToken">Token huỷ của request.</param>
    public async Task<AuthSessionDto> IssueAsync(
        User user,
        bool isFirstSignIn,
        RefreshToken? rotatedFrom,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await IssueOnceAsync(user, isFirstSignIn, rotatedFrom, cancellationToken);
            }
            catch (DbUpdateConcurrencyException) when (rotatedFrom is null && attempt < MaxLoginConcurrencyAttempts)
            {
                // Đăng nhập (không phải refresh) ghi đè bộ đếm sai của Users, mà bộ đếm đó là
                // concurrency token (NFR-06). Một lần sai song song vừa ghi trước thì lần lưu này
                // xung đột — mật khẩu/Google đã đúng nên đăng nhập vẫn phải thắng: bỏ toàn bộ
                // thay đổi chưa lưu (kể cả dòng audit interceptor vừa thêm), đọc lại, làm lại.
                // Refresh KHÔNG đi nhánh này: ở đó xung đột nghĩa là token bị dùng lại.
                db.ChangeTracker.Clear();
                user = await db.Users.FirstAsync(u => u.Id == user.Id, cancellationToken);
            }
        }
    }

    /// <summary>Một lần phát phiên, trong MỘT lần lưu. Xem <see cref="IssueAsync"/>.</summary>
    private async Task<AuthSessionDto> IssueOnceAsync(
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

        if (rotatedFrom is not null)
        {
            // Thu hồi token cũ và trỏ nó sang token mới trong CÙNG một lần lưu (một transaction).
            // Nếu một request khác vừa xoay vòng token này, concurrency token của RevokedAt làm lần
            // lưu ném DbUpdateConcurrencyException và token mới cũng bị rollback theo.
            rotatedFrom.Revoke(now);
            rotatedFrom.ReplacedByToken = refreshToken;
        }
        else
        {
            // Refresh KHÔNG phải đăng nhập: nó không chứng minh lại danh tính. Nếu coi nó là đăng
            // nhập thì lần refresh nền của frontend sẽ xoá khoá tạm đang chặn kẻ dò mật khẩu
            // (NFR-06), và `lastLoginAt` thành "lần refresh gần nhất".
            user.RegisterSuccessfulLogin(now);

            // API doc §1.9: mỗi lần đăng nhập thành công ghi một dòng `Action = Login`. Ghi tay vì
            // interceptor chỉ biết Create/Update/Delete, và người gọi lúc này còn ẩn danh nên
            // interceptor không gắn được UserId.
            db.AuditLogs.Add(new AuditLog
            {
                UserId = user.Id,
                Action = AuditActions.Login,
                EntityType = nameof(User),
                EntityId = user.Id.ToString(),
                IpAddress = currentUser.IpAddress,
                CreatedAt = now,
            });
        }

        await db.SaveChangesAsync(cancellationToken);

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
    /// xác nhận, có cần xác nhận lại hay không (BR-38), và lựa chọn đồng ý nghiên cứu hiện tại
    /// (FR-USR-05 [v1.1]).
    /// </summary>
    public async Task<PrivacyNoticeStateDto> BuildPrivacyNoticeStateAsync(
        int userId,
        CancellationToken cancellationToken)
    {
        var notice = await privacyNoticeProvider.GetCurrentAsync(cancellationToken);

        var hasAcknowledgedCurrent = await privacyNoticeProvider
            .HasAcknowledgedAsync(userId, notice.Version, cancellationToken);

        // Bản gần nhất người này từng xác nhận, để họ thấy mình đang ở đâu so với hiện hành, và
        // để màn hình hiện đúng lựa chọn nghiên cứu đang có hiệu lực.
        var lastAcknowledgement = await privacyNoticeProvider
            .GetLastAcknowledgementAsync(userId, cancellationToken);

        // Phiên bản chờ: chỉ nhắc, không chặn — để người dùng xác nhận trước giờ chuyển (SRS 1.2).
        var upcoming = await privacyNoticeProvider.GetUpcomingAsync(cancellationToken);

        return new PrivacyNoticeStateDto
        {
            CurrentVersion = notice.Version,
            AcknowledgedVersion = lastAcknowledgement?.Version,
            AcknowledgementRequired = !hasAcknowledgedCurrent,
            ResearchConsent = lastAcknowledgement?.ResearchConsent ?? false,
            Upcoming = upcoming is null
                ? null
                : new UpcomingPrivacyNoticeStateDto
                {
                    Version = upcoming.Version,
                    EffectiveAt = upcoming.EffectiveAtUtc,
                    Acknowledged = await privacyNoticeProvider
                        .HasAcknowledgedAsync(userId, upcoming.Version, cancellationToken),
                },
        };
    }
}
