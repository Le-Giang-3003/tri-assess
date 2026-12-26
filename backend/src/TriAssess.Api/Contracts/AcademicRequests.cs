using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Common.Models;

namespace TriAssess.Api.Contracts;

// Hình dạng ĐẦU VÀO của module ACD — api doc §4.2. Chúng sống ở tầng Api vì chúng là hợp đồng
// HTTP: binding từ query string, từ body JSON, từ multipart. Command của Application nhận kiểu
// riêng của nó, nên entity không bao giờ là tham số và client không gửi được field nó không có
// quyền đổi (CLAUDE.md §2.3).

/// <summary>Query của <c>GET /terms</c>.</summary>
public sealed record ListTermsRequest
{
    /// <summary>Tìm trong mã và tên kỳ.</summary>
    public string? Q { get; init; }

    /// <summary><c>Upcoming</c> · <c>Active</c> · <c>Closed</c>.</summary>
    public string? Status { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Paging.DefaultPageSize;

    /// <summary><c>code</c> · <c>name</c> · <c>startDate</c>, thêm <c>-</c> để giảm dần.</summary>
    public string? Sort { get; init; }
}

/// <summary>Body của <c>POST /terms</c>.</summary>
public sealed record CreateTermRequest
{
    /// <summary>Ví dụ <c>FA26</c>. Khoá nghiệp vụ, server lưu chữ hoa.</summary>
    public string? Code { get; init; }

    public string? Name { get; init; }

    /// <summary><c>yyyy-MM-dd</c>. Tuỳ chọn.</summary>
    public DateOnly? StartDate { get; init; }

    /// <summary><c>yyyy-MM-dd</c>. Tuỳ chọn; gửi cả hai thì phải sau <c>startDate</c>.</summary>
    public DateOnly? EndDate { get; init; }

    /// <summary>Hạn chốt baseline phiếu đăng ký (BR-25). Tuỳ chọn, đặt sau cũng được.</summary>
    public DateTimeOffset? BaselineDeadline { get; init; }

    /// <summary>Để trống thì kỳ được tạo ở <c>Upcoming</c>.</summary>
    public string? Status { get; init; }
}

/// <summary>Body của <c>PATCH /terms/{id}</c>. Field <c>null</c> = KHÔNG ĐỔI.</summary>
public sealed record UpdateTermRequest
{
    public string? Name { get; init; }
    public DateOnly? StartDate { get; init; }
    public DateOnly? EndDate { get; init; }

    /// <summary>Đặt hoặc GIA HẠN hạn chốt baseline (FR-ACD-01 [v1.1]).</summary>
    public DateTimeOffset? BaselineDeadline { get; init; }

    /// <summary>
    /// <c>true</c> để GỠ hạn chốt baseline. Cần cờ riêng vì <c>null</c> đã mang nghĩa "không đổi".
    /// </summary>
    public bool ClearBaselineDeadline { get; init; }

    public string? Status { get; init; }
}

/// <summary>Body của <c>PUT /terms/{id}/oga-components</c>. Thay CẢ BỘ.</summary>
public sealed record ReplaceOgaComponentsRequest
{
    public IReadOnlyList<OgaComponentRequest>? Components { get; init; }
}

/// <summary>Một phần OGA.</summary>
public sealed record OgaComponentRequest
{
    /// <summary>1–7.</summary>
    public byte ReportNo { get; init; }

    public string? Name { get; init; }

    /// <summary>Tổng các phần phải bằng 100.</summary>
    public decimal WeightPercent { get; init; }

    /// <summary>Để trống thì dùng điểm sàn của syllabus (2).</summary>
    public decimal? MinPartScore { get; init; }
}

/// <summary>Query của <c>GET /terms/{id}/teams</c>.</summary>
public sealed record ListTeamsRequest
{
    /// <summary>Tìm trong mã đề tài và tên đề tài.</summary>
    public string? Q { get; init; }

    /// <summary><c>Active</c> · <c>Suspended</c> · <c>Completed</c>.</summary>
    public string? Status { get; init; }

    /// <summary><c>true</c> = chỉ nhóm CHƯA có leader — lỗi dữ liệu hay gặp sau import (BR-05).</summary>
    public bool? MissingLeader { get; init; }

