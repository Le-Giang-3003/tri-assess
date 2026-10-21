using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;

namespace TriAssess.Application.Auth.Queries;

/// <summary>
/// FR-AUTH-01 · Lấy principal hiện tại: account role, PHÂN CÔNG, và trạng thái privacy notice.
/// Frontend gọi ngay sau khi đăng nhập để dựng menu và routing.
/// </summary>
public sealed record GetCurrentUserQuery : IRequest<CurrentUserDto>;

/// <summary>
/// FR-AUTH-01 · Đọc principal của người gọi.
/// Các bước: tra tài khoản kèm hồ sơ sinh viên hoặc giảng viên · lấy danh sách role ·
/// lấy phân công · dựng trạng thái privacy notice.
/// </summary>
/// <remarks>
/// <para>
/// ĐÂY LÀ DỮ LIỆU ĐỂ VẼ GIAO DIỆN, KHÔNG PHẢI ĐỂ PHÂN QUYỀN. Frontend ẩn một nút dựa vào
/// <c>assignments</c> là tiện lợi cho người dùng; backend vẫn phải kiểm đủ ba lớp ở mọi endpoint
/// (NFR-05). Một client sửa response này không giành được quyền gì.
/// </para>
/// <para>
/// Endpoint này được MIỄN TRỪ khỏi màn chặn của BR-38 — nếu bị chặn thì người dùng không bao giờ
/// biết mình cần xác nhận gì.
/// </para>
/// <para>
/// Lỗi: UNAUTHENTICATED · TOKEN_EXPIRED · ACCOUNT_INACTIVE (do <c>AccountGateMiddleware</c> trả
/// trước khi vào handler — api doc §3.10).
/// </para>
/// </remarks>
public sealed class GetCurrentUserQueryHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    SessionIssuer sessionIssuer)
    : IRequestHandler<GetCurrentUserQuery, CurrentUserDto>
{
    public async Task<CurrentUserDto> Handle(
        GetCurrentUserQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.Student)
            .Include(u => u.Lecturer)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("tài khoản", userId);

        var roles = await db.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.Role.Name)
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);

        var privacyNotice = await sessionIssuer.BuildPrivacyNoticeStateAsync(userId, cancellationToken);

        return new CurrentUserDto
        {
            User = new CurrentUserAccountDto
            {
                Id = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                IsActive = user.IsActive,
                LastLoginAt = user.LastLoginAt,
                HasPassword = user.HasPassword,
                GoogleLinked = user.IsGoogleLinked,
            },
            Roles = roles,
            Student = user.Student is null
                ? null
                : new CurrentUserStudentDto
                {
                    StudentCode = user.Student.StudentCode,
                    GitHubUsername = user.Student.GitHubUsername,
                    Major = user.Student.Major,
                    Cohort = user.Student.Cohort,
                },
            Lecturer = user.Lecturer is null
                ? null
                : new CurrentUserLecturerDto
                {
                    LecturerCode = user.Lecturer.LecturerCode,
                    Department = user.Lecturer.Department,
                },

            // Ba danh sách phân công đọc từ TeamMembers, TeamSupervisors và CouncilMembers —
            // ba bảng thuộc module ACD và SCH, CHƯA được hiện thực. Trả mảng rỗng chứ không bỏ
            // field: hợp đồng API đã khai chúng (api doc §3.10), nên frontend dựng được giao diện
            // ngay và không phải sửa khi hai module kia lên.
            Assignments = CurrentUserAssignmentsDto.Empty,

            PrivacyNotice = privacyNotice,
        };
    }
}

/// <summary>Response của <see cref="GetCurrentUserQuery"/>. Khớp <c>MeResponse</c> ở api doc §3.10.</summary>
public sealed record CurrentUserDto
{
    public required CurrentUserAccountDto User { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }

    /// <summary><c>null</c> nếu không phải sinh viên.</summary>
    public required CurrentUserStudentDto? Student { get; init; }

    /// <summary><c>null</c> nếu không phải giảng viên.</summary>
    public required CurrentUserLecturerDto? Lecturer { get; init; }

    public required CurrentUserAssignmentsDto Assignments { get; init; }
    public required PrivacyNoticeStateDto PrivacyNotice { get; init; }
}

public sealed record CurrentUserAccountDto
{
    public required int Id { get; init; }
    public required string Email { get; init; }
    public required string FullName { get; init; }

    /// <summary>Luôn <c>true</c> ở đây — tài khoản không hoạt động thì không đăng nhập được.</summary>
    public required bool IsActive { get; init; }

    public required DateTime? LastLoginAt { get; init; }

    /// <summary>Quyết định màn hình tài khoản hiện "Đặt mật khẩu" hay "Đổi mật khẩu".</summary>
    public required bool HasPassword { get; init; }

    public required bool GoogleLinked { get; init; }
}

public sealed record CurrentUserStudentDto
{
    public required string StudentCode { get; init; }

    /// <summary><c>null</c> nghĩa là CHƯA khai — frontend nhắc khai (FR-USR-04).</summary>
    public required string? GitHubUsername { get; init; }

    public required string? Major { get; init; }
    public required string? Cohort { get; init; }
}

public sealed record CurrentUserLecturerDto
{
    public required string LecturerCode { get; init; }
    public required string? Department { get; init; }
}

/// <summary>
/// Phân công của người gọi — LỚP 2 của mô hình phân quyền. Không suy ra được từ account role:
/// cùng một giảng viên có thể là GVHD của nhóm này và phản biện của nhóm khác (BR-01).
/// </summary>
public sealed record CurrentUserAssignmentsDto
{
    /// <summary>Nhóm mà người gọi là sinh viên thành viên.</summary>
    public required IReadOnlyList<TeamMembershipDto> Teams { get; init; }

    /// <summary>Nhóm mà người gọi là GVHD.</summary>
    public required IReadOnlyList<SupervisedTeamDto> SupervisedTeams { get; init; }

    /// <summary>Hội đồng mà người gọi là thành viên.</summary>
    public required IReadOnlyList<CouncilMembershipDto> CouncilMemberships { get; init; }

    /// <summary>Giá trị dùng khi module ACD và SCH chưa có dữ liệu phân công.</summary>
    public static CurrentUserAssignmentsDto Empty { get; } = new()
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
