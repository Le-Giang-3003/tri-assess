using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Registration.Commands;
using TriAssess.Application.Registration.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>REG · Một use case — api doc §4.3 (FR-REG-06).</summary>
[ApiController]
[Route("api/v1/use-cases")]
[Authorize]
public sealed class UseCasesController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-REG-06 · Leader sửa một use case.</summary>
    /// <remarks>
    /// <c>code</c> KHÔNG sửa được: nó là khoá nghiệp vụ và đã in trong Report 3 mà hội đồng đọc.
    /// <c>demoResult</c> và <c>aiCodeEvidence</c> cũng không: chúng là trụ External và Industry,
    /// do hội đồng và công cụ AI ghi (FR-OBS-05, FR-AI-02).
    /// <para>Đổi <c>teamStatus</c> thì xác nhận của GVHD bị XOÁ (FR-REG-07).</para>
    /// <para>
    /// Lỗi: VALIDATION_FAILED · USE_CASE_FEATURE_NOT_IN_BASELINE · USE_CASE_CHANGE_NOTE_REQUIRED ·
    /// USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </para>
    /// </remarks>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<UseCaseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<UseCaseDto>>> Update(
        int id,
        [FromBody] UpdateUseCaseRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateUseCaseCommand(
            id,
            request.Name,
            request.FeatureId,
            request.ClearFeature,
            request.RegisteredInReport3,
            request.TransactionCount,
            request.TeamStatus,
            request.ChangeNote);

        return Payload(await sender.Send(command, cancellationToken));
    }
}
