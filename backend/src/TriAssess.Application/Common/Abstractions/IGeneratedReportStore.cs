namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Giữ FILE mà job xuất sinh ra (<c>GeneratedReports.StorageKey</c>) — FR-USR-06 và các báo cáo
/// của RPT, OBS, TRI về sau.
/// </summary>
/// <remarks>
/// Kho riêng, không dùng chung với file import hay file minh chứng: đây là file HỆ THỐNG sinh ra, dựng
/// lại được bất cứ lúc nào từ database, nên khi deploy nó không cần chung chính sách sao lưu với
/// minh chứng. Có interface vì hiện thực phụ thuộc hạ tầng lưu trữ (CLAUDE.md §2.4 điều kiện (a)).
/// </remarks>
public interface IGeneratedReportStore
{
    /// <summary>Lưu nội dung và trả về <c>StorageKey</c>.</summary>
    /// <param name="extension">Phần mở rộng do hệ thống chọn (ví dụ <c>.xlsx</c>), kèm dấu chấm.</param>
    Task<string> SaveAsync(byte[] content, string extension, CancellationToken cancellationToken);

    /// <summary>Mở lại file đã lưu. Người gọi chịu trách nhiệm dispose.</summary>
    /// <exception cref="FileNotFoundException">Không còn file ứng với khoá này.</exception>
    Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken);
}
