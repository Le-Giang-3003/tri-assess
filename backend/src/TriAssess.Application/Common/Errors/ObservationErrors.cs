using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi của module OBS (FR-OBS-01…11). Mỗi nguyên nhân một mã riêng (CLAUDE.md §3.2) — danh sách
/// đầy đủ ở <c>docs/api/obs.md</c>.
/// </summary>
/// <remarks>
/// Khoá <c>extensions</c> ở đây KHÔNG được trùng tên dành riêng của RFC 9457 (<c>code</c>,
/// <c>status</c>, <c>title</c>, <c>detail</c>, <c>type</c>, <c>instance</c>, <c>source</c>,
/// <c>traceId</c>, <c>errors</c>): <c>ApiProblemFactory</c> ném khi gặp, nên một khoá trùng sẽ
/// biến lỗi nghiệp vụ thành 500.
/// </remarks>
public static class ObservationErrors
{
    // ── FR-OBS-01, 04 · Quan sát nhận định ───────────────────────────────────────

    /// <summary>423 · Bộ minh chứng đã niêm phong nên quan sát Internal là CHỈ ĐỌC (BR-40).</summary>
    /// <remarks>
    /// Mã riêng, không dùng lại <c>SUBMISSION_SEALED</c> của EVD: ở đó niêm phong chặn việc nộp
    /// tài liệu, ở đây nó chặn GVHD sửa đánh giá của chính mình. Hai việc khác nhau nên frontend
    /// hiện hai thông điệp khác nhau.
    /// </remarks>
    public static LockedException ObservationSealed(DateTime sealedAt) => new(
        ErrorCodes.ObservationSealed,
        "Đánh giá Internal đã khoá",
        $"Bộ minh chứng của nhóm được niêm phong lúc {sealedAt:yyyy-MM-dd HH:mm} UTC, nên đánh giá "
        + "Internal của mốc này là chỉ đọc (BR-40). Khoá này tồn tại để không ai sửa trụ của mình "
        + "sau khi đã thấy trụ khác.",
        new Dictionary<string, object?> { ["sealedAt"] = sealedAt });

    /// <summary>400 · Nhận định không thuộc khung của mốc.</summary>
    public static BusinessRuleException ClaimNotInRoundFramework(int claimDefinitionId, int roundId) => new(
        $"Nhận định {claimDefinitionId} không thuộc khung đánh giá của mốc {roundId}. Ghi nhận chỉ "
        + "nhận các nhận định của chính khung đã gắn vào mốc (FR-FWK-01).",
        ErrorCodes.ClaimNotInRoundFramework,
        "Nhận định không thuộc khung của mốc",
        new Dictionary<string, object?>
        {
            ["claimDefinitionId"] = claimDefinitionId,
            ["roundId"] = roundId,
        });

    /// <summary>400 · Trụ này của nhận định là nguồn dẫn xuất, không ghi tay được.</summary>
    public static BusinessRuleException ClaimSourceNotManual(string claimCode, string source) => new(
        $"Nhận định {claimCode} không có nguồn ghi tay ở trụ {source}. Giá trị của trụ đó được hệ "
        + "thống dẫn xuất từ dữ liệu gốc (FR-TRI-01), nên ghi tay vào đây sẽ bị lần tính lại kế "
        + "tiếp ghi đè.",
        ErrorCodes.ClaimSourceNotManual,
        "Nhận định này không ghi tay được",
        new Dictionary<string, object?>
        {
            ["claimCode"] = claimCode,
            ["claimSource"] = source,
        });

    /// <summary>400 · Giá trị không dùng được cho kiểu của nhận định.</summary>
    public static BusinessRuleException ClaimValueInvalid(string claimCode, string valueType) => new(
        valueType switch
        {
            ClaimValueTypes.Level =>
                $"Nhận định {claimCode} là nhận định theo MỨC: gửi `level` là một trong "
                + $"{string.Join(", ", ClaimLevels.All)}.",
            ClaimValueTypes.YesNo =>
                $"Nhận định {claimCode} là nhận định CÓ/KHÔNG: gửi `yesNo` là true hoặc false.",
            _ =>
                $"Nhận định {claimCode} là nhận định SỐ: gửi `number` là giá trị đo được.",
        },
        ErrorCodes.ClaimValueInvalid,
        "Giá trị không đúng kiểu của nhận định",
        new Dictionary<string, object?>
        {
            ["claimCode"] = claimCode,
            ["claimValueType"] = valueType,
        });

