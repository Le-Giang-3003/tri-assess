using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Reporting.Commands;
using TriAssess.Application.Reporting.Common;
using TriAssess.Application.Reporting.Queries;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Api.Controllers;

/// <summary>
/// RPT · Xuất bản tổng hợp mốc (FR-RPT-02) — <c>docs/api/rpt.md</c>.
/// </summary>
/// <remarks>
/// Chỉ <c>ProgramManager</c>. Không có lớp 2 của <c>NFR-05</c>: bản tổng hợp là cái nhìn toàn mốc,
/// PM không được phân công theo nhóm hay hội đồng — xem ghi chú của handler.
/// </remarks>
[ApiController]
[Route("api/v1/reports/round-summary")]
[Authorize(Roles = RoleNames.ProgramManager)]
[Produces("application/json")]
public sealed class RoundSummaryReportsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-RPT-02 · Yêu cầu xuất bản tổng hợp mốc. Trả 202, client poll trạng thái.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpPost]
    [ProducesResponseType<ApiResponse<ReportJobDto>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ReportJobDto>>> Start(
        StartRoundSummaryRequest request,
        CancellationToken cancellationToken) =>
        AcceptedPayload(await sender.Send(
            new StartRoundSummaryExportCommand(
                request.RoundId, ReportRequestDefaults.FormatOrDefault(request.Format)),
            cancellationToken));

    /// <summary>FR-RPT-02 · Các lần xuất đã yêu cầu, mới nhất trước.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.</remarks>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ReportJobDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ReportJobDto>>>> List(
        [FromQuery] ListReportExportsRequest request,
        CancellationToken cancellationToken) =>
        PagedPayload(await sender.Send(
            new ListReportExportsQuery(
                GeneratedReportTypes.RoundSummary, request.Page, request.PageSize),
            cancellationToken));

    /// <summary>FR-RPT-02 · Trạng thái một lần xuất.</summary>
    /// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiResponse<ReportJobDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ReportJobDto>>> Get(
        int id, CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new GetReportExportQuery(id, GeneratedReportTypes.RoundSummary), cancellationToken));

    /// <summary>FR-RPT-02 · Tải file đã xong. Mỗi lần tải ghi <c>AuditLogs</c> (<c>Export</c>).</summary>
    /// <remarks>Lỗi: REPORT_NOT_READY · REPORT_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpGet("{id:int}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Download(int id, CancellationToken cancellationToken)
    {
        var file = await sender.Send(
            new DownloadReportCommand(id, GeneratedReportTypes.RoundSummary), cancellationToken);

        // KHÔNG dùng envelope: đây là một file, không phải một DTO (CLAUDE.md §2.6).
        return File(file.Content, file.ContentType, file.FileName);
    }
}