    /// <summary><c>true</c> = chỉ nhóm CHƯA có GVHD nào.</summary>
    public bool? MissingSupervisor { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Paging.DefaultPageSize;

    /// <summary><c>projectCode</c> · <c>nameEn</c>, thêm <c>-</c> để giảm dần.</summary>
    public string? Sort { get; init; }
}

/// <summary>Body của <c>POST /terms/{id}/teams</c>.</summary>
public sealed record CreateTeamRequest
{
    /// <summary>Ví dụ <c>FA26SE121</c>. Server lưu chữ hoa.</summary>
    public string? ProjectCode { get; init; }

    public string? NameEn { get; init; }
    public string? NameVi { get; init; }
    public string? Description { get; init; }

    /// <summary>Đúng MỘT thành viên có <c>isLeader = true</c> (BR-05).</summary>
    public IReadOnlyList<TeamMemberRequest>? Members { get; init; }

    /// <summary>Tối đa 2, và nếu có thì đúng một người <c>isPrimary = true</c> (BR-13).</summary>
    public IReadOnlyList<TeamSupervisorRequest>? Supervisors { get; init; }
}

/// <summary>Body của <c>PATCH /teams/{id}</c>. Field <c>null</c> = không đổi.</summary>
public sealed record UpdateTeamRequest
{
    public string? NameEn { get; init; }
    public string? NameVi { get; init; }
    public string? Status { get; init; }

    /// <summary>Gửi lên là THAY CẢ TẬP thành viên, không phải thêm vào.</summary>
    public IReadOnlyList<TeamMemberRequest>? Members { get; init; }

    /// <summary>Gửi lên là THAY CẢ TẬP GVHD.</summary>
    public IReadOnlyList<TeamSupervisorRequest>? Supervisors { get; init; }
}

/// <summary>Một thành viên nhóm.</summary>
public sealed record TeamMemberRequest
{
    /// <summary><c>Students.UserId</c> — khoá chính dùng chung với <c>Users</c>.</summary>
    public int StudentId { get; init; }

    public bool IsLeader { get; init; }
}

/// <summary>Một GVHD của nhóm.</summary>
public sealed record TeamSupervisorRequest
{
    /// <summary><c>Lecturers.UserId</c>.</summary>
    public int LecturerId { get; init; }

    public bool IsPrimary { get; init; }
}

/// <summary>Body của <c>PATCH /teams/{id}/description</c> — FR-ACD-05, chỉ leader.</summary>
public sealed record UpdateTeamDescriptionRequest
{
    /// <summary>Để trống hoặc rỗng là GỠ mô tả.</summary>
    public string? Description { get; init; }
}

/// <summary>Body của <c>POST /terms/{id}/rounds</c>. Field <c>null</c> = nhận mặc định của loại mốc.</summary>
public sealed record CreateRoundRequest
{
    /// <summary>5 giá trị (SRS §5.5.1).</summary>
    public string? MilestoneType { get; init; }

    public string? Name { get; init; }

    /// <summary>Thứ tự trong chuỗi mốc của kỳ, ≥ 1. Khoá nghiệp vụ cùng với kỳ.</summary>
    public int Sequence { get; init; }

    /// <summary>Để trống thì lấy theo loại mốc (SRS §5.5.3).</summary>
    public string? OutcomeMode { get; init; }

    /// <summary>Khung đã <c>Published</c> cùng loại mốc. KHÔNG gửi với mốc <c>SecondDefense</c>.</summary>
    public int? FrameworkId { get; init; }

    /// <summary>CHỈ mốc <c>SecondDefense</c>: mốc binding cùng kỳ.</summary>
    public int? SourceRoundId { get; init; }

    public DateTimeOffset? SlotRegistrationDeadline { get; init; }
    public int? FinalizeCutoffHours { get; init; }
    public int? RequiredTeamSlots { get; init; }
    public int? TeamsPerCouncilSlot { get; init; }
    public int? MaxSessionsPerLecturer { get; init; }
    public string? ReviewerPolicy { get; init; }
    public int? DecisionPublishHours { get; init; }

    /// <summary>Tag tài liệu bắt buộc. Để trống thì mốc chưa bắt buộc tài liệu nào.</summary>
    public IReadOnlyList<string>? RequiredArtifactTypes { get; init; }
}

/// <summary>Body của <c>PATCH /rounds/{id}</c>. Field <c>null</c> = không đổi.</summary>
public sealed record UpdateRoundRequest
{
    public string? Name { get; init; }
    public int? Sequence { get; init; }
    public string? OutcomeMode { get; init; }
    public int? FrameworkId { get; init; }
    public int? SourceRoundId { get; init; }

    public DateTimeOffset? SlotRegistrationDeadline { get; init; }

