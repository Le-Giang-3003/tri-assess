using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Academic.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// ACD · Tra cứu trạng thái một lần import — api doc §4.2 (FR-ACD-02, FR-ACD-06).
/// </summary>
/// <remarks>
/// Tách khỏi <see cref="TermsController"/> vì api doc đặt nó ở <c>/import-batches/{id}</c>: một
/// lần import danh sách giảng viên không thuộc kỳ nào, nên route theo kỳ sẽ sai với FR-ACD-06.
/// </remarks>
[ApiController]
[Route("api/v1/import-batches")]
[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.ProgramManager}")]
public sealed class ImportBatchesController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// FR-ACD-02, 06 · Trạng thái một lần import kèm LỖI THEO DÒNG. Đây là endpoint client poll
    /// sau khi nhận <c>202</c>.
    /// </summary>
    /// <remarks>
    /// <c>status = Completed</c> KHÔNG có nghĩa là mọi dòng đều vào được: xem
    /// <c>succeededRows</c>, <c>failedRows</c> và <c>errors</c>.
    /// Lỗi: FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiResponse<ImportBatchDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ImportBatchDto>>> Get(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetImportBatchQuery(id), cancellationToken));
}
