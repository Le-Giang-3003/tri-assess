using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Application.AiAssessment.Common;

/// <summary>
/// FR-AI-02 · Giữ lại chỉ những vị trí minh chứng mà model trích dẫn thật sự tồn tại trong thứ đã
/// gửi đi.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-34 (không có căn cứ thì là <i>thiếu bằng chứng</i>, không phải một câu trả lời nghe
/// hợp lý) · BR-22.
/// </para>
/// <para>
/// <b>Vì sao có lớp này:</b> model có thể điền một đường dẫn nghe rất hợp lý nhưng không tồn tại, và
/// phép kiểm "minh chứng không rỗng" của client không bắt được. Người xác nhận (FR-AI-04) bấm vào
/// một vị trí bịa thì không kiểm lại được gì — tức là câu trả lời không có minh chứng thật.
/// </para>
/// <para>
/// <b>Hàm thuần và <c>static</c></b> cùng tinh thần <see cref="AiPromptBuilder.Scrub"/>: unit test
/// gọi trực tiếp, không cần nhà cung cấp.
/// </para>
/// </remarks>
public static class AiEvidenceVerifier
{
    /// <summary>
    /// Lọc các vị trí minh chứng, giữ lại những vị trí khớp một đường dẫn code, tên file / tag tài
    /// liệu, hoặc mã use case có trong <paramref name="request"/>.
    /// </summary>
    /// <param name="locations">Vị trí model trả về.</param>
    /// <param name="request">Hồ sơ ĐÃ gửi cho model.</param>
    /// <returns>Các vị trí hợp lệ, giữ nguyên thứ tự và nguyên văn.</returns>
    /// <remarks>
    /// <b>Khớp lỏng có chủ ý.</b> Không phân biệt hoa thường, chuẩn hoá <c>\</c> thành <c>/</c>, và
    /// chấp nhận ba dạng: vị trí CHỨA một khoá đã gửi (<i>"SRS.docx, mục 3.2"</i>), là phần đuôi của
    /// một đường dẫn (<i>"BookingController.cs"</i> cho <c>src/Api/BookingController.cs</c>), hoặc là
    /// một thư mục kết thúc bằng <c>/</c> có file nằm dưới (<i>"src/Api/"</i>).
    /// Khớp chặt hơn sẽ loại nhầm những câu trả lời đúng chỉ vì cách viết.
    /// </remarks>
    public static IReadOnlyList<string> KeepVerified(
        IEnumerable<string> locations,
        AiAssessmentRequest request)
    {
        var keys = request.CodeInventory
            .Concat(request.Documents.SelectMany(d => new[] { d.FileName, d.ArtifactTypeCode }))
            .Concat(request.RegisteredUseCases.Select(u => u.Code))
            .Select(Normalise)
            .Where(k => k.Length > 0) // chuỗi rỗng "chứa trong" mọi chuỗi: sẽ khớp tất cả
            .Distinct()
            .ToList();

        return locations
            .Where(l => IsVerified(Normalise(l), keys))
            .ToList();
    }

    private static bool IsVerified(string location, List<string> keys) =>
        location.Length > 0
        && keys.Any(k => location.Contains(k, StringComparison.Ordinal)
            || k.EndsWith("/" + location, StringComparison.Ordinal)
            // Thư mục (`src/Modules/`): khớp khi có ít nhất một file nằm dưới nó.
            || (location.EndsWith('/') && k.StartsWith(location, StringComparison.Ordinal)));

    private static string Normalise(string? text) =>
        (text ?? string.Empty).Trim().Replace('\\', '/').ToLowerInvariant();
}