    /// <summary>400 · <c>studentId</c> không khớp <c>Scope</c> của nhận định.</summary>
    public static BusinessRuleException ClaimStudentScopeMismatch(string claimCode, string scope) => new(
        scope == ClaimScopes.Individual
            ? $"Nhận định {claimCode} được chấm cho TỪNG SINH VIÊN nên phải gửi `studentId`."
            : $"Nhận định {claimCode} được chấm cho CẢ NHÓM nên không gửi `studentId`.",
        ErrorCodes.ClaimStudentScopeMismatch,
        "Phạm vi nhận định không khớp",
        new Dictionary<string, object?>
        {
            ["claimCode"] = claimCode,
            ["claimScope"] = scope,
        });

    /// <summary>400 · Sửa quan sát External sau khi khoá mà không ghi chú (FR-OBS-04).</summary>
    /// <remarks>
    /// Ghi chú bắt buộc là cơ chế của RQ2: một giá trị đổi sau khi lộ bằng chứng mà không có lý do
    /// thì cặp <c>InitialValue</c> / <c>Value</c> không giải thích được gì.
    /// </remarks>
    public static BusinessRuleException JudgmentNoteRequired(string claimCode) => new(
        $"Đánh giá của nhận định {claimCode} đã được khoá, nên mỗi lần sửa phải kèm ghi chú nói rõ "
        + "bằng chứng nào làm hội đồng đổi phán định (FR-OBS-04).",
        ErrorCodes.JudgmentNoteRequired,
        "Thiếu ghi chú cho lần sửa sau khi khoá",
        new Dictionary<string, object?> { ["claimCode"] = claimCode });

    // ── FR-OBS-02 · Bảng đóng góp ────────────────────────────────────────────────

    /// <summary>400 · Tổng tỉ lệ đóng góp không bằng 100.</summary>
    public static BusinessRuleException ContributionShareSumInvalid(decimal total) => new(
        $"Tổng tỉ lệ đóng góp hiện là {total:0.##}, phải bằng "
        + $"{ContributionRules.RequiredTotalSharePercent:0.##} (FR-OBS-02). Nhận định C4 so tỉ lệ "
        + "khai với tỉ lệ commit thật, nên một tổng khác 100 làm mẫu số của phép so sai.",
        ErrorCodes.ContributionShareSumInvalid,
        "Tổng tỉ lệ đóng góp không bằng 100",
        new Dictionary<string, object?> { ["totalSharePercent"] = total });

    /// <summary>400 · Bảng đóng góp không phủ đúng danh sách thành viên nhóm.</summary>
    public static BusinessRuleException ContributionMembersMismatch(
        IReadOnlyCollection<int> missingStudentIds,
        IReadOnlyCollection<int> unexpectedStudentIds) => new(
        "Bảng đóng góp phải có đúng một dòng cho mỗi thành viên của nhóm (FR-OBS-02): "
        + (missingStudentIds.Count > 0 ? $"còn thiếu {missingStudentIds.Count} thành viên. " : "")
        + (unexpectedStudentIds.Count > 0
            ? $"có {unexpectedStudentIds.Count} dòng của người không thuộc nhóm."
            : ""),
        ErrorCodes.ContributionMembersMismatch,
        "Bảng đóng góp không khớp danh sách nhóm",
        new Dictionary<string, object?>
        {
            ["missingStudentIds"] = missingStudentIds,
            ["unexpectedStudentIds"] = unexpectedStudentIds,
        });

    // ── FR-OBS-03 · Điểm OGA ─────────────────────────────────────────────────────

    /// <summary>423 · Phần OGA đã khoá vì buổi Council của nhóm đã bắt đầu.</summary>
    public static LockedException OgaScoresLocked(
        IReadOnlyCollection<byte> lockedReportNumbers,
        DateTime lockedAt) => new(
        ErrorCodes.OgaScoresLocked,
        "Điểm OGA đã khoá",
        $"Buổi hội đồng của nhóm đã bắt đầu lúc {lockedAt:yyyy-MM-dd HH:mm} UTC nên các phần "
        + $"{string.Join(", ", lockedReportNumbers)} không sửa được nữa (SRS §5.4 #9). Điểm quá "
        + "trình phải cố định trước khi hội đồng đọc nó.",
        new Dictionary<string, object?>
        {
            ["lockedReportNumbers"] = lockedReportNumbers,
            ["ogaLockedAt"] = lockedAt,
        });

