namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Giao tiếp với Google OIDC. Đứng sau interface để (a) handler test được không cần mạng,
/// và (b) thay nhà cung cấp danh tính mà không đụng Application.
/// </summary>
/// <remarks>
/// Client secret của Google KHÔNG BAO GIỜ ra frontend — việc đổi <c>code</c> lấy token do
/// implementation ở Infrastructure làm (NFR-08).
/// </remarks>
public interface IGoogleOAuthClient
{
    /// <summary>
    /// <paramref name="redirectUri"/> có nằm trong danh sách <c>Google:AllowedRedirectUris</c>
    /// của cấu hình server hay không. So khớp CHÍNH XÁC, phân biệt chữ hoa chữ thường ở phần
    /// path — không cho client tự chọn nơi Google chuyển hướng về.
    /// </summary>
    bool IsRedirectUriAllowed(string redirectUri);

    /// <summary>
    /// Dựng URL authorize của Google theo authorization-code flow kèm PKCE.
    /// </summary>
    /// <param name="redirectUri">Route callback của frontend. Phải đã được kiểm nằm trong danh sách cho phép.</param>
    /// <param name="state">Chuỗi chống CSRF; server đối chiếu lại ở bước callback.</param>
    /// <param name="codeChallenge">Thách thức PKCE, dẫn xuất từ <c>code_verifier</c> bằng S256.</param>
    string BuildAuthorizationUrl(string redirectUri, string state, string codeChallenge);

    /// <summary>
    /// Đổi authorization code lấy <c>id_token</c> rồi xác thực nó, trả về danh tính đã xác thực.
    /// </summary>
    /// <param name="code">Authorization code Google trả về cho frontend.</param>
    /// <param name="redirectUri">Phải trùng giá trị đã dùng khi dựng URL — Google yêu cầu khớp.</param>
    /// <param name="codeVerifier">Bản gốc của <c>code_challenge</c>, server giữ, không ra client.</param>
    /// <param name="cancellationToken">Token huỷ của request.</param>
    /// <exception cref="Errors.BadRequestException">
    /// <c>GOOGLE_EXCHANGE_FAILED</c> khi Google từ chối code hoặc <c>id_token</c> không xác thực được.
    /// </exception>
    Task<GoogleIdentity> ExchangeCodeAsync(
        string code,
        string redirectUri,
        string codeVerifier,
        CancellationToken cancellationToken);
}

/// <summary>Danh tính Google đã xác thực.</summary>
/// <param name="Subject">
/// Claim <c>sub</c> — định danh BẤT BIẾN của tài khoản Google. Hệ thống khớp theo cột này,
/// không khớp theo email (FR-AUTH-01).
/// </param>
/// <param name="Email">Email của tài khoản Google.</param>
/// <param name="EmailVerified">Google đã xác thực email này hay chưa.</param>
/// <param name="FullName">Tên hiển thị; có thể rỗng nếu người dùng không chia sẻ.</param>
/// <param name="HostedDomain">
/// Claim <c>hd</c> — tên miền Google Workspace. <c>null</c> với tài khoản Gmail cá nhân.
/// Dùng để chặn tài khoản ngoài trường nếu cấu hình yêu cầu.
/// </param>
public sealed record GoogleIdentity(
    string Subject,
    string Email,
    bool EmailVerified,
    string? FullName,
    string? HostedDomain);
