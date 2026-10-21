namespace TriAssess.Application.Common.Models;

/// <summary>
/// Phân công của một người — LỚP 2 của mô hình phân quyền. Dùng ở <c>/auth/me</c> (của người gọi)
/// và ở module USR (của người Admin đang xem, api doc §4.1.1). Không suy ra được từ account role:
/// cùng một giảng viên có thể là GVHD của nhóm này và phản biện của nhóm khác (BR-01).
/// </summary>
public sealed record AssignmentsDto
{
    /// <summary>Nhóm mà người gọi là sinh viên thành viên.</summary>
    public required IReadOnlyList<TeamMembershipDto> Teams { get; init; }

    /// <summary>Nhóm mà người gọi là GVHD.</summary>
    public required IReadOnlyList<SupervisedTeamDto> SupervisedTeams { get; init; }

    /// <summary>Hội đồng mà người gọi là thành viên.</summary>
    public required IReadOnlyList<CouncilMembershipDto> CouncilMemberships { get; init; }

    /// <summary>Giá trị dùng khi module ACD và SCH chưa có dữ liệu phân công.</summary>
    public static AssignmentsDto Empty { get; } = new()
    {
        Teams = [],
        SupervisedTeams = [],
        CouncilMemberships = [],
    };
}

public sealed record TeamMembershipDto
{
    public required int TeamId { get; init; }
    public required string ProjectCode { get; init; }
    public required int TermId { get; init; }

    /// <summary><c>true</c> mở các thao tác ghi của nhóm (BR-05).</summary>
    public required bool IsLeader { get; init; }
}

public sealed record SupervisedTeamDto
{
    public required int TeamId { get; init; }
    public required string ProjectCode { get; init; }
    public required int TermId { get; init; }

    /// <summary>GVHD chính; tối đa 2 GVHD mỗi nhóm (BR-13).</summary>
    public required bool IsPrimary { get; init; }
}

public sealed record CouncilMembershipDto
{
    public required int CouncilId { get; init; }
    public required int RoundId { get; init; }
    public required string RoundName { get; init; }

    /// <summary><c>ScopeReview</c> · <c>DesignReview</c> · <c>EligibilityCommittee</c> · <c>DefenseCommittee</c> · <c>SecondDefense</c>.</summary>
    public required string MilestoneType { get; init; }

    /// <summary><c>None</c> · <c>ClaimCeiling</c> · <c>ScoreMatrix</c> — quyết định màn hình buổi hội đồng hiện tab nào.</summary>
    public required string OutcomeMode { get; init; }

    /// <summary><c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c>.</summary>
    public required string CouncilRole { get; init; }

    public required IReadOnlyList<CouncilSessionDto> Sessions { get; init; }
}

public sealed record CouncilSessionDto
{
    public required int SessionId { get; init; }
    public required int TeamId { get; init; }
    public required string ProjectCode { get; init; }

    /// <summary><c>Scheduled</c> · <c>InProgress</c> · <c>Completed</c> · <c>Cancelled</c>.</summary>
    public required string Status { get; init; }

    /// <summary><c>null</c> = chưa khoá đánh giá → frontend ẩn tab Industry (BR-31).</summary>
    public required DateTime? JudgmentLockedAt { get; init; }
}
