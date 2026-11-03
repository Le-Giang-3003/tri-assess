using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.AuditLogs.Queries;
using TriAssess.Application.Common.Models;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// USR · Tra cứu audit log (FR-USR-03) — api doc §4.1.7. CHỈ ĐỌC: không có endpoint ghi, sửa, xoá.
/// </summary>
[ApiController]
[Route("api/v1/audit-logs")]
[Authorize(Roles = RoleNames.Admin)]
[Produces("application/json")]
public sealed class AuditLogsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-USR-03 · Lọc audit log trong một khoảng tối đa 31 ngày, mới nhất trước.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.</remarks>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<AuditLogItemDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AuditLogItemDto>>>> List(
        [FromQuery] ListAuditLogsRequest request,
        CancellationToken cancellationToken)
    {
        var query = new ListAuditLogsQuery(
            request.FromAt?.UtcDateTime,
            request.ToAt?.UtcDateTime,
            request.UserId,
            request.EntityType,
            request.EntityId,
            request.Action,
            request.Page,
            request.PageSize);

        return PagedPayload(await sender.Send(query, cancellationToken));
    }
}
