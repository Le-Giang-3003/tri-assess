namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi của module ACD (FR-ACD-01…09). Mỗi nguyên nhân một mã riêng (CLAUDE.md §3.2) — danh sách
/// đầy đủ ở api doc §4.2.
/// </summary>
public static class AcademicErrors
{
    // ── FR-ACD-01 · Kỳ học ───────────────────────────────────────────────────────

    /// <summary>409 · Mã kỳ đã có.</summary>
    public static ConflictException TermCodeTaken(string code) => new(
        $"Đã có kỳ mang mã {code}. Mã kỳ là khoá nghiệp vụ nên không được trùng.",
        ErrorCodes.TermCodeTaken,
        "Mã kỳ đã tồn tại");

    /// <summary>409 · FR-ACD-01 chỉ cho xoá kỳ CHƯA CÓ NHÓM.</summary>
    public static ConflictException TermHasTeams(int teamCount) => new(
        $"Kỳ này đã có {teamCount} nhóm nên không xoá được. Đặt trạng thái kỳ về Closed nếu muốn đóng nó.",
        ErrorCodes.TermHasTeams,
        "Kỳ đã có nhóm",
        new Dictionary<string, object?> { ["teamCount"] = teamCount });

    /// <summary>400 · Hạn chốt baseline phải nằm trong khoảng của kỳ (BR-25).</summary>
    public static BusinessRuleException BaselineDeadlineOutsideTerm() => new(
        "Hạn chốt baseline phải nằm trong khoảng thời gian của kỳ (BR-25).",
        ErrorCodes.BaselineDeadlineOutsideTerm,
        "Hạn baseline ngoài khoảng kỳ");

    // ── FR-ACD-07 · Các phần OGA ─────────────────────────────────────────────────

    /// <summary>400 · Tổng trọng số phải bằng đúng 100.</summary>
    public static BusinessRuleException OgaWeightSumInvalid(decimal actualSum) => new(
        $"Tổng trọng số các phần OGA phải bằng 100, hiện là {actualSum:0.##} (FR-ACD-07, BR-36).",
        ErrorCodes.OgaWeightSumInvalid,
        "Tổng trọng số OGA không bằng 100",
        new Dictionary<string, object?> { ["actualSum"] = actualSum });

    /// <summary>
    /// 423 · Kỳ đã có điểm OGA đầu tiên. Khoá lại vì đổi trọng số sau khi đã chấm sẽ làm OGA của
    /// những sinh viên đã có điểm đổi ngược lại (BR-36).
    /// </summary>
    public static LockedException OgaComponentsLocked(int scoreCount) => new(
        ErrorCodes.OgaComponentsLocked,
        "Cấu hình OGA đã bị khoá",
        $"Kỳ này đã có {scoreCount} điểm OGA được nhập nên trọng số không đổi được nữa (FR-ACD-07). "
        + "Đổi trọng số lúc này sẽ làm OGA của những sinh viên đã chấm đổi theo.",
        new Dictionary<string, object?> { ["ogaScoreCount"] = scoreCount });

    // ── FR-ACD-02, 06 · Import ───────────────────────────────────────────────────

    /// <summary>400 · Request không kèm file.</summary>
    public static BadRequestException ImportFileRequired() => new(
        ErrorCodes.ImportFileRequired,
        "Thiếu file import",
        "Request phải là multipart/form-data và có đúng một file ở field `file`.");

    /// <summary>415 · Chỉ nhận <c>.xlsx</c> và <c>.csv</c>.</summary>
    public static AppException ImportFileUnsupported(string extension) =>
        new UnsupportedMediaTypeException(
            $"Phần mở rộng {extension} không được hỗ trợ. Chỉ nhận .xlsx và .csv.");

    /// <summary>413 · File vượt trần (NFR-07).</summary>
    public static AppException ImportFileTooLarge(long maxBytes) =>
        new PayloadTooLargeException(
            $"File vượt trần {maxBytes / (1024 * 1024)} MB (NFR-07).");

    /// <summary>400 · File không có dòng dữ liệu nào.</summary>
    public static BadRequestException ImportFileEmpty() => new(
        ErrorCodes.ImportFileEmpty,
        "File không có dữ liệu",
        "File đọc được nhưng không có dòng dữ liệu nào sau dòng tiêu đề.");

    /// <summary>400 · Thiếu cột bắt buộc — nêu rõ thiếu cột nào, không chỉ nói "sai định dạng".</summary>
    public static BadRequestException ImportFileMissingColumns(IReadOnlyList<string> missingColumns) => new(
        ErrorCodes.ImportFileMissingColumns,
        "File thiếu cột bắt buộc",
        $"Dòng tiêu đề thiếu các cột: {string.Join(", ", missingColumns)}.",
        extensions: new Dictionary<string, object?> { ["missingColumns"] = missingColumns });

