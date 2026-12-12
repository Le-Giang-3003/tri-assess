using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Academic.Common;

/// <summary>
/// Hiện thực lớp 2 của NFR-05 — xem <see cref="IAssignmentGuard"/> để biết vì sao nó là MỘT service.
/// </summary>
/// <remarks>
/// <para>
/// Đặt ở module ACD vì ACD là nơi sinh ra dữ liệu phân công: <c>TeamMembers</c> và
/// <c>TeamSupervisors</c> đến từ import (FR-ACD-02, FR-ACD-06) hoặc từ việc PM tạo nhóm tay
/// (FR-ACD-03).
/// </para>
/// <para>
/// Khoá chính của <c>Students</c> và <c>Lecturers</c> DÙNG CHUNG với <c>Users</c>, nên
/// <c>userId</c> dùng thẳng được làm <c>StudentId</c> / <c>LecturerId</c> — không phải join thêm
/// một bảng để đổi id.
/// </para>
/// </remarks>
public sealed class AssignmentGuard(IApplicationDbContext db) : IAssignmentGuard
{
    public async Task<AssignmentsDto> GetAssignmentsAsync(int userId, CancellationToken cancellationToken)
    {
        var teams = await db.TeamMembers
            .Where(m => m.StudentId == userId)
            .OrderBy(m => m.Team.TermId)
            .ThenBy(m => m.Team.ProjectCode)
            .Select(m => new TeamMembershipDto
            {
                TeamId = m.TeamId,
                ProjectCode = m.Team.ProjectCode,
                TermId = m.Team.TermId,
                IsLeader = m.IsLeader,
            })
            .ToListAsync(cancellationToken);

        var supervisedTeams = await db.TeamSupervisors
            .Where(s => s.LecturerId == userId)
            .OrderBy(s => s.Team.TermId)
            .ThenBy(s => s.Team.ProjectCode)
            .Select(s => new SupervisedTeamDto
            {
                TeamId = s.TeamId,
                ProjectCode = s.Team.ProjectCode,
                TermId = s.Team.TermId,
                IsPrimary = s.IsPrimary,
            })
            .ToListAsync(cancellationToken);

        // Một truy vấn cho hội đồng, một cho các lượt của chúng. Không dùng Include lồng vì đường
        // hội đồng → slot → lượt là quan hệ một-nhiều hai tầng: Include sẽ nhân dòng và kéo về
        // nhiều lần cùng một hội đồng.
        var memberships = await db.CouncilMembers
            .Where(m => m.LecturerId == userId)
            .OrderBy(m => m.Council.RoundId)
            .ThenBy(m => m.Council.Code)
            .Select(m => new
            {
                m.CouncilId,
                m.Council.RoundId,
                RoundName = m.Council.Round.Name,
                m.Council.Round.MilestoneType,
                m.Council.Round.OutcomeMode,
                m.CouncilRole,
            })
            .ToListAsync(cancellationToken);

        var councilIds = memberships.Select(m => m.CouncilId).ToList();

        var sessions = await db.ReviewSessions
            .Where(s => councilIds.Contains(s.CouncilSlot.CouncilId))
            .OrderBy(s => s.CouncilSlot.TimeSlot.StartAt)
            .ThenBy(s => s.Position)
            .Select(s => new
            {
                CouncilId = s.CouncilSlot.CouncilId,
                SessionId = s.Id,
                s.TeamId,
                ProjectCode = s.Team.ProjectCode,
                s.Status,
                s.JudgmentLockedAt,
            })
            .ToListAsync(cancellationToken);

        var sessionsByCouncil = sessions
            .GroupBy(s => s.CouncilId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<CouncilSessionDto>)g
                .Select(s => new CouncilSessionDto
                {
                    SessionId = s.SessionId,
                    TeamId = s.TeamId,
                    ProjectCode = s.ProjectCode,
                    Status = s.Status,
                    JudgmentLockedAt = s.JudgmentLockedAt,
                })
                .ToList());

