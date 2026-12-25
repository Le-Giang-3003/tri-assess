using TriAssess.Domain.Academic;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi của module TRI (FR-TRI-01…14). Mỗi nguyên nhân một mã riêng (CLAUDE.md §3.2) — danh sách
/// đầy đủ ở <c>docs/api/tri.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Ba lỗi ở đây là ba quy tắc cốt lõi của cả đề tài</b>, và chúng được ép ở BACKEND vì đặc tả
/// yêu cầu đúng như vậy: <see cref="OutcomeBetterThanSuggested"/> (BR-28 — hội đồng không nới kết
/// luận), <see cref="StudentOutcomeBetterThanTeam"/> (BR-35), và
/// <see cref="MandatoryClaimsUnsettled"/> (BR-32 — không gửi duyệt khi còn nhận định bắt buộc chưa
/// chốt). Một trong ba lỗi này bị chuyển thành cảnh báo ở giao diện là mất chính thứ hệ thống tồn
/// tại để bảo đảm.
/// </para>
/// <para>
/// Khoá <c>extensions</c> ở đây KHÔNG được trùng tên dành riêng của RFC 9457 — xem ghi chú của
/// <see cref="ObservationErrors"/>.
/// </para>
/// </remarks>
public static class TriangulationErrors
{
    // ── FR-TRI-04 · Chốt xung đột ────────────────────────────────────────────────

    /// <summary>409 · Kết quả không ở <c>Conflict</c> nên không có gì để chốt.</summary>
    public static ConflictException ClaimResultNotInConflict(int claimResultId, string status) => new(
        status == ClaimResultStatuses.Resolved
            ? "Kết quả này đã được hội đồng chốt. Chốt lại sẽ ghi đè dấu vết của lần chốt trước, "
              + "và cặp giá trị trước/sau khi lộ bằng chứng là dữ liệu nghiên cứu của đề tài."
            : $"Kết quả đang ở {status} nên không có xung đột nào để chốt. Chỉ kết quả "
              + $"{ClaimResultStatuses.Conflict} — hai trụ nói khác nhau — mới cần hội đồng chọn "
              + "giá trị cuối (FR-TRI-04).",
        ErrorCodes.ClaimResultNotInConflict,
        "Kết quả không ở trạng thái xung đột",
        new Dictionary<string, object?>
        {
            ["claimResultId"] = claimResultId,
            ["claimResultStatus"] = status,
        });

    /// <summary>400 · Giá trị chốt nằm ngoài khoảng các trụ đã ghi (BR-41).</summary>
    public static BusinessRuleException ResolutionValueOutOfRange(
        string claimCode,
        decimal minObserved,
        decimal maxObserved) => new(
        $"Giá trị chốt của nhận định {claimCode} phải nằm trong khoảng các trụ đã ghi "
        + $"({minObserved:0.##} … {maxObserved:0.##}) — BR-41. Hội đồng chọn GIỮA các bằng chứng "
        + "đã có, không đưa thêm một giá trị thứ tư: một con số ngoài khoảng đó không còn nguồn "
        + "nào giải thích được.",
        ErrorCodes.ResolutionValueOutOfRange,
        "Giá trị chốt ngoài khoảng đã ghi",
        new Dictionary<string, object?>
        {
            ["claimCode"] = claimCode,
            ["minObservedValue"] = minObserved,
            ["maxObservedValue"] = maxObserved,
        });

    // ── FR-TRI-05, FR-TRI-13 · Cách mốc ra kết quả ──────────────────────────────

    /// <summary>409 · Mốc không ra kết luận bằng mức trần nhận định (BR-27).</summary>
    public static ConflictException OutcomeModeNotClaimCeiling(int roundId, string outcomeMode) => new(
        outcomeMode == OutcomeModes.None
            ? "Mốc này không ra kết luận đạt / không đạt (Review 1 và Review 2), nên không có gợi ý "
              + "nào để tính. Quyết định của mốc vẫn được tạo với biên bản và mục cần xử lý, chỉ "
              + "không có kết luận (FR-TRI-06)."
            : $"Mốc này ra kết quả bằng {outcomeMode}, không bằng mức trần của nhận định. Điểm bảo "
              + "vệ đọc ở ma trận điểm (FR-TRI-13), không ở đây.",
        ErrorCodes.OutcomeModeNotClaimCeiling,
        "Mốc không dùng mức trần nhận định",
        new Dictionary<string, object?>
        {
            ["roundId"] = roundId,
            ["outcomeMode"] = outcomeMode,
        });

