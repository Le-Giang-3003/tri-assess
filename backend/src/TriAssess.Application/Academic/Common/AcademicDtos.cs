namespace TriAssess.Application.Academic.Common;

/// <summary>
/// Một kỳ đồ án — api doc §4.2. Dùng bởi list, get, create và update nên sống ở <c>Common/</c>
/// (CLAUDE.md §2.1).
/// </summary>
public sealed record TermDto
{
    public required int Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }

    /// <summary><c>yyyy-MM-dd</c> (api doc §1.3). <c>null</c> = kỳ không khai ngày.</summary>
    public required DateOnly? StartDate { get; init; }

    public required DateOnly? EndDate { get; init; }

    /// <summary><c>null</c> = PM chưa đặt hạn chốt baseline (BR-25).</summary>
    public required DateTime? BaselineDeadline { get; init; }

    /// <summary>Công tắc AI theo kỳ. Chỉ Admin sửa (FR-AI-05).</summary>
    public required bool AiEnabled { get; init; }

    /// <summary><c>Upcoming</c> · <c>Active</c> · <c>Closed</c>.</summary>
    public required string Status { get; init; }

    /// <summary>Số nhóm của kỳ — cũng là thứ quyết định kỳ còn xoá được không (FR-ACD-01).</summary>
    public required int TeamCount { get; init; }

    /// <summary>Số mốc trong chuỗi mốc của kỳ.</summary>
    public required int RoundCount { get; init; }

    public required DateTime CreatedAt { get; init; }
}

/// <summary>Một phần OGA của kỳ — api doc §4.2, FR-ACD-07.</summary>
public sealed record OgaComponentDto
{
    public required int Id { get; init; }

    /// <summary>1–7.</summary>
    public required byte ReportNo { get; init; }

    public required string Name { get; init; }

    /// <summary>Tổng bảy phần = 100.</summary>
    public required decimal WeightPercent { get; init; }

    /// <summary>Điểm sàn của phần này; syllabus đặt 2.</summary>
    public required decimal MinPartScore { get; init; }
}

/// <summary>Bộ phần OGA của một kỳ, kèm trạng thái khoá — api doc §4.2.</summary>
public sealed record OgaComponentSetDto
{
    public required int TermId { get; init; }

    public required IReadOnlyList<OgaComponentDto> Components { get; init; }

    /// <summary>Tổng trọng số hiện tại. Luôn 100 sau một lần ghi thành công.</summary>
    public required decimal TotalWeightPercent { get; init; }

    /// <summary>
    /// <c>true</c> = kỳ đã có điểm OGA đầu tiên nên cấu hình bị khoá (FR-ACD-07). Frontend dùng
    /// field này để vô hiệu hoá form thay vì chờ nhận <c>423</c>.
    /// </summary>
    public required bool IsLocked { get; init; }

    /// <summary>Số điểm OGA đã nhập của kỳ — lý do bị khoá.</summary>
    public required int OgaScoreCount { get; init; }
}

/// <summary>Một mốc đánh giá — api doc §4.2, FR-ACD-04.</summary>
public sealed record RoundDto
{
    public required int Id { get; init; }
    public required int TermId { get; init; }

    /// <summary>5 giá trị (SRS §5.5.1).</summary>
    public required string MilestoneType { get; init; }

    /// <summary><c>None</c> · <c>ClaimCeiling</c> · <c>ScoreMatrix</c> — thứ handler đọc.</summary>
    public required string OutcomeMode { get; init; }

    public required string Name { get; init; }

    /// <summary>Thứ tự trong chuỗi mốc của kỳ.</summary>
    public required int Sequence { get; init; }

    /// <summary><c>null</c> khi và chỉ khi mốc là <c>SecondDefense</c>.</summary>
    public required RoundFrameworkDto? Framework { get; init; }

    /// <summary>Chỉ mốc <c>SecondDefense</c>; mốc nguồn cùng kỳ.</summary>
    public required int? SourceRoundId { get; init; }

    public required DateTime? SlotRegistrationDeadline { get; init; }
    public required int FinalizeCutoffHours { get; init; }
    public required int RequiredTeamSlots { get; init; }
    public required int TeamsPerCouncilSlot { get; init; }
    public required int? MaxSessionsPerLecturer { get; init; }

    /// <summary><c>Free</c> · <c>KeepAtLeastOne</c> · <c>AllNew</c> (BR-12).</summary>
    public required string ReviewerPolicy { get; init; }

    public required int DecisionPublishHours { get; init; }

    /// <summary>Một trong sáu trạng thái của vòng đời (FR-ACD-08).</summary>
    public required string Status { get; init; }

    /// <summary>Thành phần hội đồng của mốc (FR-ACD-04, BR-09).</summary>
    public required IReadOnlyList<RoundCouncilRoleDto> CouncilRoles { get; init; }

    /// <summary>Tag tài liệu bắt buộc của mốc (FR-ACD-04 [v1.1]).</summary>
    public required IReadOnlyList<string> RequiredArtifactTypes { get; init; }

    /// <summary><c>true</c> = còn <c>Draft</c>/<c>SlotRegistration</c> nên PM sửa cấu hình được.</summary>
    public required bool IsConfigurable { get; init; }

    public required DateTime CreatedAt { get; init; }
}

/// <summary>Khung đánh giá mà mốc đang trỏ tới — chỉ phần cần để vẽ giao diện.</summary>
public sealed record RoundFrameworkDto
{
    public required int Id { get; init; }
    public required string Code { get; init; }
    public required int Version { get; init; }
    public required string Name { get; init; }

    /// <summary><c>Draft</c> · <c>Published</c> · <c>Archived</c>.</summary>
    public required string Status { get; init; }
}

