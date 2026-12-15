using TriAssess.Application.Common.Options;
using Microsoft.Extensions.Options;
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
/// SCH · Mọi thứ của việc xếp lịch mà gắn với MỘT MỐC — <c>docs/api/sch.md</c>
/// (FR-SCH-02…07, 09, 10).
/// </summary>
/// <remarks>
/// <para>
/// Tách khỏi <see cref="RoundsController"/> (cấu hình và vòng đời mốc, FR-ACD-04 và FR-ACD-08) dù
/// cùng tiền tố <c>/rounds</c>: hai nhóm endpoint này thuộc hai module, hai chủ sở hữu tài liệu và
/// hai tập quy tắc. Routing của ASP.NET theo TEMPLATE nên hai controller chia một tiền tố là bình
/// thường.
/// </para>
/// <para>
/// <b>Phân quyền hai lớp</b> (NFR-05): lớp 1 là <c>[Authorize(Roles = …)]</c> ở từng action, lớp 2
/// là assignment guard trong handler — <c>+leader(team)</c> cho lịch rảnh của nhóm, và
/// <c>+member/+supervisor</c> cho đường đọc.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/rounds")]
[Authorize]
public sealed class RoundSchedulingController(ISender sender, IOptions<SchedulingOptions> weights) : ApiControllerBase
{
    /// <summary>FR-SCH-02 · Slot của một mốc. Mọi người đăng nhập đọc được.</summary>
    /// <remarks>Lỗi: NOT_FOUND.</remarks>
    [HttpGet("{id:int}/time-slots")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TimeSlotDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TimeSlotDto>>>> ListTimeSlots(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListTimeSlotsQuery(id), cancellationToken));

