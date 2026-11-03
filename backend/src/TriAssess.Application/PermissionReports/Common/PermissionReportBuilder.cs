using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.PermissionReports.Common;

/// <summary>
/// FR-USR-06 · Dựng báo cáo phân quyền: các dòng <i>người × (role hoặc phân công)</i> và bốn mục
/// kiểm tra xung đột.
/// </summary>
/// <remarks>
/// <para>
/// Dùng chung bởi job xuất file (Admin) và endpoint xem xung đột (Admin, PM), nên thứ PM thấy ở
/// màn hình xếp lịch và thứ nằm trong file luôn là MỘT phép kiểm.
/// </para>
/// <para>
/// Phạm vi: nhóm thuộc kỳ (của mốc, nếu lọc theo mốc); hội đồng thuộc mốc hoặc kỳ; lọc theo nhóm thì
/// chỉ giữ hội đồng có lượt chấm nhóm đó. Lượt <c>Cancelled</c> không tính — nó không còn chấm ai.
/// </para>
/// <para>
/// "Phân công đang hiệu lực" (mục 4): thành viên hoặc GVHD của nhóm <c>Active</c> trong kỳ chưa
/// <c>Closed</c>, và thành viên hội đồng của mốc chưa <c>Closed</c>. Phân công của kỳ đã đóng là
/// lịch sử, không phải lỗi cấu hình.
/// </para>
/// </remarks>
public sealed class PermissionReportBuilder(IApplicationDbContext db)
{
    /// <summary>Kiểm kỳ, mốc, nhóm trong bộ lọc có tồn tại. Lỗi: NOT_FOUND.</summary>
    public async Task EnsureScopeExistsAsync(PermissionReportFilter filter, CancellationToken cancellationToken)
    {
        if (filter.TermId is { } termId && !await db.Terms.AnyAsync(t => t.Id == termId, cancellationToken))
            throw new NotFoundException("kỳ học", termId);

        if (filter.RoundId is { } roundId && !await db.AssessmentRounds.AnyAsync(r => r.Id == roundId, cancellationToken))
            throw new NotFoundException("mốc đánh giá", roundId);

        if (filter.TeamId is { } teamId && !await db.Teams.AnyAsync(t => t.Id == teamId, cancellationToken))
            throw new NotFoundException("nhóm", teamId);
    }

