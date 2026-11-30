namespace TriAssess.Application.Common.Options;

/// <summary>
/// Nơi frontend đang chạy, bind từ section <c>Frontend</c>. Một nguồn duy nhất cho mọi chỗ
/// backend cần biết URL của frontend.
/// </summary>
/// <remarks>
/// Trước đây cùng một origin được khai BA lần ở ba section — <c>Cors:AllowedOrigins</c>,
/// <c>Google:AllowedRedirectUris</c> và <c>Auth:PasswordResetLinkTemplate</c> — nên lúc deploy
/// phải sửa ba chỗ. Quên một chỗ là một lỗi IM LẶNG: CORS đúng, OAuth đúng, nhưng email đặt lại
/// mật khẩu gửi link <c>localhost</c> cho sinh viên.
/// <para>
/// Hai section kia nay DẪN XUẤT từ <see cref="BaseUrl"/> khi người vận hành không khai tường
/// minh. Chúng vẫn khai được riêng vì cả hai là DANH SÁCH và có lúc cần nhiều hơn một giá trị
/// (frontend chạy cả http và https, hoặc một origin thứ hai cho bản staging).
/// </para>
/// </remarks>
public sealed class FrontendOptions
{
    public const string SectionName = "Frontend";

    /// <summary>
    /// Gốc của frontend, ví dụ <c>http://localhost:5173</c>. Không có dấu <c>/</c> ở cuối.
    /// </summary>
    public string BaseUrl { get; set; } = "http://localhost:5173";

    /// <summary>
    /// FR-AUTH-05 · Route đặt lại mật khẩu, nối sau <see cref="BaseUrl"/>. <c>{token}</c> được
    /// thay bằng token thật.
    /// </summary>
    public string PasswordResetPath { get; set; } = "/auth/reset-password?token={token}";

    /// <summary>FR-AUTH-01 · Route nhận authorization code của Google, nối sau <see cref="BaseUrl"/>.</summary>
    public string OAuthCallbackPath { get; set; } = "/auth/callback";

    /// <summary>FR-AUTH-01 · URL callback đầy đủ — giá trị mặc định của <c>Google:AllowedRedirectUris</c>.</summary>
    public string OAuthCallbackUrl => Join(BaseUrl, OAuthCallbackPath);

    /// <summary>FR-AUTH-05 · Link gửi trong email đặt lại mật khẩu, đã thay <c>{token}</c>.</summary>
    public string BuildPasswordResetLink(string token) =>
        Join(BaseUrl, PasswordResetPath)
            .Replace("{token}", Uri.EscapeDataString(token), StringComparison.Ordinal);

    /// <summary>
    /// Phần origin của một URL — <c>scheme://host:port</c>, KHÔNG có path.
    /// </summary>
    /// <remarks>
    /// CORS so khớp theo origin, nên một <see cref="BaseUrl"/> có path (ví dụ
    /// <c>https://truong.edu.vn/triassess</c>) phải được cắt trước khi đưa vào
    /// <c>WithOrigins</c>; để nguyên thì policy không khớp request nào và frontend bị chặn hết.
    /// <para>
    /// Phải kiểm <b>cả scheme</b>, không chỉ <c>TryCreate</c>: một giá trị thiếu scheme như
    /// <c>localhost:5173</c> VẪN parse được — <see cref="Uri"/> hiểu <c>localhost</c> là scheme
    /// và <c>5173</c> là path — rồi <c>GetLeftPart(Authority)</c> trả về chuỗi RỖNG. Đưa chuỗi
    /// rỗng vào <c>WithOrigins</c> thì CORS hỏng im lặng. Giá trị không dùng được thì trả về
    /// nguyên văn, để lỗi lộ ra ở cấu hình chứ không bị che ở đây.
    /// </para>
    /// </remarks>
    public static string OriginOf(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var parsed)) return url.TrimEnd('/');

        if (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
        {
            return url.TrimEnd('/');
        }

        var origin = parsed.GetLeftPart(UriPartial.Authority);

        return string.IsNullOrEmpty(origin) ? url.TrimEnd('/') : origin;
    }

    private static string Join(string baseUrl, string path) =>
        $"{baseUrl.TrimEnd('/')}/{path.TrimStart('/')}";
}
