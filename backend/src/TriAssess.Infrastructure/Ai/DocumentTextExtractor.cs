using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using UglyToad.PdfPig;

namespace TriAssess.Infrastructure.Ai;

/// <summary>
/// Trích văn bản của tài liệu minh chứng đã lưu — <c>.docx</c>, <c>.pdf</c> và <c>.md</c>
/// (FR-AI-02).
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-AI-02 · Quy tắc: BR-34 · NFR-26 (lọc dữ liệu cá nhân do <c>AiPromptBuilder</c> làm
/// SAU khi nhận văn bản từ lớp này).
/// </para>
/// <para>
/// <b>Lớp này KHÔNG BAO GIỜ ném</b> — hợp đồng của <see cref="IDocumentTextExtractor"/>. File mất,
/// file hỏng, định dạng lạ, package trích lỗi: tất cả trả <c>null</c> và ghi log mức Warning. Một
/// file hỏng không được phép làm cả lần chạy AI thất bại, vì những tài liệu còn lại vẫn trả lời
/// được phần của chúng và BR-34 lo phần thiếu.
/// </para>
/// <para>
/// <b>Ba định dạng được trích, ba định dạng không.</b> <c>.pptx</c>, <c>.xlsx</c> và <c>.zip</c>
/// trả <c>null</c> có chủ ý: slide và bảng tính không có mạch văn để đối chiếu với tài liệu đặc
/// tả, còn một file <c>.zip</c> thì không biết trong đó là gì. Thêm chúng sau này chỉ cần thêm một
/// nhánh <c>case</c>, không đổi hợp đồng nào.
/// </para>
/// <para>
/// <b>Cắt theo <c>maxChars</c> NGAY TRONG lúc đọc</b>, không đọc hết rồi cắt: một Report 3 vài
/// trăm trang nạp hết vào bộ nhớ chỉ để bỏ đi phần lớn là phí, và nó cũng không vào nổi cửa sổ
/// ngữ cảnh của model.
/// </para>
/// </remarks>
public sealed class DocumentTextExtractor(
    IArtifactStore artifactStore,
    ILogger<DocumentTextExtractor> logger) : IDocumentTextExtractor
{
    /// <inheritdoc />
    public async Task<string?> ExtractAsync(
        string storageKey,
        string? extension,
        int maxChars,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(storageKey) || maxChars <= 0) return null;

        var normalizedExtension = extension?.Trim().ToLowerInvariant();

        if (normalizedExtension is not (".docx" or ".pdf" or ".md")) return null;

        try
        {
            await using var stored = await artifactStore.OpenAsync(storageKey, cancellationToken);

            // .docx và .pdf đều cần stream TUA LẠI ĐƯỢC (cả hai đọc mục lục ở cuối file trước).
            // Hợp đồng của IArtifactStore không hứa điều đó, nên chép vào bộ nhớ khi cần thay vì
            // tin vào hiện thực đang dùng.
            await using var seekable = await EnsureSeekableAsync(stored, cancellationToken);

            var text = normalizedExtension switch
            {
                ".docx" => ExtractDocx(seekable, maxChars),
                ".pdf" => ExtractPdf(seekable, maxChars, cancellationToken),
                _ => await ExtractPlainAsync(seekable, maxChars, cancellationToken),
            };

            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Hệ thống đang dừng, không phải file hỏng: để nó đi lên cho người gọi huỷ cả lần chạy.
            throw;
        }
        catch (Exception ex)
        {
            // KHÔNG đưa nội dung file vào log: tài liệu của nhóm có thể chứa dữ liệu cá nhân mà
            // NFR-26 đang chặn ở đường gửi ra ngoài — một bản sao trong log là cùng một rò rỉ.
            logger.LogWarning(
                ex,
                "Không trích được nội dung tài liệu {Extension} (khoá lưu trữ {StorageKey}); "
                + "kiểm của AI dựa trên tài liệu này sẽ không có căn cứ (BR-34).",
                normalizedExtension,
                storageKey);

            return null;
        }
    }

    /// <summary>Bảo đảm stream tua lại được; chép vào bộ nhớ nếu không.</summary>
    private static async Task<Stream> EnsureSeekableAsync(
        Stream source,
        CancellationToken cancellationToken)
    {
        if (source.CanSeek)
        {
            source.Position = 0;
            return source;
        }

        var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        return buffer;
    }

    /// <summary>
    /// Văn bản của một <c>.docx</c>, nối theo từng đoạn.
    /// </summary>
    /// <remarks>
    /// Đi theo <see cref="Paragraph"/> chứ không lấy <c>Body.InnerText</c> một lần: <c>InnerText</c>
    /// dán mọi đoạn thành MỘT dòng liền, nên câu cuối của mục này nhập vào tiêu đề của mục sau và
    /// model đọc sai cấu trúc tài liệu. Mỗi đoạn một dòng giữ được mạch mục lục.
    /// </remarks>
    private static string ExtractDocx(Stream stream, int maxChars)
    {
        using var document = WordprocessingDocument.Open(stream, isEditable: false);

        var body = document.MainDocumentPart?.Document?.Body;
        if (body is null) return string.Empty;

        var builder = new StringBuilder();

        foreach (var paragraph in body.Descendants<Paragraph>())
        {
            if (!AppendLine(builder, paragraph.InnerText, maxChars)) break;
        }

        return builder.ToString();
    }

    /// <summary>Văn bản của một <c>.pdf</c>, theo thứ tự trang.</summary>
    private static string ExtractPdf(
        Stream stream,
        int maxChars,
        CancellationToken cancellationToken)
    {
        using var document = PdfDocument.Open(stream);

        var builder = new StringBuilder();

        foreach (var page in document.GetPages())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!AppendLine(builder, page.Text, maxChars)) break;
        }

        return builder.ToString();
    }

    /// <summary>
    /// Văn bản của một file text thuần (<c>.md</c>), đọc tối đa <paramref name="maxChars"/>.
    /// </summary>
    private static async Task<string> ExtractPlainAsync(
        Stream stream,
        int maxChars,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(
            stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        var buffer = new char[maxChars];
        var read = await reader.ReadBlockAsync(buffer, cancellationToken);

        return new string(buffer, 0, read).Trim();
    }

    /// <summary>
    /// Thêm một dòng vào kết quả; trả <c>false</c> khi đã đủ <paramref name="maxChars"/>.
    /// </summary>
    /// <remarks>
    /// Gộp khoảng trắng liên tiếp thành một: bảng và khung trong <c>.docx</c> / <c>.pdf</c> sinh ra
    /// hàng loạt tab và dấu cách, mỗi cụm đó là một token thật mà model phải trả tiền để đọc một
    /// thứ không mang nghĩa gì.
    /// </remarks>
    private static bool AppendLine(StringBuilder builder, string? line, int maxChars)
    {
        if (builder.Length >= maxChars) return false;

        if (string.IsNullOrWhiteSpace(line)) return true;

        var collapsed = CollapseWhitespace(line);
        if (collapsed.Length == 0) return true;

        var remaining = maxChars - builder.Length;

        if (collapsed.Length > remaining)
        {
            builder.Append(collapsed, 0, remaining);
            return false;
        }

        builder.Append(collapsed).Append('\n');

        return builder.Length < maxChars;
    }

    /// <summary>Gộp mọi chuỗi khoảng trắng thành một dấu cách và bỏ khoảng trắng hai đầu.</summary>
    private static string CollapseWhitespace(string value)
    {
        var builder = new StringBuilder(value.Length);
        var previousWasWhitespace = false;

        foreach (var character in value)
        {
            if (char.IsWhiteSpace(character))
            {
                previousWasWhitespace = true;
                continue;
            }

            if (previousWasWhitespace && builder.Length > 0) builder.Append(' ');

            previousWasWhitespace = false;
            builder.Append(character);
        }

        return builder.ToString();
    }
}
