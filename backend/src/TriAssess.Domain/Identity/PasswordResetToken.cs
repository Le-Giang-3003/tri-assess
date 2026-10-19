namespace TriAssess.Domain.Identity;

/// <summary>
/// Link đặt lại mật khẩu, dùng MỘT LẦN, hiệu lực 30 phút. Bảng kỹ thuật — không có API nào phơi nó ra.
/// </summary>
/// <remarks>Phục vụ: FR-AUTH-05.</remarks>
public class PasswordResetToken
{
    public int Id { get; set; }
    public int UserId { get; set; }

    /// <summary>SHA-256 của token đã gửi qua email. Chuỗi thô KHÔNG BAO GIỜ được lưu.</summary>
    public string TokenHash { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    /// <summary>Khác <c>null</c> nghĩa là đã dùng — không dùng lại được.</summary>
    public DateTime? UsedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;

    /// <summary>Còn dùng được: chưa dùng và chưa hết hạn.</summary>
    public bool IsUsable(DateTime utcNow) => !UsedAt.HasValue && ExpiresAt > utcNow;

    /// <summary>Đánh dấu đã dùng.</summary>
    public void MarkUsed(DateTime utcNow) => UsedAt = utcNow;
}
