using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Registration.Commands;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>REG · Một demo workflow — api doc §4.3 (FR-REG-08, FR-REG-09).</summary>
[ApiController]
[Route("api/v1/demo-workflows")]
[Authorize]
public sealed class DemoWorkflowsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-REG-08, 09 · Sửa một demo workflow.</summary>
    /// <remarks>
    /// <b>Người được sửa đổi theo trạng thái chốt.</b> Trước khi chốt: chỉ leader (BR-05). Sau
    /// khi chốt: leader nhận <c>423 DEMO_WORKFLOWS_FROZEN</c>, còn GVHD của nhóm <b>hoặc phản biện
    /// của nhóm</b> sửa được nhưng phải kèm <c>changeNote</c> — đúng FR-REG-09 ("sau đó chỉ đổi
    /// khi có ghi chú của GVHD hoặc phản biện"), và ghi chú đó đi vào <c>AuditLogs</c>.
    /// <para>
    /// Phản biện = giảng viên có vai <c>Reviewer</c> ở hội đồng của một lượt review nào của nhóm
    /// (<c>CouncilMembers</c> của module SCH). Giảng viên không thuộc hai vai đó nhận
    /// <c>403 FORBIDDEN_ASSIGNMENT</c>.
    /// </para>
    /// <para>
    /// Lỗi: VALIDATION_FAILED · DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM ·
    /// DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED · DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </para>
    /// </remarks>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Student},{RoleNames.Lecturer}")]
    [ProducesResponseType<ApiResponse<DemoWorkflowDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<DemoWorkflowDto>>> Update(
        int id,
        [FromBody] UpdateDemoWorkflowRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateDemoWorkflowCommand(
            id,
            request.Title,
            request.Actors,
            request.Preconditions,
            request.ExpectedResult,
            request.HasExceptionBranch,
            request.DurationMinutes,
            request.PresenterStudentId,
            request.ClearPresenter,
            request.SortOrder,
            request.UseCaseIds,
            request.ChangeNote);

        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>FR-REG-08 · Leader xoá một demo workflow CHƯA chốt.</summary>
    /// <remarks>
    /// Xoá cứng — khác use case, vốn dùng trạng thái <c>Dropped</c> (FR-REG-06): một workflow
    /// chưa chốt thì chưa ai ngoài nhóm nhìn thấy nó.
    /// <para>
    /// Sau khi chốt thì KHÔNG xoá được, kể cả GVHD: danh sách đã chốt là tập hạng mục mà quyết
    /// định Review 2 công bố dựa trên, nên bỏ một workflow khỏi nó là làm hẹp phạm vi sau khi đã
    /// công bố. Sửa cho đúng thì được (<c>PATCH</c>), bỏ đi thì không.
    /// </para>
    /// <para>Lỗi: DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
    /// </remarks>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteDemoWorkflowCommand(id), cancellationToken);

        return NoContent();
    }
}
