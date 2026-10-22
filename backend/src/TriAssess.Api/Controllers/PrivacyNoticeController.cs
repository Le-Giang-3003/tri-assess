using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Authorization;
using TriAssess.Api.Contracts;
using TriAssess.Application.PrivacyNotice.Commands;
using TriAssess.Application.PrivacyNotice.Queries;

namespace TriAssess.Api.Controllers;

/// <summary>
/// FR-USR-05 · Thông báo xử lý dữ liệu. Hai endpoint này thuộc module USR nhưng được làm cùng
/// AUTH, vì BR-38 biến chúng thành MÀN CHẶN của luồng đăng nhập.
/// </summary>
/// <remarks>
/// Cả controller được miễn trừ khỏi màn chặn — nếu chặn thì người dùng không bao giờ đọc được
/// thứ mà họ phải xác nhận, và không bao giờ xác nhận được.
/// </remarks>
[ApiController]
[Route("api/v1/privacy-notice")]
[SkipPrivacyNoticeGate]
[Authorize]
[Produces("application/json")]
public sealed class PrivacyNoticeController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// FR-USR-05 · Thông báo đang hiệu lực, kèm trạng thái xác nhận của người gọi.
    /// </summary>
    /// <remarks>Lỗi: UNAUTHENTICATED · PRIVACY_NOTICE_NOT_CONFIGURED.</remarks>
    [HttpGet("current")]
    [ProducesResponseType<ApiResponse<CurrentPrivacyNoticeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<CurrentPrivacyNoticeDto>>> GetCurrent(
        CancellationToken cancellationToken)
    {
        return Payload(await sender.Send(new GetCurrentPrivacyNoticeQuery(), cancellationToken));
    }

    /// <summary>
    /// FR-USR-05 · Xác nhận đã đọc thông báo. Đây là thứ MỞ màn chặn của BR-38.
    /// </summary>
    /// <remarks>
    /// IDEMPOTENT — xác nhận lại phiên bản đã xác nhận trả về bản ghi cũ, không báo lỗi.
    /// <c>researchConsent</c> là tuỳ chọn và không ảnh hưởng việc mở chặn (FR-USR-05 [v1.1]).
    /// Lỗi: VALIDATION_FAILED · UNAUTHENTICATED · NOTICE_VERSION_MISMATCH.
    /// </remarks>
    [HttpPost("acknowledge")]
    [ProducesResponseType<ApiResponse<AcknowledgePrivacyNoticeResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<AcknowledgePrivacyNoticeResponse>>> Acknowledge(
        [FromBody] AcknowledgePrivacyNoticeRequest request,
        CancellationToken cancellationToken)
    {
        var command = new AcknowledgePrivacyNoticeCommand(request.Version, request.ResearchConsent ?? false);
        var result = await sender.Send(command, cancellationToken);

        return CreatedPayload(result);
    }
}