    /// <summary>Dựng toàn bộ báo cáo — dòng phân quyền và xung đột.</summary>
    public async Task<PermissionReportDto> BuildAsync(
        PermissionReportFilter filter, DateTime generatedAt, CancellationToken cancellationToken)
    {
        var scope = await ScopeAsync(filter, cancellationToken);
        var rows = new List<PermissionReportRowDto>();

        rows.AddRange(await scope.Teams
            .SelectMany(t => t.Members)
            .Where(m => filter.Role == null || m.Student.User.UserRoles.Any(r => r.Role.Name == filter.Role))
            .Select(m => new PermissionReportRowDto
            {
                UserId = m.StudentId,
                Email = m.Student.User.Email,
                FullName = m.Student.User.FullName,
                PersonCode = m.Student.StudentCode,
                IsActive = m.Student.User.IsActive,
                Kind = PermissionAssignmentKinds.TeamMember,
                Role = m.IsLeader ? "Leader" : "Member",
                TermCode = m.Team.Term.Code,
                TeamId = m.TeamId,
                ProjectCode = m.Team.ProjectCode,
                GrantedAt = m.JoinedAt,
            })
            .ToListAsync(cancellationToken));

        rows.AddRange(await scope.Teams
            .SelectMany(t => t.Supervisors)
            .Where(s => filter.Role == null || s.Lecturer.User.UserRoles.Any(r => r.Role.Name == filter.Role))
            .Select(s => new PermissionReportRowDto
            {
                UserId = s.LecturerId,
                Email = s.Lecturer.User.Email,
                FullName = s.Lecturer.User.FullName,
                PersonCode = s.Lecturer.LecturerCode,
                IsActive = s.Lecturer.User.IsActive,
                Kind = PermissionAssignmentKinds.TeamSupervisor,
                Role = s.IsPrimary ? "Primary" : "Secondary",
                TermCode = s.Team.Term.Code,
                TeamId = s.TeamId,
                ProjectCode = s.Team.ProjectCode,
            })
            .ToListAsync(cancellationToken));

        rows.AddRange(await scope.Councils
            .SelectMany(c => c.Members)
            .Where(m => filter.Role == null || m.Lecturer.User.UserRoles.Any(r => r.Role.Name == filter.Role))
            .Select(m => new PermissionReportRowDto
            {
                UserId = m.LecturerId,
                Email = m.Lecturer.User.Email,
                FullName = m.Lecturer.User.FullName,
                PersonCode = m.Lecturer.LecturerCode,
                IsActive = m.Lecturer.User.IsActive,
                Kind = PermissionAssignmentKinds.CouncilMember,
                Role = m.CouncilRole,
                TermCode = m.Council.Round.Term.Code,
                RoundId = m.Council.RoundId,
                RoundName = m.Council.Round.Name,
                CouncilId = m.CouncilId,
                CouncilCode = m.Council.Code,
            })
            .ToListAsync(cancellationToken));

        // Báo cáo có phạm vi thì role tài khoản chỉ của người có phân công trong phạm vi đó — nếu
        // không, lọc theo một nhóm vẫn kéo về role của mọi tài khoản trong hệ thống.
        var scopedUserIds = rows.Select(r => r.UserId).Distinct().ToList();

        rows.AddRange(await db.UserRoles
            .Where(ur => !filter.HasScope || scopedUserIds.Contains(ur.UserId))
            .Where(ur => filter.Role == null || ur.User.UserRoles.Any(r => r.Role.Name == filter.Role))
            .Select(ur => new PermissionReportRowDto
            {
                UserId = ur.UserId,
                Email = ur.User.Email,
                FullName = ur.User.FullName,
                PersonCode = ur.User.Student != null
                    ? ur.User.Student.StudentCode
                    : ur.User.Lecturer != null ? ur.User.Lecturer.LecturerCode : null,
                IsActive = ur.User.IsActive,
                Kind = PermissionAssignmentKinds.AccountRole,
                Role = ur.Role.Name,
                GrantedAt = ur.AssignedAt,
            })
            .ToListAsync(cancellationToken));

        var ordered = rows
            .OrderBy(r => r.Email, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => KindOrder(r.Kind))
            .ThenBy(r => r.TermCode)
            .ThenBy(r => r.ProjectCode)
            .ThenBy(r => r.RoundName)
            .ThenBy(r => r.Role)
            .ToList();

        return new PermissionReportDto(filter, generatedAt, ordered, await ConflictsAsync(scope, cancellationToken));
    }

    /// <summary>Chỉ bốn mục kiểm tra xung đột — thứ PM xem ở màn hình xếp lịch (không xuất file).</summary>
    public async Task<IReadOnlyList<PermissionConflictDto>> BuildConflictsAsync(
        PermissionReportFilter filter, CancellationToken cancellationToken) =>
        await ConflictsAsync(await ScopeAsync(filter, cancellationToken), cancellationToken);

    private static int KindOrder(string kind) => kind switch
    {
        PermissionAssignmentKinds.AccountRole => 0,
        PermissionAssignmentKinds.TeamMember => 1,
        PermissionAssignmentKinds.TeamSupervisor => 2,
        _ => 3,
    };

    private sealed record Scope(
        IQueryable<Team> Teams,
        IQueryable<Council> Councils,
        IQueryable<ReviewSession> Sessions);

