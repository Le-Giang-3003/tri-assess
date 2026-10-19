namespace TriAssess.Application.Common.Abstractions;

/// <summary>Phát access token. Đứng sau interface để thay được thuật toán ký mà không đụng handler.</summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Phát access token cho một tài khoản.
    /// </summary>
    /// <param name="userId">Đi vào claim <c>sub</c>.</param>
    /// <param name="email">Đi vào claim <c>email</c>.</param>
    /// <param name="fullName">Đi vào claim <c>name</c>.</param>
    /// <param name="roles">Mỗi role một claim <c>role</c> — <c>[Authorize(Roles = ...)]</c> đọc chúng.</param>
    /// <param name="sessionTokenId">
    /// Id của refresh token đã phát ra access token này, đi vào claim <c>sid</c>.
    /// Nhờ nó mà đăng xuất thu hồi đúng phiên hiện tại, và đổi mật khẩu giữ lại được phiên đang gọi.
    /// </param>
    AccessToken CreateAccessToken(
        int userId,
        string email,
        string fullName,
        IEnumerable<string> roles,
        int sessionTokenId);
}

/// <summary>Access token đã phát, kèm thời điểm hết hạn để trả về cho frontend.</summary>
/// <param name="Value">Chuỗi JWT.</param>
/// <param name="ExpiresAtUtc">Thời điểm hết hạn, UTC.</param>
/// <param name="ExpiresInSeconds">Số giây còn hiệu lực — field <c>expiresIn</c> của API.</param>
public sealed record AccessToken(string Value, DateTime ExpiresAtUtc, int ExpiresInSeconds);
