using System.Security.Claims;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Api.Identity;

/// <summary>
/// Đọc người gọi của request hiện tại từ claim của access token.
/// </summary>
/// <remarks>
/// Ở tầng Api vì nó cần <c>HttpContext</c>. Application chỉ thấy <see cref="ICurrentUser"/>,
/// nên handler test được bằng một fake đơn giản.
/// </remarks>
public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    /// <summary>Tên claim mang id của refresh token, trùng hằng số của <c>JwtTokenService</c>.</summary>
    private const string SessionTokenIdClaim = "sid";

    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public int? UserId => ParseInt(FindClaim(ClaimTypes.NameIdentifier, "sub"));

    public string? Email => FindClaim(ClaimTypes.Email, "email");

    public IReadOnlyCollection<string> Roles =>
        Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray() ?? [];

    public int? SessionTokenId => ParseInt(FindClaim(SessionTokenIdClaim));

    public string? IpAddress =>
        httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public bool IsAuthenticated => UserId.HasValue;

    public int RequireUserId() =>
        UserId ?? throw new UnauthenticatedException(
            ErrorCodes.Unauthenticated,
            "Chưa đăng nhập",
            "Endpoint này yêu cầu access token hợp lệ.",
            internalReason: "HandlerRequiredUserIdButPrincipalHadNoSubjectClaim");

    /// <summary>
    /// Tìm claim theo nhiều tên. Cần vì <c>JwtSecurityTokenHandler</c> có thể map
    /// <c>sub</c> thành <see cref="ClaimTypes.NameIdentifier"/> hoặc giữ nguyên, tuỳ cấu hình
    /// <c>MapInboundClaims</c>.
    /// </summary>
    private string? FindClaim(params string[] claimTypes)
    {
        var principal = Principal;
        if (principal is null) return null;

        foreach (var claimType in claimTypes)
        {
            var value = principal.FindFirst(claimType)?.Value;
            if (!string.IsNullOrEmpty(value)) return value;
        }

        return null;
    }

    private static int? ParseInt(string? value) =>
        int.TryParse(value, out var parsed) ? parsed : null;
}
