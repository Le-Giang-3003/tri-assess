using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Academic.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// ACD · Một nhóm — api doc §4.2 (FR-ACD-03, FR-ACD-05).
/// </summary>
/// <remarks>
/// <para>
/// Controller này có HAI mức phân quyền khác nhau, và đó là chỗ LỚP 2 của NFR-05 xuất hiện lần
/// đầu trong hệ thống:
/// </para>
/// <para>
/// • <c>PATCH /teams/{id}</c> là của <c>ProgramManager</c> — lớp 1 (account role) là đủ.
/// </para>
/// <para>
/// • <c>PATCH /teams/{id}/description</c> là của <c>Student</c> <b>và</b> phải là LEADER của chính
/// nhóm đó (BR-05). Role mở cửa, phân công mới quyết định — hai lớp trả hai mã lỗi khác nhau,
/// <c>FORBIDDEN_ROLE</c> và <c>FORBIDDEN_ASSIGNMENT</c>, và NFR-05 yêu cầu test phủ cả hai.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/teams")]
[Authorize]
public sealed class TeamsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-ACD-03 · Chi tiết một nhóm kèm thành viên và GVHD.</summary>
    /// <remarks>
    /// Mở cho mọi người đăng nhập: thành viên nhóm cần xem nhóm mình, hội đồng cần xem nhóm mình
    /// chấm, và danh sách đề tài của một kỳ không phải thông tin bí mật trong trường.
    /// Lỗi: NOT_FOUND.
    /// </remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiResponse<TeamDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TeamDetailDto>>> Get(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetTeamQuery(id), cancellationToken));

    /// <summary>
    /// FR-ACD-03 · Sửa tên, trạng thái và thành phần nhóm. CHỈ trước khi mốc đầu tiên của kỳ mở
    /// đăng ký slot.
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · TEAM_COMPOSITION_LOCKED · TEAM_LEADER_REQUIRED ·
    /// TEAM_TOO_MANY_SUPERVISORS · TEAM_PRIMARY_SUPERVISOR_REQUIRED · STUDENT_ALREADY_IN_TEAM ·
    /// FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<TeamDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<TeamDetailDto>>> Update(
        int id,
        [FromBody] UpdateTeamRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateTeamCommand(
            id,
            request.NameEn,
            request.NameVi,
            request.Status,
            request.Members?.ToInputs(),
            request.Supervisors?.ToInputs());

        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>
    /// FR-ACD-05 · Leader sửa mô tả đề tài của nhóm mình. Độ ưu tiên <c>Could</c>.
    /// </summary>
    /// <remarks>
    /// Endpoint ĐẦU TIÊN của hệ thống dùng assignment guard: role <c>Student</c> là lớp 1, "phải
    /// là leader của chính nhóm này" là lớp 2 (BR-05).
    /// Lỗi: FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </remarks>
    [HttpPatch("{id:int}/description")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<TeamDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TeamDetailDto>>> UpdateDescription(
        int id,
        [FromBody] UpdateTeamDescriptionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateTeamDescriptionCommand(id, request.Description);

        return Payload(await sender.Send(command, cancellationToken));
    }
}

/// <summary>
/// ACD · Tra cứu trạng thái một lần import — api doc §4.2 (FR-ACD-02, FR-ACD-06).
/// </summary>
/// <remarks>
/// Tách khỏi <see cref="TermsController"/> vì api doc đặt nó ở <c>/import-batches/{id}</c>: một
/// lần import danh sách giảng viên không thuộc kỳ nào, nên route theo kỳ sẽ sai với FR-ACD-06.
/// </remarks>
[ApiController]
[Route("api/v1/import-batches")]
[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.ProgramManager}")]
public sealed class ImportBatchesController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// FR-ACD-02, 06 · Trạng thái một lần import kèm LỖI THEO DÒNG. Đây là endpoint client poll
    /// sau khi nhận <c>202</c>.
    /// </summary>
    /// <remarks>
    /// <c>status = Completed</c> KHÔNG có nghĩa là mọi dòng đều vào được: xem
    /// <c>succeededRows</c>, <c>failedRows</c> và <c>errors</c>.
    /// Lỗi: FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiResponse<ImportBatchDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ImportBatchDto>>> Get(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetImportBatchQuery(id), cancellationToken));
}
