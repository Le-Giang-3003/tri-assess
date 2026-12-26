using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Infrastructure.Ai;

/// <summary>
/// Văn bản prompt của FR-AI-02 — dùng chung cho MỌI nhà cung cấp.
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao dùng chung.</b> Cùng lý do với <see cref="AiResponseParser"/>: đổi nhà cung cấp là
/// đổi cách GỬI, không đổi CÂU HỎI. Hai bộ prompt khác nhau cho hai nhà cung cấp nghĩa là hai lần
/// chạy không so sánh được, và người đọc kết quả không có cách nào biết điều đó.
/// </para>
/// <para>
/// <b>Dữ liệu tới đây ĐÃ được lọc</b> (NFR-26) — việc lọc email và mã sinh viên là quyết định
/// nghiệp vụ và nó ở <c>AiPromptBuilder</c> thuộc tầng Application, không ở đây.
/// </para>
/// </remarks>
internal static class AiPromptTexts
{
    /// <summary>
    /// Phần hướng dẫn cố định: AI đánh giá SẢN PHẨM, không đánh giá người (BR-22), và chỉ đối chiếu
    /// với danh sách đã cho.
    /// </summary>
    internal static string BuildSystemPrompt() =>
        """
        Bạn là công cụ kiểm tra tính nhất quán giữa tài liệu và mã nguồn của một đồ án tốt nghiệp.

        Nguyên tắc bắt buộc:
        1. Chỉ đánh giá SẢN PHẨM (tài liệu, use case, cấu trúc mã nguồn). Không bao giờ đánh giá,
           so sánh hay nhận xét về bất kỳ cá nhân nào.
        2. Chỉ dùng dữ liệu được cung cấp trong tin nhắn. Không suy đoán về nội dung không có ở đó.
        3. Mỗi câu trả lời CÓ KẾT LUẬN PHẢI có ít nhất một vị trí minh chứng. Chép NGUYÊN VĂN từ dữ
           liệu đã cho: tên file tài liệu, mã use case (ví dụ UC-05), hoặc đường dẫn file trong danh
           sách. Không dịch, không viết tắt, không tự đặt tên mục.
        4. Nếu dữ liệu không đủ để kết luận, đặt level, yesNo và number là null, evidenceLocations là
           [], và nói rõ lý do trong `rationale` — đừng đoán và đừng bịa minh chứng. Câu trả lời
           "không đủ dữ liệu" là câu trả lời hợp lệ.

        Trả về DUY NHẤT một đối tượng JSON, không kèm giải thích ngoài JSON:
        {
          "checks": [
            {
              "checkKey": "<khoá kiểm được hỏi>",
              "level": "Pass|NeedsRevision|Fail hoặc null",
              "yesNo": true|false|null,
              "number": <số hoặc null>,
              "confidence": <0..1 hoặc null>,
              "rationale": "<lý do ngắn>",
              "evidenceLocations": ["<vị trí 1>"]
            }
          ],
          "useCaseMatches": [
            {
              "useCaseCode": "<mã use case, chép nguyên văn>",
              "hasCode": true|false|null,
              "files": ["<đường dẫn file trong danh sách>"]
            }
          ],
          "findings": [
            {
              "findingType": "DocCodeInconsistency|Risk|Recommendation",
              "severity": "Low|Medium|High",
              "claimCode": "<mã nhận định hoặc null>",
              "title": "<tiêu đề ngắn>",
              "detail": "<nội dung>",
              "evidenceLocations": ["<vị trí 1>"]
            }
          ]
        }
        """;

    /// <summary>Phần dữ liệu của một lần chạy, đã được lọc dữ liệu cá nhân từ trước (NFR-26).</summary>
    internal static string BuildUserPrompt(AiAssessmentRequest request)
    {
        var checks = string.Join(
            Environment.NewLine,
            request.Checks.Select(c =>
                $"- checkKey `{c.CheckKey}` (nhận định {c.ClaimCode}, kiểu giá trị {c.ValueType}): "
                + c.Question));

        var documents = request.Documents.Count == 0
            ? "(không có tài liệu nào trong bộ đã niêm phong)"
            : string.Join(
                Environment.NewLine,
                request.Documents.Select(d =>
                    $"- [{d.ArtifactTypeCode}] {d.FileName}"
                    + (d.Excerpt is null ? " (chưa trích được nội dung)" : $": {d.Excerpt}")));

        var useCases = request.RegisteredUseCases.Count == 0
            ? "(nhóm chưa đăng ký use case nào)"
            : string.Join(
                Environment.NewLine,
                request.RegisteredUseCases.Select(u =>
                    $"- {u.Code}: {u.Name} ({u.TransactionCount?.ToString() ?? "?"} transaction)"));

        var hints = request.CodeHints is { Count: > 0 }
            ? string.Join(
                Environment.NewLine,
                request.CodeHints.Select(h =>
                    $"- {h.UseCaseCode}: "
                    + (h.Files.Count == 0
                        ? "(chưa có file nào trùng từ khoá)"
                        : string.Join(", ", h.Files))))
            : "(không có)";

        var code = request.CodeInventory.Count == 0
            ? "(chưa đồng bộ được mã nguồn của nhóm)"
            : string.Join(Environment.NewLine, request.CodeInventory.Select(p => $"- {p}"));

        return $"""
                ## Các kiểm cần trả lời

                {checks}

                ## Tài liệu đã niêm phong

                {documents}

                ## Use case đã đăng ký

                {useCases}

                ## Gợi ý file ứng viên cho từng use case (so khớp từ khoá, chỉ để tham khảo)

                Danh sách này chỉ trùng TỪ, không hiểu nghĩa: tên use case tiếng Việt thường không có
                từ chung với tên file tiếng Anh. "Chưa có file nào trùng từ khoá" KHÔNG có nghĩa là
                use case chưa có code — hãy tự đối chiếu theo nghĩa trên danh sách đầy đủ bên dưới.

                {hints}

                ## Đường dẫn file trong mã nguồn (đã trích sẵn; chỉ đối chiếu với danh sách này)

                {code}
                """;
    }
}
