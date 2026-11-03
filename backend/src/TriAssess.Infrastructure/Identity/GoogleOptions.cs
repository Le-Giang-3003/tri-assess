namespace TriAssess.Infrastructure.Identity;

/// <summary>Cấu hình Google OAuth, bind từ section <c>Google</c>.</summary>
/// <remarks>
/// <see cref="ClientSecret"/> là SECRET: chỉ đặt ở biến môi trường, user-secrets hoặc
/// <c>appsettings.Development.json</c> (đã gitignore). KHÔNG BAO GIỜ commit (NFR-08).
/// <para>
/// Hai field <see cref="ClientId"/> và <see cref="ClientSecret"/> lấy từ Google Cloud Console →
/// APIs &amp; Services → Credentials → OAuth 2.0 Client ID loại "Web application".
/// </para>
/// </remarks>
public sealed class GoogleOptions
{
    public const string SectionName = "Google";

    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// Danh sách route callback của frontend được phép. So khớp CHÍNH XÁC — không cho client
    /// tự chọn nơi Google chuyển hướng về, vì đó là đường để lộ authorization code.
    /// </summary>
    public string[] AllowedRedirectUris { get; set; } = [];

    /// <summary>
    /// Chỉ nhận tài khoản thuộc tên miền Google Workspace này (claim <c>hd</c>).
    /// Để TRỐNG thì không kiểm tên miền — BR-20 vẫn là rào chắn đủ, vì tài khoản phải có trong
    /// bản import mới đăng nhập được.
    /// </summary>
    public string? AllowedHostedDomain { get; set; }

    /// <summary>Endpoint authorize của Google. Chỉ đổi khi test với một máy chủ giả.</summary>
    public string AuthorizationEndpoint { get; set; } = "https://accounts.google.com/o/oauth2/v2/auth";

    /// <summary>Endpoint đổi code lấy token. Chỉ đổi khi test với một máy chủ giả.</summary>
    public string TokenEndpoint { get; set; } = "https://oauth2.googleapis.com/token";

    /// <summary>
    /// Đã cấu hình đủ để chạy luồng Google chưa. Dùng để báo lỗi rõ ràng lúc khởi động thay vì
    /// để người dùng gặp lỗi lạ khi bấm đăng nhập.
    /// </summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId)
        && !string.IsNullOrWhiteSpace(ClientSecret)
        && AllowedRedirectUris.Length > 0;
}
