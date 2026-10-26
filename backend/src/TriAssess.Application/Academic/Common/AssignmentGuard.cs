using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;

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

        return new AssignmentsDto
        {
            Teams = teams,
            SupervisedTeams = supervisedTeams,

            // CouncilMembers thuộc module SCH, chưa có. Hợp đồng API đã khai đủ field nên frontend
            // dựng được giao diện ngay và không phải sửa khi SCH lên (api doc §3.10).
            CouncilMemberships = [],
        };
    }

    public Task<bool> IsTeamLeaderAsync(int userId, int teamId, CancellationToken cancellationToken) =>
        db.TeamMembers.AnyAsync(
            m => m.TeamId == teamId && m.StudentId == userId && m.IsLeader, cancellationToken);

    public Task<bool> IsTeamMemberAsync(int userId, int teamId, CancellationToken cancellationToken) =>
        db.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.StudentId == userId, cancellationToken);

    public Task<bool> IsTeamSupervisorAsync(int userId, int teamId, CancellationToken cancellationToken) =>
        db.TeamSupervisors.AnyAsync(s => s.TeamId == teamId && s.LecturerId == userId, cancellationToken);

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
}
