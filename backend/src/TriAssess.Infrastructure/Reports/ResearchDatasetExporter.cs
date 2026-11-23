using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Reporting.Common;

namespace TriAssess.Infrastructure.Reports;

/// <summary>
/// FR-RPT-05 · Kết xuất bộ dữ liệu nghiên cứu đã ẩn danh.
/// </summary>
/// <remarks>
/// <para>
/// Hai sheet, và sheet thứ hai BẮT BUỘC: <b>Dữ liệu</b> (một dòng mỗi nhận định) và <b>Loại trừ</b>
/// (đã bỏ bao nhiêu dòng, vì sao). Đặc tả nói <i>"excluded lines are counted in the accompanying
/// report"</i> — nếu con số đó chỉ nằm ở response API thì nó mất ngay khi file được chuyển cho người
/// khác, và người đọc không còn cách nào biết bộ dữ liệu có bị lệch chọn mẫu hay không.
/// </para>
/// <para>
/// <b>Không ô nào trong file này chứa tên, email, mã sinh viên hay mã nhóm.</b> Việc ẩn danh đã làm ở
/// <c>ResearchDatasetBuilder</c>; exporter chỉ ghi ra, nên nó cố tình KHÔNG có đường nào đọc thêm dữ
/// liệu — mọi thứ nó biết đến từ <see cref="ResearchDatasetDto"/>.
/// </para>
/// </remarks>
public sealed class ResearchDatasetExporter : IResearchDatasetExporter
{
    private static readonly string[] DataHeaders =
    [
        "Bút danh nhóm", "Bút danh SV", "Loại mốc", "Mã nhận định", "Nhóm nhận định",
        "Trụ Internal", "Trụ Industry", "Trụ External", "External ban đầu", "External đã đổi",
        "Số trụ", "Trạng thái đồng thuận", "Độ lệch", "Giá trị cuối", "Nguồn giá trị cuối",
        "Kết luận nhận định", "Thiếu bằng chứng", "AI xác nhận", "Độ tin AI",
        "Mã khung", "Phiên bản khung", "Commit niêm phong", "Phiên bản prompt", "Model AI",
        "Phiên bản thuật toán",
    ];

    public ExportedFile Export(ResearchDatasetDto dataset, string format)
    {
        var baseName = $"research-dataset-{dataset.GeneratedAt:yyyyMMdd-HHmm}";

        return format == ReportExportFormats.Csv
            ? new ExportedFile($"{baseName}.csv", "text/csv", ExportCsv(dataset))
            : new ExportedFile(
                $"{baseName}.xlsx",
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ExportXlsx(dataset));
    }

    private static IEnumerable<string?[]> DataValues(ResearchDatasetDto dataset) =>
        dataset.Rows.Select(r => new[]
        {
            r.TeamPseudonym,
            r.StudentPseudonym,
            r.MilestoneType,
            r.ClaimCode,
            r.ClaimCategory,
            Number(r.InternalValue),
            Number(r.IndustryValue),
            Number(r.ExternalValue),
            Number(r.ExternalInitialValue),
            r.ExternalChangedAfterReveal ? "Có" : "Không",
            r.SourceCount.ToString(CultureInfo.InvariantCulture),
            r.AgreementStatus,
            Number(r.Spread),
            Number(r.FinalValue),
            r.FinalValueSource,
            r.Verdict,
            r.InsufficientEvidence ? "Có" : "Không",
            r.AiConfirmed is null ? null : r.AiConfirmed.Value ? "Có" : "Không",
            Number(r.AiConfidence),
            r.FrameworkCode,
            r.FrameworkVersion.ToString(CultureInfo.InvariantCulture),
            r.SealedCommitSha,
            r.AiPromptVersion,
            r.AiModel,
            r.AlgorithmVersion,
        });

    private static (string Label, string Value)[] ExclusionRows(ResearchDatasetDto dataset)
    {
        var e = dataset.Excluded;

        return
        [
            ("Dòng trong phạm vi", Int(e.CandidateRows)),
            ("Dòng đã xuất", Int(e.ExportedRows)),
            ("Dòng bỏ vì thiếu đồng ý nghiên cứu", Int(e.ExcludedMissingConsent)),
            ("Số người chưa đồng ý", Int(e.PeopleWithoutConsent)),
            ("Số nhóm bị bỏ hoàn toàn", Int(e.TeamsFullyExcluded)),
            ("Phạm vi — kỳ", dataset.TermCode ?? "(mọi kỳ)"),
            ("Phạm vi — mốc", dataset.RoundName ?? "(mọi mốc)"),
            ("Xuất lúc (UTC)",
                dataset.GeneratedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)),
        ];
    }

    private static byte[] ExportXlsx(ResearchDatasetDto dataset)
    {
        using var workbook = new XLWorkbook();

        var data = workbook.Worksheets.Add("Dữ liệu");

        for (var c = 0; c < DataHeaders.Length; c++) data.Cell(1, c + 1).Value = DataHeaders[c];

        data.Row(1).Style.Font.Bold = true;

        var r = 2;

        foreach (var row in DataValues(dataset))
        {
            for (var c = 0; c < row.Length; c++) data.Cell(r, c + 1).Value = row[c] ?? string.Empty;
            r++;
        }

        if (r > 2) data.Range(1, 1, r - 1, DataHeaders.Length).CreateTable();

        data.Columns().AdjustToContents();

        var exclusions = workbook.Worksheets.Add("Loại trừ");
        var exclusionRows = ExclusionRows(dataset);

        for (var i = 0; i < exclusionRows.Length; i++)
        {
            exclusions.Cell(i + 1, 1).Value = exclusionRows[i].Label;
            exclusions.Cell(i + 1, 2).Value = exclusionRows[i].Value;
        }

        exclusions.Column(1).Style.Font.Bold = true;
        exclusions.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }

    private static byte[] ExportCsv(ResearchDatasetDto dataset)
    {
        var builder = new StringBuilder();

        // Báo cáo loại trừ đi TRƯỚC dữ liệu trong CSV: nó là thứ người đọc phải thấy để biết bộ dữ
        // liệu này đại diện cho bao nhiêu phần của thực tế.
        builder.AppendLine("# Loại trừ");

        foreach (var (label, value) in ExclusionRows(dataset))
        {
            builder.AppendLine($"{CsvCell(label)},{CsvCell(value)}");
        }

        builder.AppendLine();
        builder.AppendLine("# Dữ liệu");
        builder.AppendLine(string.Join(',', DataHeaders.Select(CsvCell)));

        foreach (var row in DataValues(dataset))
        {
            builder.AppendLine(string.Join(',', row.Select(CsvCell)));
        }

        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(builder.ToString());
    }

    private static string CsvCell(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var needsQuotes = value.Contains(',') || value.Contains('"')
            || value.Contains('\n') || value.Contains('\r');

        return needsQuotes ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }

    private static string? Number(decimal? value) =>
        value?.ToString("0.####", CultureInfo.InvariantCulture);

    private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