    /// <summary>409 · Mốc không dùng ma trận điểm (FR-TRI-13, MSG-TRI-04).</summary>
    public static ConflictException OutcomeModeNotScoreMatrix(int roundId, string outcomeMode) => new(
        $"Mốc này ra kết quả bằng {outcomeMode}, không bằng ma trận điểm, nên không nhập điểm bảo "
        + "vệ được (FR-TRI-13). Hai cơ chế không bao giờ trộn vào một mốc: mức trần nhận định và "
        + "ma trận điểm trả lời hai câu hỏi khác nhau.",
        ErrorCodes.OutcomeModeNotScoreMatrix,
        "Mốc không dùng ma trận điểm",
        new Dictionary<string, object?>
        {
            ["roundId"] = roundId,
            ["outcomeMode"] = outcomeMode,
        });

    // ── FR-TRI-06 · Nháp quyết định ──────────────────────────────────────────────

    /// <summary>409 · Quyết định không còn ở <c>Draft</c>.</summary>
    public static ConflictException DecisionNotEditable(int decisionId, string status) => new(
        status == DecisionStatuses.Published
            ? "Quyết định đã công bố là bản ghi cuối, không sửa được (FR-TRI-09). Kết luận chỉ đổi "
              + "được về sau qua theo dõi hạn sửa (BR-30) hoặc qua một mốc Council 2 riêng "
              + "(FR-TRI-14)."
            : $"Quyết định đang ở {status} nên là chỉ đọc. Gửi duyệt rồi muốn sửa thì một thành "
              + "viên phải từ chối trước — và việc đó xoá sạch mọi chữ ký, vì một chữ ký là chữ ký "
              + "trên MỘT nội dung cụ thể (FR-TRI-08).",
        ErrorCodes.DecisionNotEditable,
        "Quyết định không sửa được",
        new Dictionary<string, object?>
        {
            ["decisionId"] = decisionId,
            ["decisionStatus"] = status,
        });

    /// <summary>409 · Nhóm đã có quyết định ở mốc này.</summary>
    public static ConflictException DecisionAlreadyExists(int decisionId, int teamId, int roundId) => new(
        $"Nhóm {teamId} đã có quyết định #{decisionId} ở mốc {roundId}. Mỗi nhóm có đúng MỘT quyết "
        + "định cho mỗi mốc; sửa nháp đã có thay vì tạo mới (FR-TRI-06).",
        ErrorCodes.DecisionAlreadyExists,
        "Quyết định đã tồn tại",
        new Dictionary<string, object?>
        {
            ["decisionId"] = decisionId,
            ["teamId"] = teamId,
            ["roundId"] = roundId,
        });

    /// <summary>409 · Thao tác cần quyết định ở trạng thái khác.</summary>
    public static ConflictException DecisionStatusInvalid(
        int decisionId,
        string status,
        string requiredStatus) => new(
        $"Thao tác này cần quyết định ở {requiredStatus}; hiện nó ở {status}.",
        ErrorCodes.DecisionStatusInvalid,
        "Trạng thái quyết định không phù hợp",
        new Dictionary<string, object?>
        {
            ["decisionId"] = decisionId,
            ["decisionStatus"] = status,
            ["requiredStatus"] = requiredStatus,
        });

    /// <summary>
    /// 400 · BR-28 · Hội đồng chọn kết luận TỐT HƠN gợi ý — mã lỗi quan trọng nhất của module.
    /// </summary>
    public static BusinessRuleException OutcomeBetterThanSuggested(
        string chosenOutcome,
        string suggestedOutcome,
        IReadOnlyCollection<string> reasonClaimCodes) => new(
        $"Kết luận {chosenOutcome} tốt hơn gợi ý {suggestedOutcome}, nên không chọn được (BR-28). "
        + (reasonClaimCodes.Count > 0
            ? $"Mức trần đến từ nhận định {string.Join(", ", reasonClaimCodes)}. "
            : "")
        + "Hội đồng được chọn kết luận BẰNG hoặc XẤU HƠN gợi ý, không bao giờ tốt hơn: gợi ý là "
        + "hệ quả của chính các nhận định đã chốt, nên nới nó lên nghĩa là kết quả không còn giải "
        + "thích được bằng bằng chứng nào.",
        ErrorCodes.OutcomeBetterThanSuggested,
        "Kết luận tốt hơn gợi ý",
        new Dictionary<string, object?>
        {
            ["chosenOutcome"] = chosenOutcome,
            ["suggestedOutcome"] = suggestedOutcome,
            ["reasonClaimCodes"] = reasonClaimCodes,
        });