    /// <summary>
    /// 409 · Kỳ chưa cấu hình phần OGA nào (FR-ACD-07 là tiền đề của FR-OBS-03).
    /// </summary>
    /// <remarks>
    /// Không có trọng số thì BR-36 không tính được OGA hiện tại, nên một điểm nhập vào lúc này chỉ
    /// là dữ liệu mồ côi: nó không đi vào công thức nào và không nuôi nhận định nào.
    /// </remarks>
    public static ConflictException OgaComponentsNotConfigured(int termId) => new(
        "Kỳ này chưa cấu hình bảy phần OGA nên chưa nhập điểm được. Program Manager khai trọng số "
        + "và điểm sàn của từng phần trước (FR-ACD-07) — không có trọng số thì OGA hiện tại không "
        + "tính được (BR-36).",
        ErrorCodes.OgaComponentsNotConfigured,
        "Kỳ chưa cấu hình phần OGA",
        new Dictionary<string, object?> { ["termId"] = termId });

    /// <summary>400 · Gửi điểm cho một phần OGA không có trong cấu hình của kỳ.</summary>
    public static BusinessRuleException OgaComponentNotInTerm(
        IReadOnlyCollection<byte> reportNumbers,
        int termId) => new(
        $"Phần {string.Join(", ", reportNumbers)} không có trong cấu hình OGA của kỳ. Mỗi kỳ có bộ "
        + "phần riêng do Program Manager khai (FR-ACD-07), nên bộ phần của kỳ trước không dùng lại "
        + "được.",
        ErrorCodes.OgaComponentNotInTerm,
        "Phần OGA không thuộc kỳ này",
        new Dictionary<string, object?>
        {
            ["reportNumbers"] = reportNumbers,
            ["termId"] = termId,
        });

    // ── FR-OBS-05, 06 · Demo ─────────────────────────────────────────────────────

    /// <summary>400 · Use case hoặc workflow không thuộc nhóm của lượt.</summary>
    public static BusinessRuleException DemoTargetNotInTeam(string targetKind, int targetId, int teamId) => new(
        $"{targetKind} {targetId} không thuộc nhóm {teamId} của lượt review này. Hội đồng chỉ ghi "
        + "kết quả demo cho phạm vi mà chính nhóm đó đã đăng ký (FR-REG-06, FR-REG-08).",
        ErrorCodes.DemoTargetNotInTeam,
        "Đối tượng demo không thuộc nhóm",
        new Dictionary<string, object?>
        {
            ["targetKind"] = targetKind,
            ["targetId"] = targetId,
            ["teamId"] = teamId,
        });

    // ── FR-OBS-07 · Điểm danh ────────────────────────────────────────────────────

    /// <summary>400 · Sinh viên không thuộc nhóm của lượt.</summary>
    public static BusinessRuleException AttendanceStudentNotInTeam(
        IReadOnlyCollection<int> studentIds,
        int teamId) => new(
        $"{studentIds.Count} sinh viên được điểm danh không thuộc nhóm {teamId}. Điểm danh của một "
        + "lượt chỉ gồm thành viên của chính nhóm được chấm (FR-OBS-07).",
        ErrorCodes.AttendanceStudentNotInTeam,
        "Sinh viên không thuộc nhóm",
        new Dictionary<string, object?>
        {
            ["studentIds"] = studentIds,
            ["teamId"] = teamId,
        });

    // ── FR-OBS-10 · Vòng đời lượt review ─────────────────────────────────────────

    /// <summary>409 · Lượt không mở được ở trạng thái hiện tại.</summary>
    public static ConflictException ReviewSessionNotOpenable(string status) => new(
        status == ReviewSessionStatuses.Completed
            ? "Lượt review đã đóng và KHÔNG mở lại được (FR-OBS-10). Biên bản và đánh giá của buổi "
              + "đã đóng là bản ghi cuối cùng của buổi đó."
            : $"Lượt review đang ở {status} nên không mở được.",
        ErrorCodes.ReviewSessionNotOpenable,
        "Lượt review không mở được",
        new Dictionary<string, object?> { ["sessionStatus"] = status });

