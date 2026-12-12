using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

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
    /// Điều kiện <i>"không huỷ khi quyết định của mốc đã Approved/Published"</i> được ép ở
    /// <c>CancelReviewSessionCommandHandler</c>, tra <c>MilestoneDecisions</c> theo khoá nghiệp vụ
    /// <c>(TeamId, RoundId)</c> chứ không theo lượt: một mốc có nhiều lượt nhưng một quyết định.
    /// Lỗi: VALIDATION_FAILED · SESSION_ALREADY_COMPLETED · SESSION_ALREADY_CANCELLED ·
    /// SESSION_DECISION_ALREADY_APPROVED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.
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
