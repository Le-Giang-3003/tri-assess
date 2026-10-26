using TriAssess.Domain.Framework;

namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi của module FWK (FR-FWK-01…05, 07). Mỗi nguyên nhân một mã riêng (CLAUDE.md §3.2) —
/// danh sách đầy đủ ở <c>docs/api/fwk.md</c>.
/// </summary>
public static class FrameworkErrors
{
    // Khoá của `Extensions` KHÔNG được trùng field chuẩn của RFC 9457 mà envelope lỗi đã có:
    // `code`, `status`, `source`, `type`, `title`, `detail`, `instance`, `traceId`, `errors`.
    // ProblemDetails.Extensions là một dictionary, nên một khoá trùng làm chính lớp sinh response
    // ném ArgumentException — và khi đó người gọi nhận 500 thay vì mã lỗi thật. Vì vậy ở đây dùng
    // `frameworkCode`, `frameworkStatus`, `claimSource` thay cho ba khoá dễ trùng nhất.

    // ── FR-FWK-01, 05 · Khung ────────────────────────────────────────────────────

    /// <summary>409 · Cặp (mã, phiên bản) đã có.</summary>
    public static ConflictException CodeVersionTaken(string code, int version) => new(
        $"Đã có khung {code} phiên bản {version}. Cặp (mã, phiên bản) là khoá nghiệp vụ nên không được trùng.",
        ErrorCodes.FrameworkCodeVersionTaken,
        "Phiên bản khung đã tồn tại",
        new Dictionary<string, object?> { ["frameworkCode"] = code, ["frameworkVersion"] = version });

    /// <summary>
    /// 423 · BR-21: khung đã <c>Published</c> hoặc <c>Archived</c> là CHỈ ĐỌC. Đây là thứ giữ cho
    /// kết quả của kỳ trước vẫn giải thích được bằng đúng bộ ngưỡng đã dùng để ra nó.
    /// </summary>
    public static LockedException NotEditable(int frameworkId, string status) => new(
        ErrorCodes.FrameworkNotEditable,
        "Khung đã khoá, chỉ đọc",
        $"Khung này đang ở trạng thái {status} nên không sửa được nữa (BR-21). "
        + "Tạo một phiên bản mới từ nó nếu cần đổi tiêu chí (FR-FWK-05).",
        new Dictionary<string, object?> { ["frameworkId"] = frameworkId, ["frameworkStatus"] = status });

    /// <summary>409 · Publish một khung không còn ở <c>Draft</c>.</summary>
    public static ConflictException AlreadyPublished(int frameworkId, string status) => new(
        $"Khung này đang ở trạng thái {status} nên không publish lại được (FR-FWK-04).",
        ErrorCodes.FrameworkAlreadyPublished,
        "Khung đã publish",
        new Dictionary<string, object?> { ["frameworkId"] = frameworkId, ["frameworkStatus"] = status });

    /// <summary>
    /// 400 · Chưa đủ điều kiện publish. Envelope kèm <c>blockers</c>: FR-FWK-04 yêu cầu liệt kê
    /// lý do, nên PM biết phải điền ô nào thay vì chỉ thấy một lời từ chối.
    /// </summary>
    public static BusinessRuleException NotReadyToPublish(IReadOnlyList<object> blockers) => new(
        $"Khung còn {blockers.Count} mục chưa đạt nên chưa publish được (FR-FWK-04). "
        + "Xem `blockers` để biết mục nào.",
        ErrorCodes.FrameworkNotReadyToPublish,
        "Khung chưa đủ điều kiện publish",
        new Dictionary<string, object?> { ["blockers"] = blockers });

    /// <summary>
    /// 409 · Mã khung đã có một phiên bản <c>Draft</c>. Hai bản nháp cùng mã là hai nguồn đúng
    /// cạnh nhau, và FR-FWK-07 sẽ hiện một chuỗi kế thừa phân nhánh mà không ai đọc được.
    /// </summary>
    public static ConflictException DraftVersionExists(string code, int draftVersion) => new(
        $"Mã khung {code} đã có phiên bản {draftVersion} ở trạng thái Draft. "
        + "Sửa bản đó thay vì tạo thêm một bản nháp nữa.",
        ErrorCodes.FrameworkDraftVersionExists,
        "Đã có phiên bản nháp",
        new Dictionary<string, object?> { ["frameworkCode"] = code, ["draftVersion"] = draftVersion });

    /// <summary>400 · Ngưỡng điểm tổng chỉ có nghĩa với khung ra kết quả bằng ma trận điểm.</summary>
    public static BusinessRuleException PassScoreThresholdNotAllowed(string milestoneType) => new(
        $"`passScoreThreshold` chỉ khai được cho khung {MilestoneTypeNames.DefenseCommittee}, "
        + $"khung này là {milestoneType} (Database Design §5.1).",
        ErrorCodes.FrameworkPassScoreThresholdNotAllowed,
        "Ngưỡng điểm tổng không áp dụng",
        new Dictionary<string, object?> { ["milestoneType"] = milestoneType });

    // ── FR-FWK-07 · Lịch sử và so sánh ──────────────────────────────────────────

    /// <summary>400 · So sánh một khung với chính nó.</summary>
    public static BadRequestException DiffSameVersion(int frameworkId) => new(
        ErrorCodes.FrameworkDiffSameVersion,
        "Không so sánh khung với chính nó",
        $"`against` phải là một phiên bản khác với {frameworkId}.");

    /// <summary>400 · FR-FWK-07 so các PHIÊN BẢN của cùng một mã khung.</summary>
    public static BadRequestException DiffCodeMismatch(string code, string otherCode) => new(
        ErrorCodes.FrameworkDiffCodeMismatch,
        "Hai khung khác mã",
        $"Chỉ so sánh được các phiên bản của cùng một mã khung; đây là {code} và {otherCode} (FR-FWK-07).");

