namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Một khuôn giờ trong ngày review — FR-SCH-01. Giờ ra JSON dạng <c>"HH:mm"</c> vì nó là giờ
/// ĐỊA PHƯƠNG của cơ sở, không phải một thời điểm UTC.
/// </summary>
public sealed record SlotTemplateDto
{
    public required byte SlotNumber { get; init; }

    /// <summary><c>"07:00"</c>.</summary>
    public required string StartTime { get; init; }

    /// <summary><c>"09:15"</c>.</summary>
    public required string EndTime { get; init; }

    /// <summary>Khuôn bị tắt không sinh slot mới; slot ĐÃ SINH không bị ảnh hưởng.</summary>
    public required bool IsActive { get; init; }
}

/// <summary>Một slot cụ thể của một mốc — FR-SCH-02.</summary>
public sealed record TimeSlotDto
{
    public required int Id { get; init; }
    public required byte SlotNumber { get; init; }
    public required DateTime StartAt { get; init; }
    public required DateTime EndAt { get; init; }
}

/// <summary>Một phòng — FR-SCH-08.</summary>
public sealed record RoomDto
{
    public required int Id { get; init; }
    public required string Code { get; init; }
    public required string? Building { get; init; }

    /// <summary>Phòng bị tắt không gán được nữa, nhưng lịch cũ vẫn trỏ về được (BR-16).</summary>
    public required bool IsActive { get; init; }
}

/// <summary>
/// Một slot kèm việc người gọi (hoặc nhóm của họ) có khai rảnh ở đó hay không — FR-SCH-03,
/// FR-SCH-04. Frontend vẽ nguyên bảng chọn từ danh sách này, không phải tự ghép hai nguồn.
/// </summary>
public sealed record SlotAvailabilityDto
{
    public required int TimeSlotId { get; init; }
    public required byte SlotNumber { get; init; }
    public required DateTime StartAt { get; init; }
    public required DateTime EndAt { get; init; }
    public required bool IsAvailable { get; init; }
}

/// <summary>
/// Lịch rảnh của người gọi ở một mốc — FR-SCH-03. <see cref="IsOpen"/> là thứ frontend dùng để
/// khoá nút Lưu; không phải suy ra từ <see cref="RoundStatus"/> và <see cref="Deadline"/>.
/// </summary>
public sealed record LecturerAvailabilityDto
{
    public required int RoundId { get; init; }
    public required string RoundName { get; init; }
    public required string RoundStatus { get; init; }

    /// <summary>Hạn chung của mốc (BR-04); <c>null</c> = mốc chưa đặt hạn.</summary>
    public required DateTime? Deadline { get; init; }

    /// <summary>Còn sửa được không — mốc ở <c>SlotRegistration</c> và chưa quá hạn.</summary>
    public required bool IsOpen { get; init; }

    /// <summary>KHÔNG có trần số slot (BR-03) — field này chỉ để hiện số đã chọn.</summary>
    public required int SelectedCount { get; init; }

    public required IReadOnlyList<SlotAvailabilityDto> Slots { get; init; }
}

/// <summary>
/// Lịch rảnh của một nhóm ở một mốc — FR-SCH-04. Khác bản của giảng viên ở
/// <see cref="RequiredSlotCount"/>: nhóm phải chọn ĐÚNG con số đó (BR-04).
/// </summary>
public sealed record TeamAvailabilityDto
{
    public required int RoundId { get; init; }
    public required string RoundName { get; init; }
    public required string RoundStatus { get; init; }
    public required int TeamId { get; init; }
    public required string ProjectCode { get; init; }
    public required DateTime? Deadline { get; init; }
    public required bool IsOpen { get; init; }

    /// <summary>Số slot nhóm phải chọn, ĐÚNG BẰNG (BR-04). Đọc từ cấu hình của mốc (NFR-21).</summary>
    public required int RequiredSlotCount { get; init; }

    public required int SelectedCount { get; init; }

    /// <summary>Leader đã khai; <c>null</c> khi nhóm chưa khai gì.</summary>
    public required int? RegisteredByStudentId { get; init; }

    public required DateTime? RegisteredAt { get; init; }

    public required IReadOnlyList<SlotAvailabilityDto> Slots { get; init; }
}

/// <summary>
/// Một lần chạy xếp lịch — FR-SCH-05, FR-SCH-06, FR-SCH-09. Client poll endpoint chi tiết cho tới
/// khi <see cref="Status"/> khác <c>Running</c>.
/// </summary>
public sealed record ScheduleRunDto
{
    public required int Id { get; init; }
    public required int RoundId { get; init; }

