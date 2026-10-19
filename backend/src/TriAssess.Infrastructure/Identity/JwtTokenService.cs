using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;

namespace TriAssess.Infrastructure.Identity;

/// <summary>Phát access token HS256.</summary>
/// <remarks>
/// Claim <c>sid</c> mang id của refresh token đã phát ra access token này. Nhờ nó mà đăng xuất
/// thu hồi đúng phiên hiện tại (FR-AUTH-06) và đổi mật khẩu giữ lại được phiên đang gọi
/// (FR-AUTH-03) — hai việc không làm được nếu access token không biết nó thuộc phiên nào.
/// </remarks>
public sealed class JwtTokenService(
    IOptions<JwtOptions> jwtOptions,
    IOptions<AuthOptions> authOptions,
    IDateTimeProvider clock)
    : IJwtTokenService
{
    /// <summary>Tên claim mang id của refresh token. Trùng <c>sid</c> của OIDC.</summary>
    public const string SessionTokenIdClaim = "sid";

    private readonly JwtOptions _jwt = jwtOptions.Value;
    private readonly AuthOptions _auth = authOptions.Value;

    public AccessToken CreateAccessToken(
        int userId,
        string email,
        string fullName,
        IEnumerable<string> roles,
        int sessionTokenId)
    {
        var issuedAt = clock.UtcNow;
        var expiresAt = issuedAt.AddMinutes(_auth.AccessTokenLifetimeMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Subject, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Name, fullName),
            new(SessionTokenIdClaim, sessionTokenId.ToString()),
            new(JwtRegisteredClaimNames.JwtId, Guid.NewGuid().ToString()),
        };

        // Mỗi role một claim riêng — đó là hình dạng mà [Authorize(Roles = "...")] đọc được.
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SigningKey));

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            notBefore: issuedAt,
            expires: expiresAt,
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        var value = new JwtSecurityTokenHandler().WriteToken(token);

        return new AccessToken(
            value,
            expiresAt,
            (int)Math.Round((expiresAt - issuedAt).TotalSeconds));
    }
}

/// <summary>
/// Tên claim chuẩn dùng trong token. Khai hằng số để không phụ thuộc vào việc
/// <c>JwtSecurityTokenHandler</c> có map tên claim hay không.
/// </summary>
internal static class JwtRegisteredClaimNames
{
    public const string Subject = "sub";
    public const string Email = "email";
    public const string Name = "name";
    public const string JwtId = "jti";
}