    /// <summary>400 · Chọn kết luận xấu hơn gợi ý mà không ghi lý do (MSG-TRI-03).</summary>
    public static BusinessRuleException OutcomeNoteRequired(
        string chosenOutcome,
        string suggestedOutcome) => new(
        $"Kết luận {chosenOutcome} xấu hơn gợi ý {suggestedOutcome}, nên phải ghi lý do "
        + "(FR-TRI-06). Hội đồng hoàn toàn được siết kết luận — họ thấy những thứ công cụ không "
        + "thấy — nhưng một lần siết không có lý do thì về sau không ai biết nó dựa trên điều gì.",
        ErrorCodes.OutcomeNoteRequired,
        "Thiếu lý do cho kết luận xấu hơn gợi ý",
        new Dictionary<string, object?>
        {
            ["chosenOutcome"] = chosenOutcome,
            ["suggestedOutcome"] = suggestedOutcome,
        });

    /// <summary>400 · BR-35 · Kết luận của sinh viên tốt hơn kết luận của nhóm.</summary>
    public static BusinessRuleException StudentOutcomeBetterThanTeam(
        int studentId,
        string studentOutcome,
        string teamOutcome) => new(
        $"Kết luận {studentOutcome} của sinh viên {studentId} tốt hơn kết luận {teamOutcome} của "
        + "nhóm, nên không chọn được (BR-35). Sản phẩm là của cả nhóm: một thành viên không thể "
        + "đạt cao hơn mức mà chính sản phẩm đạt được.",
        ErrorCodes.StudentOutcomeBetterThanTeam,
        "Kết luận sinh viên tốt hơn kết luận nhóm",
        new Dictionary<string, object?>
        {
            ["studentId"] = studentId,
            ["studentOutcome"] = studentOutcome,
            ["teamOutcome"] = teamOutcome,
        });

    /// <summary>400 · <c>PassWithRevisions</c> thiếu hạn sửa hoặc thiếu mục bắt buộc.</summary>
    public static BusinessRuleException RevisionPlanRequired(
        bool missingDeadline,
        bool missingMandatoryItem) => new(
        "Kết luận \"đạt có điều kiện\" phải có "
        + (missingDeadline && missingMandatoryItem
            ? "cả hạn sửa và ít nhất một mục bắt buộc"
            : missingDeadline ? "hạn sửa" : "ít nhất một mục bắt buộc")
        + " (FR-TRI-06). Không có hạn thì việc theo dõi (FR-TRI-10) không có thời điểm nào để "
        + "chạy; không có mục bắt buộc nào thì nó không có gì để kiểm — và kết luận đó vĩnh viễn "
        + "không đóng lại được.",
        ErrorCodes.RevisionPlanRequired,
        "Thiếu kế hoạch sửa",
        new Dictionary<string, object?>
        {
            ["missingRevisionDueAt"] = missingDeadline,
            ["missingMandatoryActionItem"] = missingMandatoryItem,
        });

    /// <summary>400 · BR-32 · Còn nhận định bắt buộc chưa chốt (MSG-TRI-01).</summary>
    /// <remarks>
    /// Ở mốc Review 1 và Review 2 đặc tả nói đây là một CẢNH BÁO, không phải chặn — nên handler
    /// chỉ ném lỗi này ở mốc ràng buộc, và endpoint đọc trả cảnh báo cho hai mốc kia.
    /// </remarks>
    public static BusinessRuleException MandatoryClaimsUnsettled(
        IReadOnlyCollection<string> pendingClaimCodes,
        IReadOnlyCollection<string> conflictClaimCodes) => new(
        "Chưa gửi duyệt được vì còn nhận định bắt buộc chưa chốt (BR-32): "
        + (pendingClaimCodes.Count > 0
            ? $"{string.Join(", ", pendingClaimCodes)} còn thiếu bằng chứng. "
            : "")
        + (conflictClaimCodes.Count > 0
            ? $"{string.Join(", ", conflictClaimCodes)} đang xung đột giữa các trụ — hội đồng chốt "
              + "giá trị cuối kèm ghi chú (FR-TRI-04). "
            : "")
        + "Một quyết định dựa trên nhận định chưa chốt là một quyết định không giải thích được.",
        ErrorCodes.MandatoryClaimsUnsettled,
        "Còn nhận định bắt buộc chưa chốt",
        new Dictionary<string, object?>
        {
            ["pendingClaimCodes"] = pendingClaimCodes,
            ["conflictClaimCodes"] = conflictClaimCodes,
        });

