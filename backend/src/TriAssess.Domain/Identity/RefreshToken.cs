namespace TriAssess.Domain.Identity;

/// <summary>
/// Refresh token xoay vòng cho phiên JWT. Bảng kỹ thuật — không có API nào phơi nó ra.
/// </summary>
/// <remarks>
/// Phục vụ: FR-AUTH-02, NFR-06.
/// <para>
/// <see cref="ReplacedByTokenId"/> là thứ cho phép phát hiện token bị đánh cắp: một token đã
/// được xoay vòng (đã có người thay thế) mà vẫn được gửi lên nghĩa là có hai bên đang giữ
/// cùng một token — khi đó THU HỒI CẢ CHUỖI, không chỉ token đó.
/// </para>
/// </remarks>
public class RefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }

    /// <summary>SHA-256 của token. Chuỗi thô KHÔNG BAO GIỜ được lưu (NFR-06).</summary>
    public string TokenHash { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Khác <c>null</c> nghĩa là đã bị thu hồi — do đăng xuất, do xoay vòng, hoặc do đổi mật khẩu.</summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>Token đã thay thế token này khi xoay vòng. Dùng để phát hiện dùng lại.</summary>
    public int? ReplacedByTokenId { get; set; }

    public User User { get; set; } = null!;
    public RefreshToken? ReplacedByToken { get; set; }

    /// <summary>Đã bị thu hồi hoặc đã được xoay vòng.</summary>
    public bool IsRevoked => RevokedAt.HasValue;

    /// <summary>Đã bị xoay vòng — tức có một token khác thay thế nó.</summary>
    public bool IsRotated => ReplacedByTokenId.HasValue;

    /// <summary>Còn dùng được tại thời điểm <paramref name="utcNow"/>: chưa thu hồi và chưa hết hạn.</summary>
    public bool IsUsable(DateTime utcNow) => !IsRevoked && ExpiresAt > utcNow;

    /// <summary>Thu hồi token. Gọi lại nhiều lần không đổi gì thêm (idempotent).</summary>
    public void Revoke(DateTime utcNow)
    {
        RevokedAt ??= utcNow;
    }
}
