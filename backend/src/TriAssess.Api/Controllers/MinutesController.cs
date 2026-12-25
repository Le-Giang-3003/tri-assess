using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using TriAssess.Api.Contracts;
using TriAssess.Application.Observations.Commands;
using TriAssess.Application.Observations.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// OBS · Sửa và xoá MỘT dòng biên bản (<c>docs/api/obs.md</c>, FR-OBS-11).
/// </summary>
/// <remarks>
/// <para>
/// Tách khỏi <see cref="CouncilSessionController"/> vì tài nguyên ở đây là <b>dòng</b>, không phải
/// lượt: id của dòng đã xác định lượt, nên bắt client gửi lại <c>reviewSessionId</c> trong đường
/// dẫn chỉ tạo ra một cách để hai giá trị mâu thuẫn nhau.
/// </para>
/// <para>
/// <b><c>If-Match</c> là BẮT BUỘC ở cả hai thao tác.</b> Nhiều thành viên hội đồng ghi cùng lúc,
/// nên không có nó thì không phân biệt được "sửa trên bản mới nhất" với "ghi đè bản của người
/// khác" — thiếu header thì <c>428</c>, lệch phiên bản thì <c>409</c> kèm nội dung hiện hành.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/minutes")]
[Authorize(Roles = RoleNames.Lecturer)]
public sealed class MinutesController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-OBS-11 · Sửa nội dung một dòng biên bản.</summary>
    /// <remarks>
    /// Tác giả sửa dòng của mình; Chủ tịch và Thư ký sửa được mọi dòng, và mỗi lần như vậy được
    /// ghi lại ở <c>lastEditedByUserId</c> — quyền đó không được là quyền vô hình.
    /// Lỗi: VALIDATION_FAILED · PRECONDITION_REQUIRED · MINUTE_ENTRY_CONFLICT · MINUTES_READ_ONLY ·
    /// MINUTES_LOCKED_BY_DECISION · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPatch("{entryId:int}")]
    [ProducesResponseType<ApiResponse<MinuteEntryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<ActionResult<ApiResponse<MinuteEntryDto>>> UpdateMinuteEntry(
        int entryId,
        [FromBody] MinuteEntryRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new UpdateMinuteEntryCommand(entryId, request.Content ?? string.Empty, ReadIfMatch()),
            cancellationToken));

    /// <summary>FR-OBS-11 · Xoá MỀM một dòng biên bản.</summary>
    /// <remarks>
    /// Xoá mềm vì một dòng đã bị người khác đọc trong buổi không được biến mất khỏi dấu vết
    /// (Report 4 §2, NFR-13).
    /// Lỗi: PRECONDITION_REQUIRED · MINUTE_ENTRY_CONFLICT · MINUTES_READ_ONLY ·
    /// MINUTES_LOCKED_BY_DECISION · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpDelete("{entryId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> DeleteMinuteEntry(
        int entryId,
        CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteMinuteEntryCommand(entryId, ReadIfMatch()), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Đọc <c>rowVersion</c> từ header <c>If-Match</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Đây là xử lý HÌNH DẠNG HTTP, không phải quyết định nghiệp vụ (CLAUDE.md §2.4): handler nhận
    /// một <c>int?</c> và không biết gì về header. Thiếu hoặc sai dạng đều trả <c>null</c>, và
    /// handler biến nó thành <c>428 PRECONDITION_REQUIRED</c> — một header sai dạng cũng là
    /// "không có điều kiện hợp lệ".
    /// </para>
    /// <para>
    /// Chấp nhận cả dạng có nháy kép (<c>"3"</c>) lẫn không, vì RFC 7232 định nghĩa ETag có nháy
    /// còn nhiều client HTTP gửi giá trị trần.
    /// </para>
    /// </remarks>
    private int? ReadIfMatch()
    {
        var raw = Request.Headers[HeaderNames.IfMatch].ToString();

        if (string.IsNullOrWhiteSpace(raw)) return null;

        return int.TryParse(raw.Trim().Trim('"', 'W', '/'), out var rowVersion) ? rowVersion : null;
    }
}
