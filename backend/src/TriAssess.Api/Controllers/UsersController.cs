using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Users.Commands;
using TriAssess.Application.Users.Common;
using TriAssess.Application.Users.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// USR · Quản trị người dùng (FR-USR-01, FR-USR-04 phần gỡ username) — api doc §4.1.2–4.1.6.
/// </summary>
/// <remarks>
/// Chỉ <c>Admin</c>. Không có endpoint xoá; hồ sơ sinh viên và nhóm chỉ do import TẠO (BR-06, BR-20),
/// <c>PUT /users/{id}</c> chỉ sửa hồ sơ đã có. <c>POST /users</c> là ngoại lệ HẸP của BR-06 — chỉ hai role vận hành, để database
/// trống thoát khỏi vòng lặp kỳ ⇄ PM ⇄ hồ sơ giảng viên; lý do đầy đủ ở
/// <c>CreateUserCommandHandler</c>. Controller không có <c>if</c> nghiệp vụ nào — mọi luật nằm trong
/// handler.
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

    /// <summary>FR-USR-01 · Tạo tay một tài khoản vận hành (ngoại lệ hẹp của BR-06).</summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · USER_EMAIL_TAKEN · LECTURER_CODE_TAKEN ·
    /// PROGRAM_MANAGER_REQUIRES_LECTURER · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPost]
    [ProducesResponseType<ApiResponse<UserDetailDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserDetailDto>>> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateUserCommand(
            request.Email,
            request.FullName,
            request.Password,
            request.Role,
            request.LecturerCode,
            request.Department);

        var user = await sender.Send(command, cancellationToken);

        return CreatedPayload($"/api/v1/users/{user.Id}", user);
    }

    /// <summary>FR-USR-01 · Sửa email, họ tên và hồ sơ sinh viên / giảng viên của một tài khoản.</summary>
    /// <remarks>
    /// Thay toàn bộ. Đổi email thì gỡ liên kết Google và đăng xuất người đó.
    /// Lỗi: VALIDATION_FAILED · USER_EMAIL_TAKEN · STUDENT_CODE_TAKEN · LECTURER_CODE_TAKEN ·
    /// GITHUB_USERNAME_TAKEN · CONFLICT · FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPut("{id:int}")]
    [ProducesResponseType<ApiResponse<UserDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserDetailDto>>> Update(
        int id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateUserCommand(
            id,
            request.Email ?? string.Empty,
            request.FullName ?? string.Empty,
            request.StudentCode,
            request.Major,
            request.Cohort,
            request.GitHubUsername,
            request.LecturerCode,
            request.Department);

        return Payload(await sender.Send(command, cancellationToken));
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

    /// <summary>FR-USR-01 · Cấp lại mật khẩu cho người dùng quên mật khẩu; mật khẩu mới chỉ trả một lần.</summary>
    /// <remarks>Lỗi: OWN_PASSWORD_RESET_NOT_ALLOWED · CONFLICT · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpPost("{id:int}/password/reset")]
    [ProducesResponseType<ApiResponse<UserPasswordResetResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserPasswordResetResponse>>> ResetPassword(int id, CancellationToken cancellationToken)
    {
        // Mật khẩu bản rõ nằm trong response: không để trình duyệt hay proxy giữ lại.
        Response.Headers.CacheControl = "no-store";
        return Payload(await sender.Send(new ResetUserPasswordCommand(id), cancellationToken));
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