    /// <summary><c>TeamScheduling</c> (pha 1) · <c>RoomAssignment</c> (pha 2).</summary>
    public required string RunType { get; init; }

    public required string Algorithm { get; init; }

    /// <summary><c>Running</c> · <c>Succeeded</c> · <c>Infeasible</c> · <c>Failed</c>.</summary>
    public required string Status { get; init; }

    /// <summary>Giá trị hàm mục tiêu — dùng để so sánh các lần chạy (FR-SCH-06).</summary>
    public required decimal? ObjectiveValue { get; init; }

    /// <summary>Số nhóm chưa xếp được. &gt; 0 đi cùng <c>Infeasible</c>.</summary>
    public required int? UnscheduledTeams { get; init; }

    /// <summary>Số lần đổi phòng — chỉ pha 2 (BR-16).</summary>
    public required int? RoomChanges { get; init; }

    /// <summary>
    /// Lý do vô nghiệm và cảnh báo, nhiều dòng. Frontend hiện NGUYÊN VĂN cho PM: FR-SCH-05 đòi
    /// "giải thích được khi vô nghiệm".
    /// </summary>
    public required string? Log { get; init; }

    public required bool IsApplied { get; init; }
    public required DateTime? AppliedAt { get; init; }
    public required int TriggeredByUserId { get; init; }
    public required DateTime StartedAt { get; init; }
    public required DateTime? FinishedAt { get; init; }

    /// <summary>Số hội đồng và số lượt mà lần chạy này tạo ra (0 khi chưa áp dụng).</summary>
    public required int CouncilCount { get; init; }

    public required int SessionCount { get; init; }
}

/// <summary>Một thành viên hội đồng — FR-SCH-05, FR-SCH-07, FR-SCH-13.</summary>
public sealed record CouncilMemberDto
{
    /// <summary><c>Lecturers.UserId</c>.</summary>
    public required int LecturerId { get; init; }

    public required string LecturerCode { get; init; }
    public required string FullName { get; init; }

    /// <summary><c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c>.</summary>
    public required string CouncilRole { get; init; }
}

/// <summary>Một lượt review trong một council slot — FR-SCH-05, FR-SCH-12.</summary>
public sealed record ReviewSessionDto
{
    public required int Id { get; init; }
    public required int RoundId { get; init; }
    public required int TeamId { get; init; }
    public required string ProjectCode { get; init; }
    public required int CouncilSlotId { get; init; }
    public required byte Position { get; init; }

    /// <summary>Giờ bắt đầu của chính lượt này = đầu slot + (vị trí − 1) × độ dài lượt (BR-11).</summary>
    public required DateTime StartAt { get; init; }

    public required DateTime EndAt { get; init; }

    /// <summary><c>Scheduled</c> · <c>InProgress</c> · <c>Completed</c> · <c>Cancelled</c>.</summary>
    public required string Status { get; init; }

    /// <summary><c>null</c> = chưa khoá đánh giá → ẩn mọi tab Industry (BR-31).</summary>
    public required DateTime? JudgmentLockedAt { get; init; }

    public required string? CancellationReason { get; init; }
}

/// <summary>Một hội đồng chiếm một slot — FR-SCH-05, FR-SCH-09.</summary>
public sealed record CouncilSlotDto
{
    public required int Id { get; init; }
    public required int TimeSlotId { get; init; }
    public required byte SlotNumber { get; init; }
    public required DateTime StartAt { get; init; }
    public required DateTime EndAt { get; init; }

    /// <summary><c>null</c> = chưa gán phòng. HỢP LỆ để công bố lịch (BR-16).</summary>
    public required int? RoomId { get; init; }

    public required string? RoomCode { get; init; }
    public required string? Building { get; init; }
    public required string? MeetingUrl { get; init; }

    public required IReadOnlyList<ReviewSessionDto> Sessions { get; init; }
}

/// <summary>Một hội đồng kèm thành viên và các slot nó chiếm — FR-SCH-05, FR-SCH-07.</summary>
public sealed record CouncilDto
{
    public required int Id { get; init; }
    public required int RoundId { get; init; }
    public required string Code { get; init; }

    /// <summary><c>null</c> = PM lập thủ công (FR-SCH-07).</summary>
    public required int? ScheduleRunId { get; init; }

    public required IReadOnlyList<CouncilMemberDto> Members { get; init; }
    public required IReadOnlyList<CouncilSlotDto> Slots { get; init; }
}