/// <summary>Một vai hội đồng và số người của vai đó trong một mốc.</summary>
public sealed record RoundCouncilRoleDto
{
    /// <summary><c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c>.</summary>
    public required string CouncilRole { get; init; }

    /// <summary>≥ 1. Ví dụ 2 phản biện ở Review 1.</summary>
    public required int MemberCount { get; init; }
}

/// <summary>Một nhóm trong danh sách — api doc §4.2.</summary>
public sealed record TeamListItemDto
{
    public required int Id { get; init; }
    public required int TermId { get; init; }
    public required string ProjectCode { get; init; }
    public required string NameEn { get; init; }
    public required string? NameVi { get; init; }

    /// <summary><c>Active</c> · <c>Suspended</c> · <c>Completed</c>.</summary>
    public required string Status { get; init; }

    public required int MemberCount { get; init; }
    public required int SupervisorCount { get; init; }

    /// <summary><c>null</c> = nhóm chưa có leader, tức dữ liệu import bị thiếu (BR-05).</summary>
    public required string? LeaderStudentCode { get; init; }
}

/// <summary>Một nhóm kèm thành viên và GVHD — api doc §4.2.</summary>
public sealed record TeamDetailDto
{
    public required int Id { get; init; }
    public required int TermId { get; init; }
    public required string ProjectCode { get; init; }
    public required string NameEn { get; init; }
    public required string? NameVi { get; init; }

    /// <summary>Leader sửa được (FR-ACD-05).</summary>
    public required string? Description { get; init; }

    public required string Status { get; init; }

    /// <summary>Lần import đã tạo nhóm; <c>null</c> = PM tạo tay (FR-ACD-03).</summary>
    public required int? ImportBatchId { get; init; }

    public required IReadOnlyList<TeamMemberDto> Members { get; init; }
    public required IReadOnlyList<TeamSupervisorDto> Supervisors { get; init; }

    public required DateTime CreatedAt { get; init; }
}

/// <summary>Một thành viên nhóm.</summary>
/// <remarks>
/// <see cref="StudentCode"/> và <see cref="Email"/> là <b>định danh cá nhân</b> và chỉ được trả
/// cho người có quan hệ với nhóm — xem <c>TeamIdentifierVisibility</c>. Người ngoài nhận
/// <c>null</c> ở hai field này, không phải <c>403</c>: danh sách đề tài của một kỳ vẫn công khai
/// trong trường, chỉ thông tin liên hệ của từng sinh viên là không.
/// </remarks>
public sealed record TeamMemberDto
{
    /// <summary><c>Students.UserId</c> — khoá chính dùng chung với <c>Users</c>.</summary>
    public required int StudentId { get; init; }

    /// <summary><c>null</c> khi người gọi không có quan hệ với nhóm (NFR-05).</summary>
    public required string? StudentCode { get; init; }

    public required string FullName { get; init; }

    /// <summary><c>null</c> khi người gọi không có quan hệ với nhóm (NFR-05).</summary>
    public required string? Email { get; init; }
    public required string? Major { get; init; }
    public required string? Cohort { get; init; }

    /// <summary><c>true</c> mở mọi thao tác ghi của nhóm (BR-05).</summary>
    public required bool IsLeader { get; init; }
}

/// <summary>Một GVHD của nhóm.</summary>
/// <remarks>Cùng luật che định danh với <see cref="TeamMemberDto"/>.</remarks>
public sealed record TeamSupervisorDto
{
    /// <summary><c>Lecturers.UserId</c>.</summary>
    public required int LecturerId { get; init; }

    /// <summary><c>null</c> khi người gọi không có quan hệ với nhóm (NFR-05).</summary>
    public required string? LecturerCode { get; init; }

    public required string FullName { get; init; }

    /// <summary><c>null</c> khi người gọi không có quan hệ với nhóm (NFR-05).</summary>
    public required string? Email { get; init; }
    public required string? Department { get; init; }

    /// <summary>GVHD chính; tối đa một người mỗi nhóm (BR-13).</summary>
    public required bool IsPrimary { get; init; }
}

/// <summary>Một lần import — api doc §4.2, FR-ACD-02 và FR-ACD-06.</summary>
public sealed record ImportBatchDto
{
    public required int Id { get; init; }

    /// <summary><c>TeamList</c> · <c>LecturerList</c>.</summary>
    public required string ImportType { get; init; }

    public required int? TermId { get; init; }
    public required string FileName { get; init; }

    /// <summary><c>Processing</c> · <c>Completed</c> · <c>Failed</c>.</summary>
    public required string Status { get; init; }

    public required int TotalRows { get; init; }
    public required int SucceededRows { get; init; }
    public required int FailedRows { get; init; }

    /// <summary>
    /// Lỗi THEO DÒNG. FR-ACD-02 yêu cầu dòng hợp lệ vẫn được import, nên danh sách này là kết quả
    /// chính của một lần import, không phải phần phụ.
    /// </summary>
    public required IReadOnlyList<ImportRowErrorDto> Errors { get; init; }

    public required DateTime CreatedAt { get; init; }
    public required DateTime? CompletedAt { get; init; }
}

/// <summary>Một dòng không import được, kèm lý do chính xác.</summary>
public sealed record ImportRowErrorDto
{
    /// <summary>Số dòng TRONG FILE, 1-based, tính cả dòng tiêu đề — để người dùng mở Excel là thấy.</summary>
    public required int RowNumber { get; init; }

    /// <summary>Mã lý do, để frontend nhóm các lỗi giống nhau.</summary>
    public required string Code { get; init; }

    public required string Message { get; init; }
}
