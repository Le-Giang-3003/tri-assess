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
