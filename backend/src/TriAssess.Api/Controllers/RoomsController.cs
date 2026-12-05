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
/// SCH · Danh mục phòng review — <c>docs/api/sch.md</c> (FR-SCH-08, BR-16).
/// </summary>
/// <remarks>
/// Không có endpoint xoá: tiêu chí chấp nhận của FR-SCH-08 là <i>"vô hiệu hoá, không xoá"</i> —
/// lịch của một mốc đã đóng vẫn phải đọc được tên phòng.
/// </remarks>
[ApiController]
[Route("api/v1/rooms")]
[Authorize]
public sealed class RoomsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-SCH-08 · Danh mục phòng.</summary>
    /// <remarks>
    /// <para>
    /// <c>400</c> ở đây chỉ đến từ model binding — <c>includeInactive</c> không phải boolean.
    /// </para>
    /// <para>
    /// Không có <c>FORBIDDEN_ROLE</c> và cũng không có <c>FORBIDDEN_ASSIGNMENT</c>: endpoint mở cho
    /// mọi người đã đăng nhập nên lớp 1 không chặn ai, và không có phân công nào để kiểm. Ma trận
    /// allow/deny của NFR-05 cho endpoint này vì vậy chỉ có hai ô, không phải bốn.
    /// Lỗi: VALIDATION_FAILED · ACCOUNT_INACTIVE · PRIVACY_NOTICE_REQUIRED.
    /// </para>
    /// </remarks>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<RoomDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RoomDto>>>> List(
        [FromQuery] ListRoomsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListRoomsQuery(request.IncludeInactive), cancellationToken));

    /// <summary>FR-SCH-08 · Thêm một phòng. Thêm được bất kỳ lúc nào, kể cả sau khi công bố lịch (BR-16).</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · ROOM_CODE_TAKEN · FORBIDDEN_ROLE.</remarks>
    [HttpPost]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<RoomDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RoomDto>>> Create(
        [FromBody] CreateRoomRequest request,
        CancellationToken cancellationToken)
    {
        var room = await sender.Send(
            new CreateRoomCommand(request.Code ?? string.Empty, request.Building), cancellationToken);

        return CreatedPayload($"/api/v1/rooms/{room.Id}", room);
    }

    /// <summary>FR-SCH-08 · Sửa hoặc VÔ HIỆU HOÁ một phòng.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · ROOM_CODE_TAKEN · NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<RoomDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RoomDto>>> Update(
        int id,
        [FromBody] UpdateRoomRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new UpdateRoomCommand(
                id, request.Code, request.Building, request.ClearBuilding, request.IsActive),
            cancellationToken));
}
