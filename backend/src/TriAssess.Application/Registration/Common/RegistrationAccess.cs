using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Registration.Common;

/// <summary>
/// Phân quyền ĐỌC của module REG: ai được xem phạm vi, sổ use case và ma trận truy vết của một
/// nhóm (api doc §4.3).
/// </summary>
/// <remarks>
/// <para>
/// Tách thành một service vì SÁU endpoint đọc của REG dùng cùng một luật —
/// <c>+member(team)</c> hoặc <c>+supervisor(team)</c> hoặc <c>ProgramManager</c> — và viết lại ở
/// từng handler là bảo đảm sáu chỗ sẽ lệch nhau (CLAUDE.md §2.4). Nó KHÔNG thay
/// <see cref="IAssignmentGuard"/>: luật ghi (chỉ leader, chỉ GVHD) vẫn đi qua guard, đây chỉ là
/// luật đọc, vốn còn phải xét cả account role nên không thuộc guard.
/// </para>
/// <para>
/// <b>Nhánh <c>+council(session)</c> đã mở</b> từ khi module SCH tạo ra <c>CouncilMembers</c> và
/// <c>ReviewSessions</c>: thành viên hội đồng chấm một nhóm đọc được phạm vi, sổ use case và ma
/// trận truy vết của nhóm đó. Hợp đồng API không đổi — chỉ thêm một lần kiểm ở
/// <see cref="EnsureCanReadAsync"/>, đúng như đã ghi khi REG được hiện thực.
/// </para>
/// <para>
/// <b>Vì sao 403 chứ không 404.</b> Mã đề tài của mọi nhóm trong kỳ không phải thông tin bí mật
/// (xem <c>UpdateTeamDescriptionCommand</c>), nên che sự tồn tại của nhóm là vô ích; nhưng NỘI
/// DUNG phiếu đăng ký thì riêng của nhóm. Vì vậy nhóm không tồn tại → <c>404</c>, nhóm tồn tại mà
/// người gọi không liên quan → <c>403 FORBIDDEN_ASSIGNMENT</c>, và thông điệp nói đúng vấn đề.
/// </para>
/// </remarks>
public sealed class RegistrationAccess(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
{
    /// <summary>Nhóm theo id, hoặc <c>404</c>. Mọi handler của REG bắt đầu bằng hàm này.</summary>
    public async Task<Team> RequireTeamAsync(int teamId, CancellationToken cancellationToken) =>
        await db.Teams.AsNoTracking().FirstOrDefaultAsync(t => t.Id == teamId, cancellationToken)
        ?? throw new NotFoundException("nhóm", teamId);

    /// <summary>Kỳ của một nhóm, kèm hạn chốt baseline — thứ FR-REG-05 cần.</summary>
    public async Task<Term> RequireTermOfTeamAsync(int teamId, CancellationToken cancellationToken) =>
        await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == teamId)
            .Select(t => t.Term)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("nhóm", teamId);

    /// <summary>
    /// Ném <c>403 FORBIDDEN_ASSIGNMENT</c> nếu người gọi không được đọc dữ liệu phạm vi của nhóm.
    /// </summary>
    public async Task EnsureCanReadAsync(int teamId, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        // Program Manager và Admin xem được mọi nhóm: PM điều phối cả kỳ và phải thấy nhóm nào
        // chưa chốt baseline, Admin cần nhìn được dữ liệu khi xử lý sự cố.
        if (currentUser.Roles.Contains(RoleNames.ProgramManager)
            || currentUser.Roles.Contains(RoleNames.Admin))
        {
            return;
        }

        if (await assignmentGuard.IsTeamMemberAsync(userId, teamId, cancellationToken)) return;
        if (await assignmentGuard.IsTeamSupervisorAsync(userId, teamId, cancellationToken)) return;

        // +council(session) · thành viên hội đồng chấm nhóm này, ở BẤT KỲ mốc nào. Hội đồng cần
        // phạm vi đã duyệt của nhóm để đối chiếu với thứ nhóm demo (BR-33), nên quyền đọc này
        // không chờ tới JudgmentLockedAt — BR-31 chỉ che bằng chứng INDUSTRY, không che phạm vi.
        var isCouncilMember = await db.ReviewSessions
            .Where(s => s.TeamId == teamId && s.Status != ReviewSessionStatuses.Cancelled)
            .Join(
                db.CouncilMembers.Where(m => m.LecturerId == userId),
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (_, member) => member.CouncilId)
            .AnyAsync(cancellationToken);

        if (isCouncilMember) return;

        throw new ForbiddenException(
            ErrorCodes.ForbiddenAssignment,
            "Không được xem phạm vi của nhóm này",
            "Phạm vi, sổ use case và ma trận truy vết của một nhóm chỉ dành cho thành viên nhóm, "
            + "GVHD của nhóm, hội đồng chấm nhóm đó, và Program Manager (docs/api/reg.md).",
            internalReason:
            $"UserId={userId} không phải member/supervisor/council member của TeamId={teamId}");
    }

    /// <summary>
    /// FR-REG-01 · Ai được nạp phiếu v1.0: <c>ProgramManager</c>, hoặc GVHD của chính nhóm đó.
    /// Trả về <c>Lecturers.UserId</c> của người nạp — bản v1.0 vào thẳng <c>Approved</c> nên nó
    /// phải có người duyệt.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Hai người khác nhau vì hai tình huống khác nhau: PM nạp hàng loạt sau khi phòng đào tạo
    /// chốt danh sách đề tài, còn GVHD nạp bản của nhóm mình khi bản đó tới muộn. Role
    /// <c>Lecturer</c> một mình là KHÔNG đủ — đó đúng là lớp 2 của NFR-05.
    /// </para>
    /// <para>
    /// Cả hai đều phải có hồ sơ giảng viên, và điều đó luôn đúng: <c>FR-USR-01</c> không cấp role
    /// <c>ProgramManager</c> cho tài khoản không có hồ sơ giảng viên
    /// (<c>PROGRAM_MANAGER_REQUIRES_LECTURER</c>), còn GVHD thì theo định nghĩa là giảng viên.
    /// Lần kiểm dưới đây vì vậy là chặn một dữ liệu đã hỏng, không phải một luồng bình thường —
    /// nếu không có nó thì lỗi sẽ ra <c>500</c> từ khoá ngoại, không ai đọc được.
    /// </para>
    /// </remarks>
    public async Task<int> EnsureCanLoadInitialVersionAsync(
        int teamId,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        if (!currentUser.Roles.Contains(RoleNames.ProgramManager))
        {
            await assignmentGuard.EnsureTeamSupervisorAsync(userId, teamId, cancellationToken);
        }

        if (!await db.Lecturers.AnyAsync(l => l.UserId == userId, cancellationToken))
        {
            throw new ForbiddenException(
                ErrorCodes.ForbiddenAssignment,
                "Cần hồ sơ giảng viên",
                "Bản v1.0 vào thẳng trạng thái Approved nên nó phải ghi được người duyệt, và "
                + "người đó là một giảng viên (FR-REG-01).",
                internalReason: $"UserId={userId} không có dòng trong Lecturers");
        }

        return userId;
    }
}