/// <summary>
/// Kết quả một thao tác đổi lịch của một lượt — FR-SCH-07, FR-SCH-12.
/// </summary>
/// <remarks>
/// Trả kèm CẢNH BÁO chứ không chỉ trả lượt đã đổi, vì tiêu chí chấp nhận của FR-SCH-12 đòi hệ
/// thống nói cho PM biết nhóm vẫn được chấm trên bản minh chứng đã niêm phong (BR-19) — một
/// response chỉ có dữ liệu mới sẽ im lặng về đúng điều quan trọng nhất.
/// </remarks>
public sealed record ReviewSessionChangeDto
{
    public required ReviewSessionDto Session { get; init; }

    /// <summary><c>LockAt</c> mới của bộ minh chứng; <c>null</c> khi không tính lại được.</summary>
    public required DateTime? LockAt { get; init; }

    /// <summary>
    /// <c>true</c> khi bộ minh chứng của nhóm đã niêm phong nên <c>LockAt</c> GIỮ NGUYÊN (BR-19).
    /// Frontend hiện cảnh báo: nhóm vẫn được chấm trên bản đã niêm phong.
    /// </summary>
    public required bool SubmissionKeptSealed { get; init; }

    /// <summary>Số người được thông báo về thay đổi; 0 khi lịch chưa công bố.</summary>
    public required int NotifiedUserCount { get; init; }
}

/// <summary>
/// Một dòng trong lịch của người gọi — FR-SCH-11. Dùng CHUNG cho giảng viên và sinh viên:
/// <see cref="Role"/> nói người gọi có mặt với vai gì, và đó là thứ quyết định màn hình hiện gì.
/// </summary>
public sealed record MyScheduleItemDto
{
    public required int RoundId { get; init; }
    public required string RoundName { get; init; }
    public required string MilestoneType { get; init; }

    /// <summary>
    /// <c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c> (vai hội đồng) hoặc <c>TeamLeader</c> ·
    /// <c>TeamMember</c> (nhóm được chấm).
    /// </summary>
    public required string Role { get; init; }

    public required int CouncilId { get; init; }
    public required string CouncilCode { get; init; }
    public required int ReviewSessionId { get; init; }
    public required int TeamId { get; init; }
    public required string ProjectCode { get; init; }
    public required DateTime StartAt { get; init; }
    public required DateTime EndAt { get; init; }
    public required string? RoomCode { get; init; }
    public required string? Building { get; init; }
    public required string? MeetingUrl { get; init; }

    /// <summary><c>Scheduled</c> · <c>InProgress</c> · <c>Completed</c> · <c>Cancelled</c>.</summary>
    public required string Status { get; init; }

    /// <summary>
    /// Các thành viên hội đồng khác của lượt. Rỗng với sinh viên TRƯỚC khi lịch công bố —
    /// nhưng FR-SCH-10 công bố mới sinh ra dòng này, nên trong thực tế luôn có.
    /// </summary>
    public required IReadOnlyList<CouncilMemberDto> CouncilMembers { get; init; }
}

/// <summary>
/// Kết quả công bố lịch — FR-SCH-10. Trả về số người đã được thông báo để PM đối chiếu ngay,
/// vì tiêu chí chấp nhận là <i>"thông báo cho MỌI thành viên hội đồng và MỌI thành viên nhóm"</i>.
/// </summary>
public sealed record SchedulePublishResultDto
{
    public required int RoundId { get; init; }

    /// <summary>Trạng thái mốc SAU khi công bố — <c>Submission</c> (FR-SCH-10 [v1.1]).</summary>
    public required string RoundStatus { get; init; }

    public required DateTime PublishedAt { get; init; }
    public required int SessionCount { get; init; }
    public required int NotifiedLecturerCount { get; init; }
    public required int NotifiedStudentCount { get; init; }

    /// <summary>
    /// Số council slot chưa có phòng. KHÔNG phải lỗi: BR-16 cho thêm phòng sau khi công bố — field
    /// này để frontend hiện lời nhắc, không để chặn.
    /// </summary>
    public required int CouncilSlotsWithoutRoom { get; init; }

    /// <summary>
    /// <c>LockAt</c> đã được tính cho bao nhiêu bộ minh chứng (BR-18). Công bố là lúc cửa sổ nộp
    /// mở, nên mọi nhóm có lượt đều phải có <c>LockAt</c>.
    /// </summary>
    public required int SubmissionsWithLockAt { get; init; }
}
