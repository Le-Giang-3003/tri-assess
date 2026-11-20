using TriAssess.Domain.Ai;

namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi của module AI (FR-AI-01…05). Mỗi nguyên nhân một mã riêng (CLAUDE.md §3.2) — danh sách
/// đầy đủ ở <c>docs/api/ai.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Chú ý một điều không giống các module khác:</b> ở đây <i>AI không chạy được</i> và <i>AI chạy
/// rồi lỗi</i> là hai thứ khác hẳn. Cái thứ nhất là lỗi của request và ném exception. Cái thứ hai
/// KHÔNG phải lỗi — nó là một run <c>Failed</c> cùng quan sát Industry <c>Unavailable</c>, và
/// người dùng thấy nhãn <i>thiếu bằng chứng</i> chứ không thấy thông báo lỗi (BR-34, MSG-AI-01).
/// Vì vậy file này KHÔNG có lỗi nào cho nhánh thứ hai.
/// </para>
/// <para>
/// Khoá <c>extensions</c> ở đây KHÔNG được trùng tên dành riêng của RFC 9457 — xem ghi chú của
/// <see cref="ObservationErrors"/>.
/// </para>
/// </remarks>
public static class AiErrors
{
    // ── FR-AI-01 · Kích hoạt lần chạy ────────────────────────────────────────────

    /// <summary>409 · Admin đã TẮT AI cho kỳ này (FR-AI-05, BR-34).</summary>
    /// <remarks>
    /// Là một <c>409</c> chứ không phải <c>403</c>: người gọi đúng quyền, chỉ là tính năng đang
    /// tắt. Một <c>403</c> ở đây sẽ làm giao diện hiện <i>"bạn không có quyền"</i> cho một GVHD
    /// hoàn toàn có quyền.
    /// </remarks>
    public static ConflictException AiDisabledForTerm(int termId) => new(
        "AI đang tắt cho kỳ này nên không chạy được. Khi AI tắt thì quan sát Industry do AI cung "
        + "cấp là \"thiếu bằng chứng\", và nhận định vẫn được đối chiếu bằng các nguồn còn lại "
        + "(BR-34) — nhóm không bị phạt vì điều đó. Admin bật lại ở cấu hình AI của kỳ (FR-AI-05).",
        ErrorCodes.AiDisabledForTerm,
        "AI đang tắt cho kỳ này",
        new Dictionary<string, object?> { ["termId"] = termId });

    /// <summary>409 · Hệ thống chưa khai khoá của nhà cung cấp LLM.</summary>
    public static ConflictException AiProviderNotConfigured() => new(
        "Hệ thống chưa được nối với nhà cung cấp LLM nên chưa chạy AI được. Đây là việc của người "
        + "vận hành, không phải việc của người dùng. Trong lúc chờ, quan sát Industry do AI cung "
        + "cấp là \"thiếu bằng chứng\" (BR-34).",
        ErrorCodes.AiProviderNotConfigured,
        "Chưa nối nhà cung cấp AI");

    /// <summary>409 · Bộ minh chứng chưa niêm phong (BR-14).</summary>
    public static ConflictException SubmissionNotSealed(string submissionStatus) => new(
        $"Bộ minh chứng đang ở {submissionStatus}. AI chỉ chạy trên bộ ĐÃ NIÊM PHONG (BR-14) — "
        + "niêm phong là thứ bảo đảm AI, hội đồng và nhóm đọc cùng một bộ tài liệu và cùng một "
        + "commit, nên một lần chạy trước đó sẽ không giải thích được nó đã đọc gì.",
        ErrorCodes.AiSubmissionNotSealed,
        "Bộ minh chứng chưa niêm phong",
        new Dictionary<string, object?> { ["submissionStatus"] = submissionStatus });

    /// <summary>409 · Đã có một lần chạy đang chờ hoặc đang chạy.</summary>
    public static ConflictException RunInProgress(int runId, string status) => new(
        $"Lần chạy #{runId} đang ở {status}. Mỗi bộ minh chứng chỉ có MỘT lần chạy tại một thời "
        + "điểm: hai lần chạy song song sẽ ghi hai bộ quan sát Industry cho cùng một nhận định, và "
        + "dòng nào thắng là do thứ tự lưu quyết định. Chờ lần chạy này xong rồi thử lại.",
        ErrorCodes.AiRunInProgress,
        "Đang có một lần chạy AI",
        new Dictionary<string, object?>
        {
            ["runId"] = runId,
            ["runStatus"] = status,
        });

    /// <summary>409 · Mốc đã dùng hết hạn mức token (NFR-27).</summary>
    public static ConflictException BudgetExceeded(int roundId, int usedTokens, int budgetTokens) => new(
        $"Mốc này đã dùng {usedTokens:N0} trên {budgetTokens:N0} token được cấp, nên không nhận "
        + "thêm lần chạy nào (NFR-27). Hạn mức tính theo MỐC để một nhóm chạy lại nhiều lần không "
        + "ăn hết phần của cả đợt chấm.",
        ErrorCodes.AiBudgetExceeded,
        "Hết hạn mức token của mốc",
        new Dictionary<string, object?>
        {
            ["roundId"] = roundId,
            ["usedTokens"] = usedTokens,
            ["budgetTokens"] = budgetTokens,
        });

    /// <summary>409 · Khung của mốc không khai nguồn Industry AI nào.</summary>
    public static ConflictException NoChecksInFramework(int roundId) => new(
        "Khung đánh giá của mốc này không khai nhận định nào có nguồn Industry do AI cung cấp, nên "
        + "không có gì để chạy. Đây không phải lỗi dữ liệu — một khung hoàn toàn được phép không "
        + "dùng AI. Program Manager thêm nguồn `ai.*` cho nhận định nếu muốn dùng (FR-FWK-02).",
        ErrorCodes.AiNoChecksInFramework,
        "Khung của mốc không dùng AI",
        new Dictionary<string, object?> { ["roundId"] = roundId });

    // ── FR-AI-04 · Xác nhận hoặc bỏ qua nhận xét ─────────────────────────────────

    /// <summary>409 · Nhận xét đã được xét rồi.</summary>
    public static ConflictException FindingAlreadyReviewed(
        int findingId,
        string status,
        DateTime reviewedAt) => new(
        $"Nhận xét này đã được {(status == AiFindingStatuses.Confirmed ? "xác nhận" : "bỏ qua")} "
        + $"lúc {reviewedAt:yyyy-MM-dd HH:mm} UTC. Một lần đã xét thì không xét lại: tỉ lệ nhận "
        + "xét được xác nhận là số đo độ chính xác của AI (NFR-22), và nó không còn là một phép đo "
        + "nếu đổi được mỗi lần ai đó đổi ý.",
        ErrorCodes.AiFindingAlreadyReviewed,
        "Nhận xét đã được xét",
        new Dictionary<string, object?>
        {
            ["findingId"] = findingId,
            ["findingStatus"] = status,
            ["reviewedAt"] = reviewedAt,
        });
}
