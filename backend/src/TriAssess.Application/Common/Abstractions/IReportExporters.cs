using TriAssess.Application.Reporting.Common;

namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// FR-RPT-02 · Kết xuất bản tổng hợp mốc ra <c>.xlsx</c> hoặc <c>.csv</c>.
/// </summary>
/// <remarks>
/// Có interface cùng lý do với <see cref="IPermissionReportExporter"/>: hiện thực dùng ClosedXML của
/// hạ tầng, và test của FR-RPT-02 kiểm NỘI DUNG (<see cref="RoundSummaryDto"/>) chứ không mở file
/// nhị phân ra đọc lại.
/// </remarks>
public interface IRoundSummaryExporter
{
    /// <param name="format">Một giá trị của <see cref="ReportExportFormats"/>.</param>
    ExportedFile Export(RoundSummaryDto summary, string format);
}

/// <summary>
/// FR-RPT-05 · Kết xuất bộ dữ liệu nghiên cứu đã ẩn danh ra <c>.xlsx</c> hoặc <c>.csv</c>.
/// </summary>
/// <remarks>
/// Hiện thực PHẢI ghi cả báo cáo loại trừ vào file: đặc tả nói <i>"excluded lines are counted in the
/// accompanying report"</i>, và "accompanying" nghĩa là đi CÙNG file dữ liệu — một con số nằm ở
/// response API sẽ mất ngay khi file được gửi cho người khác.
/// </remarks>
public interface IResearchDatasetExporter
{
    /// <param name="format">Một giá trị của <see cref="ReportExportFormats"/>.</param>
    ExportedFile Export(ResearchDatasetDto dataset, string format);
}
