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
/// SCH · Khuôn giờ của một ngày review — <c>docs/api/sch.md</c> (FR-SCH-01, BR-10).
/// </summary>
/// <remarks>
/// <para>
/// Ghi là của <b>Admin</b>, không phải PM: giờ làm việc của cơ sở là cấu hình VẬN HÀNH KỸ THUẬT,
/// không phải cấu hình nghiệp vụ đánh giá (phiếu v1.1 §3.2c). Đây là một trong rất ít chỗ của hệ
/// thống mà Admin ghi dữ liệu nghiệp vụ.
/// </para>
/// <para>
/// Đọc mở cho mọi người đăng nhập: PM cần biết khuôn nào đang bật để chọn ngày review
/// (FR-SCH-02), và giảng viên thấy giờ của từng slot khi khai lịch rảnh.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/slot-templates")]
[Authorize]
public sealed class SlotTemplatesController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-SCH-01 · Khuôn slot trong ngày, kể cả khuôn đã tắt.</summary>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SlotTemplateDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SlotTemplateDto>>>> List(
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListSlotTemplatesQuery(), cancellationToken));

    /// <summary>
    /// FR-SCH-01 · Thay CẢ khuôn slot. Slot ĐÃ SINH không bị ảnh hưởng.
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · SLOT_TEMPLATE_OVERLAP · FORBIDDEN_ROLE · PRIVACY_NOTICE_REQUIRED.
    /// </remarks>
    [HttpPut]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SlotTemplateDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SlotTemplateDto>>>> Replace(
        [FromBody] ReplaceSlotTemplatesRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceSlotTemplatesCommand(request.Slots.ToInputs()), cancellationToken));
}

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
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<RoomDto>>>(StatusCodes.Status200OK)]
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
