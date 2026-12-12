using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Infrastructure.Ai;

namespace TriAssess.Application.UnitTests.Ai;

/// <summary>
/// FR-AI-02 · Trích nội dung tài liệu đã niêm phong để gửi cho nhà cung cấp LLM, và BR-34 · một
/// file không đọc được KHÔNG phải lỗi hệ thống.
/// </summary>
/// <remarks>
/// <para>
/// <b>Hợp đồng được nghiệm thu ở đây là "không bao giờ ném".</b> Nếu một file hỏng làm
/// <c>DocumentTextExtractor</c> ném, cả lần chạy AI thành <c>Failed</c> vì một tài liệu, trong khi
/// những tài liệu còn lại vẫn trả lời được phần của chúng.
/// </para>
/// <para>
/// <b>Lớp này KHÔNG lọc dữ liệu cá nhân</b> — đó là việc của <c>AiPromptBuilder.Scrub</c>
/// (NFR-26), và có một test dưới đây giữ đúng ranh giới đó: một ngày ai thêm phép lọc vào
/// Infrastructure thì hệ thống có hai chỗ lọc và chúng sẽ lệch nhau.
/// </para>
/// </remarks>
public sealed class DocumentTextExtractorTests
{
    private readonly FakeArtifactStore _store = new();

    private DocumentTextExtractor Extractor() =>
        new(_store, NullLogger<DocumentTextExtractor>.Instance);

    // ── .docx ────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Docx_duoc_trich_theo_tung_doan()
    {
        var key = await SaveAsync(
            DocxBytes("1. Giới thiệu", "Hệ thống quản lý đánh giá đồ án.", "2. Phạm vi"),
            ".docx");

        var text = await Extractor().ExtractAsync(key, ".docx", 10_000, default);

        Assert.NotNull(text);
        Assert.Contains("1. Giới thiệu", text);
        Assert.Contains("Hệ thống quản lý đánh giá đồ án.", text);

        // Mỗi đoạn một dòng, không dán liền: Body.InnerText sẽ cho "…đồ án.2. Phạm vi" và model
        // đọc sai cấu trúc tài liệu.
        Assert.DoesNotContain("đồ án.2. Phạm vi", text);
        Assert.Contains("\n", text);
    }

    [Fact]
    public async Task Docx_dai_bi_cat_dung_maxChars()
    {
        var longParagraph = new string('a', 500);
        var key = await SaveAsync(DocxBytes(longParagraph, longParagraph, longParagraph), ".docx");

        var text = await Extractor().ExtractAsync(key, ".docx", 120, default);

        Assert.NotNull(text);
        Assert.True(text!.Length <= 120, $"Trích {text.Length} ký tự, vượt trần 120.");
    }

    [Fact]
    public async Task Docx_hong_tra_null_va_khong_nem()
    {
        // Byte rác mang đuôi .docx: đúng cái mà NFR-07 chặn ở đường tải lên, nhưng một file lưu từ
        // kỳ trước vẫn có thể hỏng vì lý do khác (đĩa lỗi, chép dở).
        var key = await SaveAsync([0x50, 0x4B, 0x03, 0x04, 0xFF, 0xFF, 0xFF], ".docx");

        var text = await Extractor().ExtractAsync(key, ".docx", 10_000, default);

        Assert.Null(text);
    }

    // ── .md và .pdf ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Md_duoc_doc_va_cat_theo_maxChars()
    {
        var key = await SaveAsync(
            Encoding.UTF8.GetBytes("# Report\n" + new string('b', 300)), ".md");

        var text = await Extractor().ExtractAsync(key, ".md", 50, default);

        Assert.NotNull(text);
        Assert.True(text!.Length <= 50, $"Trích {text.Length} ký tự, vượt trần 50.");
        Assert.StartsWith("# Report", text);
    }

    [Fact]
    public async Task Pdf_hong_tra_null_va_khong_nem()
    {
        // Không dựng được một .pdf hợp lệ mà không kéo thêm thư viện SINH pdf, nên phần được
        // nghiệm thu ở đây là nhánh lỗi — nhánh duy nhất có thể làm cả lần chạy AI thất bại.
        var key = await SaveAsync(
            Encoding.ASCII.GetBytes("%PDF-1.7 nhưng phần còn lại là rác"), ".pdf");

        var text = await Extractor().ExtractAsync(key, ".pdf", 10_000, default);

        Assert.Null(text);
    }

    // ── Định dạng không trích được, và đầu vào không dùng được ───────────────────