        return new AssignmentsDto
        {
            Teams = teams,
            SupervisedTeams = supervisedTeams,
            CouncilMemberships = memberships
                .Select(m => new CouncilMembershipDto
                {
                    CouncilId = m.CouncilId,
                    RoundId = m.RoundId,
                    RoundName = m.RoundName,
                    MilestoneType = m.MilestoneType,
                    OutcomeMode = m.OutcomeMode,
                    CouncilRole = m.CouncilRole,
                    Sessions = sessionsByCouncil.TryGetValue(m.CouncilId, out var list) ? list : [],
                })
                .ToList(),
        };
    }

    public Task<bool> IsTeamLeaderAsync(int userId, int teamId, CancellationToken cancellationToken) =>
        db.TeamMembers.AnyAsync(
            m => m.TeamId == teamId && m.StudentId == userId && m.IsLeader, cancellationToken);

    public Task<bool> IsTeamMemberAsync(int userId, int teamId, CancellationToken cancellationToken) =>
        db.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.StudentId == userId, cancellationToken);

    public Task<bool> IsTeamSupervisorAsync(int userId, int teamId, CancellationToken cancellationToken) =>
        db.TeamSupervisors.AnyAsync(s => s.TeamId == teamId && s.LecturerId == userId, cancellationToken);

    public Task<bool> IsTeamReviewerAsync(int userId, int teamId, CancellationToken cancellationToken) =>
        db.ReviewSessions
            .Where(s => s.TeamId == teamId && s.Status != ReviewSessionStatuses.Cancelled)
            .Join(
                db.CouncilMembers.Where(
                    m => m.LecturerId == userId && m.CouncilRole == CouncilRoles.Reviewer),
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (_, member) => member.LecturerId)
            .AnyAsync(cancellationToken);

    public async Task EnsureTeamLeaderAsync(int userId, int teamId, CancellationToken cancellationToken)
    {
        if (await IsTeamLeaderAsync(userId, teamId, cancellationToken)) return;

        throw new ForbiddenException(
            ErrorCodes.ForbiddenAssignment,
            "Chỉ leader của nhóm thực hiện được",
            "Chỉ leader của nhóm thực hiện các thao tác ghi của nhóm (BR-05).",
            internalReason: $"UserId={userId} không phải leader của TeamId={teamId}");
    }

    public async Task EnsureTeamSupervisorAsync(int userId, int teamId, CancellationToken cancellationToken)
    {
        if (await IsTeamSupervisorAsync(userId, teamId, cancellationToken)) return;

        throw new ForbiddenException(
            ErrorCodes.ForbiddenAssignment,
            "Chỉ GVHD của nhóm thực hiện được",
            "Thao tác này dành cho giảng viên hướng dẫn của chính nhóm đó (BR-01).",
            internalReason: $"UserId={userId} không phải GVHD của TeamId={teamId}");
    }

    /// <remarks>
    /// JOIN tường minh chứ không <c>SelectMany</c> qua navigation: <c>SelectMany</c> kèm điều kiện
    /// dịch thành SQL APPLY, mà SQLite — provider của cả hai bộ test — không hỗ trợ.
    /// </remarks>
    public Task<string?> GetCouncilRoleForSessionAsync(
        int userId, int reviewSessionId, CancellationToken cancellationToken) =>
        db.ReviewSessions
            .Where(s => s.Id == reviewSessionId)
            .Join(
                db.CouncilMembers.Where(m => m.LecturerId == userId),
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (_, member) => member.CouncilRole)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<string> EnsureCouncilMemberOfSessionAsync(
        int userId, int reviewSessionId, CancellationToken cancellationToken)
    {
        var role = await GetCouncilRoleForSessionAsync(userId, reviewSessionId, cancellationToken);

        if (role is not null) return role;

        throw new ForbiddenException(
            ErrorCodes.ForbiddenAssignment,
            "Chỉ thành viên hội đồng của lượt này thực hiện được",
            "Thao tác này dành cho thành viên hội đồng được phân công cho lượt review đó (BR-09).",
            internalReason: $"UserId={userId} không ở hội đồng của ReviewSessionId={reviewSessionId}");
    }
}