    // ── FR-ACD-03, 05 · Nhóm ─────────────────────────────────────────────────────

    /// <summary>409 · Mã đề tài đã có trong kỳ.</summary>
    public static ConflictException TeamProjectCodeTaken(string projectCode) => new(
        $"Kỳ này đã có nhóm mang mã đề tài {projectCode}.",
        ErrorCodes.TeamProjectCodeTaken,
        "Mã đề tài đã tồn tại trong kỳ");

    /// <summary>400 · Đúng một leader (BR-05).</summary>
    public static BusinessRuleException TeamLeaderRequired(int leaderCount) => new(
        $"Nhóm phải có ĐÚNG MỘT leader, hiện khai {leaderCount} (FR-ACD-03, BR-05). "
        + "Leader là người duy nhất thực hiện các thao tác ghi của nhóm.",
        ErrorCodes.TeamLeaderRequired,
        "Nhóm phải có đúng một leader",
        new Dictionary<string, object?> { ["leaderCount"] = leaderCount });

    /// <summary>400 · Tối đa 2 GVHD (BR-13).</summary>
    public static BusinessRuleException TeamTooManySupervisors(int maxSupervisors, int actual) => new(
        $"Mỗi nhóm tối đa {maxSupervisors} GVHD, hiện khai {actual} (BR-13).",
        ErrorCodes.TeamTooManySupervisors,
        "Vượt số GVHD cho phép",
        new Dictionary<string, object?> { ["maxSupervisors"] = maxSupervisors, ["actual"] = actual });

    /// <summary>400 · Có GVHD thì phải có đúng một người là chính (BR-13).</summary>
    public static BusinessRuleException TeamPrimarySupervisorRequired() => new(
        "Nhóm có GVHD thì phải chỉ định ĐÚNG MỘT người là GVHD chính (BR-13).",
        ErrorCodes.TeamPrimarySupervisorRequired,
        "Thiếu GVHD chính");

    /// <summary>409 · Một sinh viên thuộc một nhóm mỗi kỳ.</summary>
    public static ConflictException StudentAlreadyInTeam(string studentCode, string otherProjectCode) => new(
        $"Sinh viên {studentCode} đã thuộc nhóm {otherProjectCode} của cùng kỳ. "
        + "Một sinh viên chỉ thuộc một nhóm mỗi kỳ.",
        ErrorCodes.StudentAlreadyInTeam,
        "Sinh viên đã thuộc nhóm khác",
        new Dictionary<string, object?> { ["studentCode"] = studentCode, ["teamProjectCode"] = otherProjectCode });

    /// <summary>423 · Mốc đầu tiên của kỳ đã mở đăng ký (api doc §4.2).</summary>
    public static LockedException TeamCompositionLocked(string roundName) => new(
        ErrorCodes.TeamCompositionLocked,
        "Thành phần nhóm đã bị khoá",
        $"Mốc \"{roundName}\" đã mở đăng ký slot nên thành phần nhóm không đổi được nữa: "
        + "lịch và hội đồng đã được xếp theo danh sách nhóm hiện tại.",
        new Dictionary<string, object?> { ["roundName"] = roundName });

    // ── FR-ACD-04 · Cấu hình mốc ─────────────────────────────────────────────────

    /// <summary>409 · Kỳ đã có mốc ở thứ tự này.</summary>
    public static ConflictException RoundSequenceTaken(int sequence) => new(
        $"Kỳ này đã có mốc ở thứ tự {sequence}. Thứ tự trong chuỗi mốc là khoá nghiệp vụ.",
        ErrorCodes.RoundSequenceTaken,
        "Thứ tự mốc đã được dùng");

    /// <summary>400 · Chỉ gán được khung đã <c>Published</c> (BR-21).</summary>
    public static BusinessRuleException FrameworkNotPublished(string status) => new(
        $"Khung đánh giá đang ở trạng thái {status}. Chỉ khung đã Published mới gán được cho một mốc "
        + "(FR-ACD-04, BR-21) — khung còn Draft vẫn sửa được nên quyết định dựa trên nó sẽ không truy vết được.",
        ErrorCodes.FrameworkNotPublished,
        "Khung chưa được publish");

    /// <summary>400 · Khung phải cùng <c>MilestoneType</c> với mốc.</summary>
    public static BusinessRuleException FrameworkMilestoneTypeMismatch(
        string frameworkMilestoneType, string roundMilestoneType) => new(
        $"Khung được chọn dành cho mốc loại {frameworkMilestoneType}, còn mốc này là {roundMilestoneType} (FR-ACD-04).",
        ErrorCodes.FrameworkMilestoneTypeMismatch,
        "Khung không cùng loại mốc");