    /// <summary>400 · Chưa đủ kết luận của từng sinh viên.</summary>
    public static BusinessRuleException StudentOutcomesIncomplete(
        IReadOnlyCollection<int> missingStudentIds) => new(
        $"Còn {missingStudentIds.Count} thành viên chưa có kết luận. Mốc ra kết luận phải có kết "
        + "luận cho MỌI thành viên trước khi gửi duyệt (FR-TRI-06): BR-35 áp cho từng người, nên "
        + "một người bị bỏ trống là một người không có kết quả nào.",
        ErrorCodes.StudentOutcomesIncomplete,
        "Chưa đủ kết luận của sinh viên",
        new Dictionary<string, object?> { ["missingStudentIds"] = missingStudentIds });

    // ── FR-TRI-08 · Duyệt và từ chối ─────────────────────────────────────────────

    /// <summary>409 · Người gọi đã ký rồi.</summary>
    public static ConflictException DecisionAlreadySigned(int decisionId, DateTime signedAt) => new(
        $"Bạn đã ký quyết định này lúc {signedAt:yyyy-MM-dd HH:mm} UTC. Muốn đổi ý thì từ chối — "
        + "việc đó xoá sạch mọi chữ ký và trả quyết định về nháp (FR-TRI-08).",
        ErrorCodes.DecisionAlreadySigned,
        "Bạn đã ký quyết định này",
        new Dictionary<string, object?>
        {
            ["decisionId"] = decisionId,
            ["signedAt"] = signedAt,
        });

    /// <summary>400 · Từ chối mà không có nhận xét.</summary>
    public static BusinessRuleException RejectionCommentRequired() => new(
        "Từ chối một quyết định phải kèm nhận xét (FR-TRI-08). Từ chối xoá sạch chữ ký của mọi "
        + "thành viên và trả quyết định về nháp, nên nhận xét là thứ duy nhất nói cho hội đồng "
        + "biết phải sửa gì trước khi gửi lại.",
        ErrorCodes.RejectionCommentRequired,
        "Thiếu nhận xét khi từ chối");

    // ── FR-TRI-11, FR-TRI-12 · Mục cần xử lý ─────────────────────────────────────

    /// <summary>409 · Mục không nhận trả lời ở trạng thái hiện tại.</summary>
    public static ConflictException ActionItemNotOpenForResponse(int actionItemId, string status) => new(
        status == ActionItemStatuses.Verified
            ? "Mục này đã được xác minh nên không nhận trả lời nữa."
            : $"Mục đang ở {status} nên chưa nhận trả lời mới. Chờ người chấm xử lý trả lời hiện "
              + "tại (FR-TRI-12).",
        ErrorCodes.ActionItemNotOpenForResponse,
        "Mục không nhận trả lời",
        new Dictionary<string, object?>
        {
            ["actionItemId"] = actionItemId,
            ["actionItemStatus"] = status,
        });

    /// <summary>400 · Gửi trả lời sau hạn.</summary>
    public static BusinessRuleException ActionItemPastDue(int actionItemId, DateTime dueAt) => new(
        $"Hạn của mục này là {dueAt:yyyy-MM-dd HH:mm} UTC và đã qua, nên không gửi trả lời được "
        + "nữa (FR-TRI-11). Hạn là mốc mà việc theo dõi chạy để kết luận nhóm đã sửa xong hay chưa "
        + "(BR-30); nhận trả lời sau đó nghĩa là kết quả theo dõi đã công bố không còn đúng.",
        ErrorCodes.ActionItemPastDue,
        "Đã quá hạn gửi trả lời",
        new Dictionary<string, object?>
        {
            ["actionItemId"] = actionItemId,
            ["dueAt"] = dueAt,
        });

