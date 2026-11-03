using TriAssess.Application.PermissionReports.Common;

namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Kết xuất báo cáo phân quyền ra <c>.xlsx</c> hoặc <c>.csv</c> (FR-USR-06).
/// </summary>
/// <remarks>
/// Có interface cùng lý do với <see cref="ITraceabilityMatrixExporter"/>: hiện thực dùng ClosedXML
/// của hạ tầng, và test của FR-USR-06 kiểm NỘI DUNG báo cáo chứ không kiểm byte của file.
/// </remarks>
public interface IPermissionReportExporter
{
    /// <param name="format">Một giá trị của <see cref="PermissionReportFormats"/>.</param>
    ExportedFile Export(PermissionReportDto report, string format);
}
