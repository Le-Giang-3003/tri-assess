using System.Globalization;
using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.Triangulation.Queries;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Infrastructure.Reports;

/// <summary>
/// FR-TRI-09, FR-TRI-13 · Biên bản và bảng yêu cầu chỉnh sửa ra <c>.docx</c>, phiếu điểm ra <c>.xlsx</c>.
/// </summary>
/// <remarks>
/// Mọi giờ in ra là giờ Việt Nam và có ghi rõ: tệp rời khỏi hệ thống nên không còn frontend nào đổi
/// múi giờ hộ người đọc.
/// </remarks>
public sealed class DecisionDocumentExporter : IDecisionDocumentExporter
{
    public ExportedFile ExportMinutes(DecisionDocumentDto document, IReadOnlyList<RevisionSheetItem> items)
    {
        var body = new Body(
            Line($"BIÊN BẢN {document.RoundName.ToUpperInvariant()}", bold: true, size: 32),
            Line($"Nhóm: {document.TeamCode}"),
            Line(document.PublishedAt is null
                ? "Trạng thái: CHƯA CÔNG BỐ — bản này chưa có hiệu lực"
                : $"Công bố lúc: {VietnamTime(document.PublishedAt)}"),
            Line($"Phiên bản khung đánh giá: {document.FrameworkVersion}"));

        if (document.FinalOutcome is not null)
        {
            body.Append(Line($"Kết luận: {OutcomeLabel(document.FinalOutcome)}", bold: true));

            // BR-30 · kết luận hiệu lực chỉ khác khi nhóm không hoàn thành sửa đổi đúng hạn.
            if (document.EffectiveOutcome is not null && document.EffectiveOutcome != document.FinalOutcome)
            {
                body.Append(Line($"Kết luận hiệu lực: {OutcomeLabel(document.EffectiveOutcome)}", bold: true));
            }
        }

        if (document.RevisionDueAt is not null)
        {
            body.Append(Line($"Hạn sửa: {VietnamTime(document.RevisionDueAt)}"));
        }

        body.Append(Line("Nội dung biên bản", bold: true, size: 26));

        var minutes = string.IsNullOrWhiteSpace(document.Minutes)
            ? ["(Không có nội dung.)"]
            : document.Minutes.ReplaceLineEndings("\n").Split('\n');

        foreach (var line in minutes) body.Append(Line(line));

        if (items.Count > 0)
        {
            body.Append(Line("Bảng yêu cầu chỉnh sửa", bold: true, size: 26));
            body.Append(RevisionTable(items));
        }

        using var stream = new MemoryStream();

        using (var file = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            file.AddMainDocumentPart().Document = new Document(body);
        }

        return new ExportedFile(
            $"bien-ban-{document.TeamCode}-{document.DecisionId}.docx",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            stream.ToArray());
    }