    /// <summary>409 · Mục chưa có trả lời nào để xác minh.</summary>
    public static ConflictException ActionItemNotSubmitted(int actionItemId, string status) => new(
        $"Mục đang ở {status} nên chưa có trả lời nào để xác minh. Nhóm gửi trả lời trước "
        + "(FR-TRI-11).",
        ErrorCodes.ActionItemNotSubmitted,
        "Mục chưa có trả lời",
        new Dictionary<string, object?>
        {
            ["actionItemId"] = actionItemId,
            ["actionItemStatus"] = status,
        });

    /// <summary>400 · Từ chối một trả lời mà không ghi chú ⚠ SRS §5.4 #10.</summary>
    public static BusinessRuleException VerificationNoteRequired() => new(
        "Từ chối một trả lời phải kèm ghi chú (FR-TRI-12). Nhóm gửi lại được nếu còn hạn, nên ghi "
        + "chú là thứ duy nhất nói cho họ biết còn thiếu gì.",
        ErrorCodes.VerificationNoteRequired,
        "Thiếu ghi chú khi từ chối trả lời");

    // ── FR-TRI-13 · Ma trận điểm ─────────────────────────────────────────────────

    /// <summary>400 · Điểm vượt <c>MaxScore</c> của thành phần.</summary>
    public static BusinessRuleException DefenseScoreOutOfRange(
        string componentCode,
        decimal score,
        decimal maxScore) => new(
        $"Điểm {score:0.##} vượt điểm tối đa {maxScore:0.##} của thành phần {componentCode}. "
        + "Điểm tối đa là dữ liệu của khung (FR-FWK-01), nên vượt nó làm tổng có trọng số không "
        + "còn nằm trên thang mà khung định nghĩa.",
        ErrorCodes.DefenseScoreOutOfRange,
        "Điểm vượt mức tối đa",
        new Dictionary<string, object?>
        {
            ["scoreComponentCode"] = componentCode,
            ["score"] = score,
            ["maxScore"] = maxScore,
        });

    /// <summary>400 · Thành phần không thuộc khung của mốc.</summary>
    public static BusinessRuleException ScoreComponentNotInFramework(
        IReadOnlyCollection<int> scoreComponentIds,
        int roundId) => new(
        $"{scoreComponentIds.Count} thành phần điểm không thuộc khung của mốc {roundId}. Ma trận "
        + "điểm chỉ nhận các thành phần của chính khung đã gắn vào mốc (FR-FWK-01).",
        ErrorCodes.ScoreComponentNotInFramework,
        "Thành phần điểm không thuộc khung",
        new Dictionary<string, object?>
        {
            ["scoreComponentIds"] = scoreComponentIds,
            ["roundId"] = roundId,
        });

    /// <summary>400 · <c>studentId</c> không khớp <c>ScoreScope</c> của thành phần.</summary>
    public static BusinessRuleException ScoreComponentScopeMismatch(
        string componentCode,
        string scoreScope) => new(
        scoreScope == Domain.Framework.ScoreComponentScopes.Individual
            ? $"Thành phần {componentCode} được chấm cho TỪNG SINH VIÊN nên phải gửi `studentId`."
            : $"Thành phần {componentCode} được chấm cho CẢ NHÓM nên không gửi `studentId`.",
        ErrorCodes.ScoreComponentScopeMismatch,
        "Phạm vi thành phần điểm không khớp",
        new Dictionary<string, object?>
        {
            ["scoreComponentCode"] = componentCode,
            ["scoreScope"] = scoreScope,
        });

    /// <summary>400 · Còn ô thiếu điểm của một thành viên (MSG-TRI-05).</summary>
    public static BusinessRuleException DefenseScoresIncomplete(int missingCellCount) => new(
        $"Còn {missingCellCount} ô trong ma trận điểm chưa có điểm của một thành viên hội đồng, "
        + "nên chưa gửi duyệt được (FR-TRI-13). Tổng điểm là trung bình của các thành viên ĐÃ "
        + "chấm, nên gửi duyệt khi còn thiếu nghĩa là một người vắng mặt lặng lẽ làm đổi kết quả.",
        ErrorCodes.DefenseScoresIncomplete,
        "Ma trận điểm chưa đủ",
        new Dictionary<string, object?> { ["missingCellCount"] = missingCellCount });

