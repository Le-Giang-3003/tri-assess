using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Analytics.Common;

/// <summary>
/// Phân quyền của module ANL — và nó là <b>chỗ duy nhất trong hệ thống hiện thực lớp thứ ba của
/// <c>NFR-05</c></b>: <i>"endpoint Industry còn phải kiểm rằng đánh giá của lượt nhóm đó đã được
/// khoá"</i> (BR-31).
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-ANL-01, FR-ANL-02, FR-ANL-03, FR-ANL-04.
/// </para>
/// <para>
/// <b>Bốn nhóm người, ba luật khác nhau</b> — FR-ANL-03 ghi rõ từng nhóm, và chúng không suy ra
/// được từ nhau:
/// </para>
/// <list type="table">
/// <item>
/// <term>PM, Admin</term>
/// <description>
/// Xem mọi nhóm, mọi lúc — họ điều phối cả kỳ. Ngồi hội đồng chấm nhóm đó thì chịu luật của hội
/// đồng ở dòng cuối: BR-31 bảo vệ người CHẤM, mang thêm role nào cũng không miễn.
/// </description>
/// </item>
/// <item>
/// <term>GVHD của nhóm</term>
/// <description>
/// Xem SUỐT KỲ, có chủ ý. FR-ANL-03: <i>"supervisors see it throughout the term on purpose
/// (formative), because the Internal pillar is locked at sealing (BR-40)"</i>. Nghĩa là BR-31
/// KHÔNG áp cho GVHD: đánh giá Internal của họ đã bị đóng tại lúc niêm phong, nên việc họ thấy
/// số liệu Industry sau đó không làm hỏng tính độc lập của ba trụ.
/// </description>
/// </item>
/// <item>
/// <term>Thành viên nhóm</term>
/// <description>
/// Chỉ xem nhóm MÌNH. Leader và thành viên thường như nhau ở đường đọc; riêng nút đồng bộ chỉ leader.
/// </description>
/// </item>
/// <item>
/// <term>Thành viên hội đồng</term>
/// <description>
/// Bị chặn tới khi lượt của chính nhóm đó có <c>JudgmentLockedAt</c>, rồi xem mọi thứ (BR-31).
/// </description>
/// </item>
/// </list>
/// <para>
/// <b>Ba mã lỗi, không gộp</b> (CLAUDE.md §3.2): người không liên quan nhận <c>404</c> — id là số
/// tuần tự nên không ai được dò sự tồn tại của nhóm khác; đúng role sai phân công nhận
/// <c>403 FORBIDDEN_ASSIGNMENT</c>; và đúng cả hai nhưng chưa tới lúc nhận
/// <c>403 FORBIDDEN_BEFORE_JUDGMENT_LOCK</c>. NFR-05 yêu cầu test phủ cả ba.
/// </para>
/// </remarks>
public sealed class AnalyticsAccess(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
{
    /// <summary>Nhóm theo id, hoặc <c>404</c>.</summary>
    public async Task<Team> RequireTeamAsync(int teamId, CancellationToken cancellationToken) =>
        await db.Teams.FirstOrDefaultAsync(t => t.Id == teamId, cancellationToken)
        ?? throw new NotFoundException("nhóm", teamId);

    /// <summary>
    /// Ném lỗi nếu người gọi không được ĐỌC số liệu của nhóm (FR-ANL-03, BR-31).
    /// </summary>
    /// <remarks>
    /// Phân công nhóm → phân công hội đồng → role toàn hệ thống. Role ở CUỐI có chủ ý: đặt nó lên
    /// đầu thì PM ngồi hội đồng đi vòng qua được BR-31.
    /// </remarks>
    public async Task EnsureCanReadTeamAnalyticsAsync(int teamId, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        // Nhóm xem nhóm mình — mọi thành viên, không chỉ leader (FR-ANL-03 là đường đọc).
        if (await assignmentGuard.IsTeamMemberAsync(userId, teamId, cancellationToken)) return;

        // GVHD xem suốt kỳ, KHÔNG chịu BR-31 — xem phần ghi chú của lớp.
        if (await assignmentGuard.IsTeamSupervisorAsync(userId, teamId, cancellationToken)) return;

        await EnsureCouncilOrSystemRoleAsync(teamId, userId, cancellationToken);
    }

    /// <summary>
    /// Ném lỗi nếu người gọi không được KÍCH HOẠT một lần đồng bộ của nhóm (FR-ANL-01).
    /// </summary>
    /// <remarks>
    /// Hẹp hơn đường đọc có chủ ý: đồng bộ gọi API của GitHub và tiêu hạn mức dùng chung của cả
    /// hệ thống, nên chỉ PM, GVHD và leader của chính nhóm bấm được. Thành viên thường KHÔNG
    /// (BR-05). Thời gian chờ tính theo repository nên thêm leader không làm tăng số lần gọi GitHub.
    /// </remarks>
    public async Task<int> EnsureCanSyncAsync(int teamId, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        if (currentUser.Roles.Contains(RoleNames.ProgramManager)) return userId;

        // Người không giữ role Lecturer chỉ có thể là leader; hỏi đúng guard để câu lỗi nói đúng vai.
        if (currentUser.Roles.Contains(RoleNames.Lecturer))
            await assignmentGuard.EnsureTeamSupervisorAsync(userId, teamId, cancellationToken);
        else
            await assignmentGuard.EnsureTeamLeaderAsync(userId, teamId, cancellationToken);

        return userId;
    }

    /// <summary>
    /// Người gọi ở hội đồng chấm nhóm thì lượt đó phải đã khoá đánh giá (BR-31); không ở hội đồng
    /// nào thì phải là PM hoặc Admin.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Một truy vấn trả về <i>lượt còn hiệu lực của nhóm mà người này ngồi hội đồng, kèm
    /// <c>JudgmentLockedAt</c></i>. Gộp hai câu hỏi vào một truy vấn vì chúng không tách được:
    /// "có ở hội đồng không" và "lượt nào" phải cho cùng một lượt, nếu không thì một người ngồi
    /// hội đồng của mốc Review 1 đã khoá sẽ xem được số liệu của mốc Council 1.1 chưa khoá.
    /// </para>
    /// <para>
    /// JOIN tường minh chứ không <c>SelectMany</c> qua navigation: <c>SelectMany</c> kèm điều
    /// kiện dịch thành SQL APPLY, mà SQLite — provider của cả hai bộ test — không hỗ trợ.
    /// </para>
    /// </remarks>
    private async Task EnsureCouncilOrSystemRoleAsync(
        int teamId,
        int userId,
        CancellationToken cancellationToken)
    {
        var sessions = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId && s.Status != ReviewSessionStatuses.Cancelled)
            .Join(
                db.CouncilMembers.Where(m => m.LecturerId == userId),
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (session, _) => new { session.Id, session.JudgmentLockedAt })
            .ToListAsync(cancellationToken);

        if (sessions.Count == 0)
        {
            if (currentUser.Roles.Contains(RoleNames.ProgramManager)
                || currentUser.Roles.Contains(RoleNames.Admin))
            {
                return;
            }

            // 404, không phải 403 — người gọi không được phép biết nhóm này tồn tại
            // (CLAUDE.md §3.5).
            throw new NotFoundException("nhóm", teamId);
        }

        // ĐÃ khoá ở BẤT KỲ lượt nào mà người này ngồi hội đồng là đủ: sau khi khoá, FR-ANL-03 cho
        // họ "xem mọi thứ". Một người ngồi hai hội đồng của cùng nhóm ở hai mốc là trường hợp mà
        // BR-12 cho phép ở Review 2.
        if (sessions.Any(s => s.JudgmentLockedAt is not null)) return;

        throw ObservationErrors.ForbiddenBeforeJudgmentLock(sessions[0].Id);
    }
}