    /// <summary>409 · Mở buổi khi bộ minh chứng chưa niêm phong.</summary>
    public static ConflictException SubmissionNotSealed(string submissionStatus) => new(
        $"Bộ minh chứng của nhóm đang ở {submissionStatus}. Buổi review chỉ mở được sau khi bộ minh "
        + "chứng được niêm phong (FR-OBS-10) — niêm phong là thứ bảo đảm hội đồng, công cụ và nhóm "
        + "nhìn cùng một bộ tài liệu (BR-19).",
        ErrorCodes.SubmissionNotSealed,
        "Bộ minh chứng chưa niêm phong",
        new Dictionary<string, object?> { ["submissionStatus"] = submissionStatus });

    /// <summary>409 · Thao tác cần lượt đang diễn ra.</summary>
    public static ConflictException ReviewSessionNotInProgress(string status) => new(
        $"Thao tác này cần lượt review đang diễn ra; hiện nó ở {status}. Mở buổi trước (FR-OBS-10).",
        ErrorCodes.ReviewSessionNotInProgress,
        "Lượt review chưa mở",
        new Dictionary<string, object?> { ["sessionStatus"] = status });

    /// <summary>409 · Đánh giá ban đầu đã khoá.</summary>
    public static ConflictException JudgmentsAlreadyLocked(DateTime lockedAt) => new(
        $"Đánh giá ban đầu của lượt đã được khoá lúc {lockedAt:yyyy-MM-dd HH:mm} UTC. Khoá chỉ xảy "
        + "ra một lần — nó là mốc chụp `initialValue` của dữ liệu RQ2 (BR-31).",
        ErrorCodes.JudgmentsAlreadyLocked,
        "Đánh giá ban đầu đã khoá",
        new Dictionary<string, object?> { ["judgmentLockedAt"] = lockedAt });

    /// <summary>409 · Đóng buổi khi chưa khoá đánh giá.</summary>
    public static ConflictException JudgmentsNotLocked() => new(
        "Phải khoá đánh giá ban đầu trước khi đóng buổi (FR-OBS-10). Đóng buổi mà chưa khoá sẽ để "
        + "lượt đó không bao giờ có `initialValue`, và dữ liệu blind-then-reveal của buổi mất hẳn.",
        ErrorCodes.JudgmentsNotLocked,
        "Chưa khoá đánh giá ban đầu");

    /// <summary>409 · Đóng buổi khi chưa điểm danh đủ.</summary>
    public static ConflictException AttendanceIncomplete(IReadOnlyCollection<int> missingStudentIds) => new(
        $"Còn {missingStudentIds.Count} thành viên chưa được điểm danh. Đóng buổi yêu cầu đã điểm "
        + "danh đủ nhóm (FR-OBS-10) ⚠ SRS v1.0 §5.3 #9 (Report 3 bỏ) — tài liệu Review 1–2 nói điểm danh là tuỳ chọn, "
        + "FR-OBS-10 nói bắt buộc, và hệ thống đang theo FR-OBS-10.",
        ErrorCodes.AttendanceIncomplete,
        "Chưa điểm danh đủ nhóm",
        new Dictionary<string, object?> { ["missingStudentIds"] = missingStudentIds });

    // ── FR-OBS-11 · Biên bản đồng thời ───────────────────────────────────────────

    /// <summary>409 · Biên bản của lượt đã đóng là chỉ đọc.</summary>
    public static ConflictException MinutesReadOnly(string sessionStatus) => new(
        $"Lượt review đang ở {sessionStatus} nên biên bản là chỉ đọc (FR-OBS-11).",
        ErrorCodes.MinutesReadOnly,
        "Biên bản chỉ đọc",
        new Dictionary<string, object?> { ["sessionStatus"] = sessionStatus });

    /// <summary>423 · Quyết định của mốc đã được duyệt nên biên bản khoá theo nó.</summary>
    public static LockedException MinutesLockedByDecision() => new(
        ErrorCodes.MinutesLockedByDecision,
        "Biên bản đã khoá",
        "Quyết định của mốc này đã được mọi thành viên hội đồng duyệt, nên biên bản là chỉ đọc "
        + "(FR-OBS-11): sửa nó lúc này là sửa căn cứ của một quyết định đã ký.");

