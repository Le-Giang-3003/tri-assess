using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Analytics.Commands;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Analytics.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// ANL · Analytics Engine — số đo tất định của trụ Industry (<c>docs/api/anl.md</c>,
/// FR-ANL-01…04).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là controller duy nhất của hệ thống có LỚP THỨ BA của <c>NFR-05</c></b>: ngoài role
/// (lớp 1) và phân công (lớp 2), ba endpoint đọc số liệu còn kiểm <i>đánh giá của lượt nhóm đó đã
/// được khoá chưa</i> (BR-31) và trả mã riêng <c>403 FORBIDDEN_BEFORE_JUDGMENT_LOCK</c>. Phép
/// kiểm đó sống ở <see cref="AnalyticsAccess"/>, không ở controller.
/// </para>
/// <para>
/// <b>GVHD KHÔNG chịu BR-31</b> và đó là có chủ ý, không phải lỗ hổng: FR-ANL-03 nói rõ GVHD xem
/// dashboard suốt kỳ vì đánh giá Internal của họ đã bị đóng tại lúc niêm phong (BR-40), nên việc
/// họ thấy số liệu Industry sau đó không làm hỏng tính độc lập của ba trụ.
/// </para>
/// <para>
/// <c>FR-ANL-01</c> và <c>FR-ANL-02</c> phần tự động <b>không có endpoint</b>: chúng là hai job
/// nền (mỗi 6 giờ và sau khi niêm phong). Ở đây chỉ có đường kích hoạt theo yêu cầu và các đường
/// đọc.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class AnalyticsController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// FR-ANL-03 · Danh mục số đo kèm công thức, đơn vị, hướng tốt và nhận định nó nuôi.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Mở cho mọi người đã đăng nhập: đây là ĐỊNH NGHĨA của số đo, không phải giá trị của một
    /// nhóm, nên BR-31 không áp. Che định nghĩa sẽ làm nhóm không phản biện được con số trước hội
    /// đồng — đúng thứ trụ Industry tồn tại để cho phép.
    /// </para>
    /// <para>
    /// Không có <c>FORBIDDEN_ROLE</c> và cũng không có <c>FORBIDDEN_ASSIGNMENT</c>: endpoint mở cho
    /// mọi người đã đăng nhập nên lớp 1 không chặn ai, và không có phân công nào để kiểm. Ma trận
    /// allow/deny của NFR-05 cho endpoint này vì vậy chỉ có hai ô, không phải bốn.
    /// Lỗi: ACCOUNT_INACTIVE · PRIVACY_NOTICE_REQUIRED.
    /// </para>
    /// </remarks>
    [HttpGet("metric-definitions")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<MetricDefinitionDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MetricDefinitionDto>>>> GetMetricDefinitions(
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListMetricDefinitionsQuery(), cancellationToken));

    /// <summary>
    /// FR-ANL-01 · Đồng bộ ngay commit và pull request của một nhóm.
    /// </summary>
    /// <remarks>
    /// Chỉ <c>ProgramManager</c>, GVHD hoặc leader của nhóm — hẹp hơn đường đọc vì mỗi lần bấm
    /// tiêu hạn mức API của GitHub dùng chung cho cả hệ thống.
    /// Lỗi: REPOSITORY_NOT_REGISTERED · REPOSITORY_SYNC_TOO_SOON ·
    /// ANALYTICS_PROVIDER_UNAVAILABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPost("teams/{teamId:int}/repository/sync")]
    [Authorize(Roles = $"{RoleNames.ProgramManager},{RoleNames.Lecturer},{RoleNames.Student}")]
    [ProducesResponseType<ApiResponse<RepositorySyncResultDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ApiResponse<RepositorySyncResultDto>>> SyncRepository(
        int teamId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new SyncRepositoryCommand(teamId), cancellationToken));

    /// <summary>
    /// FR-ANL-02 · Snapshot số đo của một bộ minh chứng đã niêm phong, kèm phiên bản công cụ.
    /// </summary>
    /// <remarks>
    /// Snapshot <c>Failed</c> VẪN trả về kèm <c>errorMessage</c> — nó nói vì sao nhận định liên
    /// quan hiện "thiếu bằng chứng" (BR-34).
    /// Lỗi: ANALYTICS_SNAPSHOT_NOT_AVAILABLE · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    [HttpGet("submissions/{submissionId:int}/analytics-snapshot")]
    [ProducesResponseType<ApiResponse<AnalyticsSnapshotDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<AnalyticsSnapshotDto>>> GetAnalyticsSnapshot(
        int submissionId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetAnalyticsSnapshotQuery(submissionId), cancellationToken));

    /// <summary>
    /// FR-ANL-03 · Dashboard số liệu repository của một nhóm.
    /// </summary>
    /// <remarks>
    /// <c>roundId</c> là tuỳ chọn và chỉ dùng để đọc bảng đóng góp đã khai (bảng đó khai theo
    /// mốc); không truyền thì cột <c>declaredSharePercent</c> và <c>deltaPercent</c> trống, mọi
    /// số đo từ GitHub vẫn đầy đủ.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    [HttpGet("teams/{teamId:int}/analytics")]
    [ProducesResponseType<ApiResponse<TeamAnalyticsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TeamAnalyticsDto>>> GetTeamAnalytics(
        int teamId,
        [FromQuery] int? roundId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetTeamAnalyticsQuery(teamId, roundId), cancellationToken));

    /// <summary>
    /// FR-ANL-04 · Cảnh báo sớm của một nhóm trước một mốc.
    /// </summary>
    /// <remarks>
    /// Mỗi cảnh báo mang số đo được VÀ ngưỡng đã so, để người nhận kiểm chứng được (BR-08). Quy
    /// tắc nào chưa có ngưỡng trong khung thì không chạy — hệ thống không đoán một con số
    /// (NFR-21).
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    [HttpGet("teams/{teamId:int}/early-warnings")]
    [ProducesResponseType<ApiResponse<EarlyWarningSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EarlyWarningSetDto>>> GetEarlyWarnings(
        int teamId,
        [FromQuery] int roundId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetEarlyWarningsQuery(teamId, roundId), cancellationToken));
}
