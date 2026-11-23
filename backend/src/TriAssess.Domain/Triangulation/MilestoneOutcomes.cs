using TriAssess.Domain.Framework;

namespace TriAssess.Domain.Triangulation;

/// <summary>
/// Thứ tự TỐT → XẤU của bốn kết luận, và ba phép so sánh mà cả module TRI đứng trên.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-05, FR-TRI-06, FR-TRI-10, FR-TRI-13 · Quy tắc: BR-28 (hội đồng KHÔNG được chọn
/// kết luận tốt hơn gợi ý) · BR-30 (quá hạn sửa thì kết luận hiệu lực thành <c>Redo</c>) · BR-35
/// (kết luận của sinh viên không tốt hơn kết luận của nhóm).
/// </para>
/// <para>
/// <b>Vì sao ba quy tắc khác nhau lại là MỘT phép so sánh.</b> BR-28, BR-30 và BR-35 đều nói cùng
/// một dạng câu: <i>"kết luận X không được tốt hơn kết luận Y"</i>. Viết lại phép so sánh ở từng
/// handler nghĩa là ba chỗ cùng phải biết <c>PassWithRevisions</c> tốt hơn <c>RetakeDefense2</c>,
/// và chỉ cần một chỗ sắp sai thứ tự là hệ thống cho hội đồng nới kết luận — đúng thứ BR-28 tồn
/// tại để chặn.
/// </para>
/// <para>
/// Thứ tự lấy từ <see cref="CeilingOutcomes.All"/> chứ không khai lại: mức trần và kết luận dùng
/// CÙNG bốn giá trị, và FR-TRI-05 so một mức trần với một kết luận trực tiếp. Hai danh sách rời
/// nhau là hai danh sách sẽ lệch nhau.
/// </para>
/// </remarks>
public static class MilestoneOutcomes
{
    /// <summary>Bốn kết luận, từ TỐT xuống XẤU.</summary>
    public static IReadOnlyList<string> All => CeilingOutcomes.All;

    public const string Pass = CeilingOutcomes.Pass;
    public const string PassWithRevisions = CeilingOutcomes.PassWithRevisions;
    public const string RetakeDefense2 = CeilingOutcomes.RetakeDefense2;
    public const string Redo = CeilingOutcomes.Redo;

    public static bool IsValid(string? value) => CeilingOutcomes.IsValid(value);

    /// <summary>
    /// Hạng của một kết luận: 0 là tốt nhất. <c>null</c> được coi là <b>tốt nhất</b> (hạng -1).
    /// </summary>
    /// <remarks>
    /// <c>null</c> ở đây nghĩa là <i>"không có mức trần nào"</i> — tức là nhận định đó không hạ
    /// kết luận xuống chút nào, nên nó phải thua mọi mức trần thật khi tìm mức trần thấp nhất.
    /// </remarks>
    public static int Rank(string? outcome)
    {
        if (outcome is null) return -1;

        var index = All.ToList().IndexOf(outcome);

        // Giá trị lạ bị coi là XẤU NHẤT thay vì bị bỏ qua: một kết luận mà hệ thống không hiểu
        // không được phép âm thầm trở thành `Pass`.
        return index < 0 ? All.Count : index;
    }

    /// <summary>
    /// <paramref name="candidate"/> có tốt hơn <paramref name="reference"/> hay không — phép kiểm
    /// của BR-28 và BR-35.
    /// </summary>
    public static bool IsBetterThan(string? candidate, string? reference) =>
        Rank(candidate) < Rank(reference);

    /// <summary>
    /// Kết luận XẤU NHẤT trong một tập; <c>null</c> khi tập rỗng hoặc mọi phần tử là <c>null</c>.
    /// </summary>
    /// <remarks>
    /// Đây chính là quy tắc <i>"mức trần thấp nhất trong các nhận định của nhóm"</i> của FR-TRI-05
    /// (BR-28), và cũng là cách BR-35 ghép kết luận của nhóm với mức trần riêng của sinh viên.
    /// </remarks>
    public static string? Worst(IEnumerable<string?> outcomes)
    {
        string? worst = null;

        foreach (var outcome in outcomes)
        {
            if (outcome is null) continue;
            if (worst is null || Rank(outcome) > Rank(worst)) worst = outcome;
        }

        return worst;
    }

    /// <summary>
    /// <c>PassWithRevisions</c> là kết luận DUY NHẤT bắt buộc có hạn sửa và ít nhất một mục bắt
    /// buộc (FR-TRI-06).
    /// </summary>
    /// <remarks>
    /// Ở Domain vì hai chỗ hỏi cùng một câu: lúc lưu nháp quyết định và lúc gửi duyệt. Lý do của quy
    /// tắc: không có hạn thì job theo dõi của FR-TRI-10 không có thời điểm nào để chạy, và không
    /// có mục bắt buộc nào thì nó không có gì để kiểm — kết luận "đạt có điều kiện" sẽ vĩnh viễn
    /// không bao giờ đóng lại được.
    /// </remarks>
    public static bool RequiresRevisionPlan(string? outcome) => outcome == PassWithRevisions;
}
