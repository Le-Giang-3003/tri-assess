using TriAssess.Domain.Framework;

namespace TriAssess.Application.AiAssessment.Common;

/// <summary>
/// FR-AI-02 · Chỉ dẫn CỐ ĐỊNH cho từng khoá kiểm AI: kiểm đó so cái gì với cái gì, câu trả lời
/// nghĩa là gì, và khi nào phải bỏ trống.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-22 · BR-34 · NFR-21 (ngưỡng KHÔNG nằm ở đây).
/// </para>
/// <para>
/// <b>Vì sao cần.</b> Câu hỏi gửi cho model trước đây là tiêu đề của nhận định (ví dụ B1: <i>"Hoàn
/// thành ít nhất 75% use case…"</i>). Tiêu đề nói về NGHIỆP VỤ của nhận định, không nói kiểm AI
/// thực sự làm gì: model không biết <c>ai.usecase_code_found</c> đòi đối chiếu use case với đường
/// dẫn file, không biết <c>number</c> là tỉ lệ hay số đếm, nên nó đoán — và đo trên dữ liệu seed,
/// nó trả "không đủ dữ liệu" cho cả hai kiểm số khi use case viết tiếng Việt.
/// </para>
/// <para>
/// <b>Ngưỡng và khoảng giá trị vẫn đến từ nhận định.</b> Chỉ dẫn ở đây mô tả CÁCH LÀM; ngưỡng
/// (3–7 transaction, 75%…) nằm ở nội dung nhận định, được ghép vào sau, nên đổi khung không cần
/// deploy lại (NFR-21).
/// </para>
/// </remarks>
public static class AiCheckInstructions
{
    private const string LevelScale =
        "Trả `level`: Pass nếu khớp, NeedsRevision nếu khớp một phần hoặc còn chỗ lệch, Fail nếu "
        + "mâu thuẫn rõ.";

    /// <summary>Chỉ dẫn của một khoá kiểm; <c>null</c> khi khoá chưa được khai ở đây.</summary>
    public static string? For(string checkKey) => checkKey switch
    {
        FrameworkCheckKeys.AiUseCaseCodeFound =>
            "Trả lời bằng mảng `useCaseMatches`, MỘT phần tử cho MỖI use case ở mục \"Use case đã "
            + "đăng ký\". `useCaseCode` CHỈ là mã (ví dụ UC-01), không kèm tên. `hasCode` true nếu "
            + "danh sách đường dẫn file có ít nhất một file mà tên hoặc thư mục thể hiện use case "
            + "đó, false nếu không file nào liên quan; `files` là các đường dẫn đó, chép nguyên văn "
            + "từ danh sách. Danh sách file đã được cung cấp nên KHÔNG dùng null — hãy quyết true "
            + "hoặc false cho từng use case. Đối chiếu theo NGHĨA, kể cả khi use case viết tiếng "
            + "Việt còn file đặt tên tiếng Anh. Ví dụ: use case \"Thêm vào giỏ hàng\" và file "
            + "`src/Services/CartService.cs` → hasCode true, files [\"src/Services/CartService.cs\"]; "
            + "use case \"Xuất báo cáo\" mà không file nào nói về báo cáo → hasCode false, files []. "
            + "File chỉ có thật mà không liên quan tới use case thì KHÔNG tính. KHÔNG tự đếm hay "
            + "tính tỉ lệ — hệ thống sẽ tính. Ở mục `checks`, kiểm này chỉ cần `rationale` ngắn.",

        FrameworkCheckKeys.AiUseCaseTransactionCount =>
            "Đếm use case ở mục \"Use case đã đăng ký\" thoả điều kiện về số transaction được nêu ở "
            + "phần \"Nhận định\" bên dưới. Trả `number` là SỐ ĐẾM đó (không phải tỉ lệ). "
            + "evidenceLocations là mã các use case đã đếm.",

        FrameworkCheckKeys.AiSrsProductMatch =>
            "So mô tả sản phẩm và use case trong tài liệu SRS (Report 3) với use case đã đăng ký và "
            + "cấu trúc mã nguồn. " + LevelScale + " evidenceLocations là tên tài liệu hoặc mã use "
            + "case đã dùng. Thiếu nội dung tài liệu → để `level` null.",

        FrameworkCheckKeys.AiSddCodeMatch =>
            "So thiết kế trong tài liệu SDD với cấu trúc mã nguồn (danh sách đường dẫn file). "
            + LevelScale + " evidenceLocations là tên tài liệu và đường dẫn file đã dùng. Thiếu "
            + "tài liệu hoặc danh sách file rỗng → để `level` null.",

        FrameworkCheckKeys.AiTestReportCredibility =>
            "Đánh giá test report có đáng tin không: số ca, kết quả và mô tả có nhất quán với use "
            + "case và sản phẩm, hay chỉ là số liệu không kiểm chứng được. " + LevelScale
            + " evidenceLocations là tên tài liệu đã dùng. Thiếu test report → để `level` null.",

        FrameworkCheckKeys.AiReportLanguageEnglish =>
            "Xét phần lớn NỘI DUNG các tài liệu báo cáo có viết bằng tiếng Anh không. Trả `yesNo` "
            + "true nếu phần lớn là tiếng Anh, false nếu không. evidenceLocations là tên tài liệu đã "
            + "xét. Không có nội dung tài liệu → để `yesNo` null.",

        _ => null,
    };

    /// <summary>
    /// Câu hỏi đầy đủ: chỉ dẫn của khoá kiểm, rồi nội dung nhận định làm nguồn của ngưỡng.
    /// </summary>
    public static string Compose(string checkKey, string claimText)
    {
        var instruction = For(checkKey);

        return instruction is null
            ? claimText
            : $"{instruction} Nhận định: {claimText}";
    }
}
