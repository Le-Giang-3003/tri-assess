using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Frameworks.Commands;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// FWK · Một nhận định đã tồn tại: sửa định nghĩa, sửa nguồn bằng chứng, neo vào tiêu chuẩn, xoá
/// — <c>docs/api/fwk.md</c> (FR-FWK-01, 02, 03).
/// </summary>
/// <remarks>
/// <para>
/// Tách khỏi <see cref="FrameworksController"/> vì tài nguyên ở đây là NHẬN ĐỊNH, không phải
/// khung: frontend giữ <c>claimId</c> trong tay sau khi tạo và không phải mang theo cả
/// <c>frameworkId</c> cho mỗi lần sửa. Khung của nhận định được tra từ chính nhận định, và lần
/// kiểm BR-21 chạy trên khung đó.
/// </para>
/// <para>
/// Mọi endpoint là <c>ProgramManager</c>: đây đều là thao tác GHI cấu hình nghiệp vụ (SRS 1.1).
/// ĐỌC một nhận định thì qua <c>GET /frameworks/{id}/claims</c>, nơi <c>Lecturer</c> cũng xem được.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/claims")]
[Authorize(Roles = RoleNames.ProgramManager)]
public sealed class ClaimsController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// FR-FWK-01 · Thay CẢ định nghĩa của một nhận định. Khung phải còn <c>Draft</c> (BR-21).
    /// </summary>
    /// <remarks>
    /// <c>PUT</c> chứ không <c>PATCH</c>: nhận định có 15 cột và 8 trong số đó nhận <c>null</c> như
    /// một giá trị có nghĩa, nên <c>PATCH</c> sẽ cần tám cờ <c>clear*</c>. Gửi cả nhận định.
    /// <c>sources</c> trong body bị BỎ QUA ở đây — sửa nguồn qua <c>PUT .../sources</c>.
    /// Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_CODE_TAKEN ·
    /// CLAIM_CEILING_NOT_ALLOWED · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL · FORBIDDEN_ROLE ·
    /// NOT_FOUND.
    /// </remarks>
    [HttpPut("{claimId:int}")]
    [ProducesResponseType<ApiResponse<ClaimDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<ClaimDto>>> Update(
        int claimId,
        [FromBody] ClaimRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new UpdateClaimCommand(claimId, request.ToInput()), cancellationToken));

    /// <summary>FR-FWK-01 · Xoá một nhận định. Nguồn và neo tiêu chuẩn của nó đi theo.</summary>
    /// <remarks>Lỗi: FRAMEWORK_NOT_EDITABLE · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpDelete("{claimId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> Delete(int claimId, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteClaimCommand(claimId), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// FR-FWK-02 · Thay CẢ tập nguồn bằng chứng của nhận định: trụ nào xác minh nó, ghi tay hay
    /// dẫn xuất, và trụ dẫn xuất đo bằng <c>checkKey</c> nào.
    /// </summary>
    /// <remarks>
    /// Nhận định <c>Individual</c> KHÔNG được có nguồn Industry AI (BR-22) — metric của Analytics
    /// thì được. <c>checkKey</c> phải tồn tại trong danh mục quy tắc, metric hoặc kiểm tra AI;
    /// mã lỗi <c>CLAIM_SOURCE_CHECK_KEY_UNKNOWN</c> kèm <c>knownCheckKeys</c> để frontend hiện
    /// danh sách chọn ⚠ hai key của C1a và C3 còn là đề xuất (SRS §5.4 #4).
    /// Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_SOURCE_CHECK_KEY_REQUIRED ·
    /// CLAIM_SOURCE_CHECK_KEY_UNKNOWN · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL ·
    /// FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPut("{claimId:int}/sources")]
    [ProducesResponseType<ApiResponse<ClaimDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<ClaimDto>>> ReplaceSources(
        int claimId,
        [FromBody] ReplaceClaimSourcesRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceClaimSourcesCommand(claimId, request.Sources.ToInputs()), cancellationToken));

    /// <summary>
    /// FR-FWK-03 · Thay CẢ tập neo tiêu chuẩn của nhận định — nền của trụ "industry standard".
    /// </summary>
    /// <remarks>
    /// Tập dòng này trên toàn hệ thống CHÍNH LÀ <i>standards reference register</i> mà phiếu v1.1
    /// §3.2f bàn giao ⚠ SRS v1.0 §5.3 #25 (Report 3 bỏ) ghi nhận FR-FWK-03 chỉ là <c>Should</c> trong khi register là
    /// cam kết. Nội dung hiện trên màn hình ghi nhận.
    /// Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPut("{claimId:int}/standard-refs")]
    [ProducesResponseType<ApiResponse<ClaimDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<ClaimDto>>> ReplaceStandardRefs(
        int claimId,
        [FromBody] ReplaceClaimStandardRefsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceClaimStandardRefsCommand(claimId, request.StandardRefs.ToInputs()),
            cancellationToken));
}
