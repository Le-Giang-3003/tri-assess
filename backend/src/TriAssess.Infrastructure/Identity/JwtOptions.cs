using System.ComponentModel.DataAnnotations;

namespace TriAssess.Infrastructure.Identity;

/// <summary>Cấu hình phát và kiểm access token, bind từ section <c>Jwt</c>.</summary>
/// <remarks>
/// <see cref="SigningKey"/> là SECRET: chỉ đặt ở biến môi trường, user-secrets hoặc
/// <c>appsettings.Development.json</c> (đã gitignore). KHÔNG BAO GIỜ commit (NFR-08).
/// </remarks>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required(AllowEmptyStrings = false, ErrorMessage = "Jwt:Issuer là bắt buộc.")]
    public string Issuer { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = false, ErrorMessage = "Jwt:Audience là bắt buộc.")]
    public string Audience { get; set; } = string.Empty;

    /// <summary>Khoá ký HS256. Tối thiểu 32 byte — ngắn hơn thì thuật toán từ chối.</summary>
    [Required(AllowEmptyStrings = false, ErrorMessage = "Jwt:SigningKey là bắt buộc.")]
    [MinLength(32, ErrorMessage = "Jwt:SigningKey phải dài ít nhất 32 ký tự để ký HS256.")]
    public string SigningKey { get; set; } = string.Empty;
}
