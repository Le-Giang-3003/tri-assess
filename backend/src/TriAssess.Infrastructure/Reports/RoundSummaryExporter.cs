using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Reporting.Common;

namespace TriAssess.Infrastructure.Reports;

/// <summary>
/// FR-RPT-02 · Kết xuất bản tổng hợp mốc — <c>.xlsx</c> bằng ClosedXML, <c>.csv</c> bằng tay.
/// </summary>
/// <remarks>
/// <para>
/// Excel có ba sheet: <b>Kết luận</b> (một dòng mỗi nhóm), <b>Mục cần xử lý</b> (một dòng mỗi mục) và
/// <b>Thông tin</b> (phạm vi và thời điểm xuất). Sheet thứ ba có vì file này rời khỏi hệ thống —
/// nó phải tự nói nó là bản tổng hợp của mốc nào, kỳ nào, chụp lúc nào.
/// </para>
/// <para>
/// CSV ghi hai bảng nối tiếp, cách nhau một dòng trống và một dòng tiêu đề <c># Mục cần xử lý</c> —
/// cùng quy ước với <see cref="PermissionReportExporter"/>. Có BOM UTF-8 để Excel mở đúng tiếng Việt.
/// </para>
/// </remarks>
public sealed class RoundSummaryExporter : IRoundSummaryExporter
{
    private static readonly string[] TeamHeaders =
    [
        "Mã nhóm", "Tên nhóm", "Kết luận cuối", "Kết luận hiệu lực", "Ghi chú kết luận",
        "Hạn sửa (UTC)", "Kết quả theo dõi", "Công bố lúc (UTC)", "Công bố muộn",
        "Mục bắt buộc", "Mục bắt buộc chưa xong", "Nhận định xung đột", "Điểm tổng TB",
    ];

    private static readonly string[] ActionItemHeaders =
    [
        "Mã nhóm", "Mã mục", "Mức", "Tiêu đề", "Hạn (UTC)", "Trạng thái", "Nhận định", "Ghi chú kiểm",
    ];

    public ExportedFile Export(RoundSummaryDto summary, string format)
    {
        var baseName = $"round-summary-{summary.RoundId}-{summary.GeneratedAt:yyyyMMdd-HHmm}";

        return format == ReportExportFormats.Csv
            ? new ExportedFile($"{baseName}.csv", "text/csv", ExportCsv(summary))
            : new ExportedFile(
                $"{baseName}.xlsx",
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ExportXlsx(summary));
    }

    private static IEnumerable<string?[]> TeamValues(RoundSummaryDto summary) =>
        summary.Teams.Select(t => new[]
        {
            t.ProjectCode,
            t.TeamName,
            t.FinalOutcome,
            t.EffectiveOutcome,
            t.OutcomeNote,
            Date(t.RevisionDueAt),
            t.FollowUpResult,
            Date(t.PublishedAt),
            t.PublishedLate ? "Có" : "Không",
            t.MandatoryActionItems.ToString(CultureInfo.InvariantCulture),
            t.OpenMandatoryActionItems.ToString(CultureInfo.InvariantCulture),
            t.ConflictClaims.ToString(CultureInfo.InvariantCulture),
            t.AverageTotalScore?.ToString("0.##", CultureInfo.InvariantCulture),
        });

    private static IEnumerable<string?[]> ActionItemValues(RoundSummaryDto summary) =>
        summary.ActionItems.Select(a => new[]
        {
            a.ProjectCode, a.Code, a.Priority, a.Title,
            Date(a.DueAt), a.Status, a.ClaimCode, a.VerificationNote,
        });

    private static byte[] ExportXlsx(RoundSummaryDto summary)
    {
        using var workbook = new XLWorkbook();

        WriteSheet(workbook, "Kết luận", TeamHeaders, TeamValues(summary));
        WriteSheet(workbook, "Mục cần xử lý", ActionItemHeaders, ActionItemValues(summary));

        var info = workbook.Worksheets.Add("Thông tin");
        var infoRows = new (string Label, string? Value)[]
        {
            ("Mốc", summary.RoundName),
            ("Kỳ", summary.TermCode),
            ("Chế độ kết luận", summary.OutcomeMode),
            ("Số nhóm đã công bố", summary.Teams.Count.ToString(CultureInfo.InvariantCulture)),
            ("Số mục cần xử lý", summary.ActionItems.Count.ToString(CultureInfo.InvariantCulture)),
            ("Xuất lúc (UTC)", summary.GeneratedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)),
        };

        for (var i = 0; i < infoRows.Length; i++)
        {
            info.Cell(i + 1, 1).Value = infoRows[i].Label;
            info.Cell(i + 1, 2).Value = infoRows[i].Value ?? string.Empty;
        }

        info.Column(1).Style.Font.Bold = true;
        info.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }

    private static void WriteSheet(
        XLWorkbook workbook, string name, string[] headers, IEnumerable<string?[]> rows)
    {
        var sheet = workbook.Worksheets.Add(name);

        for (var c = 0; c < headers.Length; c++) sheet.Cell(1, c + 1).Value = headers[c];

        sheet.Row(1).Style.Font.Bold = true;

        var r = 2;

        foreach (var row in rows)
        {
            for (var c = 0; c < row.Length; c++) sheet.Cell(r, c + 1).Value = row[c] ?? string.Empty;
            r++;
        }

        // Bảng có tiêu đề để người đọc lọc ngay được — mục đích chính của bản tổng hợp là tra cứu.
        if (r > 2) sheet.Range(1, 1, r - 1, headers.Length).CreateTable();

        sheet.Columns().AdjustToContents();
    }

    private static byte[] ExportCsv(RoundSummaryDto summary)
    {
        var builder = new StringBuilder();

        builder.AppendLine($"# Tổng hợp mốc: {summary.RoundName} ({summary.TermCode})");
        builder.AppendLine(
            $"# Xuất lúc (UTC): {summary.GeneratedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}");
        builder.AppendLine();

        AppendCsvTable(builder, TeamHeaders, TeamValues(summary));
        builder.AppendLine();
        builder.AppendLine("# Mục cần xử lý");
        AppendCsvTable(builder, ActionItemHeaders, ActionItemValues(summary));

        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(builder.ToString());
    }

    private static void AppendCsvTable(
        StringBuilder builder, string[] headers, IEnumerable<string?[]> rows)
    {
        builder.AppendLine(string.Join(',', headers.Select(CsvCell)));

        foreach (var row in rows) builder.AppendLine(string.Join(',', row.Select(CsvCell)));
    }

    /// <summary>Bọc ô CSV theo RFC 4180 — dấu phẩy, dấu ngoặc kép và xuống dòng đều phải thoát.</summary>
    private static string CsvCell(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var needsQuotes = value.Contains(',') || value.Contains('"')
            || value.Contains('\n') || value.Contains('\r');

        return needsQuotes ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }

    private static string? Date(DateTime? value) =>
        value?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
