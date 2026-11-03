using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Common.Models;
using TriAssess.Application.Users.Commands;
using TriAssess.Application.Users.Common;
using TriAssess.Application.Users.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// USR · Quản trị người dùng (FR-USR-01, FR-USR-04 phần gỡ username) — api doc §4.1.2–4.1.6.
/// </summary>
/// <remarks>
/// Chỉ <c>Admin</c>. Không có endpoint tạo, sửa hồ sơ hay xoá: tài khoản và hồ sơ chỉ đến từ import
/// (BR-06, BR-20). Controller không có <c>if</c> nghiệp vụ nào — mọi luật nằm trong handler.
/// </remarks>
[ApiController]
[Route("api/v1/users")]
[Authorize(Roles = RoleNames.Admin)]
[Produces("application/json")]
public sealed class UsersController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-USR-01 · Tra cứu người dùng.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.</remarks>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<UserListItemDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserListItemDto>>>> List(
        [FromQuery] ListUsersRequest request,
        CancellationToken cancellationToken)
    {
        var query = new ListUsersQuery(
            request.Q, request.Role, request.IsActive, request.GitHubUsername,
            request.Page, request.PageSize, request.Sort);

        return PagedPayload(await sender.Send(query, cancellationToken));
    }

    /// <summary>FR-USR-01 · Chi tiết một tài khoản.</summary>
    /// <remarks>Lỗi: FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiResponse<UserDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserDetailDto>>> Get(int id, CancellationToken cancellationToken)
    {
        return Payload(await sender.Send(new GetUserDetailQuery(id), cancellationToken));
    }

    /// <summary>FR-USR-01 · Cấp một role (<c>Admin</c>, <c>ProgramManager</c>). Idempotent.</summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · ROLE_NOT_GRANTABLE · PROGRAM_MANAGER_REQUIRES_LECTURER ·
    /// ADMIN_NOT_ALLOWED_FOR_STUDENT · FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPut("{id:int}/roles/{role}")]
    [ProducesResponseType<ApiResponse<UserRolesResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserRolesResponse>>> GrantRole(int id, string role, CancellationToken cancellationToken)
    {
        return Payload(await sender.Send(new GrantRoleCommand(id, role), cancellationToken));
    }

    /// <summary>FR-USR-01 · Thu hồi một role (<c>Admin</c>, <c>ProgramManager</c>). Idempotent.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · ROLE_NOT_GRANTABLE · LAST_ACTIVE_ADMIN · CONFLICT · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpDelete("{id:int}/roles/{role}")]
    [ProducesResponseType<ApiResponse<UserRolesResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserRolesResponse>>> RevokeRole(int id, string role, CancellationToken cancellationToken)
    {
        return Payload(await sender.Send(new RevokeRoleCommand(id, role), cancellationToken));
    }

    /// <summary>FR-USR-01 · Vô hiệu hoá tài khoản và thu hồi mọi phiên. Idempotent.</summary>
    /// <remarks>Lỗi: LAST_ACTIVE_ADMIN · CONFLICT · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpPost("{id:int}/deactivate")]
    [ProducesResponseType<ApiResponse<UserActivationResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserActivationResponse>>> Deactivate(int id, CancellationToken cancellationToken)
    {
        return Payload(await sender.Send(new SetUserActiveCommand(id, IsActive: false), cancellationToken));
    }

    /// <summary>FR-USR-01 · Kích hoạt lại tài khoản. Idempotent.</summary>
    /// <remarks>Lỗi: FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpPost("{id:int}/activate")]
    [ProducesResponseType<ApiResponse<UserActivationResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserActivationResponse>>> Activate(int id, CancellationToken cancellationToken)
    {
        return Payload(await sender.Send(new SetUserActiveCommand(id, IsActive: true), cancellationToken));
    }

    /// <summary>FR-USR-04 · Gỡ GitHub username bị chiếm, kèm lý do bắt buộc.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · GITHUB_USERNAME_NOT_SET · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpPost("{id:int}/github-username/release")]
    [ProducesResponseType<ApiResponse<GitHubUsernameReleaseResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<GitHubUsernameReleaseResponse>>> ReleaseGitHubUsername(
        int id,
        [FromBody] ReleaseGitHubUsernameRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ReleaseGitHubUsernameCommand(id, request.Reason ?? string.Empty);
        return Payload(await sender.Send(command, cancellationToken));
    }
}
