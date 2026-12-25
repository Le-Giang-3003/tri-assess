using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.Triangulation.Queries;

namespace TriAssess.Application.Common.Abstractions;

/// <summary>Kết xuất tài liệu của một quyết định ra tệp (FR-TRI-09, FR-TRI-13).</summary>
/// <remarks>
/// Có interface vì hiện thực cần thư viện Open XML và ClosedXML của hạ tầng — cùng lý do với
/// <see cref="ITraceabilityMatrixExporter"/>.
/// </remarks>
public interface IDecisionDocumentExporter
{
    /// <summary>Biên bản, kết luận và bảng yêu cầu chỉnh sửa — <c>.docx</c>.</summary>
    ExportedFile ExportMinutes(DecisionDocumentDto document, IReadOnlyList<RevisionSheetItem> items);

    /// <summary>Phiếu điểm đã chụp lúc công bố — <c>.xlsx</c>.</summary>
    ExportedFile ExportScoreSheet(
        string teamCode, string roundName, DateTime? publishedAt, DefenseScoreAggregateDto sheet);
}
