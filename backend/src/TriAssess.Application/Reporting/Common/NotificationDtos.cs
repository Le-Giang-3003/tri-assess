namespace TriAssess.Application.Reporting.Common;

/// <summary>
/// FR-RPT-04 · Một thông báo trong ứng dụng, như người nhận thấy nó.
/// </summary>
/// <remarks>
/// <b>Không có <c>userId</c>.</b> Mọi endpoint của FR-RPT-04 là <c>+self</c>, nên người nhận luôn là
/// người đang gọi; trả thêm id của chính họ chỉ mời frontend viết logic so sánh không cần thiết.
/// </remarks>
public sealed record NotificationDto
{
    public required int Id { get; init; }

    /// <summary>Một giá trị của <c>NotificationTypes</c> — frontend chọn icon và nhóm theo field này.</summary>
    public required string Type { get; init; }

    public required string Title { get; init; }

    public string? Body { get; init; }

    /// <summary>Đường dẫn TƯƠNG ĐỐI của frontend, hoặc <c>null</c> khi thông báo không dẫn đi đâu.</summary>
    public string? LinkUrl { get; init; }

    public required bool IsRead { get; init; }

    public required DateTime CreatedAt { get; init; }

    public DateTime? ReadAt { get; init; }
}

/// <summary>FR-RPT-04 · Số thông báo chưa đọc — cho chỉ số trên chuông.</summary>
public sealed record UnreadNotificationCountDto
{
    public required int Unread { get; init; }
}