    /// <summary>409 · Khung chưa khai ngưỡng đạt.</summary>
    public static ConflictException PassThresholdNotConfigured(int frameworkId) => new(
        "Khung của mốc chưa khai ngưỡng điểm đạt nên không kết luận được (FR-TRI-13). Program "
        + "Manager khai nó trên khung ⚠ Report 3 §5.4 #3 — bộ thành phần điểm và ngưỡng đạt của "
        + "Council 1.2 còn chờ GVHD chốt.",
        ErrorCodes.PassThresholdNotConfigured,
        "Khung chưa khai ngưỡng đạt",
        new Dictionary<string, object?> { ["frameworkId"] = frameworkId });

    /// <summary>409 · Mốc ra kết luận nhưng không có tiêu chí nào để chấm.</summary>
    public static ConflictException RoundCriteriaNotConfigured(int roundId) => new(
        "Mốc này không có khung đánh giá riêng nên không có thành phần điểm hay nhận định nào để "
        + "chấm, và một kết luận không có căn cứ thì không gửi duyệt hay công bố được (FR-TRI-13). "
        + "⚠ Report 3 §5.4 #7 — cách chấm của Council 2 còn chờ GVHD chốt.",
        ErrorCodes.RoundCriteriaNotConfigured,
        "Mốc chưa có tiêu chí để chấm",
        new Dictionary<string, object?> { ["roundId"] = roundId });

    // ── FR-TRI-14 · Chuyển sang Council 2 ────────────────────────────────────────

    /// <summary>409 · Mốc đích không phải Council 2.</summary>
    public static ConflictException RoundNotSecondDefense(int roundId, string milestoneType) => new(
        $"Mốc {roundId} là {milestoneType}, không phải mốc bảo vệ lần hai, nên không nhận hạng mục "
        + "chuyển sang (FR-TRI-14). Council 2 là mốc DUY NHẤT đánh giá lại hạng mục đã trượt, và "
        + "nó đọc tiêu chí từ khung của mốc nguồn chứ không có tiêu chí riêng.",
        ErrorCodes.RoundNotSecondDefense,
        "Mốc đích không phải Council 2",
        new Dictionary<string, object?>
        {
            ["roundId"] = roundId,
            ["milestoneType"] = milestoneType,
        });

    /// <summary>409 · Quyết định nguồn chưa công bố.</summary>
    public static ConflictException SourceDecisionNotPublished(int decisionId, string status) => new(
        $"Quyết định nguồn #{decisionId} đang ở {status}. Chỉ quyết định ĐÃ CÔNG BỐ chuyển hạng "
        + "mục sang Council 2 được (FR-TRI-14): trước khi công bố thì kết luận còn sửa được, và "
        + "một hạng mục chuyển đi dựa trên kết luận chưa chốt có thể biến mất sau đó.",
        ErrorCodes.SourceDecisionNotPublished,
        "Quyết định nguồn chưa công bố",
        new Dictionary<string, object?>
        {
            ["decisionId"] = decisionId,
            ["decisionStatus"] = status,
        });

    /// <summary>409 · Quyết định nguồn không có hạng mục nào cần làm lại.</summary>
    public static ConflictException NoCarryOverCandidates(int decisionId) => new(
        $"Quyết định #{decisionId} không có hạng mục nào cần làm lại ở Council 2. Nguồn hợp lệ là "
        + "kết luận `RetakeDefense2` của Council 1.1, hoặc kết quả `RetakeDefense2` theo ma trận "
        + "điểm của Council 1.2 (FR-TRI-14).",
        ErrorCodes.NoCarryOverCandidates,
        "Không có hạng mục nào để chuyển",
        new Dictionary<string, object?> { ["decisionId"] = decisionId });

    /// <summary>409 · Hạng mục đã được chuyển rồi.</summary>
    public static ConflictException CarryOverAlreadyExists(
        int targetRoundId,
        IReadOnlyCollection<string> itemCodes) => new(
        $"Hạng mục {string.Join(", ", itemCodes)} đã được chuyển sang mốc {targetRoundId}. Chuyển "
        + "hai lần sẽ tạo hai bản ghi cho cùng một việc, và Council 2 sẽ đánh giá nó hai lần.",
        ErrorCodes.CarryOverAlreadyExists,
        "Hạng mục đã được chuyển",
        new Dictionary<string, object?>
        {
            ["targetRoundId"] = targetRoundId,
            ["itemCodes"] = itemCodes,
        });
}
