using System.Text;
using ClosedXML.Excel;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.PermissionReports.Common;

namespace TriAssess.Infrastructure.Reports;

/// <summary>
/// Kết xuất báo cáo phân quyền (FR-USR-06) — <c>.xlsx</c> bằng ClosedXML, <c>.csv</c> bằng tay.
/// </summary>
/// <remarks>
/// <para>
/// Excel có bốn sheet: <b>Theo người</b> (mỗi người một dòng — đọc cho nhanh), <b>Phân quyền</b> (bảng
/// phẳng, mỗi cặp người × vai một dòng, để lọc và đúng FR-USR-06), <b>Xung đột</b> (thứ cần sửa trước buổi)
/// và <b>Thông tin</b> (phạm vi và thời điểm xuất — file rời khỏi hệ thống thì phải tự nói nó là gì).
/// </para>
/// <para>
/// CSV chỉ có một bảng nên hai phần được ghi nối tiếp, cách nhau một dòng trống và một dòng tiêu đề
/// <c># Xung đột</c>. Có BOM UTF-8 để Excel mở đúng tiếng Việt.
/// </para>
/// </remarks>
public sealed class PermissionReportExporter : IPermissionReportExporter
{
    private static readonly string[] RowHeaders =
    [
        "Email", "Họ tên", "Mã", "Tài khoản hoạt động", "Loại", "Role / vai",
        "Kỳ", "Mã nhóm", "Mốc", "Hội đồng", "Ngày cấp (UTC)",
    ];

    private static readonly string[] PersonHeaders =
    [
        "Email", "Họ tên", "Mã", "Tài khoản hoạt động", "Role tài khoản", "Thành viên nhóm", "GVHD nhóm", "Hội đồng",
    ];

    private static readonly string[] ConflictHeaders =
    [
        "Loại xung đột", "Mô tả", "Email", "Họ tên", "Mã nhóm", "Mốc", "Hội đồng", "Vai", "Mong đợi", "Thực tế",
    ];

    public ExportedFile Export(PermissionReportDto report, string format)
    {
        var baseName = $"permission-report-{report.GeneratedAt:yyyyMMdd-HHmm}";

        return format == PermissionReportFormats.Csv
            ? new ExportedFile($"{baseName}.csv", "text/csv", ExportCsv(report))
            : new ExportedFile(
                $"{baseName}.xlsx",
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ExportXlsx(report));
    }

    private static IEnumerable<string?[]> RowValues(PermissionReportDto report) =>
        report.Rows.Select(r => new[]
        {
            r.Email, r.FullName, r.PersonCode, r.IsActive ? "Có" : "Không", r.Kind, r.Role,
            r.TermCode, r.ProjectCode, r.RoundName, r.CouncilCode, r.GrantedAt?.ToString("yyyy-MM-dd HH:mm"),
        });

    /// <summary>
    /// Gộp bảng phẳng về một dòng mỗi người: một email có thể giữ nhiều vai (vừa GVHD vừa hội đồng...) nên
    /// bảng phẳng lặp email trên nhiều dòng và nhìn như bị trùng. Dòng ở đây chỉ để đọc, không thay bảng phẳng.
    /// </summary>
    public static IEnumerable<string?[]> PersonValues(PermissionReportDto report) =>
        report.Rows.GroupBy(r => r.UserId).Select(g =>
        {
            var first = g.First();
            string Join(string kind, Func<PermissionReportRowDto, string> text) =>
                string.Join("; ", g.Where(r => r.Kind == kind).Select(text).Distinct());

            return new[]
            {
                first.Email, first.FullName, first.PersonCode, first.IsActive ? "Có" : "Không",
                Join(PermissionAssignmentKinds.AccountRole, r => r.Role),
                Join(PermissionAssignmentKinds.TeamMember, r => $"{r.ProjectCode} ({r.Role})"),
                Join(PermissionAssignmentKinds.TeamSupervisor, r => $"{r.ProjectCode} ({r.Role})"),
                Join(PermissionAssignmentKinds.CouncilMember, r => $"{r.CouncilCode} · {r.RoundName} ({r.Role})"),
            };
        });

