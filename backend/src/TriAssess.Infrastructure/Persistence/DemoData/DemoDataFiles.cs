using System.Globalization;
using System.IO.Compression;
using System.Text;
using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace TriAssess.Infrastructure.Persistence.DemoData;

/// <summary>
/// Sinh file THẬT, mở được, cho bộ dữ liệu UAT — để nút "Tải" trên mọi màn hình trả về một tài liệu đọc
/// được thay vì 404. Nội dung chỉ là khung tiêu đề của từng loại báo cáo.
/// </summary>
internal static class DemoDataFiles
{
    /// <summary>Tài liệu Word: một tiêu đề và các đoạn văn.</summary>
    public static byte[] Docx(string title, IEnumerable<string> paragraphs)
    {
        using var stream = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var main = doc.AddMainDocumentPart();
            var body = new Body();
            body.Append(new Paragraph(new Run(new RunProperties(new Bold(), new FontSize { Val = "32" }), new Text(title))));
            foreach (var text in paragraphs)
                body.Append(new Paragraph(new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve })));
            main.Document = new Document(body);
            main.Document.Save();
        }
        return stream.ToArray();
    }

    /// <summary>
    /// PDF một trang, phông Helvetica chuẩn. Phông chuẩn của PDF không có dấu tiếng Việt nên chữ được bỏ dấu.
    /// </summary>
    public static byte[] Pdf(string title, IEnumerable<string> lines)
    {
        static string Escape(string s) =>
            DemoDataCatalog.Ascii(s).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

        var content = new StringBuilder();
        content.Append("BT /F1 18 Tf 56 780 Td (").Append(Escape(title)).Append(") Tj ET\n");
        var y = 748;
        foreach (var line in lines)
        {
            content.Append(CultureInfo.InvariantCulture, $"BT /F1 11 Tf 56 {y} Td (").Append(Escape(line)).Append(") Tj ET\n");
            y -= 18;
        }

        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {Encoding.ASCII.GetByteCount(content.ToString())} >>\nstream\n{content}endstream",
        };

        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(pdf.ToString()));
            pdf.Append(CultureInfo.InvariantCulture, $"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }
        var xref = Encoding.ASCII.GetByteCount(pdf.ToString());
        pdf.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) pdf.Append(CultureInfo.InvariantCulture, $"{offset:D10} 00000 n \n");
        pdf.Append(CultureInfo.InvariantCulture, $"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    /// <summary>Bảng theo dõi tiến độ: một dòng mỗi task, kèm người phụ trách và trạng thái.</summary>
    public static byte[] TrackingXlsx(string projectName, IReadOnlyList<string> members, IReadOnlyList<string> tasks)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Tiến độ");
        sheet.Cell(1, 1).Value = projectName;
        sheet.Cell(1, 1).Style.Font.Bold = true;
        string[] header = ["#", "Công việc", "Phụ trách", "Trạng thái", "Ước lượng (giờ)"];
        for (var c = 0; c < header.Length; c++) sheet.Cell(3, c + 1).Value = header[c];
        sheet.Row(3).Style.Font.Bold = true;
        for (var i = 0; i < tasks.Count; i++)
        {
            sheet.Cell(4 + i, 1).Value = i + 1;
            sheet.Cell(4 + i, 2).Value = tasks[i];
            sheet.Cell(4 + i, 3).Value = members[i % members.Count];
            sheet.Cell(4 + i, 4).Value = i % 4 == 3 ? "Đang làm" : "Xong";
            sheet.Cell(4 + i, 5).Value = 6 + (i * 3) % 10;
        }
        sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>Gói mã nguồn: README và một file khởi động.</summary>
    public static byte[] SourceZip(string projectName, string repository)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(zip, "README.md", $"# {projectName}\n\nMã nguồn đầy đủ ở https://github.com/{repository}.\n");
            Write(zip, "src/Program.cs", "Console.WriteLine(\"Hello, TriAssess!\");\n");
        }
        return stream.ToArray();

        static void Write(ZipArchive zip, string path, string text)
        {
            using var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false));
            writer.Write(text);
        }
    }

    /// <summary>Kịch bản demo dạng Markdown: mỗi workflow một mục.</summary>
    public static byte[] DemoScript(string projectName, IEnumerable<(string Code, string Title, string Expected)> workflows)
    {
        var md = new StringBuilder($"# Kịch bản demo — {projectName}\n");
        foreach (var (code, title, expected) in workflows)
            md.Append(CultureInfo.InvariantCulture, $"\n## {code} · {title}\n\n**Kết quả mong đợi:** {expected}\n");
        return Encoding.UTF8.GetBytes(md.ToString());
    }
}
