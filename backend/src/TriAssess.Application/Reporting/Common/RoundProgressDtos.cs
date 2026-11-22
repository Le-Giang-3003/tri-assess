namespace TriAssess.Application.Reporting.Common;

/// <summary>
/// FR-RPT-01 · Bảng tiến độ của MỘT mốc — sáu nhóm số của <c>SCR-27</c>.
/// </summary>
/// <remarks>
/// <para>
/// Sáu nhóm đúng theo thứ tự đặc tả: slot, bộ minh chứng, quan sát, xung đột, quyết định, kết luận.
/// Một endpoint trả cả sáu chứ không sáu endpoint, vì <c>SCR-27</c> hiện chúng CÙNG LÚC trên một
/// màn hình, và sáu lần gọi sẽ cho PM một ảnh ghép từ sáu thời điểm khác nhau — số không khớp nhau
/// trên cùng một màn hình là thứ làm người đọc mất tin vào cả bảng.
/// </para>
/// <para>
/// <b>Mọi nhóm đều mang <c>totalTeams</c> làm mẫu số</b> ở cấp ngoài: "12 nhóm đã niêm phong" vô
/// nghĩa khi không biết mốc có bao nhiêu nhóm, và để frontend tự chia là mời nó chia sai.
/// </para>
/// </remarks>
public sealed record RoundProgressDto
{
    public required int RoundId { get; init; }

    public required string RoundName { get; init; }

    /// <summary>Trạng thái vòng đời mốc — <c>Draft</c> … <c>Completed</c>.</summary>
    public required string RoundStatus { get; init; }

    /// <summary><c>Claims</c> hoặc <c>ScoreMatrix</c> — quyết định nhóm <see cref="Outcomes"/> có điểm hay không.</summary>
    public required string OutcomeMode { get; init; }

    /// <summary>Mẫu số của mọi tỉ lệ trong bảng: số nhóm đang hoạt động của kỳ.</summary>
    public required int TotalTeams { get; init; }

    public required RoundSlotProgressDto Slots { get; init; }

    public required RoundSubmissionProgressDto Submissions { get; init; }

    public required RoundObservationProgressDto Observations { get; init; }

    public required RoundConflictProgressDto Conflicts { get; init; }

    public required RoundDecisionProgressDto Decisions { get; init; }

    /// <summary>Phân bố kết luận hiệu lực, chỉ tính quyết định đã <c>Published</c>.</summary>
    public required IReadOnlyList<RoundOutcomeCountDto> Outcomes { get; init; }

    public required DateTime GeneratedAt { get; init; }
}

/// <summary>FR-RPT-01 · Slot và lượt review của mốc.</summary>
public sealed record RoundSlotProgressDto
{
    /// <summary>Số slot hội đồng đã mở.</summary>
    public required int CouncilSlots { get; init; }

    /// <summary>Số nhóm đã được xếp vào một lượt chưa bị huỷ.</summary>
    public required int TeamsScheduled { get; init; }

    /// <summary>
    /// Số nhóm CHƯA có lượt nào. Đây là con số PM cần nhất ở màn hình này: nó là việc còn phải làm.
    /// </summary>
    public required int TeamsUnscheduled { get; init; }

    public required int SessionsScheduled { get; init; }

    public required int SessionsInProgress { get; init; }

    public required int SessionsCompleted { get; init; }

    public required int SessionsCancelled { get; init; }
}

/// <summary>FR-RPT-01 · Bộ minh chứng của mốc.</summary>
public sealed record RoundSubmissionProgressDto
{
    public required int Draft { get; init; }

    public required int Finalized { get; init; }

    /// <summary>Đã niêm phong — chỉ bộ này hội đồng đọc được (<c>BR-24</c>).</summary>
    public required int Sealed { get; init; }

    /// <summary>Số nhóm chưa có dòng <c>Submissions</c> nào ở mốc này.</summary>
    public required int Missing { get; init; }
}

/// <summary>FR-RPT-01 · Quan sát đã ghi, theo trụ.</summary>
/// <remarks>
/// Tách theo trụ chứ không gộp một con số, vì ba trụ có ba chủ sở hữu khác nhau và một tổng lớn có
/// thể che việc một trụ hoàn toàn trống — đúng tình huống <c>TRI-2</c> sẽ trả <c>SingleSource</c>.
/// </remarks>
public sealed record RoundObservationProgressDto
{
    /// <summary>Trụ <c>Internal</c> — GVHD và hội đồng.</summary>
    public required int Internal { get; init; }

    /// <summary>Trụ <c>Industry</c> — số đo tự động và AI.</summary>
    public required int Industry { get; init; }

    /// <summary>Trụ <c>External</c> — quan sát từ bên ngoài.</summary>
    public required int External { get; init; }

    public required int Total { get; init; }
}

/// <summary>FR-RPT-01 · Nhận định theo trạng thái tam giác hoá.</summary>
public sealed record RoundConflictProgressDto
{
    public required int Pending { get; init; }

    public required int SingleSource { get; init; }

    public required int Consistent { get; init; }

    /// <summary>Đang xung đột — chặn quyết định (<c>ClaimResult.IsBlockingDecision</c>).</summary>
    public required int Conflict { get; init; }

    /// <summary>Đã được GVHD xử lý tay.</summary>
    public required int Resolved { get; init; }

    /// <summary>Thiếu bằng chứng — <c>BR-34</c>, KHÁC với "đạt 0 điểm".</summary>
    public required int InsufficientEvidence { get; init; }
}

/// <summary>FR-RPT-01 · Quyết định mốc theo trạng thái.</summary>
public sealed record RoundDecisionProgressDto
{
    public required int Draft { get; init; }

    public required int PendingApproval { get; init; }

    public required int Approved { get; init; }

    public required int Published { get; init; }

    /// <summary>Số nhóm chưa có quyết định nào ở mốc này.</summary>
    public required int Missing { get; init; }

    /// <summary>Công bố muộn so với hạn của mốc — <c>BR-29</c>.</summary>
    public required int PublishedLate { get; init; }

    /// <summary>Số mục cần xử lý bắt buộc còn chưa <c>Verified</c>, trên toàn mốc.</summary>
    public required int OpenMandatoryActionItems { get; init; }
}

/// <summary>FR-RPT-01 · Một mức kết luận và số nhóm đạt mức đó.</summary>
public sealed record RoundOutcomeCountDto
{
    /// <summary><c>Pass</c> · <c>PassWithRevisions</c> · <c>RetakeDefense2</c> · <c>Redo</c>.</summary>
    public required string Outcome { get; init; }

    public required int Teams { get; init; }
}