    private async Task<Scope> ScopeAsync(PermissionReportFilter filter, CancellationToken cancellationToken)
    {
        IQueryable<Team> teams = db.Teams;
        IQueryable<Council> councils = db.Councils;
        IQueryable<ReviewSession> sessions = db.ReviewSessions.Where(s => s.Status != ReviewSessionStatuses.Cancelled);

        if (filter.TermId is { } termId)
        {
            teams = teams.Where(t => t.TermId == termId);
            councils = councils.Where(c => c.Round.TermId == termId);
            sessions = sessions.Where(s => s.Round.TermId == termId);
        }

        if (filter.RoundId is { } roundId)
        {
            // Phân công nhóm không gắn với mốc — nhóm của một mốc là nhóm của kỳ chứa mốc đó.
            var roundTermId = await db.AssessmentRounds
                .Where(r => r.Id == roundId)
                .Select(r => r.TermId)
                .FirstAsync(cancellationToken);

            teams = teams.Where(t => t.TermId == roundTermId);
            councils = councils.Where(c => c.RoundId == roundId);
            sessions = sessions.Where(s => s.RoundId == roundId);
        }

        if (filter.TeamId is { } teamId)
        {
            teams = teams.Where(t => t.Id == teamId);
            councils = councils.Where(c => c.Slots.Any(cs => cs.Sessions.Any(
                s => s.TeamId == teamId && s.Status != ReviewSessionStatuses.Cancelled)));
            sessions = sessions.Where(s => s.TeamId == teamId);
        }

        return new Scope(teams, councils, sessions);
    }

    private async Task<IReadOnlyList<PermissionConflictDto>> ConflictsAsync(
        Scope scope, CancellationToken cancellationToken)
    {
        var conflicts = new List<PermissionConflictDto>();

        conflicts.AddRange(await SupervisorOnOwnCouncilAsync(scope, cancellationToken));
        conflicts.AddRange(await CouncilRoleCountMismatchAsync(scope, cancellationToken));
        conflicts.AddRange(await TeamLeaderCountAsync(scope, cancellationToken));
        conflicts.AddRange(await InactiveUsersWithAssignmentAsync(scope, cancellationToken));

        return conflicts;
    }

    /// <summary>
    /// Mục 1 · BR-02: giảng viên vừa là GVHD của nhóm vừa ngồi (ở bất kỳ vai nào) trong hội đồng có
    /// lượt chấm nhóm đó. Một vi phạm làm mất giá trị toàn bộ tam giác hoá của nhóm.
    /// </summary>
    private async Task<IEnumerable<PermissionConflictDto>> SupervisorOnOwnCouncilAsync(
        Scope scope, CancellationToken cancellationToken)
    {
        var found = await (
                from session in scope.Sessions
                join member in db.CouncilMembers on session.CouncilSlot.CouncilId equals member.CouncilId
                where db.TeamSupervisors.Any(ts => ts.TeamId == session.TeamId && ts.LecturerId == member.LecturerId)
                select new
                {
                    member.LecturerId,
                    member.Lecturer.User.Email,
                    member.Lecturer.User.FullName,
                    session.TeamId,
                    session.Team.ProjectCode,
                    session.RoundId,
                    RoundName = session.Round.Name,
                    member.CouncilId,
                    CouncilCode = member.Council.Code,
                    member.CouncilRole,
                })
            .Distinct()
            .ToListAsync(cancellationToken);

        return found
            .OrderBy(x => x.RoundId).ThenBy(x => x.CouncilCode).ThenBy(x => x.ProjectCode)
            .Select(x => new PermissionConflictDto
            {
                Type = PermissionConflictTypes.SupervisorOnOwnCouncil,
                Detail = $"{x.FullName} là GVHD của nhóm {x.ProjectCode} nhưng ngồi vai {x.CouncilRole} "
                    + $"trong hội đồng {x.CouncilCode} chấm nhóm đó (BR-02).",
                UserId = x.LecturerId,
                Email = x.Email,
                FullName = x.FullName,
                TeamId = x.TeamId,
                ProjectCode = x.ProjectCode,
                RoundId = x.RoundId,
                RoundName = x.RoundName,
                CouncilId = x.CouncilId,
                CouncilCode = x.CouncilCode,
                CouncilRole = x.CouncilRole,
            });
    }