    [Theory]
    [InlineData(".pptx")]
    [InlineData(".xlsx")]
    [InlineData(".zip")]
    [InlineData(null)]
    public async Task Dinh_dang_khong_trich_duoc_tra_null(string? extension)
    {
        var key = await SaveAsync(DocxBytes("Nội dung thật"), extension ?? ".bin");

        var text = await Extractor().ExtractAsync(key, extension, 10_000, default);

        // Trả null chứ không ném, và cũng không cố đoán định dạng theo nội dung: BR-34 biến
        // "không có căn cứ" thành quan sát Unavailable, còn một phép đoán sai thì thành một con số
        // mà không ai kiểm lại được.
        Assert.Null(text);
    }

    [Fact]
    public async Task Duoi_file_khong_phan_biet_chu_hoa_chu_thuong()
    {
        var key = await SaveAsync(DocxBytes("Giới thiệu"), ".docx");

        var text = await Extractor().ExtractAsync(key, ".DOCX", 10_000, default);

        Assert.NotNull(text);
        Assert.Contains("Giới thiệu", text);
    }

    [Fact]
    public async Task File_khong_con_tren_kho_tra_null_va_khong_nem()
    {
        var text = await Extractor()
            .ExtractAsync("202611/khong-ton-tai.docx", ".docx", 10_000, default);

        Assert.Null(text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Khoa_luu_tru_rong_tra_null(string storageKey)
    {
        var text = await Extractor().ExtractAsync(storageKey, ".docx", 10_000, default);

        Assert.Null(text);
    }

    [Fact]
    public async Task MaxChars_bang_khong_tra_null()
    {
        var key = await SaveAsync(DocxBytes("Nội dung"), ".docx");

        // Xảy ra thật khi hạn mức tổng của một lần chạy đã bị các tài liệu trước dùng hết
        // (AiOptions.MaxTotalDocumentChars) — tài liệu còn lại phải đi tiếp như một file không đọc
        // được, không phải một lỗi.
        var text = await Extractor().ExtractAsync(key, ".docx", 0, default);

        Assert.Null(text);
    }

    [Fact]
    public async Task Tai_lieu_rong_tra_null_chu_khong_tra_chuoi_rong()
    {
        var key = await SaveAsync(DocxBytes("   ", "\t"), ".docx");

        // Chuỗi rỗng đi vào prompt sẽ thành "tài liệu này không có gì" — khác hẳn "hệ thống không
        // đọc được tài liệu này". Hai thứ đó phải nói khác nhau với model.
        var text = await Extractor().ExtractAsync(key, ".docx", 10_000, default);

        Assert.Null(text);
    }

    // ── NFR-26 · ranh giới: lớp này KHÔNG lọc ────────────────────────────────────

    [Fact]
    public async Task Khong_tu_loc_du_lieu_ca_nhan_viec_do_la_cua_AiPromptBuilder()
    {
        var key = await SaveAsync(
            DocxBytes("Liên hệ sinhvien@fpt.edu.vn, SE170001 phụ trách."), ".docx");

        var text = await Extractor().ExtractAsync(key, ".docx", 10_000, default);

        // Trả về THÔ là đúng hợp đồng: AiPromptBuilder.Scrub là chỗ DUY NHẤT thực hiện NFR-26, và
        // nó test được mà không cần đọc file nào. Hai chỗ lọc là hai chỗ sẽ lệch nhau.
        Assert.NotNull(text);
        Assert.Contains("sinhvien@fpt.edu.vn", text);
        Assert.Contains("SE170001", text);
    }

    // ── Helper ───────────────────────────────────────────────────────────────────

    private async Task<string> SaveAsync(byte[] bytes, string extension)
    {
        var stored = await _store.SaveAsync(new MemoryStream(bytes), extension, default);

        return stored.StorageKey;
    }

    /// <summary>Dựng một <c>.docx</c> hợp lệ trong bộ nhớ, mỗi tham số là một đoạn.</summary>
    private static byte[] DocxBytes(params string[] paragraphs)
    {
        var stream = new MemoryStream();

        using (var document = WordprocessingDocument.Create(
            stream, WordprocessingDocumentType.Document))
        {
            var body = new Body();

            foreach (var paragraph in paragraphs)
            {
                body.AppendChild(new Paragraph(new Run(
                    new Text(paragraph) { Space = SpaceProcessingModeValues.Preserve })));
            }

            document.AddMainDocumentPart().Document = new Document(body);
        }

        return stream.ToArray();
    }
}
