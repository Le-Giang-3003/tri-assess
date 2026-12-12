using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Evidence.Commands;
using TriAssess.Application.Evidence.Common;
using TriAssess.Application.Evidence.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// EVD · Repository mã nguồn của một nhóm — <c>docs/api/evd.md</c> (FR-EVD-07).
/// </summary>
[ApiController]
[Route("api/v1/teams/{teamId:int}/repository")]
[Authorize]
public sealed class TeamRepositoryController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-EVD-07 · Repository đang hoạt động của nhóm.</summary>
    /// <remarks>
    /// Trả <c>data: null</c> khi nhóm chưa khai — **không** phải <c>404</c>: "chưa khai" là trạng
    /// thái bình thường mà frontend phải vẽ được.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpGet]
    [ProducesResponseType<ApiResponse<TeamRepositoryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TeamRepositoryDto?>>> Get(
        int teamId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetTeamRepositoryQuery(teamId), cancellationToken));

    /// <summary>
    /// FR-EVD-07 · Leader đăng ký repository GitHub của nhóm. Hệ thống kiểm quyền truy cập trước
    /// khi lưu.
    /// </summary>
    /// <remarks>
    /// Mỗi nhóm MỘT repository đang hoạt động; đăng ký lần nữa thì bản cũ bị vô hiệu hoá, không bị
    /// xoá.
    /// Lỗi: VALIDATION_FAILED · REPOSITORY_URL_INVALID · REPOSITORY_NOT_ACCESSIBLE ·
    /// REPOSITORY_TAKEN_BY_ANOTHER_TEAM · DEPENDENCY_UNAVAILABLE · NOT_FOUND ·
    /// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPost]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<TeamRepositoryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ApiResponse<TeamRepositoryDto>>> Register(
        int teamId,
        [FromBody] RegisterTeamRepositoryRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new RegisterTeamRepositoryCommand(
                teamId, request.Repository ?? string.Empty, request.DefaultBranch),
            cancellationToken));
}
