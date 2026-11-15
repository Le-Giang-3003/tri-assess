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
/// SCH · Một lần chạy xếp lịch — <c>docs/api/sch.md</c> (FR-SCH-05, FR-SCH-06).
/// </summary>
[ApiController]
[Route("api/v1/schedule-runs")]
[Authorize(Roles = RoleNames.ProgramManager)]
public sealed class ScheduleRunsController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// FR-SCH-05 · Chi tiết một lần chạy. Client POLL endpoint này tới khi <c>status</c> khác
    /// <c>Running</c>.
    /// </summary>
    /// <remarks>
    /// <c>log</c> được hiện NGUYÊN VĂN cho PM khi <c>status = Infeasible</c>: FR-SCH-05 đòi
    /// <i>"giải thích được khi vô nghiệm"</i>.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiResponse<ScheduleRunDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ScheduleRunDto>>> Get(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetScheduleRunQuery(id), cancellationToken));

    /// <summary>
    /// FR-SCH-06 · Áp dụng MỘT lần chạy: biến phương án thành lịch thật và tính <c>LockAt</c>
    /// (BR-18).
    /// </summary>
    /// <remarks>
    /// Áp dụng KHÔNG chuyển trạng thái mốc — việc đó thuộc <c>POST /rounds/{id}/schedule/publish</c>
    /// (FR-SCH-10 [v1.1]).
    /// Lỗi: SCHEDULE_RUN_NOT_SUCCEEDED · SCHEDULE_RUN_ALREADY_APPLIED ·
    /// SCHEDULE_PHASE_ALREADY_APPLIED · SCHEDULE_CONSTRAINT_VIOLATED · NOT_FOUND ·
    /// FORBIDDEN_ROLE · CONFLICT.
    /// </remarks>
    [HttpPost("{id:int}/apply")]
    [ProducesResponseType<ApiResponse<ScheduleRunDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ScheduleRunDto>>> Apply(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ApplyScheduleRunCommand(id), cancellationToken));
}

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

/// <summary>
/// SCH · Một lượt review — <c>docs/api/sch.md</c> (FR-SCH-07, FR-SCH-12).
/// </summary>
/// <remarks>
/// Các thao tác MỞ, KHOÁ và ĐÓNG một lượt thuộc FR-OBS-10 (module OBS), không ở đây: chúng do
/// thành viên hội đồng thực hiện, còn mọi thứ ở controller này là của PM.
/// </remarks>
[ApiController]
[Route("api/v1/review-sessions")]
[Authorize(Roles = RoleNames.ProgramManager)]
public sealed class ReviewSessionsController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// FR-SCH-07, FR-SCH-12 · Chuyển một lượt sang council slot khác và TÍNH LẠI <c>LockAt</c>.
    /// </summary>
    /// <remarks>
    /// Response bật <c>submissionKeptSealed</c> khi bộ minh chứng đã niêm phong nên <c>LockAt</c>
    /// giữ nguyên (BR-19) — frontend phải cảnh báo PM rằng nhóm vẫn được chấm trên bản đã niêm phong.
    /// Lỗi: VALIDATION_FAILED · SESSION_ALREADY_COMPLETED · SESSION_ALREADY_CANCELLED ·
    /// SCHEDULE_CONSTRAINT_VIOLATED · TIME_SLOT_NOT_IN_ROUND · ROUND_CLOSED · NOT_FOUND ·
    /// FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPut("{id:int}/slot")]
    [ProducesResponseType<ApiResponse<ReviewSessionChangeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<ReviewSessionChangeDto>>> MoveToSlot(
        int id,
        [FromBody] MoveReviewSessionRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new MoveReviewSessionCommand(id, request.CouncilId, request.TimeSlotId),
            cancellationToken));

    /// <summary>FR-SCH-12 · Huỷ một lượt review, BẮT BUỘC kèm lý do.</summary>
    /// <remarks>
    /// ⚠ Điều kiện <i>"không huỷ khi quyết định của mốc đã Approved/Published"</i> chưa áp được —
    /// bảng <c>MilestoneDecisions</c> thuộc module TRI, chưa hiện thực.
    /// Lỗi: VALIDATION_FAILED · SESSION_ALREADY_COMPLETED · SESSION_ALREADY_CANCELLED ·
    /// ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType<ApiResponse<ReviewSessionChangeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<ReviewSessionChangeDto>>> Cancel(
        int id,
        [FromBody] CancelReviewSessionRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new CancelReviewSessionCommand(id, request.Reason ?? string.Empty), cancellationToken));
}
