namespace TriAssess.Domain.Common;

/// <summary>
/// Bảng được đánh dấu [audit] trong Database Design: có <see cref="CreatedAt"/> và
/// <see cref="UpdatedAt"/> do interceptor của Infrastructure tự điền, handler không gán tay.
/// </summary>
public interface IAuditable
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}
