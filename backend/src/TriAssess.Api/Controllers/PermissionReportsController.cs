using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.PermissionReports.Commands;
using TriAssess.Application.PermissionReports.Common;
using TriAssess.Application.PermissionReports.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// USR · Báo cáo phân quyền (FR-USR-06) — <c>docs/api/usr.md</c>.
/// </summary>
/// <remarks>
/// Chỉ <c>Admin</c> xuất file; mục xung đột thì <c>Admin</c> và <c>ProgramManager</c> cùng xem
/// (PM là người sửa lỗi xếp lịch mà báo cáo phát hiện). Không có lớp 2 của NFR-05 — xem handler.
/// Role khai ở TỪNG action, không ở class: hai <c>[Authorize(Roles)]</c> chồng nhau là phép AND, nên
/// <c>Admin</c> ở class sẽ chặn PM khỏi endpoint xung đột.
/// </remarks>
[ApiController]
[Route("api/v1/reports/permission")]
[Authorize]
[Produces("application/json")]
public sealed class PermissionReportsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-USR-06 · Yêu cầu xuất báo cáo phân quyền (Excel hoặc CSV). Trả 202, client poll.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType<ApiResponse<GeneratedReportDto>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<GeneratedReportDto>>> Start(
        StartPermissionReportRequest request,
        CancellationToken cancellationToken) =>
        AcceptedPayload(await sender.Send(
            new StartPermissionReportExportCommand(
                request.TermId, request.RoundId, request.TeamId, request.Role, request.Format ?? string.Empty),
            cancellationToken));

    /// <summary>FR-USR-06 · Các lần xuất đã yêu cầu, mới nhất trước.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.</remarks>
    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<GeneratedReportDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<GeneratedReportDto>>>> List(
        [FromQuery] ListPermissionReportsRequest request,
        CancellationToken cancellationToken) =>
        PagedPayload(await sender.Send(
            new ListPermissionReportExportsQuery(request.Page, request.PageSize), cancellationToken));

    /// <summary>FR-USR-06 · Mục kiểm tra xung đột trong phạm vi kỳ / mốc / nhóm, không xuất file.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpGet("conflicts")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.ProgramManager}")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PermissionConflictDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PermissionConflictDto>>>> Conflicts(
        [FromQuery] PermissionConflictsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new GetPermissionConflictsQuery(request.TermId, request.RoundId, request.TeamId), cancellationToken));

    /// <summary>FR-USR-06 · Trạng thái một lần xuất.</summary>
    /// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpGet("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType<ApiResponse<GeneratedReportDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<GeneratedReportDto>>> Get(int id, CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetPermissionReportExportQuery(id), cancellationToken));

    /// <summary>FR-USR-06 · Tải file của lần xuất đã xong. Mỗi lần tải ghi <c>AuditLogs</c> (<c>Export</c>).</summary>
    /// <remarks>Lỗi: REPORT_NOT_READY · REPORT_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpGet("{id:int}/file")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Download(int id, CancellationToken cancellationToken)
    {
        var file = await sender.Send(new DownloadPermissionReportCommand(id), cancellationToken);

        // KHÔNG dùng envelope: đây là một file, không phải một DTO (CLAUDE.md §2.6).
        return File(file.Content, file.ContentType, file.FileName);
    }
}
