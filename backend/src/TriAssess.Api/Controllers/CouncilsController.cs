using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Application.Scheduling.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// SCH · Một hội đồng — <c>docs/api/sch.md</c> (FR-SCH-07, FR-SCH-13).
/// </summary>
[ApiController]
[Route("api/v1/councils")]
[Authorize(Roles = RoleNames.ProgramManager)]
public sealed class CouncilsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-SCH-07 · Chi tiết một hội đồng.</summary>
    /// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiResponse<CouncilDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CouncilDto>>> Get(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetCouncilQuery(id), cancellationToken));

    /// <summary>
    /// FR-SCH-07 · Sửa mã hội đồng, hoặc thay CẢ tập thành viên khi hội đồng chưa có lượt nào.
    /// </summary>
    /// <remarks>
    /// Hội đồng ĐÃ CÓ lượt thì thay người qua <c>PUT /councils/{id}/members/{lecturerId}</c>
    /// (FR-SCH-13) — đường đó bắt buộc có lý do và gửi thông báo.
    /// Lỗi: VALIDATION_FAILED · COUNCIL_CODE_TAKEN · COUNCIL_HAS_SESSIONS ·
    /// SCHEDULE_CONSTRAINT_VIOLATED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPatch("{id:int}")]
    [ProducesResponseType<ApiResponse<CouncilDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<CouncilDto>>> Update(
        int id,
        [FromBody] UpdateCouncilRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new UpdateCouncilCommand(
                id, request.Code, request.Members is null ? null : request.Members.ToInputs()),
            cancellationToken));

    /// <summary>FR-SCH-07 · Xoá một hội đồng CHƯA có lượt review nào.</summary>
    /// <remarks>Lỗi: COUNCIL_HAS_SESSIONS · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteCouncilCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// FR-SCH-13 · Thay MỘT thành viên hội đồng. Chỉ khi MỌI lượt của hội đồng còn <c>Scheduled</c>.
    /// </summary>
    /// <remarks>
    /// Bắt buộc có lý do; thông báo cho người cũ, người mới và các nhóm liên quan
    /// ⚠ SRS v1.0 §5.3 #10 (Report 3 bỏ).
    /// Lỗi: VALIDATION_FAILED · COUNCIL_NOT_REPLACEABLE · SCHEDULE_CONSTRAINT_VIOLATED ·
    /// ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPut("{id:int}/members/{lecturerId:int}")]
    [ProducesResponseType<ApiResponse<CouncilDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<CouncilDto>>> ReplaceMember(
        int id,
        int lecturerId,
        [FromBody] ReplaceCouncilMemberRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceCouncilMemberCommand(
                id, lecturerId, request.NewLecturerId, request.Reason ?? string.Empty),
            cancellationToken));
}
