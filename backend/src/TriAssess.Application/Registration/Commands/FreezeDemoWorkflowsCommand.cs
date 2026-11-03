using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-09 · Chốt danh sách demo workflow của một nhóm — api doc §4.3.
/// </summary>
public sealed record FreezeDemoWorkflowsCommand(int TeamId) : IRequest<DemoWorkflowSetDto>;

/// <summary>
/// FR-REG-09 · Đặt <c>FrozenAt</c> cho MỌI workflow của nhóm, sau khi kiểm BR-26, và ghi một
/// dòng <c>AuditLogs</c> mô tả cả lần chốt.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-26 (4–7 workflow, ≥ 1 nhánh ngoại lệ, chốt sau Review 2) · NFR-13.
/// Lỗi: DEMO_WORKFLOWS_ALREADY_FROZEN · DEMO_WORKFLOWS_NOT_READY_TO_FREEZE · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.</para>
/// <para>
/// <b>Chỉ nhánh THỦ CÔNG của FR-REG-09 được hiện thực ở đây.</b> Đặc tả nói danh sách được chốt
/// khi quyết định Review 2 (<c>DesignReview</c>) được công bố, và người thực hiện gồm cả
/// <c>SYS</c>. Đường tự động đó đọc <c>MilestoneDecisions.Status = Published</c> — bảng của module
/// TRI, chưa hiện thực. Vì vậy hiện tại GVHD của nhóm chốt bằng tay; khi TRI lên,
/// <c>FR-TRI-06</c> gọi CHÍNH command này sau khi công bố quyết định, và không có gì ở đây phải
/// đổi. Phản biện (<c>+council(session)</c>) cũng sẽ mở được khi SCH có <c>CouncilMembers</c> —
/// thêm một nhánh ở lần kiểm phân công, hợp đồng API không đổi.
/// </para>
/// <para>
/// <b>Transaction <c>Serializable</c></b> vì chốt là <i>kiểm rồi ghi</i> trên cả tập: BR-13 cho
/// mỗi nhóm hai GVHD, và leader có thể đang thêm workflow thứ tám đúng lúc GVHD bấm chốt. Không
/// có ràng buộc database nào ép được "mọi workflow của nhóm cùng trạng thái chốt", nên luật này
/// dựa hoàn toàn vào transaction (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class FreezeDemoWorkflowsCommandHandler(
    IApplicationDbContext db,
    RegistrationAccess access,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard,
    DemoWorkflowFreezeCheck freezeCheck,
    IDateTimeProvider clock)
    : IRequestHandler<FreezeDemoWorkflowsCommand, DemoWorkflowSetDto>
{
    public async Task<DemoWorkflowSetDto> Handle(
        FreezeDemoWorkflowsCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await assignmentGuard.EnsureTeamSupervisorAsync(userId, request.TeamId, cancellationToken);

        await db.ExecuteInTransactionAsync(
            ct => FreezeAsync(request.TeamId, ct),
            IsolationLevel.Serializable,
            cancellationToken);

        return await freezeCheck.InspectAsync(request.TeamId, cancellationToken);
    }

    /// <remarks>
    /// Operation có thể được CHẠY LẠI sau deadlock với change tracker đã xoá sạch, nên nó tự đọc
    /// trong thân mình mọi workflow nó sửa (CLAUDE.md bẫy #9).
    /// </remarks>
    private async Task<Unit> FreezeAsync(int teamId, CancellationToken cancellationToken)
    {
        var workflows = await db.DemoWorkflows
            .Include(w => w.UseCaseLinks)
            .Where(w => w.TeamId == teamId)
            .ToListAsync(cancellationToken);

        var alreadyFrozen = workflows.FirstOrDefault(w => w.IsFrozen);
        if (alreadyFrozen is not null)
        {
            throw RegistrationErrors.DemoWorkflowsAlreadyFrozen(alreadyFrozen.FrozenAt!.Value);
        }

        DemoWorkflowFreezeCheck.EnsureReadyToFreeze(workflows);

        var now = clock.UtcNow;

        // Một giá trị FrozenAt duy nhất cho cả tập: nó là dấu của MỘT lần chốt, nên n giá trị
        // lệch nhau vài milligiây sẽ làm "danh sách này chốt lúc nào" không có câu trả lời đúng.
        foreach (var workflow in workflows) workflow.FrozenAt = now;

        db.AuditLogs.Add(DemoWorkflowAudit.DescribeFreeze(
            teamId, workflows, now, now, currentUser.UserId, currentUser.IpAddress));

        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