    // ── FR-FWK-01 · Nhận định ───────────────────────────────────────────────────

    /// <summary>409 · Mã nhận định đã có trong khung.</summary>
    public static ConflictException ClaimCodeTaken(string code) => new(
        $"Khung này đã có nhận định mang mã {code}. Mã nhận định phải duy nhất trong khung (FR-FWK-01).",
        ErrorCodes.ClaimCodeTaken,
        "Mã nhận định đã tồn tại trong khung",
        new Dictionary<string, object?> { ["code"] = code });

    /// <summary>
    /// 400 · FR-FWK-04: mức trần CHỈ có ở khung <c>EligibilityCommittee</c>. Mốc Review không ra
    /// kết luận nên mức trần ở đó là dữ liệu không ai đọc; Council 1.2 ra kết quả bằng ma trận điểm.
    /// </summary>
    public static BusinessRuleException ClaimCeilingNotAllowed(string milestoneType) => new(
        $"Mức trần chỉ khai được ở khung {MilestoneTypeNames.EligibilityCommittee}, "
        + $"khung này là {milestoneType} (FR-FWK-04).",
        ErrorCodes.ClaimCeilingNotAllowed,
        "Mức trần không áp dụng cho khung này",
        new Dictionary<string, object?> { ["milestoneType"] = milestoneType });

    // ── FR-FWK-02 · Nguồn bằng chứng ────────────────────────────────────────────

    /// <summary>400 · Nguồn <c>Derived</c> phải có <c>checkKey</c>.</summary>
    public static BusinessRuleException CheckKeyRequired(string source) => new(
        $"Nguồn {source} khai Origin = {ClaimSourceOrigins.Derived} thì phải có `checkKey` (FR-FWK-02). "
        + "Nguồn dẫn xuất không có khoá kiểm sẽ không bao giờ sinh quan sát nào, "
        + "và nhận định đứng ở Pending mà không ai biết tại sao.",
        ErrorCodes.ClaimSourceCheckKeyRequired,
        "Thiếu checkKey cho nguồn dẫn xuất",
        new Dictionary<string, object?> { ["claimSource"] = source });

    /// <summary>400 · <c>checkKey</c> không có trong danh mục.</summary>
    public static BusinessRuleException CheckKeyUnknown(string source, string checkKey) => new(
        $"`checkKey` {checkKey} không có trong danh mục quy tắc, metric hay kiểm tra AI (FR-FWK-02). "
        + "Xem `knownCheckKeys` để biết các khoá dùng được.",
        ErrorCodes.ClaimSourceCheckKeyUnknown,
        "checkKey không tồn tại",
        new Dictionary<string, object?>
        {
            ["claimSource"] = source,
            ["checkKey"] = checkKey,
            ["knownCheckKeys"] = FrameworkCheckKeys.RuleKeys
                .Concat(FrameworkCheckKeys.MetricKeys)
                .Concat(FrameworkCheckKeys.AiCheckKeys)
                .ToList(),
        });

    /// <summary>
    /// 400 · BR-22: nhận định <c>Individual</c> KHÔNG được có nguồn Industry AI. AI đọc được sản
    /// phẩm nhưng không biết AI HIỂU GÌ, nên để nó chấm từng người là gán một kết luận về con
    /// người cho một thứ không quan sát được con người. Metric của Analytics thì vẫn được.
    /// </summary>
    public static BusinessRuleException AiSourceNotAllowedForIndividual(string claimCode, string checkKey) => new(
        $"Nhận định {claimCode} có Scope = {ClaimScopes.Individual} nên không được dùng kiểm tra AI "
        + $"{checkKey} làm nguồn Industry (BR-22). Metric của Analytics vẫn dùng được.",
        ErrorCodes.ClaimSourceAiNotAllowedForIndividual,
        "Không dùng AI cho nhận định cá nhân",
        new Dictionary<string, object?> { ["claimCode"] = claimCode, ["checkKey"] = checkKey });

    // ── FR-FWK-01 [v1.1] · Ma trận điểm ─────────────────────────────────────────

    /// <summary>400 · Thành phần điểm CHỈ có ở khung <c>DefenseCommittee</c>.</summary>
    public static BusinessRuleException ScoreComponentsNotAllowed(string milestoneType) => new(
        $"Thành phần điểm chỉ khai được ở khung {MilestoneTypeNames.DefenseCommittee}, "
        + $"khung này là {milestoneType} (FR-FWK-01 [v1.1]).",
        ErrorCodes.ScoreComponentsNotAllowed,
        "Ma trận điểm không áp dụng cho khung này",
        new Dictionary<string, object?> { ["milestoneType"] = milestoneType });

    /// <summary>400 · Tổng trọng số phải bằng đúng 100.</summary>
    public static BusinessRuleException ScoreComponentWeightSumInvalid(decimal actualSum) => new(
        $"Tổng trọng số các thành phần điểm phải bằng {ScoreComponentRules.TotalWeightPercent}, "
        + $"hiện là {actualSum:0.##} (FR-FWK-01 [v1.1]).",
        ErrorCodes.ScoreComponentWeightSumInvalid,
        "Tổng trọng số không bằng 100",
        new Dictionary<string, object?> { ["actualSum"] = actualSum });

    /// <summary>
    /// Tên loại mốc dùng trong thông điệp lỗi. Khai lại ở đây để <c>Common/Errors</c> không phải
    /// tham chiếu namespace <c>Domain.Academic</c> chỉ vì hai chuỗi.
    /// </summary>
    private static class MilestoneTypeNames
    {
        public const string EligibilityCommittee = "EligibilityCommittee";
        public const string DefenseCommittee = "DefenseCommittee";
    }
}
