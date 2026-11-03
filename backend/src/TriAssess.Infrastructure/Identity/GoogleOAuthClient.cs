using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Google.Apis.Auth;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Infrastructure.Identity;

/// <summary>
/// Giao tiếp với Google OIDC theo authorization-code flow kèm PKCE.
/// </summary>
/// <remarks>
/// <para>
/// Client secret ở lại server: frontend chỉ nhận <c>code</c>, còn việc đổi <c>code</c> lấy
/// <c>id_token</c> do lớp này làm (NFR-08).
/// </para>
/// <para>
/// Việc xác thực <c>id_token</c> giao cho <see cref="GoogleJsonWebSignature"/> của thư viện
/// Google — nó lo tải và cache JWKS, kiểm chữ ký, <c>iss</c>, <c>aud</c> và thời hạn.
/// Tự cài phần này là chỗ rất dễ sai và không có lý do để tự làm.
/// </para>
/// </remarks>
public sealed class GoogleOAuthClient(
    HttpClient httpClient,
    IOptions<GoogleOptions> options,
    ILogger<GoogleOAuthClient> logger)
    : IGoogleOAuthClient
{
    private readonly GoogleOptions _options = options.Value;

    public bool IsRedirectUriAllowed(string redirectUri) =>
        _options.AllowedRedirectUris.Contains(redirectUri, StringComparer.Ordinal);

    public string BuildAuthorizationUrl(string redirectUri, string state, string codeChallenge)
    {
        var query = new Dictionary<string, string?>
        {
            ["client_id"] = _options.ClientId,
            ["response_type"] = "code",
            ["scope"] = "openid email profile",
            ["redirect_uri"] = redirectUri,
            ["state"] = state,
            ["code_challenge"] = codeChallenge,
            ["code_challenge_method"] = "S256",

            // Buộc Google trả về claim `hd` và email đã xác thực một cách nhất quán.
            ["include_granted_scopes"] = "true",
        };

        if (!string.IsNullOrWhiteSpace(_options.AllowedHostedDomain))
        {
            // Gợi ý cho Google ưu tiên tài khoản thuộc tên miền này. Đây CHỈ là gợi ý giao diện —
            // việc chặn thật vẫn do handler kiểm claim `hd` sau khi đổi code.
            query["hd"] = _options.AllowedHostedDomain;
        }

        var queryString = string.Join('&', query
            .Where(kv => !string.IsNullOrEmpty(kv.Value))
            .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!)}"));

        return $"{_options.AuthorizationEndpoint}?{queryString}";
    }

    public async Task<GoogleIdentity> ExchangeCodeAsync(
        string code,
        string redirectUri,
        string codeVerifier,
        CancellationToken cancellationToken)
    {
        var idToken = await RequestIdTokenAsync(code, redirectUri, codeVerifier, cancellationToken);
        var payload = await ValidateIdTokenAsync(idToken, cancellationToken);

        return new GoogleIdentity(
            Subject: payload.Subject,
            Email: payload.Email,
            EmailVerified: payload.EmailVerified,
            FullName: payload.Name,
            HostedDomain: payload.HostedDomain);
    }

    /// <summary>POST tới token endpoint của Google để đổi <c>code</c> lấy <c>id_token</c>.</summary>
    private async Task<string> RequestIdTokenAsync(
        string code,
        string redirectUri,
        string codeVerifier,
        CancellationToken cancellationToken)
    {
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"] = code,
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
            ["redirect_uri"] = redirectUri,
            ["grant_type"] = "authorization_code",
            ["code_verifier"] = codeVerifier,
        });

        HttpResponseMessage response;
        try
        {
            response = await httpClient.PostAsync(_options.TokenEndpoint, form, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Không với tới Google là lỗi hạ tầng, không phải lỗi của người dùng — 503 chứ không 400.
            throw new ExternalServiceException("Google OAuth", "Không kết nối được tới Google.", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            // Body của Google có thể chứa thông tin chẩn đoán — chỉ ghi log, không trả ra response.
            logger.LogWarning(
                "Google token endpoint trả {StatusCode}: {Body}",
                (int)response.StatusCode, Truncate(body, 500));

            // RFC 6749 §5.2: token endpoint chỉ trả 401 khi xác thực CLIENT thất bại (`invalid_client`) —
            // ClientId/ClientSecret của server sai, không phải lỗi của người dùng. Trả 400 "thử đăng nhập
            // lại" thì người dùng thử mãi không được; trả 503 để lỗi ra log mức Error cho người vận hành.
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new ExternalServiceException(
                    "Google OAuth",
                    "Đăng nhập Google đang lỗi cấu hình phía hệ thống. Hãy báo quản trị viên.");
            }

            throw AuthErrors.GoogleExchangeFailed($"TokenEndpointStatus={(int)response.StatusCode}");
        }

        var token = await response.Content.ReadFromJsonAsync<GoogleTokenResponse>(cancellationToken);

        if (string.IsNullOrWhiteSpace(token?.IdToken))
        {
            throw AuthErrors.GoogleExchangeFailed("TokenEndpointReturnedNoIdToken");
        }

        return token.IdToken;
    }

    /// <summary>Xác thực chữ ký, <c>iss</c>, <c>aud</c> và thời hạn của <c>id_token</c>.</summary>
    private async Task<GoogleJsonWebSignature.Payload> ValidateIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken)
    {
        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = [_options.ClientId],
            };

            return await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
        }
        catch (InvalidJwtException ex)
        {
            logger.LogWarning(ex, "id_token của Google không xác thực được");
            throw AuthErrors.GoogleExchangeFailed($"InvalidIdToken: {ex.Message}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Không tải được JWKS của Google.
            throw new ExternalServiceException("Google OAuth", "Không tải được khoá công khai của Google.", ex);
        }
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    /// <summary>Phần response của token endpoint mà lớp này dùng.</summary>
    private sealed record GoogleTokenResponse
    {
        [JsonPropertyName("id_token")]
        public string? IdToken { get; init; }
    }
}