    /// <summary>428 · Thiếu <c>If-Match</c>.</summary>
    public static PreconditionRequiredException IfMatchRequired() => new(
        "Sửa hoặc xoá một dòng biên bản phải kèm header `If-Match` mang `rowVersion` của dòng mà "
        + "bạn đang nhìn. Nhiều thành viên hội đồng ghi cùng lúc, nên không có nó thì không phân "
        + "biệt được sửa trên bản mới nhất và ghi đè bản của người khác (FR-OBS-11).");

    /// <summary>
    /// 409 · Dòng biên bản đã bị người khác sửa — trả kèm nội dung hiện hành để client hiện cho
    /// người dùng đối chiếu, KHÔNG ghi đè (FR-OBS-11).
    /// </summary>
    public static ConflictException MinuteEntryConflict(
        int entryId,
        int currentRowVersion,
        string currentContent) => new(
        "Dòng biên bản này đã được người khác sửa từ lúc bạn mở nó. Nội dung hiện hành đi kèm lỗi "
        + "này — đối chiếu rồi gửi lại với `rowVersion` mới (FR-OBS-11).",
        ErrorCodes.MinuteEntryConflict,
        "Dòng biên bản đã bị sửa",
        new Dictionary<string, object?>
        {
            ["entryId"] = entryId,
            ["currentRowVersion"] = currentRowVersion,
            ["currentContent"] = currentContent,
        });

    // ── FR-OBS-08 · Hồ sơ minh chứng ─────────────────────────────────────────────

    /// <summary>409 · Hồ sơ minh chứng chưa sinh được vì bộ minh chứng chưa niêm phong.</summary>
    public static ConflictException DossierNotAvailable(string submissionStatus) => new(
        $"Bộ minh chứng đang ở {submissionStatus}. Hồ sơ minh chứng được sinh SAU khi niêm phong "
        + "(FR-OBS-08) để mọi người đọc cùng một bản.",
        ErrorCodes.DossierNotAvailable,
        "Hồ sơ minh chứng chưa sẵn sàng",
        new Dictionary<string, object?> { ["submissionStatus"] = submissionStatus });

    /// <summary>
    /// 403 · Thành viên hội đồng ghi dữ liệu trụ Industry khi lượt của nhóm đó chưa khoá đánh giá
    /// (BR-31).
    /// </summary>
    /// <remarks>
    /// <c>FORBIDDEN_BEFORE_JUDGMENT_LOCK</c> là mã 403 THỨ BA của NFR-05 + BR-31, và nó tồn tại
    /// riêng vì nguyên nhân khác hai mã kia: người gọi đúng role VÀ đúng phân công, chỉ là chưa
    /// tới lúc được xem.
    /// </remarks>
    public static ForbiddenException ForbiddenBeforeJudgmentLock(int reviewSessionId) => new(
        ErrorCodes.ForbiddenBeforeJudgmentLock,
        "Chưa khoá đánh giá ban đầu",
        "Bằng chứng của trụ Industry chỉ hiện sau khi hội đồng khoá đánh giá ban đầu của lượt "
        + "(BR-31). Thứ tự này là cốt lõi của mô hình: đánh giá của hội đồng phải được ghi trước "
        + "khi họ thấy kết quả công cụ, nếu không thì không còn ba nguồn độc lập để đối chiếu.",
        internalReason: $"ReviewSessionId={reviewSessionId} còn JudgmentLockedAt null");
}

/// <summary>
/// 428 · Server yêu cầu request có điều kiện (RFC 6585 §3) — thiếu <c>If-Match</c>.
/// </summary>
/// <remarks>
/// Đặt ở file lỗi của OBS vì OBS là module đầu tiên dùng <c>If-Match</c>, theo đúng tiền lệ của
/// <see cref="PayloadTooLargeException"/> và <see cref="UnsupportedMediaTypeException"/> ở
/// <c>AcademicErrors.cs</c>. Module sau dùng lại kiểu này, không khai thêm kiểu mới.
/// </remarks>
public sealed class PreconditionRequiredException(string? detail = null)
    : AppException(ErrorCodes.PreconditionRequired, "Thiếu điều kiện của request", detail)
{
    public override int StatusCode => 428;
    public override ErrorSource ErrorSource => ErrorSource.Validation;
}
