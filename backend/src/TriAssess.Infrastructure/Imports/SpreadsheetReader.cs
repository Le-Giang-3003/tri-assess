using ClosedXML.Excel;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Infrastructure.Imports;

/// <summary>
/// Đọc <c>.xlsx</c> bằng ClosedXML và <c>.csv</c> bằng một parser nhỏ — hiện thực của
/// <see cref="ISpreadsheetReader"/>.
/// </summary>
/// <remarks>
/// <para>
/// Nhận cả CSV vì file phòng đào tạo gửi không phải lúc nào cũng là Excel, và CSV là định dạng mà
/// mọi công cụ đều xuất được. Cả hai đường đi qua CÙNG một hình dạng
/// <see cref="SpreadsheetTable"/>, nên tầng Application không biết file gốc là gì.
/// </para>
/// <para>
/// Parser CSV tự viết thay vì thêm một package nữa: nó phải xử lý đúng ba thứ — dấu phẩy trong ô
/// có ngoặc kép, ngoặc kép thoát bằng <c>""</c>, và xuống dòng trong ô có ngoặc kép. Ba thứ đó
/// gọn hơn một dependency mới.
/// </para>
/// </remarks>
public sealed class SpreadsheetReader : ISpreadsheetReader
{
    public SpreadsheetTable Read(Stream content, string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        return extension switch
        {
            ".xlsx" => ReadExcel(content),
            ".csv" => ReadCsv(content),
            _ => throw new UnsupportedMediaTypeException(
                $"Phần mở rộng {(string.IsNullOrEmpty(extension) ? "(không có)" : extension)} "
                + "không được hỗ trợ. Chỉ nhận .xlsx và .csv."),
        };
    }

    /// <summary>
    /// Đọc sheet ĐẦU TIÊN. Dòng đầu tiên có dữ liệu là dòng tiêu đề.
    /// </summary>
    /// <remarks>
    /// Dùng <c>RangeUsed()</c> chứ không <c>LastRowUsed()</c>: file Excel do người dùng lưu thường
    /// có hàng nghìn dòng "đã dùng" nhưng rỗng ở cuối, và đọc theo dòng sẽ sinh ra hàng nghìn dòng
    /// lỗi "thiếu giá trị".
    /// </remarks>
    private static SpreadsheetTable ReadExcel(Stream content)
    {
        using var workbook = new XLWorkbook(content);
        var worksheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new BadRequestException(
                ErrorCodes.ImportFileEmpty, "File không có dữ liệu", "File Excel không có sheet nào.");

        var range = worksheet.RangeUsed();
        if (range is null) return new SpreadsheetTable([], []);

        var rows = range.RowsUsed().ToList();
        if (rows.Count == 0) return new SpreadsheetTable([], []);

        var headerRow = rows[0];
        var headers = headerRow.Cells()
            .Select(cell => SpreadsheetColumns.Normalize(cell.GetString()))
            .ToList();

        var dataRows = new List<SpreadsheetRow>(rows.Count - 1);

        foreach (var row in rows.Skip(1))
        {
            var cells = new Dictionary<string, string>(headers.Count);

            for (var index = 0; index < headers.Count; index++)
            {
                if (headers[index].Length == 0) continue;

                // Cell(1) là ô đầu của range, nên cột thứ index là index + 1.
                cells[headers[index]] = row.Cell(index + 1).GetString();
            }

            if (cells.Values.All(string.IsNullOrWhiteSpace)) continue;

            // RowNumber() là số dòng THẬT trong sheet, đúng thứ người dùng thấy trong Excel.
            dataRows.Add(new SpreadsheetRow(row.WorksheetRow().RowNumber(), cells));
        }

        return new SpreadsheetTable(headers, dataRows);
    }

    private static SpreadsheetTable ReadCsv(Stream content)
    {
        using var reader = new StreamReader(content, leaveOpen: true);
        var text = reader.ReadToEnd();
        var lines = ParseCsv(text);

        if (lines.Count == 0) return new SpreadsheetTable([], []);

        var headers = lines[0].Select(SpreadsheetColumns.Normalize).ToList();
        var dataRows = new List<SpreadsheetRow>(lines.Count - 1);

        for (var lineIndex = 1; lineIndex < lines.Count; lineIndex++)
        {
            var fields = lines[lineIndex];
            if (fields.All(string.IsNullOrWhiteSpace)) continue;

            var cells = new Dictionary<string, string>(headers.Count);

            for (var index = 0; index < headers.Count; index++)
            {
                if (headers[index].Length == 0) continue;
                cells[headers[index]] = index < fields.Count ? fields[index] : string.Empty;
            }

            // +1 vì dòng tiêu đề là dòng 1 trong cách đếm của người dùng.
            dataRows.Add(new SpreadsheetRow(lineIndex + 1, cells));
        }

        return new SpreadsheetTable(headers, dataRows);
    }

    /// <summary>
    /// Parse CSV theo RFC 4180 ở mức đủ dùng: ô có ngoặc kép giữ được dấu phẩy và dấu xuống dòng,
    /// <c>""</c> là một dấu ngoặc kép.
    /// </summary>
    private static List<List<string>> ParseCsv(string text)
    {
        var rows = new List<List<string>>();
        var fields = new List<string>();
        var field = new System.Text.StringBuilder();
        var inQuotes = false;

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];

            if (inQuotes)
            {
                if (character != '"')
                {
                    field.Append(character);
                    continue;
                }

                // "" bên trong ô có ngoặc kép là một dấu ngoặc kép, không phải kết thúc ô.
                if (index + 1 < text.Length && text[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                    continue;
                }

                inQuotes = false;
                continue;
            }

            switch (character)
            {
                case '"':
                    inQuotes = true;
                    break;

                case ',':
                    fields.Add(field.ToString());
                    field.Clear();
                    break;

                case '\r':
                    break;

                case '\n':
                    fields.Add(field.ToString());
                    field.Clear();
                    rows.Add([.. fields]);
                    fields.Clear();
                    break;

                default:
                    field.Append(character);
                    break;
            }
        }

        // Dòng cuối không kết thúc bằng ký tự xuống dòng.
        if (field.Length > 0 || fields.Count > 0)
        {
            fields.Add(field.ToString());
            rows.Add([.. fields]);
        }

        return rows;
    }
}