    /// <summary>400 · Mốc <c>SecondDefense</c> không có khung riêng (SRS §5.5.1).</summary>
    public static BusinessRuleException FrameworkNotAllowedForSecondDefense() => new(
        "Mốc SecondDefense không khai khung riêng: tiêu chí của từng hạng mục lấy từ khung mà quyết định "
        + "nguồn đã dùng (SRS §5.5.1). Gửi `sourceRoundId` thay cho `frameworkId`.",
        ErrorCodes.FrameworkNotAllowedForSecondDefense,
        "Mốc SecondDefense không có khung riêng");

    /// <summary>400 · Mốc <c>SecondDefense</c> phải có mốc nguồn.</summary>
    public static BusinessRuleException SourceRoundRequired() => new(
        "Mốc SecondDefense phải trỏ `sourceRoundId` tới một mốc binding cùng kỳ (FR-ACD-08, SRS §5.5.1).",
        ErrorCodes.SourceRoundRequired,
        "Thiếu mốc nguồn");

    /// <summary>400 · Chỉ mốc <c>SecondDefense</c> có mốc nguồn.</summary>
    public static BusinessRuleException SourceRoundNotAllowed(string milestoneType) => new(
        $"Chỉ mốc SecondDefense khai `sourceRoundId`; mốc này là {milestoneType} nên phải có `frameworkId`.",
        ErrorCodes.SourceRoundNotAllowed,
        "Mốc này không có mốc nguồn");

    /// <summary>400 · Mốc nguồn phải cùng kỳ.</summary>
    public static BusinessRuleException SourceRoundNotInSameTerm() => new(
        "Mốc nguồn phải thuộc CÙNG KỲ với mốc SecondDefense (FR-ACD-08). "
        + "Clone chuỗi mốc sẽ ánh xạ lại mốc nguồn sang kỳ đích, không trỏ sang kỳ cũ.",
        ErrorCodes.SourceRoundNotInSameTerm,
        "Mốc nguồn thuộc kỳ khác");

    /// <summary>400 · Mốc nguồn phải là mốc binding, tức <c>OutcomeMode ≠ None</c>.</summary>
    public static BusinessRuleException SourceRoundNotBinding(string sourceOutcomeMode) => new(
        $"Mốc nguồn phải là mốc binding — mốc có ra kết luận, tức OutcomeMode khác None (SRS §5.5.1). "
        + $"Mốc đã chọn có OutcomeMode = {sourceOutcomeMode}, nên không có hạng mục nào để chuyển sang Council 2.",
        ErrorCodes.SourceRoundNotBinding,
        "Mốc nguồn không phải mốc binding");

    /// <summary>409 · Cấu hình chỉ sửa được khi mốc còn <c>Draft</c>/<c>SlotRegistration</c>.</summary>
    public static ConflictException RoundNotConfigurable(string status) => new(
        $"Mốc đang ở trạng thái {status}. Cấu hình chỉ sửa được khi mốc còn Draft hoặc SlotRegistration (FR-ACD-04).",
        ErrorCodes.RoundNotConfigurable,
        "Mốc không còn sửa cấu hình được",
        new Dictionary<string, object?> { ["currentStatus"] = status });

    /// <summary>400 · Chỉ chọn được tag đang hoạt động.</summary>
    public static BusinessRuleException ArtifactTypeInactive(IReadOnlyList<string> codes) => new(
        $"Các tag sau đang bị vô hiệu hoá nên không chọn làm tài liệu bắt buộc được: {string.Join(", ", codes)} (FR-ACD-04).",
        ErrorCodes.ArtifactTypeInactive,
        "Tag tài liệu đã bị vô hiệu hoá");

    // ── FR-ACD-08 · Vòng đời mốc ─────────────────────────────────────────────────

    /// <summary>423 · Mốc <c>Closed</c> là chỉ đọc.</summary>
    public static LockedException RoundClosed() => new(
        ErrorCodes.RoundClosed,
        "Mốc đã khoá sổ",
        "Mốc ở trạng thái Closed là CHỈ ĐỌC (FR-ACD-08).");

