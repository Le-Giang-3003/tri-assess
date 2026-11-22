using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi của module SCH (FR-SCH-01…13). Mỗi nguyên nhân một mã riêng (CLAUDE.md §3.2) — danh sách
/// đầy đủ ở <c>docs/api/sch.md</c>.
/// </summary>
public static class SchedulingErrors
{
    // ── FR-SCH-01, FR-SCH-02 · Khuôn slot và slot ────────────────────────────────

    /// <summary>400 · Hai khuôn slot chồng giờ nhau.</summary>
    public static BadRequestException SlotTemplateOverlap(byte first, byte second) => new(
        ErrorCodes.SlotTemplateOverlap,
        "Khuôn slot chồng giờ",
        $"Slot {first} và slot {second} chồng giờ nhau. Năm slot trong ngày phải rời nhau (BR-10).",
        extensions: new Dictionary<string, object?> { ["slotNumbers"] = new[] { first, second } });

    /// <summary>409 · Không còn khuôn nào đang hoạt động thì không có gì để sinh slot từ đó.</summary>
    public static ConflictException NoActiveSlotTemplate() => new(
        "Không có khuôn slot nào đang hoạt động. Admin phải bật ít nhất một khuôn trước khi sinh slot "
        + "(FR-SCH-01).",
        ErrorCodes.NoActiveSlotTemplate,
        "Chưa có khuôn slot hoạt động");

    /// <summary>409 · Mốc đã có slot ở đúng giờ đó.</summary>
    public static ConflictException TimeSlotAlreadyExists(DateTime startAt) => new(
        $"Mốc này đã có slot bắt đầu lúc {startAt:yyyy-MM-dd HH:mm} UTC. Khoá nghiệp vụ của một slot là "
        + "(mốc, giờ bắt đầu).",
        ErrorCodes.TimeSlotAlreadyExists,
        "Slot đã tồn tại",
        new Dictionary<string, object?> { ["startAt"] = startAt });

    /// <summary>400 · Slot gửi lên thuộc mốc khác.</summary>
    public static BusinessRuleException TimeSlotNotInRound(IReadOnlyList<int> timeSlotIds) => new(
        "Có slot không thuộc mốc đang thao tác. Chỉ đăng ký rảnh trên slot của chính mốc đó.",
        ErrorCodes.TimeSlotNotInRound,
        "Slot không thuộc mốc",
        new Dictionary<string, object?> { ["timeSlotIds"] = timeSlotIds });

    /// <summary>409 · Mốc đã qua <c>SlotRegistration</c> nên tập slot bị đóng.</summary>
    public static ConflictException TimeSlotsLocked(string roundStatus) => new(
        $"Mốc đang ở {roundStatus} nên không sinh thêm hay xoá slot được nữa — nhóm và giảng viên đã "
        + "khai lịch rảnh trên tập slot hiện tại (FR-SCH-02).",
        ErrorCodes.TimeSlotsLocked,
        "Tập slot đã bị khoá",
        new Dictionary<string, object?> { ["roundStatus"] = roundStatus });

    // ── FR-SCH-03, FR-SCH-04 · Đăng ký lịch rảnh ─────────────────────────────────

    /// <summary>409 · Mốc không ở <c>SlotRegistration</c>.</summary>
    public static ConflictException SlotRegistrationClosed(string roundStatus) => new(
        $"Cửa sổ đăng ký lịch rảnh chỉ mở khi mốc ở trạng thái SlotRegistration; mốc đang ở {roundStatus}.",
        ErrorCodes.SlotRegistrationClosed,
        "Cửa sổ đăng ký lịch rảnh không mở",
        new Dictionary<string, object?> { ["roundStatus"] = roundStatus });

