using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Triangulation.Commands;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.Triangulation.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// TRI · Mục cần xử lý sau quyết định (<c>docs/api/tri.md</c>, FR-TRI-07, FR-TRI-11, FR-TRI-12).
/// </summary>
/// <remarks>
/// <para>
/// <b>Ba vai, ba việc khác nhau</b>: hội đồng TẠO và SỬA mục khi quyết định còn nháp (FR-TRI-07),
/// leader của nhóm TRẢ LỜI sau khi công bố (FR-TRI-11, BR-05), người chấm XÁC MINH hoặc TỪ CHỐI
/// (FR-TRI-12).
/// </para>
/// <para>
/// <b>Mục <c>Mandatory</c> là thứ quyết định kết quả theo dõi hạn sửa</b> (BR-30): tới
/// <c>revisionDueAt</c>, nếu còn mục bắt buộc chưa <c>Verified</c> thì kết luận hiệu lực của nhóm
/// và của mọi sinh viên thành <c>Redo</c> — job FR-TRI-10 làm việc đó, không có ai bấm nút nào.
/// </para>
/// <para>
/// ⚠ SRS §5.4 #10 còn mở: <i>ai xác nhận khi phản biện không còn</i>. Hiện thực theo FR-TRI-12
/// nguyên văn — ở mốc ràng buộc chỉ hội đồng của lượt, ở Review 1 và Review 2 thì GVHD của nhóm
/// cũng được.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/action-items")]
[Authorize]
public sealed class ActionItemsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-TRI-07 · Sửa một mục cần xử lý.</summary>
    /// <remarks>
    /// Chỉ khi quyết định còn <c>Draft</c>. Mã của mục KHÔNG đổi: nó đã xuất hiện trong biên bản
    /// và trong thư gửi nhóm.
    /// Lỗi: DECISION_NOT_EDITABLE · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Mục cần sửa.</param>
    /// <param name="request">Nội dung mới.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<ActionItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ActionItemDto>>> Update(
        int id,
        [FromBody] CreateActionItemRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new UpdateActionItemCommand(
                id,
                request.Priority,
                request.Title,
                request.Description,
                request.ClaimDefinitionId,
                request.DueAt),
            cancellationToken));

    /// <summary>FR-TRI-07 · Xoá một mục cần xử lý khỏi nháp.</summary>
    /// <remarks>
    /// Xoá CỨNG, khác với dòng biên bản (xoá mềm): một mục chưa bao giờ ra khỏi nháp thì chưa có ai
    /// dựa vào nó. Nháp đã gửi duyệt thì không xoá được nữa.
    /// Lỗi: DECISION_NOT_EDITABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Mục cần xoá.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteActionItemCommand(id), cancellationToken);

        return NoContent();
    }

    /// <summary>FR-TRI-11 · Leader của nhóm trả lời một mục cần xử lý.</summary>
    /// <remarks>
    /// Chỉ leader (BR-05): một trả lời là lời của cả nhóm, nên nó phải có một người chịu trách
    /// nhiệm. Trước HẠN của mục — hạn riêng nếu có, nếu không thì hạn sửa của quyết định. Một mục
    /// bị từ chối nhận trả lời LẠI được nếu còn hạn.
    /// Lỗi: ACTION_ITEM_NOT_OPEN_FOR_RESPONSE · ACTION_ITEM_PAST_DUE · DECISION_STATUS_INVALID ·
    /// VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Mục cần trả lời.</param>
    /// <param name="request">Nội dung trả lời và tài liệu minh chứng.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("{id:int}/responses")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<ActionItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ActionItemDto>>> Respond(
        int id,
        [FromBody] RespondToActionItemRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new RespondToActionItemCommand(id, request.Response, request.ResponseArtifactId),
            cancellationToken));

    /// <summary>FR-TRI-11, FR-TRI-12 · Tải minh chứng mà nhóm đính kèm khi trả lời.</summary>
    /// <remarks>
    /// Hội đồng của lượt, GVHD và thành viên nhóm; PM không phụ trách nhóm bị chặn (SCR-53). Quyền đi theo quyết định chứ không
    /// theo bộ minh chứng chứa tài liệu, vì nhóm thường đính tài liệu của mốc sau. Trả TỆP nên không
    /// có envelope.
    /// Lỗi: ARTIFACT_HAS_NO_FILE · ARTIFACT_CHECKSUM_MISMATCH · NOT_FOUND · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Mục đã có trả lời kèm tài liệu.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("{id:int}/response-artifact/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DownloadResponseArtifact(int id, CancellationToken cancellationToken)
    {
        var download = await sender.Send(new DownloadResponseArtifactQuery(id), cancellationToken);

        return File(download.Content, download.ContentType, download.FileName);
    }

    /// <summary>FR-TRI-12 · Xác minh một trả lời.</summary>
    /// <remarks>
    /// Một mục <c>Verified</c> không còn chặn kết quả theo dõi hạn sửa (BR-30).
    /// Lỗi: ACTION_ITEM_NOT_SUBMITTED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Mục đang ở <c>Submitted</c>.</param>
    /// <param name="request">Ghi chú tuỳ chọn.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("{id:int}/verify")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<ActionItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ActionItemDto>>> Verify(
        int id,
        [FromBody] VerifyActionItemRequest? request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new VerifyActionItemCommand(id, Verify: true, request?.Note), cancellationToken));

    /// <summary>FR-TRI-12 · Từ chối một trả lời kèm ghi chú.</summary>
    /// <remarks>
    /// Ghi chú là BẮT BUỘC ⚠ SRS §5.4 #10: nhóm gửi lại được nếu còn hạn, nên ghi chú là thứ duy
    /// nhất nói cho họ biết còn thiếu gì.
    /// Lỗi: ACTION_ITEM_NOT_SUBMITTED · VERIFICATION_NOTE_REQUIRED · VALIDATION_FAILED ·
    /// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Mục đang ở <c>Submitted</c>.</param>
    /// <param name="request">Ghi chú.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<ActionItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ActionItemDto>>> RejectResponse(
        int id,
        [FromBody] VerifyActionItemRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new VerifyActionItemCommand(id, Verify: false, request.Note), cancellationToken));
}

/// <summary>Body của <c>POST /action-items/{id}/responses</c>.</summary>
/// <param name="Response">Nhóm đã làm gì.</param>
/// <param name="ResponseArtifactId">Tài liệu minh chứng; bỏ trống khi không có.</param>
public sealed record RespondToActionItemRequest(string Response, int? ResponseArtifactId);

/// <summary>Body của <c>POST /action-items/{id}/verify</c> và <c>/reject</c>.</summary>
/// <param name="Note">Ghi chú; BẮT BUỘC khi từ chối (FR-TRI-12).</param>
public sealed record VerifyActionItemRequest(string? Note);