    /// <summary>409 · Nhảy cóc hoặc quay lui không được phép.</summary>
    public static ConflictException TransitionNotAllowed(string from, string to, string? allowedNext) => new(
        allowedNext is null
            ? $"Không chuyển được từ {from} sang {to}: {from} là trạng thái cuối của vòng đời."
            : $"Không chuyển được từ {from} sang {to}: vòng đời không cho nhảy cóc. "
              + $"Bước tiếp theo hợp lệ là {allowedNext}"
              + (from == RoundStatusNames.SlotRegistration ? ", hoặc quay lui về Draft." : "."),
        ErrorCodes.TransitionNotAllowed,
        "Bước chuyển không hợp lệ",
        new Dictionary<string, object?>
        {
            ["from"] = from,
            ["to"] = to,
            ["allowedNext"] = allowedNext,
        });

    /// <summary>
    /// 409 · Đúng thứ tự nhưng chưa đủ điều kiện. Kèm <c>blockers</c> vì FR-ACD-08 yêu cầu LIỆT KÊ
    /// các mục còn thiếu — từ chối mà không nói thiếu gì thì PM không biết phải làm gì tiếp.
    /// </summary>
    public static ConflictException TransitionPreconditionsNotMet(
        string from, string to, IReadOnlyList<object> blockers) => new(
        $"Chưa đủ điều kiện để chuyển từ {from} sang {to}: còn {blockers.Count} mục chưa thoả. "
        + "Xem `blockers` để biết thiếu gì.",
        ErrorCodes.TransitionPreconditionsNotMet,
        "Chưa đủ điều kiện chuyển trạng thái",
        new Dictionary<string, object?>
        {
            ["from"] = from,
            ["to"] = to,
            ["blockers"] = blockers,
        });

    // ── FR-ACD-09 · Clone chuỗi mốc ──────────────────────────────────────────────

    /// <summary>409 · Kỳ đích phải chưa có mốc nào.</summary>
    public static ConflictException TargetTermHasRounds(int roundCount) => new(
        $"Kỳ đích đã có {roundCount} mốc. FR-ACD-09 chỉ clone vào kỳ chưa có mốc nào — "
        + "nếu không, thứ tự mốc của hai nguồn sẽ chồng nhau.",
        ErrorCodes.TargetTermHasRounds,
        "Kỳ đích đã có mốc",
        new Dictionary<string, object?> { ["roundCount"] = roundCount });

    /// <summary>400 · Kỳ nguồn không có mốc nào.</summary>
    public static BusinessRuleException SourceTermHasNoRounds() => new(
        "Kỳ nguồn không có mốc nào để clone.",
        ErrorCodes.SourceTermHasNoRounds,
        "Kỳ nguồn chưa có mốc");

    /// <summary>409 · Không có phiên bản <c>Published</c> nào để trỏ sang.</summary>
    public static ConflictException FrameworkNoPublishedVersion(string frameworkCode, string milestoneType) => new(
        $"Không tìm thấy phiên bản Published nào của khung {frameworkCode} cho loại mốc {milestoneType}. "
        + "Publish một phiên bản trước, hoặc chọn chiến lược KeepVersion.",
        ErrorCodes.FrameworkNoPublishedVersion,
        "Không có phiên bản khung đã publish",
        new Dictionary<string, object?> { ["frameworkCode"] = frameworkCode, ["milestoneType"] = milestoneType });
}

/// <summary>
/// Tên trạng thái mốc dùng trong thông điệp lỗi. Khai lại ở tầng Errors để
/// <see cref="AcademicErrors"/> không phải tham chiếu Domain chỉ vì một chuỗi.
/// </summary>
internal static class RoundStatusNames
{
    public const string SlotRegistration = "SlotRegistration";
}

/// <summary>413 · File vượt trần dung lượng (NFR-07, api doc §1.5).</summary>
public sealed class PayloadTooLargeException(string? detail = null)
    : AppException(ErrorCodes.PayloadTooLarge, "File quá lớn", detail)
{
    public override int StatusCode => 413;
    public override ErrorSource ErrorSource => ErrorSource.Validation;
}

/// <summary>
/// 415 · Loại file không được hỗ trợ (<c>docs/api/README.md</c> §1.4).
/// </summary>
/// <remarks>
/// <paramref name="code"/> cho phép một nguyên nhân khác dùng chung status 415 với mã riêng của
/// nó — <c>ARTIFACT_SIGNATURE_MISMATCH</c> của NFR-07 là trường hợp đó: loại file nằm trong danh
/// sách cho phép, chỉ NỘI DUNG không phải thứ nó khai, và frontend phải nói hai điều khác nhau
/// (CLAUDE.md §3.2).
/// </remarks>
public sealed class UnsupportedMediaTypeException(string? detail = null, string? code = null)
    : AppException(code ?? ErrorCodes.UnsupportedMediaType, "Loại file không được hỗ trợ", detail)
{
    public override int StatusCode => 415;
    public override ErrorSource ErrorSource => ErrorSource.Validation;
}