    /// <summary>400 · Quá hạn chung của mốc (BR-04).</summary>
    public static BusinessRuleException SlotRegistrationDeadlinePassed(DateTime deadline) => new(
        $"Đã quá hạn đăng ký lịch rảnh của mốc ({deadline:yyyy-MM-dd HH:mm} UTC). Liên hệ Program Manager "
        + "nếu cần mở lại (BR-04).",
        ErrorCodes.SlotRegistrationDeadlinePassed,
        "Quá hạn đăng ký lịch rảnh",
        new Dictionary<string, object?> { ["deadline"] = deadline });

    /// <summary>400 · Nhóm phải khai ĐÚNG số slot mà mốc yêu cầu (BR-04).</summary>
    public static BusinessRuleException TeamSlotCountInvalid(int submitted, int required) => new(
        $"Nhóm phải chọn đúng {required} slot, hiện gửi {submitted} (BR-04). Cả tập được lưu một lần, "
        + "không lưu từng slot.",
        ErrorCodes.TeamSlotCountInvalid,
        "Số slot của nhóm không đúng",
        new Dictionary<string, object?>
        {
            ["submittedCount"] = submitted,
            ["requiredCount"] = required,
        });

    // ── FR-SCH-05, 06, 09 · Lần chạy xếp lịch ────────────────────────────────────

    /// <summary>409 · Mốc không ở <c>Scheduling</c>.</summary>
    public static ConflictException RoundNotScheduling(string roundStatus) => new(
        $"Xếp lịch chỉ chạy khi mốc ở trạng thái Scheduling; mốc đang ở {roundStatus} (FR-ACD-08).",
        ErrorCodes.RoundNotScheduling,
        "Mốc không ở trạng thái xếp lịch",
        new Dictionary<string, object?> { ["roundStatus"] = roundStatus });

    /// <summary>409 · Chỉ lần chạy <c>Succeeded</c> áp dụng được.</summary>
    public static ConflictException ScheduleRunNotSucceeded(string status) => new(
        $"Chỉ áp dụng được lần chạy ở trạng thái Succeeded; lần chạy này đang ở {status} (FR-SCH-06).",
        ErrorCodes.ScheduleRunNotSucceeded,
        "Lần chạy chưa thành công",
        new Dictionary<string, object?> { ["currentStatus"] = status });

    /// <summary>409 · Lần chạy này đã áp dụng.</summary>
    public static ConflictException ScheduleRunAlreadyApplied() => new(
        "Lần chạy này đã được áp dụng. Áp dụng lần hai không có nghĩa (FR-SCH-06).",
        ErrorCodes.ScheduleRunAlreadyApplied,
        "Lần chạy đã được áp dụng");

    /// <summary>409 · Mỗi pha chỉ MỘT lần chạy được áp dụng.</summary>
    public static ConflictException SchedulePhaseAlreadyApplied(string runType, int appliedRunId) => new(
        $"Pha {runType} của mốc này đã có lần chạy #{appliedRunId} được áp dụng. Mỗi pha chỉ một lần chạy "
        + "được áp dụng (FR-SCH-06).",
        ErrorCodes.SchedulePhaseAlreadyApplied,
        "Pha này đã có lần chạy được áp dụng",
        new Dictionary<string, object?>
        {
            ["runType"] = runType,
            ["appliedRunId"] = appliedRunId,
        });

    /// <summary>409 · Pha 2 cần pha 1 đã áp dụng — không có council slot thì không gán phòng.</summary>
    public static ConflictException SchedulePhase1NotApplied() => new(
        "Gán phòng là pha 2 nên cần một lần chạy pha 1 đã được áp dụng (hoặc lịch lập tay) trước đó "
        + "(FR-SCH-09).",
        ErrorCodes.SchedulePhase1NotApplied,
        "Pha 1 chưa được áp dụng");

    // ── FR-SCH-07, 12, 13 · Hội đồng và lượt review ──────────────────────────────

    /// <summary>409 · Mã hội đồng đã có trong mốc.</summary>
    public static ConflictException CouncilCodeTaken(string code) => new(
        $"Mốc này đã có hội đồng mang mã {code}. Khoá nghiệp vụ của một hội đồng là (mốc, mã).",
        ErrorCodes.CouncilCodeTaken,
        "Mã hội đồng đã tồn tại",
        new Dictionary<string, object?> { ["councilCode"] = code });

