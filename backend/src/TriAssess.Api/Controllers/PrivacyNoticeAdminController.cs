using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.PrivacyNotice.Commands;
using TriAssess.Application.PrivacyNotice.Common;
using TriAssess.Application.PrivacyNotice.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// FR-USR-05 · Phía Admin của thông báo xử lý dữ liệu: đăng, rút, xem phiên bản và ai chưa xác nhận —
/// api doc §4.1.10.
/// </summary>
/// <remarks>
/// Tách khỏi <see cref="PrivacyNoticeController"/> vì controller kia được MIỄN TRỪ màn chặn BR-38 ở
/// mức class; các endpoint ở đây thì KHÔNG — Admin cũng phải xác nhận thông báo hiện hành trước.
/// </remarks>
[ApiController]
[Route("api/v1/privacy-notice")]
[Authorize(Roles = RoleNames.Admin)]
[Produces("application/json")]
public sealed class PrivacyNoticeAdminController(ISender sender) : ControllerBase
{
    /// <summary>FR-USR-05 · Mọi phiên bản, mới nhất trước.</summary>
    /// <remarks>Lỗi: FORBIDDEN_ROLE.</remarks>
    [HttpGet("versions")]
    [ProducesResponseType<IReadOnlyList<PrivacyNoticeVersionSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<PrivacyNoticeVersionSummaryDto>>> ListVersions(
        CancellationToken cancellationToken)
    {
        return Ok(await sender.Send(new ListPrivacyNoticeVersionsQuery(), cancellationToken));
    }

    /// <summary>FR-USR-05 · Một phiên bản kèm năm mục nội dung.</summary>
    /// <remarks>Lỗi: FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpGet("versions/{version:int}")]
    [ProducesResponseType<PrivacyNoticeVersionDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PrivacyNoticeVersionDetailDto>> GetVersion(int version, CancellationToken cancellationToken)
    {
        return Ok(await sender.Send(new GetPrivacyNoticeVersionQuery(version), cancellationToken));
    }

    /// <summary>FR-USR-05 · Đăng phiên bản mới; số phiên bản do server cấp.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · PRIVACY_NOTICE_PENDING_EXISTS · CONFLICT · FORBIDDEN_ROLE.</remarks>
    [HttpPost("versions")]
    [ProducesResponseType<PrivacyNoticeVersionDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PrivacyNoticeVersionDetailDto>> Publish(
        [FromBody] PublishPrivacyNoticeRequest request,
        CancellationToken cancellationToken)
    {
        var command = new PublishPrivacyNoticeVersionCommand(
            request.DataCollected ?? string.Empty,
            request.Purposes ?? string.Empty,
            request.Retention ?? string.Empty,
            request.LlmDisclosure ?? string.Empty,
            request.Contact ?? string.Empty,
            request.EffectiveAt?.UtcDateTime);

        var result = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetVersion), new { version = result.Version }, result);
    }

    /// <summary>FR-USR-05 · Rút phiên bản chờ. Idempotent.</summary>
    /// <remarks>Lỗi: PRIVACY_NOTICE_ALREADY_EFFECTIVE · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpPost("versions/{version:int}/withdraw")]
    [ProducesResponseType<PrivacyNoticeVersionDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PrivacyNoticeVersionDetailDto>> Withdraw(int version, CancellationToken cancellationToken)
    {
        return Ok(await sender.Send(new WithdrawPrivacyNoticeVersionCommand(version), cancellationToken));
    }

    /// <summary>FR-USR-05 · Ai đã / chưa xác nhận một phiên bản (mặc định: hiện hành, chưa xác nhận).</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpGet("acknowledgements")]
    [ProducesResponseType<PrivacyNoticeAcknowledgementListDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PrivacyNoticeAcknowledgementListDto>> ListAcknowledgements(
        [FromQuery] ListPrivacyNoticeAcknowledgementsRequest request,
        CancellationToken cancellationToken)
    {
        var query = new ListPrivacyNoticeAcknowledgementsQuery(
            request.Version, request.Acknowledged, request.Role, request.Q, request.Page, request.PageSize);

        return Ok(await sender.Send(query, cancellationToken));
    }
}