    /// <summary><c>true</c> để GỠ hạn đăng ký slot.</summary>
    public bool ClearSlotRegistrationDeadline { get; init; }

    public int? FinalizeCutoffHours { get; init; }
    public int? RequiredTeamSlots { get; init; }
    public int? TeamsPerCouncilSlot { get; init; }
    public int? MaxSessionsPerLecturer { get; init; }

    /// <summary><c>true</c> để GỠ trần số lượt mỗi giảng viên (không giới hạn).</summary>
    public bool ClearMaxSessionsPerLecturer { get; init; }

    public string? ReviewerPolicy { get; init; }
    public int? DecisionPublishHours { get; init; }
}

/// <summary>Body của <c>PUT /rounds/{id}/council-roles</c>. Thay CẢ thành phần hội đồng.</summary>
public sealed record ReplaceCouncilRolesRequest
{
    public IReadOnlyList<CouncilRoleRequest>? Roles { get; init; }
}

/// <summary>Một vai hội đồng và số người.</summary>
public sealed record CouncilRoleRequest
{
    /// <summary><c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c>.</summary>
    public string? CouncilRole { get; init; }

    /// <summary>≥ 1.</summary>
    public int MemberCount { get; init; }
}

/// <summary>Body của <c>PUT /rounds/{id}/required-artifact-types</c>. Thay CẢ tập tag.</summary>
public sealed record ReplaceRequiredArtifactTypesRequest
{
    /// <summary>Mảng rỗng là hợp lệ: mốc không bắt buộc tài liệu nào.</summary>
    public IReadOnlyList<string>? ArtifactTypeCodes { get; init; }
}

/// <summary>Body của <c>POST /rounds/{id}/transitions</c>.</summary>
public sealed record TransitionRoundRequest
{
    /// <summary>Trạng thái đích. Chỉ một bước tiến, hoặc <c>Draft</c> khi đang <c>SlotRegistration</c>.</summary>
    public string? To { get; init; }

    /// <summary>BẮT BUỘC với bước quay lui về <c>Draft</c>.</summary>
    public string? Reason { get; init; }
}

/// <summary>Body của <c>POST /terms/{id}/rounds/delete</c>.</summary>
public sealed record DeleteTermRoundsRequest
{
    public IReadOnlyList<int>? RoundIds { get; init; }
}

/// <summary>Body của <c>POST /terms/{targetTermId}/rounds/clone</c>.</summary>
public sealed record CloneTermRoundsRequest
{
    /// <summary>Kỳ đã có chuỗi mốc để clone.</summary>
    public int SourceTermId { get; init; }

    /// <summary><c>KeepVersion</c> · <c>LatestPublished</c>.</summary>
    public string? FrameworkStrategy { get; init; }
}

/// <summary>Query của <c>GET /terms/{id}/rounds/clone-preview</c>.</summary>
public sealed record CloneRoundsPreviewRequest
{
    public int SourceTermId { get; init; }

    /// <summary>Để trống thì xem trước theo <c>KeepVersion</c>.</summary>
    public string? FrameworkStrategy { get; init; }
}

/// <summary>
/// Đối tượng chuyển đổi giữa hợp đồng HTTP và command của Application — một chỗ duy nhất đổi
/// <see cref="DateTimeOffset"/> của JSON sang <see cref="DateTime"/> UTC mà Domain dùng.
/// </summary>
/// <remarks>
/// Mọi thời gian trong hệ thống là UTC (Database Design §0). Client gửi lên có offset thì server
/// quy về UTC Ở ĐÚNG MỘT CHỖ — nếu để từng controller tự gọi <c>.UtcDateTime</c> thì sớm muộn sẽ
/// có một chỗ quên, và cái quên đó rất khó thấy vì giờ Việt Nam lệch UTC 7 tiếng chứ không phải 0.
/// </remarks>
internal static class AcademicRequestMapping
{
    public static DateTime? ToUtc(this DateTimeOffset? value) => value?.UtcDateTime;

    public static IReadOnlyList<TeamMemberInput> ToInputs(this IReadOnlyList<TeamMemberRequest>? members) =>
        members?.Select(m => new TeamMemberInput(m.StudentId, m.IsLeader)).ToList() ?? [];

    public static IReadOnlyList<TeamSupervisorInput> ToInputs(
        this IReadOnlyList<TeamSupervisorRequest>? supervisors) =>
        supervisors?.Select(s => new TeamSupervisorInput(s.LecturerId, s.IsPrimary)).ToList() ?? [];
}
