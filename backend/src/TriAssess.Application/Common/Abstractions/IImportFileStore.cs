namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Giữ lại FILE GỐC của mỗi lần import (FR-ACD-02, FR-ACD-06).
/// </summary>
/// <remarks>
/// <para>
/// Vì sao phải giữ: bảng <c>ImportBatches</c> ghi được "dòng 12 lỗi vì thiếu mã sinh viên", nhưng
/// khi có tranh chấp — <i>"tôi đã gửi đúng danh sách"</i> — câu trả lời chỉ nằm trong chính file
/// đã nạp. Database Design §3.2 vì vậy đặt <c>StorageKey</c> là <c>NOT NULL</c>.
/// </para>
/// <para>
/// Có interface vì hiện thực phụ thuộc hạ tầng lưu trữ (đĩa cục bộ bây giờ, blob storage khi
/// deploy) — đúng điều kiện (a) của CLAUDE.md §2.4.
/// </para>
/// </remarks>
public interface IImportFileStore
{
    /// <summary>Lưu file và trả về <c>StorageKey</c> để đọc lại về sau.</summary>
    Task<string> SaveAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken);

    /// <summary>
    /// Mở lại file đã lưu. Người gọi chịu trách nhiệm dispose.
    /// </summary>
    /// <exception cref="FileNotFoundException">Không còn file ứng với khoá này.</exception>
    Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken);
}
