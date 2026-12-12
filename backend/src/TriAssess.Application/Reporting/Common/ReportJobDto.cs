using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Reporting.Common;

/// <summary>
/// FR-RPT-02, FR-RPT-05 · Trạng thái một lần xuất của RPT.
/// </summary>
/// <remarks>
/// <para>
/// <b>DTO riêng, không dùng lại <c>GeneratedReportDto</c> của FR-USR-06.</b> DTO đó mang bộ lọc của
/// báo cáo phân quyền (<c>role</c>, <c>termId</c>, <c>roundId</c>, <c>teamId</c>) ngay trong hợp
/// đồng; nhồi hai bộ tham số khác nhau vào một DTO sẽ cho frontend một hình dạng mà nửa số field
/// luôn <c>null</c>, và không ai đọc được field nào thuộc lần xuất nào. Hai bảng chung một bảng
/// database (<c>GeneratedReports</c>) không bắt buộc chúng chung một hợp đồng API.
/// </para>
/// <para>
/// <c>parameters</c> là JSON nguyên văn của <c>GeneratedReports.Parameters</c>, để frontend hiện lại
/// đúng phạm vi mà người dùng đã chọn mà không cần RPT thêm một field cho mỗi bộ lọc mới.
/// </para>
/// </remarks>
public sealed record ReportJobDto
{
    public required int Id { get; init; }

    /// <summary><c>RoundSummary</c> hoặc <c>ResearchDataset</c>.</summary>
    public required string ReportType { get; init; }

    /// <summary><c>Queued</c> · <c>Running</c> · <c>Succeeded</c> · <c>Failed</c>.</summary>
    public required string Status { get; init; }

    /// <summary><c>Xlsx</c> hoặc <c>Csv</c>.</summary>
    public required string Format { get; init; }

    /// <summary>JSON phạm vi của lần xuất, như đã lưu.</summary>
    public string? Parameters { get; init; }

    public int? RoundId { get; init; }

    /// <summary>Tên file — chỉ có khi <c>Succeeded</c>.</summary>
    public string? FileName { get; init; }

    /// <summary>Lý do lỗi — chỉ có khi <c>Failed</c>.</summary>
    public string? ErrorMessage { get; init; }

    public int? GeneratedByUserId { get; init; }

    public required DateTime CreatedAt { get; init; }

    public DateTime? CompletedAt { get; init; }
}

/// <summary>Map <c>GeneratedReports</c> → <see cref="ReportJobDto"/> cho hai lần xuất của RPT.</summary>
public static class ReportJobMapping
{
    public static ReportJobDto ToDto(GeneratedReport report, string format) => new()
    {
        Id = report.Id,
        ReportType = report.ReportType,
        Status = report.Status,
        Format = format,
        Parameters = report.Parameters,
        RoundId = report.RoundId,
        FileName = report.FileName,
        ErrorMessage = report.ErrorMessage,
        GeneratedByUserId = report.GeneratedByUserId,
        CreatedAt = report.CreatedAt,
        CompletedAt = report.CompletedAt,
    };

    /// <summary>
    /// Đọc <c>format</c> ra khỏi JSON tham số — hai loại báo cáo lưu nó dưới cùng tên field.
    /// </summary>
    /// <remarks>
    /// Đọc từ <c>Parameters</c> chứ không suy từ phần mở rộng của <c>FileName</c>: dòng ở
    /// <c>Queued</c> chưa có tên file, nhưng client vẫn cần biết nó đang xuất định dạng nào.
    /// </remarks>
    public static string FormatOf(GeneratedReport report)
    {
        if (string.IsNullOrWhiteSpace(report.Parameters)) return ReportExportFormats.Xlsx;

        try
        {
            return report.ReportType == GeneratedReportTypes.RoundSummary
                ? RoundSummaryParameters.FromJson(report.Parameters).Format
                : ResearchDatasetParameters.FromJson(report.Parameters).Format;
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidOperationException)
        {
            // Một dòng cũ có JSON không đọc được không được làm cả danh sách lần xuất hỏng.
            return ReportExportFormats.Xlsx;
        }
    }

    /// <summary>MIME type theo phần mở rộng — chỉ hai loại mà hai exporter sinh ra.</summary>
    public static string ContentTypeOf(string fileName) =>
        fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
            ? "text/csv"
            : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
}
