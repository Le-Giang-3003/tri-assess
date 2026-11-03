using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.PrivacyNotice.Commands;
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
}