    /// <summary>
    /// 400 · Vi phạm ràng buộc cứng. <c>blockers</c> nêu rõ MÃ ràng buộc và câu giải thích, vì
    /// FR-SCH-05 đòi "giải thích được khi vô nghiệm" và FR-SCH-07/12/13 dùng chung bộ kiểm tra đó.
    /// </summary>
    public static BusinessRuleException ConstraintViolated(IReadOnlyList<ScheduleBlocker> blockers) => new(
        "Thao tác vi phạm ràng buộc cứng của việc xếp lịch; xem `blockers` để biết ràng buộc nào "
        + "(SRS §5.4).",
        ErrorCodes.ScheduleConstraintViolated,
        "Vi phạm ràng buộc xếp lịch",
        new Dictionary<string, object?>
        {
            ["blockers"] = blockers
                .Select(b => new Dictionary<string, object?>
                {
                    ["constraint"] = b.Constraint,
                    ["message"] = b.Message,
                })
                .ToList(),
        });

    /// <summary>409 · Hội đồng còn lượt review treo vào.</summary>
    public static ConflictException CouncilHasSessions(int sessionCount) => new(
        $"Hội đồng này còn {sessionCount} lượt review. Chuyển hoặc huỷ các lượt đó trước (FR-SCH-07, "
        + "FR-SCH-12).",
        ErrorCodes.CouncilHasSessions,
        "Hội đồng còn lượt review",
        new Dictionary<string, object?> { ["sessionCount"] = sessionCount });

    /// <summary>
    /// 409 · FR-SCH-13 chỉ cho thay người khi MỌI lượt của hội đồng còn <c>Scheduled</c>: buổi đã
    /// mở thì người mới không có mặt ở phần đã diễn ra, và quan sát đã ghi không quy được cho ai.
    /// </summary>
    public static ConflictException CouncilNotReplaceable(IReadOnlyList<string> blockingStatuses) => new(
        "Chỉ thay được thành viên khi mọi lượt review của hội đồng còn ở Scheduled; hội đồng này đã có "
        + $"lượt ở {string.Join(", ", blockingStatuses.Distinct())} (FR-SCH-13) ⚠ SRS v1.0 §5.3 #10 (Report 3 bỏ).",
        ErrorCodes.CouncilNotReplaceable,
        "Hội đồng đã bắt đầu làm việc",
        new Dictionary<string, object?> { ["blockingStatuses"] = blockingStatuses.Distinct().ToList() });

    /// <summary>409 · Lượt đã đóng.</summary>
    public static ConflictException SessionAlreadyCompleted() => new(
        "Lượt review đã đóng nên không huỷ hay xếp lại được (FR-SCH-12, FR-OBS-10).",
        ErrorCodes.SessionAlreadyCompleted,
        "Lượt review đã đóng");

    /// <summary>409 · Lượt đã huỷ.</summary>
    public static ConflictException SessionAlreadyCancelled() => new(
        "Lượt review đã bị huỷ. Tạo lượt mới cho nhóm nếu cần xếp lại (FR-SCH-12).",
        ErrorCodes.SessionAlreadyCancelled,
        "Lượt review đã bị huỷ");

    /// <summary>409 · Quyết định của mốc đã chốt nên không huỷ được lượt đã sinh ra nó.</summary>
    public static ConflictException SessionDecisionAlreadyApproved(string decisionStatus) => new(
        $"Quyết định của mốc cho nhóm này đã ở {decisionStatus} nên không huỷ được lượt review đã "
        + "sinh ra nó (FR-SCH-12). Nếu phải xếp lại thì phải mở lại quyết định trước.",
        ErrorCodes.SessionDecisionAlreadyApproved,
        "Quyết định của mốc đã chốt",
        new Dictionary<string, object?> { ["decisionStatus"] = decisionStatus });