    public ExportedFile ExportScoreSheet(
        string teamCode, string roundName, DateTime? publishedAt, DefenseScoreAggregateDto sheet)
    {
        using var workbook = new XLWorkbook();
        var page = workbook.Worksheets.Add("Phiếu điểm");

        page.Cell(1, 1).Value = $"Phiếu điểm {roundName} — nhóm {teamCode}";
        page.Cell(2, 1).Value = $"Công bố lúc: {VietnamTime(publishedAt)}";
        page.Cell(3, 1).Value = "Ngưỡng đạt:";
        if (sheet.PassScoreThreshold is { } threshold) page.Cell(3, 2).Value = threshold;
        page.Cell(4, 1).Value = $"Công thức: {sheet.ScoreFormulaVersion}";
        page.Cell(1, 1).Style.Font.Bold = true;

        const int headerRow = 6;

        // Cột theo thứ tự thành phần của khung, đã sắp ở ScoreSheetReader.
        var components = sheet.Students
            .SelectMany(s => s.Components)
            .DistinctBy(c => c.ScoreComponentId)
            .ToList();

        string[] headers =
        [
            "Mã sinh viên", "Họ tên",
            .. components.Select(c => string.Create(
                CultureInfo.InvariantCulture, $"{c.Code} ({c.WeightPercent:0.##}%)")),
            "Tổng", "Kết quả", "Thành phần dưới điểm sàn",
        ];

        for (var i = 0; i < headers.Length; i++) page.Cell(headerRow, i + 1).Value = headers[i];
        page.Row(headerRow).Style.Font.Bold = true;

        var row = headerRow + 1;

        foreach (var student in sheet.Students)
        {
            page.Cell(row, 1).Value = student.StudentCode;
            page.Cell(row, 2).Value = student.FullName;

            for (var i = 0; i < components.Count; i++)
            {
                var score = student.Components
                    .FirstOrDefault(c => c.ScoreComponentId == components[i].ScoreComponentId)?.AverageScore;

                if (score is not null) page.Cell(row, 3 + i).Value = score.Value;
            }

            var next = 3 + components.Count;
            if (student.TotalScore is { } total) page.Cell(row, next).Value = total;
            page.Cell(row, next + 1).Value = OutcomeLabel(student.FinalResult);
            page.Cell(row, next + 2).Value = string.Join(", ", student.ComponentsBelowFloor);
            row++;
        }

        page.Columns().AdjustToContents(headerRow);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return new ExportedFile(
            $"phieu-diem-{teamCode}.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            stream.ToArray());
    }

    private static Table RevisionTable(IReadOnlyList<RevisionSheetItem> items)
    {
        var table = new Table(new TableProperties(
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4 },
                new LeftBorder { Val = BorderValues.Single, Size = 4 },
                new BottomBorder { Val = BorderValues.Single, Size = 4 },
                new RightBorder { Val = BorderValues.Single, Size = 4 },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4 },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4 })),
            // Schema bắt buộc có lưới cột; thiếu nó thì Word có thể báo tệp hỏng.
            new TableGrid(Enumerable.Range(0, 5).Select(_ => new GridColumn())));

        table.Append(Row(bold: true, "Mã", "Mức", "Nội dung", "Hạn", "Trạng thái"));

        foreach (var item in items)
        {
            var content = string.IsNullOrWhiteSpace(item.Description)
                ? item.Title
                : $"{item.Title} — {item.Description}";

            table.Append(Row(
                bold: false,
                item.Code,
                item.Priority == ActionItemPriorities.Mandatory ? "Bắt buộc" : "Nên làm",
                content,
                VietnamTime(item.DueAt),
                StatusLabel(item.Status)));
        }

        return table;
    }

    private static TableRow Row(bool bold, params string[] cells) =>
        new(cells.Select(text => new TableCell(Line(text, bold))));

    private static Paragraph Line(string text, bool bold = false, int? size = null)
    {
        var properties = new RunProperties();
        if (bold) properties.Append(new Bold());
        if (size is not null) properties.Append(new FontSize { Val = size.Value.ToString(CultureInfo.InvariantCulture) });

        return new Paragraph(new Run(
            properties, new Text(Printable(text)) { Space = SpaceProcessingModeValues.Preserve }));
    }

    /// <summary>Bỏ ký tự điều khiển mà XML cấm: dán từ Word/PDF hay kèm chúng, và một ký tự làm hỏng cả tệp.</summary>
    private static string Printable(string text) =>
        new(text.Where(c => c == '\t' || !char.IsControl(c)).ToArray());

    private static string OutcomeLabel(string? outcome) => outcome switch
    {
        null => string.Empty,
        MilestoneOutcomes.Pass => "Đạt",
        MilestoneOutcomes.PassWithRevisions => "Đạt, phải sửa",
        MilestoneOutcomes.RetakeDefense2 => "Bảo vệ lại ở Hội đồng 2",
        MilestoneOutcomes.Redo => "Làm lại",
        _ => outcome,
    };

    private static string StatusLabel(string status) => status switch
    {
        ActionItemStatuses.Open => "Chưa làm",
        ActionItemStatuses.Submitted => "Đã nộp, chờ kiểm",
        ActionItemStatuses.Verified => "Đã kiểm đạt",
        ActionItemStatuses.Rejected => "Phải làm lại",
        _ => status,
    };

    private static string VietnamTime(DateTime? utc) =>
        utc is null
            ? "—"
            : $"{utc.Value.AddHours(7).ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture)} (giờ Việt Nam)";
}