    /// <summary>
    /// Mục 2 · Số thành viên mỗi vai của từng hội đồng phải khớp <c>RoundCouncilRoles</c> của mốc.
    /// Vai có trong hội đồng mà mốc không khai cũng là lệch (mong đợi 0).
    /// </summary>
    /// <remarks>
    /// Ba truy vấn phẳng rồi so trong bộ nhớ, không gom nhóm lồng trong một projection: EF Core 8
    /// không dịch được <c>GroupBy</c> bên trong một collection lồng.
    /// </remarks>
    private async Task<IEnumerable<PermissionConflictDto>> CouncilRoleCountMismatchAsync(
        Scope scope, CancellationToken cancellationToken)
    {
        var councils = await scope.Councils
            .Select(c => new { c.Id, c.Code, c.RoundId, RoundName = c.Round.Name })
            .ToListAsync(cancellationToken);

        if (councils.Count == 0) return [];

        var councilIds = councils.Select(c => c.Id).ToList();
        var roundIds = councils.Select(c => c.RoundId).Distinct().ToList();

        var actual = (await db.CouncilMembers
                .Where(m => councilIds.Contains(m.CouncilId))
                .Select(m => new { m.CouncilId, m.CouncilRole })
                .ToListAsync(cancellationToken))
            .GroupBy(m => (m.CouncilId, m.CouncilRole))
            .ToDictionary(g => g.Key, g => g.Count());

        var expected = (await db.RoundCouncilRoles
                .Where(r => roundIds.Contains(r.RoundId))
                .Select(r => new { r.RoundId, r.CouncilRole, r.MemberCount })
                .ToListAsync(cancellationToken))
            .ToLookup(r => r.RoundId);

        var result = new List<PermissionConflictDto>();

        foreach (var council in councils.OrderBy(c => c.RoundId).ThenBy(c => c.Code))
        {
            var expectedByRole = expected[council.RoundId].ToDictionary(r => r.CouncilRole, r => r.MemberCount);

            var roles = expectedByRole.Keys
                .Concat(actual.Keys.Where(k => k.CouncilId == council.Id).Select(k => k.CouncilRole))
                .Distinct()
                .Order(StringComparer.Ordinal);

            foreach (var role in roles)
            {
                var want = expectedByRole.GetValueOrDefault(role);
                var have = actual.GetValueOrDefault((council.Id, role));

                if (want == have) continue;

                result.Add(new PermissionConflictDto
                {
                    Type = PermissionConflictTypes.CouncilRoleCountMismatch,
                    Detail = $"Hội đồng {council.Code} có {have} thành viên vai {role}, mốc yêu cầu {want}.",
                    RoundId = council.RoundId,
                    RoundName = council.RoundName,
                    CouncilId = council.Id,
                    CouncilCode = council.Code,
                    CouncilRole = role,
                    ExpectedCount = want,
                    ActualCount = have,
                });
            }
        }

        return result;
    }

    /// <summary>Mục 3 · Mỗi nhóm phải có đúng một leader (BR-05 cần một người ghi duy nhất).</summary>
    private async Task<IEnumerable<PermissionConflictDto>> TeamLeaderCountAsync(
        Scope scope, CancellationToken cancellationToken)
    {
        var teams = await scope.Teams
            .Select(t => new { t.Id, t.ProjectCode, LeaderCount = t.Members.Count(m => m.IsLeader) })
            .Where(t => t.LeaderCount != 1)
            .OrderBy(t => t.ProjectCode)
            .ToListAsync(cancellationToken);

        return teams.Select(t => new PermissionConflictDto
        {
            Type = PermissionConflictTypes.TeamLeaderCountInvalid,
            Detail = t.LeaderCount == 0
                ? $"Nhóm {t.ProjectCode} không có leader."
                : $"Nhóm {t.ProjectCode} có {t.LeaderCount} leader.",
            TeamId = t.Id,
            ProjectCode = t.ProjectCode,
            ExpectedCount = 1,
            ActualCount = t.LeaderCount,
        });
    }

