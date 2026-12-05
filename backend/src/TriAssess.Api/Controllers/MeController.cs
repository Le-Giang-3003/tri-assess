using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.PrivacyNotice.Commands;
using TriAssess.Application.Reporting.Commands;
using TriAssess.Application.Reporting.Common;
using TriAssess.Application.Reporting.Queries;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Application.Scheduling.Queries;
using TriAssess.Application.Users.Commands;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// USR · Các thao tác của người dùng lên CHÍNH MÌNH (<c>Auth: any +self</c>, API doc §4.1).
/// </summary>
/// <remarks>
/// KHÔNG miễn trừ khỏi màn chặn BR-38: mọi thao tác ở đây đòi người dùng đã xác nhận thông báo
/// hiện hành. Không có role nào được yêu cầu — người gọi chỉ tác động lên tài khoản của mình,
/// nên lớp phân công của NFR-05 chính là <c>+self</c> lấy từ access token.
/// </remarks>
[ApiController]
[Route("api/v1/me")]
[Authorize]
[Produces("application/json")]
public sealed class MeController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// FR-USR-05 [v1.1] · Đồng ý hoặc rút lại việc cho dữ liệu của mình dùng trong nghiên cứu.
    /// </summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · UNAUTHENTICATED · PRIVACY_NOTICE_REQUIRED.</remarks>
    [HttpPut("research-consent")]
    [ProducesResponseType<ApiResponse<ResearchConsentResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<ResearchConsentResponse>>> SetResearchConsent(
        [FromBody] SetResearchConsentRequest request,
        CancellationToken cancellationToken)
    {
        return Payload(await sender.Send(new SetResearchConsentCommand(request.ResearchConsent), cancellationToken));
    }

    /// <summary>
    /// FR-USR-04 · Sinh viên khai hoặc đổi GitHub username của mình. Server lưu chữ thường.
    /// </summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · GITHUB_USERNAME_TAKEN · FORBIDDEN_ROLE · PRIVACY_NOTICE_REQUIRED.</remarks>
    [HttpPut("github-username")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<MyGitHubUsernameResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<MyGitHubUsernameResponse>>> SetGitHubUsername(
        [FromBody] SetGitHubUsernameRequest request,
        CancellationToken cancellationToken)
    {
        var command = new SetMyGitHubUsernameCommand(request.GitHubUsername ?? string.Empty);
        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>
    /// FR-SCH-11 · Lịch review của CHÍNH người gọi, kèm vai, giờ, phòng và hội đồng.
    /// </summary>
    /// <remarks>
    /// MỘT endpoint cho cả giảng viên và sinh viên — <c>role</c> nói người gọi có mặt với vai gì
    /// (<c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c> · <c>TeamLeader</c> · <c>TeamMember</c>).
    /// Không có tham số nào chỉ sang người khác, nên endpoint này không rò lịch của ai (NFR-05).
    /// <para>Lỗi: UNAUTHENTICATED · PRIVACY_NOTICE_REQUIRED.</para>
    /// </remarks>
    [HttpGet("schedule")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<MyScheduleItemDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MyScheduleItemDto>>>> GetSchedule(
        [FromQuery] MyScheduleRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new GetMyScheduleQuery(request.RoundId, request.IncludeCancelled), cancellationToken));

    /// <summary>
    /// FR-RPT-03 · Kết quả ĐÃ CÔNG BỐ của chính mình: kết luận nhóm, kết luận của mình, nhận định,
    /// mục cần xử lý và điểm thành phần của mình.
    /// </summary>
    /// <remarks>
    /// <c>BR-23</c> · Không thấy gì trước khi quyết định được công bố — quyết định còn
    /// <c>Draft</c>/<c>PendingApproval</c>/<c>Approved</c> thì KHÔNG có trong kết quả, và endpoint trả
    /// mảng rỗng chứ không 404: "chưa có kết quả" là một câu trả lời hợp lệ, không phải một lỗi.
    /// Lỗi: FORBIDDEN_ROLE.
    /// </remarks>
    [HttpGet("results")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<MyResultDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MyResultDto>>>> GetResults(
        [FromQuery] MyResultsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetMyResultsQuery(request.RoundId), cancellationToken));

    /// <summary>FR-RPT-04 · Thông báo trong ứng dụng của chính mình, mới nhất trước.</summary>
    /// <remarks>
    /// Mọi role đọc được: 11 sự kiện của FR-RPT-04 đi tới cả sinh viên, GVHD, hội đồng và PM.
    /// Lỗi: VALIDATION_FAILED.
    /// </remarks>
    [HttpGet("notifications")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<NotificationDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<NotificationDto>>>> GetNotifications(
        [FromQuery] ListMyNotificationsRequest request,
        CancellationToken cancellationToken) =>
        PagedPayload(await sender.Send(
            new ListMyNotificationsQuery(request.UnreadOnly, request.Page, request.PageSize),
            cancellationToken));

    /// <summary>FR-RPT-04 · Số thông báo chưa đọc — cho chỉ số trên chuông ở mọi màn hình.</summary>
    /// <remarks>
    /// Đếm thông báo của CHÍNH người gọi, nên không có <c>NOT_FOUND</c>: chưa có thông báo nào thì
    /// <c>unreadCount</c> là <c>0</c>, không phải <c>404</c>. Lỗi: ACCOUNT_INACTIVE ·
    /// PRIVACY_NOTICE_REQUIRED.
    /// </remarks>
    [HttpGet("notifications/unread-count")]
    [ProducesResponseType<ApiResponse<UnreadNotificationCountDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<UnreadNotificationCountDto>>> GetUnreadCount(
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetMyUnreadNotificationCountQuery(), cancellationToken));

    /// <summary>FR-RPT-04 · Đánh dấu một thông báo của chính mình là đã đọc. Idempotent.</summary>
    /// <remarks>
    /// Trả 404 khi thông báo thuộc người khác, KHÔNG 403: id là số tuần tự nên một 403 sẽ cho người
    /// gọi biết thông báo đó tồn tại (CLAUDE.md §3.5). Lỗi: NOT_FOUND.
    /// </remarks>
    [HttpPost("notifications/{id:int}/read")]
    [ProducesResponseType<ApiResponse<NotificationDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<NotificationDto>>> MarkNotificationRead(
        int id, CancellationToken cancellationToken) =>
        Payload(await sender.Send(new MarkNotificationReadCommand(id), cancellationToken));

    /// <summary>FR-RPT-04 · Đánh dấu TẤT CẢ thông báo chưa đọc của chính mình là đã đọc.</summary>
    /// <remarks>
    /// Chỉ chạm thông báo của CHÍNH người gọi, và là idempotent: gọi lần thứ hai trả
    /// <c>markedCount = 0</c> chứ không lỗi, nên không có <c>NOT_FOUND</c>. Lỗi: ACCOUNT_INACTIVE ·
    /// PRIVACY_NOTICE_REQUIRED.
    /// </remarks>
    [HttpPost("notifications/read-all")]
    [ProducesResponseType<ApiResponse<MarkAllNotificationsReadResult>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<MarkAllNotificationsReadResult>>> MarkAllNotificationsRead(
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new MarkAllNotificationsReadCommand(), cancellationToken));
}
