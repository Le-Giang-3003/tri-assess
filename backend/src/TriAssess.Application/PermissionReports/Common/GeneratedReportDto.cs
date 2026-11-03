using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.PermissionReports.Common;

/// <summary>
/// Một lần xuất báo cáo phân quyền (FR-USR-06) — trả bởi lệnh tạo, poll trạng thái và danh sách.
/// </summary>
public sealed record GeneratedReportDto
{
    public required int Id { get; init; }

    /// <summary><c>Queued</c> · <c>Running</c> · <c>Succeeded</c> · <c>Failed</c>.</summary>
    public required string Status { get; init; }

    /// <summary><c>Xlsx</c> hoặc <c>Csv</c>.</summary>
    public required string Format { get; init; }

    public int? TermId { get; init; }
    public int? RoundId { get; init; }
    public int? TeamId { get; init; }
    public string? Role { get; init; }

    /// <summary>Tên file — chỉ có khi <c>Succeeded</c>.</summary>
    public string? FileName { get; init; }

    /// <summary>Lý do lỗi — chỉ có khi <c>Failed</c>.</summary>
    public string? ErrorMessage { get; init; }

    public int? GeneratedByUserId { get; init; }
    public string? GeneratedByEmail { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
}

/// <summary>Map <c>GeneratedReports</c> → <see cref="GeneratedReportDto"/>.</summary>
public static class GeneratedReportMapping
{
    public static GeneratedReportDto ToDto(GeneratedReport report, string? generatedByEmail) =>
        ToDto(report, PermissionReportParameters.FromJson(report.Parameters!), generatedByEmail);

    public static GeneratedReportDto ToDto(
        GeneratedReport report, PermissionReportParameters parameters, string? generatedByEmail) => new()
    {
        Id = report.Id,
        Status = report.Status,
        Format = parameters.Format,
        TermId = parameters.TermId,
        RoundId = parameters.RoundId,
        TeamId = parameters.TeamId,
        Role = parameters.Role,
        FileName = report.FileName,
        ErrorMessage = report.ErrorMessage,
        GeneratedByUserId = report.GeneratedByUserId,
        GeneratedByEmail = generatedByEmail,
        CreatedAt = report.CreatedAt,
        CompletedAt = report.CompletedAt,
    };

    /// <summary>MIME type theo phần mở rộng — chỉ hai loại mà exporter sinh ra.</summary>
    public static string ContentTypeOf(string fileName) =>
        fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
            ? "text/csv"
            : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
}
