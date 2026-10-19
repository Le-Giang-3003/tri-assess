namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Hash và kiểm mật khẩu dự phòng. Implementation bọc <c>PasswordHasher&lt;T&gt;</c> của
/// ASP.NET Core — NFR-06 yêu cầu dùng thư viện, không tự cài thuật toán hash.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>
    /// Kiểm mật khẩu. Trả <c>false</c> khi không khớp, KHÔNG ném exception — handler quyết định
    /// biến nó thành lỗi gì (FR-AUTH-04 gộp mọi nguyên nhân thành một mã).
    /// </summary>
    bool Verify(string hash, string password);
}

/// <summary>
/// Sinh và hash token dạng chuỗi đối chiếu (refresh token, token đặt lại mật khẩu).
/// </summary>
/// <remarks>
/// Hai token này KHÔNG phải JWT: chúng là chuỗi ngẫu nhiên, và database chỉ lưu SHA-256 của
/// chúng (NFR-06). Hash bằng SHA-256 chứ không bằng PasswordHasher là CÓ CHỦ Ý — token đã có
/// đủ entropy nên không cần chống brute force bằng hàm chậm, và việc tra token theo hash cần
/// một hash tất định.
/// </remarks>
public interface ISecureTokenService
{
    /// <summary>Sinh một token ngẫu nhiên an toàn, dạng base64url.</summary>
    string GenerateToken();

    /// <summary>SHA-256 của token, 64 ký tự hex thường — đúng kiểu cột <c>TokenHash char(64)</c>.</summary>
    string HashToken(string token);
}
