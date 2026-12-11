using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Academic.Common;

/// <summary>
/// FR-ACD-03 · Cửa DUY NHẤT quyết định ai được thấy <b>định danh cá nhân</b> của một nhóm — mã
/// sinh viên, mã giảng viên và email.
/// </summary>
/// <remarks>
/// <para>
/// <c>GET /teams/{id}</c> mở cho mọi người đăng nhập, và điều đó có chủ ý: thành viên cần xem nhóm
/// mình, hội đồng cần xem nhóm mình chấm, và danh sách đề tài của một kỳ không phải thông tin bí
/// mật trong trường. Nhưng <i>tên đề tài</i> và <i>email của từng sinh viên</i> là hai mức riêng
/// tư khác nhau: id của nhóm là số TUẦN TỰ, nên một endpoint mở mà trả email là một endpoint xuất
/// được toàn bộ danh bạ của trường bằng một vòng lặp. <c>NFR-05</c> đòi lớp 2 (phân công) chứ
/// không chỉ lớp 1 (role), và đây là chỗ lớp 2 của FR-ACD-03 sống.
/// </para>
/// <para>
/// <b>Che chứ không chặn</b>, và đó là lý do service này tồn tại thay cho một
/// <c>Ensure…Async</c> như các module khác: chặn sẽ phá hợp đồng <c>any</c> mà
/// <c>docs/api/acd.md</c> đã công bố và làm vỡ mọi màn hình chỉ cần tên đề tài. Người ngoài vẫn
/// nhận <c>200</c> với đủ thông tin đề tài, chỉ <c>studentCode</c>, <c>lecturerCode</c> và
/// <c>email</c> về <c>null</c>. <c>fullName</c> KHÔNG bị che: Screen Authorization của SRS
/// (<c>docs/srs/04-screens.md</c>) cho mọi vai thấy nhóm nào do ai hướng dẫn, và tên là thứ hiển
/// thị ở mọi màn lịch.
/// </para>
/// <para>
/// <b>Bốn nhóm được thấy</b>, không nhóm nào suy ra được từ nhóm khác: PM và Admin (điều phối cả
/// kỳ) · thành viên nhóm (mọi thành viên, không chỉ leader — đây là đường đọc) · GVHD của nhóm ·
/// thành viên hội đồng của một lượt còn hiệu lực của nhóm.
/// </para>
/// <para>
/// <b>BR-31 KHÔNG áp ở đây.</b> Mã và email không phải chứng cứ tool, nên việc hội đồng thấy
/// chúng trước khi khoá đánh giá không neo nhận định của họ vào số liệu Industry. Vì vậy nhánh
/// hội đồng ở đây không hỏi <c>JudgmentLockedAt</c>, khác với
/// <c>AnalyticsAccess.EnsureCanReadTeamAnalyticsAsync</c>.
/// </para>
/// </remarks>
public sealed class TeamIdentifierVisibility(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
{
    /// <summary>
    /// Trả nguyên bản nếu người gọi được thấy định danh, ngược lại trả bản đã che.
    /// </summary>
    public async Task<TeamDetailDto> ApplyAsync(TeamDetailDto team, CancellationToken cancellationToken) =>
        await CanSeeIdentifiersAsync(team.Id, cancellationToken)
            ? team
            : Redact(team);

    /// <summary>Người gọi có được thấy mã và email của nhóm này không.</summary>
    /// <remarks>
    /// Thứ tự kiểm là thứ tự "rẻ trước": role toàn hệ thống đọc từ token, hai phép kiểm phân công
    /// nhóm là một truy vấn mỗi cái, nhánh hội đồng phải nối <c>ReviewSessions</c> với
    /// <c>CouncilMembers</c> nên nó ở cuối — cùng mẫu với <c>AnalyticsAccess</c> và
    /// <c>EvidenceAccess</c>.
    /// </remarks>
    public async Task<bool> CanSeeIdentifiersAsync(int teamId, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId) return false;

        if (currentUser.Roles.Contains(RoleNames.ProgramManager)
            || currentUser.Roles.Contains(RoleNames.Admin))
        {
            return true;
        }

        if (await assignmentGuard.IsTeamMemberAsync(userId, teamId, cancellationToken)) return true;

        if (await assignmentGuard.IsTeamSupervisorAsync(userId, teamId, cancellationToken)) return true;

        return await IsCouncilMemberOfTeamAsync(teamId, userId, cancellationToken);
    }

    /// <summary>
    /// Người gọi có ngồi hội đồng của một lượt còn hiệu lực của nhóm không.
    /// </summary>
    /// <remarks>
    /// JOIN tường minh chứ không <c>SelectMany</c> qua navigation: <c>SelectMany</c> kèm điều kiện
    /// dịch thành SQL APPLY, mà SQLite — provider của cả hai bộ test — không hỗ trợ
    /// (<c>backend/CLAUDE.md</c> §4.2). Lượt đã <c>Cancelled</c> không tính: hội đồng đó chưa từng
    /// họp.
    /// </remarks>
    private Task<bool> IsCouncilMemberOfTeamAsync(
        int teamId,
        int userId,
        CancellationToken cancellationToken) =>
        db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.TeamId == teamId && s.Status != ReviewSessionStatuses.Cancelled)
            .Join(
                db.CouncilMembers.Where(m => m.LecturerId == userId),
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (session, _) => session.Id)
            .AnyAsync(cancellationToken);

    /// <summary>Bản đã che — ba field định danh về <c>null</c>, mọi field khác giữ nguyên.</summary>
    private static TeamDetailDto Redact(TeamDetailDto team) => team with
    {
        Members = team.Members
            .Select(m => m with { StudentCode = null, Email = null })
            .ToList(),
        Supervisors = team.Supervisors
            .Select(s => s with { LecturerCode = null, Email = null })
            .ToList(),
    };
}
