namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Đọc NỘI DUNG văn bản của một file minh chứng đã lưu, để <c>AiPromptBuilder</c> gửi cho nhà cung
/// cấp LLM (FR-AI-02).
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-AI-02 · Quy tắc: BR-34 · NFR-26 (việc LỌC dữ liệu cá nhân KHÔNG ở đây — xem dưới).
/// </para>
/// <para>
/// <b>Hợp đồng: không bao giờ ném.</b> Cùng lý do với <see cref="IAiAssessmentClient"/> và
/// <see cref="IGitHubRepositoryClient"/>: một file không đọc được KHÔNG phải lỗi hệ thống — nó chỉ
/// làm kiểm tương ứng không có căn cứ, và BR-34 biến điều đó thành <i>thiếu bằng chứng</i>. Một
/// exception lọt ra ngoài sẽ làm cả lần chạy AI thất bại vì một file hỏng, trong khi những tài
/// liệu còn lại vẫn dùng được.
/// </para>
/// <para>
/// <b>Trích XONG rồi mới lọc, và việc lọc nằm ở người gọi.</b> Interface này trả về văn bản THÔ:
/// nó chưa qua <c>AiPromptBuilder.Scrub</c>, nên <b>không được</b> đưa thẳng vào prompt.
/// NFR-26 nói CÁI GÌ không được gửi — đó là quyết định nghiệp vụ, nên nó ở tầng Application, một
/// chỗ duy nhất, test được mà không cần đọc file nào. Nếu hiện thực này cũng lọc thì hệ thống có
/// hai chỗ lọc và chúng sẽ lệch nhau.
/// </para>
/// <para>
/// <b>Vì sao là interface</b> (CLAUDE.md §2.4): (a) việc đọc <c>.docx</c> / <c>.pdf</c> cần package
/// ngoài nên nó thuộc Infrastructure; (b) cả hai bộ test cần fake để chạy mà không có file thật
/// trên đĩa.
/// </para>
/// </remarks>
public interface IDocumentTextExtractor
{
    /// <summary>
    /// Trích văn bản của một file đã lưu; <c>null</c> khi không đọc được.
    /// </summary>
    /// <param name="storageKey">
    /// Khoá lưu trữ của <c>SubmissionArtifacts.StorageKey</c>; hiện thực đọc qua
    /// <see cref="IArtifactStore.OpenAsync"/>.
    /// </param>
    /// <param name="extension">
    /// Đuôi file có dấu chấm, ví dụ <c>.docx</c>. Hiện thực tự so không phân biệt chữ hoa/thường.
    /// </param>
    /// <param name="maxChars">
    /// Số ký tự tối đa được trả về. Hiện thực cắt NGAY TRONG lúc đọc chứ không đọc hết rồi cắt:
    /// một Report 3 vài trăm trang đọc hết vào bộ nhớ chỉ để bỏ đi phần lớn là phí, và cửa sổ ngữ
    /// cảnh của model không nhận hết được.
    /// </param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <returns>
    /// Văn bản THÔ (chưa lọc dữ liệu cá nhân), hoặc <c>null</c> khi: định dạng không trích được
    /// (<c>.pptx</c>, <c>.xlsx</c>, <c>.zip</c>), file không còn trên kho, file hỏng, hoặc nội
    /// dung trích ra rỗng.
    /// </returns>
    Task<string?> ExtractAsync(
        string storageKey,
        string? extension,
        int maxChars,
        CancellationToken cancellationToken);
}