    /// <summary>
    /// FR-SCH-02 · Sinh slot cho các ngày review được chọn — 5 slot mỗi ngày (BR-10).
    /// </summary>
    /// <remarks>
    /// Idempotent: gọi lại với một ngày đã có slot thì ngày đó được bỏ qua, không sinh trùng.
    /// Lỗi: VALIDATION_FAILED · NO_ACTIVE_SLOT_TEMPLATE · TIME_SLOTS_LOCKED · NOT_FOUND ·
    /// FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPost("{id:int}/time-slots")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TimeSlotDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TimeSlotDto>>>> GenerateTimeSlots(
        int id,
        [FromBody] GenerateTimeSlotsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new GenerateTimeSlotsCommand(id, request.ReviewDates ?? []), cancellationToken));

    /// <summary>FR-SCH-03 · Lịch rảnh của CHÍNH người gọi ở một mốc.</summary>
    /// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpGet("{id:int}/my-availability")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<LecturerAvailabilityDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<LecturerAvailabilityDto>>> GetMyAvailability(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetMyAvailabilityQuery(id), cancellationToken));

    /// <summary>
    /// FR-SCH-03 · Khai CẢ tập slot rảnh của mình. KHÔNG giới hạn số slot (BR-03).
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · SLOT_REGISTRATION_CLOSED · SLOT_REGISTRATION_DEADLINE_PASSED ·
    /// TIME_SLOT_NOT_IN_ROUND · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPut("{id:int}/my-availability")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<LecturerAvailabilityDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<LecturerAvailabilityDto>>> ReplaceMyAvailability(
        int id,
        [FromBody] ReplaceAvailabilityRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceMyAvailabilityCommand(id, request.TimeSlotIds ?? []), cancellationToken));

    /// <summary>FR-SCH-04 · Lịch rảnh của một nhóm. Thành viên nhóm, GVHD và PM đọc được.</summary>
    /// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpGet("{id:int}/teams/{teamId:int}/availability")]
    [ProducesResponseType<ApiResponse<TeamAvailabilityDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TeamAvailabilityDto>>> GetTeamAvailability(
        int id,
        int teamId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetTeamAvailabilityQuery(id, teamId), cancellationToken));

    /// <summary>
    /// FR-SCH-04 · Leader khai lịch rảnh của nhóm: ĐÚNG <c>requiredSlotCount</c> slot, một
    /// transaction (BR-04).
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · TEAM_SLOT_COUNT_INVALID · SLOT_REGISTRATION_CLOSED ·
    /// SLOT_REGISTRATION_DEADLINE_PASSED · TIME_SLOT_NOT_IN_ROUND · NOT_FOUND ·
    /// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPut("{id:int}/teams/{teamId:int}/availability")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<TeamAvailabilityDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<TeamAvailabilityDto>>> ReplaceTeamAvailability(
        int id,
        int teamId,
        [FromBody] ReplaceAvailabilityRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceTeamAvailabilityCommand(id, teamId, request.TimeSlotIds ?? []),
            cancellationToken));

    /// <summary>FR-SCH-06 · Các lần chạy xếp lịch của một mốc — màn hình SO SÁNH phương án.</summary>
    /// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpGet("{id:int}/schedule-runs")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ScheduleRunDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ScheduleRunDto>>>> ListScheduleRuns(
        int id,
        [FromQuery] ListScheduleRunsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListScheduleRunsQuery(id, request.RunType), cancellationToken));

    /// <summary>
    /// FR-SCH-05 · Chạy xếp lịch pha 1. BẤT ĐỒNG BỘ: trả <c>202</c>, client poll
    /// <c>GET /schedule-runs/{id}</c>.
    /// </summary>
    /// <remarks>
    /// Chạy bao nhiêu lần cũng được — mỗi lần là một PHƯƠNG ÁN. Chỉ việc áp dụng mới bị giới hạn
    /// một lần mỗi pha (FR-SCH-06).
    /// Lỗi: VALIDATION_FAILED · ROUND_NOT_SCHEDULING · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPost("{id:int}/schedule-runs")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<ScheduleRunDto>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ScheduleRunDto>>> StartScheduleRun(
        int id,
        [FromBody] StartScheduleRunRequest? request,
        CancellationToken cancellationToken) =>
        AcceptedPayload(await sender.Send(
            new StartScheduleRunCommand(id, request.ToParameters(weights.Value)), cancellationToken));

    /// <summary>
    /// FR-SCH-09 · Chạy gán phòng pha 2. BẤT ĐỒNG BỘ như pha 1.
    /// </summary>
    /// <remarks>
    /// Chạy được cả sau khi lịch đã công bố — phòng thêm được sau (BR-16).
    /// Lỗi: SCHEDULE_PHASE1_NOT_APPLIED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPost("{id:int}/room-assignment-runs")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<ScheduleRunDto>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<ScheduleRunDto>>> StartRoomAssignmentRun(
        int id,
        [FromBody] StartScheduleRunRequest? request,
        CancellationToken cancellationToken) =>
        AcceptedPayload(await sender.Send(
            new StartRoomAssignmentRunCommand(id, request.ToParameters(weights.Value)), cancellationToken));

    /// <summary>FR-SCH-05, FR-SCH-07 · Hội đồng của một mốc kèm thành viên, slot, phòng và lượt.</summary>
    /// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpGet("{id:int}/councils")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CouncilDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CouncilDto>>>> ListCouncils(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListCouncilsQuery(id), cancellationToken));

    /// <summary>
    /// FR-SCH-07 · Lập một hội đồng và xếp nhóm THỦ CÔNG, qua cùng bộ kiểm tra với FR-SCH-05.
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · COUNCIL_CODE_TAKEN · SCHEDULE_CONSTRAINT_VIOLATED ·
    /// TIME_SLOT_NOT_IN_ROUND · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPost("{id:int}/councils")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<CouncilDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<CouncilDto>>> CreateCouncil(
        int id,
        [FromBody] CreateCouncilRequest request,
        CancellationToken cancellationToken)
    {
        var council = await sender.Send(
            new CreateCouncilCommand(
                id, request.Code, request.Members.ToInputs(), request.Assignments.ToInputs()),
            cancellationToken);

        return CreatedPayload($"/api/v1/councils/{council.Id}", council);
    }

    /// <summary>
    /// FR-SCH-10 · Công bố lịch: thông báo cho MỌI người liên quan và chuyển mốc
    /// <c>Scheduling → Submission</c> (mở cửa sổ nộp).
    /// </summary>
    /// <remarks>
    /// Gán phòng KHÔNG phải điều kiện (BR-16) — response trả <c>councilSlotsWithoutRoom</c> để
    /// frontend nhắc, không để chặn.
    /// Lỗi: ROUND_NOT_SCHEDULING · SCHEDULE_NOT_READY_TO_PUBLISH · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPost("{id:int}/schedule/publish")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<SchedulePublishResultDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<SchedulePublishResultDto>>> PublishSchedule(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new PublishScheduleCommand(id), cancellationToken));
}