    /// <summary>
    /// Mục 4 · Tài khoản <c>IsActive = false</c> còn phân công đang hiệu lực — người đó không đăng
    /// nhập được nên phần việc của họ sẽ bị bỏ trống. PM thay người qua FR-SCH-13.
    /// </summary>
    private async Task<IEnumerable<PermissionConflictDto>> InactiveUsersWithAssignmentAsync(
        Scope scope, CancellationToken cancellationToken)
    {
        var liveTeams = scope.Teams.Where(t => t.Status == TeamStatuses.Active && t.Term.Status != TermStatuses.Closed);

        var members = await liveTeams
            .SelectMany(t => t.Members)
            .Where(m => !m.Student.User.IsActive)
            .Select(m => new
            {
                UserId = m.StudentId,
                m.Student.User.Email,
                m.Student.User.FullName,
                Kind = PermissionAssignmentKinds.TeamMember,
                TeamId = (int?)m.TeamId,
                ProjectCode = (string?)m.Team.ProjectCode,
                RoundId = (int?)null,
                RoundName = (string?)null,
                CouncilId = (int?)null,
                CouncilCode = (string?)null,
            })
            .ToListAsync(cancellationToken);

        var supervisors = await liveTeams
            .SelectMany(t => t.Supervisors)
            .Where(s => !s.Lecturer.User.IsActive)
            .Select(s => new
            {
                UserId = s.LecturerId,
                s.Lecturer.User.Email,
                s.Lecturer.User.FullName,
                Kind = PermissionAssignmentKinds.TeamSupervisor,
                TeamId = (int?)s.TeamId,
                ProjectCode = (string?)s.Team.ProjectCode,
                RoundId = (int?)null,
                RoundName = (string?)null,
                CouncilId = (int?)null,
                CouncilCode = (string?)null,
            })
            .ToListAsync(cancellationToken);

        var councilMembers = await scope.Councils
            .Where(c => c.Round.Status != RoundStatuses.Closed)
            .SelectMany(c => c.Members)
            .Where(m => !m.Lecturer.User.IsActive)
            .Select(m => new
            {
                UserId = m.LecturerId,
                m.Lecturer.User.Email,
                m.Lecturer.User.FullName,
                Kind = PermissionAssignmentKinds.CouncilMember,
                TeamId = (int?)null,
                ProjectCode = (string?)null,
                RoundId = (int?)m.Council.RoundId,
                RoundName = (string?)m.Council.Round.Name,
                CouncilId = (int?)m.CouncilId,
                CouncilCode = (string?)m.Council.Code,
            })
            .ToListAsync(cancellationToken);

        return members.Concat(supervisors).Concat(councilMembers)
            .OrderBy(x => x.Email, StringComparer.OrdinalIgnoreCase)
            .Select(x => new PermissionConflictDto
            {
                Type = PermissionConflictTypes.InactiveUserWithAssignment,
                Detail = x.Kind switch
                {
                    PermissionAssignmentKinds.TeamMember =>
                        $"{x.FullName} đã bị vô hiệu hoá nhưng vẫn là thành viên nhóm {x.ProjectCode}.",
                    PermissionAssignmentKinds.TeamSupervisor =>
                        $"{x.FullName} đã bị vô hiệu hoá nhưng vẫn là GVHD của nhóm {x.ProjectCode}.",
                    _ => $"{x.FullName} đã bị vô hiệu hoá nhưng vẫn ngồi hội đồng {x.CouncilCode}.",
                },
                UserId = x.UserId,
                Email = x.Email,
                FullName = x.FullName,
                TeamId = x.TeamId,
                ProjectCode = x.ProjectCode,
                RoundId = x.RoundId,
                RoundName = x.RoundName,
                CouncilId = x.CouncilId,
                CouncilCode = x.CouncilCode,
            });
    }
}
