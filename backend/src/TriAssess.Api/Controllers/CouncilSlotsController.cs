using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// SCH · Một council slot — <c>docs/api/sch.md</c> (FR-SCH-09).
/// </summary>
[ApiController]
[Route("api/v1/council-slots")]
[Authorize(Roles = RoleNames.ProgramManager)]
public sealed class CouncilSlotsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-SCH-09 · Gán hoặc bỏ phòng của một council slot, và đặt link họp.</summary>
    /// <remarks>
    /// Gán tay tồn tại song song với pha 2 tự động vì phòng được cấp dần (BR-16).
    /// Lỗi: VALIDATION_FAILED · ROOM_INACTIVE · ROOM_OCCUPIED · ROUND_CLOSED · NOT_FOUND ·
    /// FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPut("{id:int}/room")]
    [ProducesResponseType<ApiResponse<CouncilSlotDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<CouncilSlotDto>>> AssignRoom(
        int id,
        [FromBody] AssignCouncilSlotRoomRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new AssignCouncilSlotRoomCommand(
                id, request.RoomId, request.ClearRoom, request.MeetingUrl, request.ClearMeetingUrl),
            cancellationToken));
}