    private static IEnumerable<string?[]> ConflictValues(PermissionReportDto report) =>
        report.Conflicts.Select(c => new[]
        {
            c.Type, c.Detail, c.Email, c.FullName, c.ProjectCode, c.RoundName, c.CouncilCode, c.CouncilRole,
            c.ExpectedCount?.ToString(), c.ActualCount?.ToString(),
        });

    private static byte[] ExportXlsx(PermissionReportDto report)
    {
        using var workbook = new XLWorkbook();

        WriteTable(workbook.Worksheets.Add("Theo người"), PersonHeaders, PersonValues(report));
        WriteTable(workbook.Worksheets.Add("Phân quyền"), RowHeaders, RowValues(report));
        WriteTable(workbook.Worksheets.Add("Xung đột"), ConflictHeaders, ConflictValues(report));

        var info = workbook.Worksheets.Add("Thông tin");
        var filter = report.Filter;
        (string Label, string Value)[] lines =
        [
            ("Thời điểm xuất (UTC)", report.GeneratedAt.ToString("yyyy-MM-dd HH:mm:ss")),
            ("Kỳ (id)", filter.TermId?.ToString() ?? "Tất cả"),
            ("Mốc (id)", filter.RoundId?.ToString() ?? "Tất cả"),
            ("Nhóm (id)", filter.TeamId?.ToString() ?? "Tất cả"),
            ("Role", filter.Role ?? "Tất cả"),
            ("Số dòng phân quyền", report.Rows.Count.ToString()),
            ("Số xung đột", report.Conflicts.Count.ToString()),
        ];

        for (var i = 0; i < lines.Length; i++)
        {
            info.Cell(i + 1, 1).Value = lines[i].Label;
            info.Cell(i + 1, 1).Style.Font.Bold = true;
            info.Cell(i + 1, 2).Value = lines[i].Value;
        }

        info.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteTable(IXLWorksheet sheet, string[] headers, IEnumerable<string?[]> values)
    {
        for (var column = 0; column < headers.Length; column++)
        {
            sheet.Cell(1, column + 1).Value = headers[column];
            sheet.Cell(1, column + 1).Style.Font.Bold = true;
        }

        var row = 2;
        foreach (var line in values)
        {
            // Gán giá trị chuỗi (không phải FormulaA1) nên tên bắt đầu bằng "=" không thành công thức.
            for (var column = 0; column < line.Length; column++) sheet.Cell(row, column + 1).Value = line[column];
            row++;
        }

        sheet.SheetView.FreezeRows(1);
        sheet.RangeUsed()?.SetAutoFilter();
        sheet.Columns().AdjustToContents();
    }

    private static byte[] ExportCsv(PermissionReportDto report)
    {
        var csv = new StringBuilder();

        AppendLine(csv, RowHeaders);
        foreach (var line in RowValues(report)) AppendLine(csv, line);

        csv.AppendLine();
        csv.AppendLine("# Xung đột");
        AppendLine(csv, ConflictHeaders);
        foreach (var line in ConflictValues(report)) AppendLine(csv, line);

        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())];
    }

    private static void AppendLine(StringBuilder csv, IEnumerable<string?> values) =>
        csv.AppendLine(string.Join(",", values.Select(Escape)));

    /// <summary>
    /// Trích dẫn theo RFC 4180, và chặn CSV injection: họ tên đến từ file import, một ô bắt đầu bằng
    /// <c>= + - @</c> sẽ thành công thức khi Admin mở file bằng Excel.
    /// </summary>
    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        if (value[0] is '=' or '+' or '-' or '@' or '\t' or '\r') value = "'" + value;

        return value.IndexOfAny([',', '"', '\n', '\r']) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}