    /// <summary>409 · Council slot đã đủ nhóm hoặc vị trí đã có nhóm khác (H5, BR-11).</summary>
    public static ConflictException CouncilSlotCapacityReached(int capacity) => new(
        $"Council slot này đã nhận đủ {capacity} nhóm (ràng buộc cứng H5, BR-11).",
        ErrorCodes.CouncilSlotCapacityReached,
        "Council slot đã đủ nhóm",
        new Dictionary<string, object?> { ["capacity"] = capacity });

    // ── FR-SCH-08, FR-SCH-09 · Phòng ─────────────────────────────────────────────

    /// <summary>409 · Mã phòng đã có.</summary>
    public static ConflictException RoomCodeTaken(string code) => new(
        $"Đã có phòng mang mã {code}. Mã phòng là khoá nghiệp vụ.",
        ErrorCodes.RoomCodeTaken,
        "Mã phòng đã tồn tại",
        new Dictionary<string, object?> { ["roomCode"] = code });

    /// <summary>400 · Phòng đang bị vô hiệu hoá.</summary>
    public static BusinessRuleException RoomInactive(string code) => new(
        $"Phòng {code} đang bị vô hiệu hoá nên không gán được. Phòng chỉ vô hiệu hoá, không xoá "
        + "(FR-SCH-08).",
        ErrorCodes.RoomInactive,
        "Phòng đang bị vô hiệu hoá",
        new Dictionary<string, object?> { ["roomCode"] = code });

    /// <summary>409 · Phòng đã có hội đồng khác ở slot đó.</summary>
    public static ConflictException RoomOccupied(string roomCode) => new(
        $"Phòng {roomCode} đã có một hội đồng khác ở slot này. Một phòng phục vụ một hội đồng mỗi slot.",
        ErrorCodes.RoomOccupied,
        "Phòng đã có hội đồng khác",
        new Dictionary<string, object?> { ["roomCode"] = roomCode });

    // ── FR-SCH-10 · Công bố lịch ─────────────────────────────────────────────────

    /// <summary>
    /// 409 · Chưa đủ điều kiện công bố. <c>blockers</c> liệt kê cái còn thiếu, vì FR-SCH-10 đòi
    /// liệt kê chứ không chỉ từ chối.
    /// </summary>
    public static ConflictException ScheduleNotReadyToPublish(IReadOnlyList<ScheduleBlocker> blockers) => new(
        "Lịch chưa đủ điều kiện công bố; xem `blockers` để biết còn thiếu gì (FR-SCH-10).",
        ErrorCodes.ScheduleNotReadyToPublish,
        "Lịch chưa đủ điều kiện công bố",
        new Dictionary<string, object?>
        {
            ["blockers"] = blockers
                .Select(b => new Dictionary<string, object?>
                {
                    ["constraint"] = b.Constraint,
                    ["message"] = b.Message,
                })
                .ToList(),
        });
}

/// <summary>
/// Một lý do khiến thao tác xếp lịch không được phép. <paramref name="Constraint"/> là mã ổn định
/// (<see cref="HardConstraints"/> hoặc một mã điều kiện công bố), <paramref name="Message"/> là câu
/// cho PM đọc.
/// </summary>
/// <remarks>
/// Hai field tách nhau vì frontend nhóm theo mã còn người đọc cần câu — giống cách <c>code</c> và
/// <c>title</c> của envelope lỗi tách nhau (CLAUDE.md §3.1).
/// </remarks>
public sealed record ScheduleBlocker(string Constraint, string Message)
{
    /// <summary>Blocker của một ràng buộc cứng, lấy luôn câu giải thích chuẩn của nó.</summary>
    public static ScheduleBlocker ForConstraint(string constraint, string? detail = null) =>
        new(constraint, detail is null
            ? HardConstraints.Describe(constraint)
            : $"{HardConstraints.Describe(constraint)} {detail}");
}
