using MediatR;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Registration.Common;

namespace TriAssess.Application.Registration.Commands;

/// <summary>
/// FR-REG-08 · Leader xoá một demo workflow CHƯA chốt — api doc §4.3.
/// </summary>
public sealed record DeleteDemoWorkflowCommand(int WorkflowId) : IRequest<Unit>;

/// <summary>
/// FR-REG-08 · Xoá một workflow khỏi danh sách đăng ký của nhóm.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-05 (chỉ leader) · BR-26 (đã chốt thì không đổi tự do).
/// Lỗi: DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
/// <para>
/// <b>Xoá CỨNG ở đây là đúng, khác với use case.</b> Use case dùng trạng thái <c>Dropped</c> thay
/// vì xoá (FR-REG-06) vì nó đã nằm trong Report 3 mà hội đồng đọc, nên biến mất khỏi sổ là làm
/// mất dấu một lời hứa. Một workflow chưa chốt thì chưa ai ngoài nhóm nhìn thấy: nó chỉ là bản
/// nháp của buổi demo, và giữ lại một workflow bị bỏ sẽ làm phép đếm 4–7 của BR-26 phải tự lọc
/// thêm một điều kiện ở mọi chỗ.
/// </para>
/// <para>
/// <b>Sau khi chốt thì KHÔNG xoá được, kể cả GVHD</b> — khác với <c>PATCH</c>, vốn cho GVHD sửa
/// kèm ghi chú (FR-REG-09). Danh sách đã chốt là tập hạng mục mà quyết định Review 2 công bố dựa
/// trên, và tính năng bắt buộc của Hội đồng 1.1 được suy ra từ chính tập đó (SRS §4.2.1): bỏ một
/// workflow khỏi tập ấy là làm hẹp phạm vi sau khi nó đã được công bố. Sửa một hạng mục cho đúng
/// là một việc; bỏ nó đi là một việc khác.
/// </para>
/// </remarks>
public sealed class DeleteDemoWorkflowCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IAssignmentGuard assignmentGuard)
    : IRequestHandler<DeleteDemoWorkflowCommand, Unit>
{
    public async Task<Unit> Handle(
        DeleteDemoWorkflowCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var workflow = await db.RequireWorkflowAsync(request.WorkflowId, cancellationToken);

        await assignmentGuard.EnsureTeamLeaderAsync(userId, workflow.TeamId, cancellationToken);
        await db.EnsureNotFrozenAsync(workflow.TeamId, cancellationToken);

        // Bảng nối bị xoá theo bằng khoá ngoại Cascade, nhưng xoá tường minh ở đây để
        // AuditLogInterceptor ghi được từng dòng nối (NFR-13: mọi thay đổi có dấu vết).
        db.DemoWorkflowUseCases.RemoveRange(workflow.UseCaseLinks);
        db.DemoWorkflows.Remove(workflow);

        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
