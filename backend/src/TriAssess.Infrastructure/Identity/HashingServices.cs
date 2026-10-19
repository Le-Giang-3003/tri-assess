using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Identity;

namespace TriAssess.Infrastructure.Identity;

/// <summary>
/// Hash mật khẩu bằng <see cref="PasswordHasher{TUser}"/> của ASP.NET Core.
/// </summary>
/// <remarks>
/// NFR-06 yêu cầu dùng thư viện, không tự cài thuật toán hash. Mặc định của
/// <see cref="PasswordHasher{TUser}"/> là PBKDF2-HMAC-SHA512 với 100 000 vòng và salt riêng
/// cho từng mật khẩu — đó là câu trả lời cho câu hỏi mẫu của hướng dẫn 1.1 §6.2
/// *"Mật khẩu người dùng được lưu như thế nào?"*.
/// </remarks>
public sealed class AspNetPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(null!, password);

    /// <summary>
    /// Kiểm mật khẩu. Trả <c>false</c> thay vì ném exception — handler quyết định biến nó thành
    /// lỗi gì, vì FR-AUTH-04 gộp mọi nguyên nhân thành một mã duy nhất.
    /// </summary>
    public bool Verify(string hash, string password)
    {
        if (string.IsNullOrEmpty(hash)) return false;

        try
        {
            var result = _hasher.VerifyHashedPassword(null!, hash, password);
            return result is PasswordVerificationResult.Success
                or PasswordVerificationResult.SuccessRehashNeeded;
        }
        catch (FormatException)
        {
            // Hash trong database không đúng định dạng — coi như không khớp. Xảy ra khi dùng
            // hash giả để cân bằng thời gian xử lý ở FR-AUTH-04.
            return false;
        }
    }
}

/// <summary>
/// Sinh và hash token dạng chuỗi đối chiếu: refresh token và token đặt lại mật khẩu.
/// </summary>
/// <remarks>
/// Hash bằng SHA-256 chứ không bằng <see cref="PasswordHasher{TUser}"/> là CÓ CHỦ Ý:
/// token đã có 256 bit entropy nên không cần hàm chậm để chống brute force, và việc TRA token
/// theo hash cần một hash tất định (PasswordHasher dùng salt ngẫu nhiên nên không tra được).
/// </remarks>
public sealed class Sha256SecureTokenService : ISecureTokenService
{
    private const int TokenByteLength = 32;

    public string GenerateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(TokenByteLength);

        // base64url: an toàn khi nằm trong URL của link đặt lại mật khẩu.
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <summary>SHA-256 dạng hex thường, 64 ký tự — đúng kiểu cột <c>TokenHash char(64)</c>.</summary>
    public string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}

/// <summary>Nguồn thời gian thật.</summary>
public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
