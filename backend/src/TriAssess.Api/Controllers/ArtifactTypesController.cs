using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Evidence.Commands;
using TriAssess.Application.Evidence.Common;
using TriAssess.Application.Evidence.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// EVD · Danh mục tag tài liệu — <c>docs/api/evd.md</c> (FR-EVD-06, BR-17).
/// </summary>
/// <remarks>
/// <para>
/// Ghi là của <b>Admin</b>: danh mục tag là cấu hình vận hành dùng chung cho mọi kỳ. Việc *mốc nào
/// BẮT BUỘC tag nào* là cấu hình nghiệp vụ và thuộc Program Manager
/// (<c>PUT /rounds/{id}/required-artifact-types</c>, FR-ACD-04) — đừng lẫn hai thứ.
/// </para>
/// <para>
/// Đọc mở cho mọi người đăng nhập: nhóm cần danh mục để chọn tag khi tải lên, hội đồng cần tên tag
/// để đọc hồ sơ minh chứng.
/// </para>
/// <para>
/// <b>Không có <c>DELETE</c></b> — FR-EVD-06 là *"chỉ vô hiệu hoá"*.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/artifact-types")]
[Authorize]
public sealed class ArtifactTypesController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-EVD-06 · Danh mục tag tài liệu.</summary>
    /// <remarks>
    /// <para>
    /// <c>400</c> ở đây chỉ đến từ model binding — <c>includeInactive</c> không phải boolean. Không
    /// có validator nào khác, vì endpoint không nhận gì ngoài một cờ.
    /// </para>
    /// <para>
    /// Không có <c>FORBIDDEN_ROLE</c> và cũng không có <c>FORBIDDEN_ASSIGNMENT</c>: endpoint mở cho
    /// mọi người đã đăng nhập nên lớp 1 không chặn ai, và không có phân công nào để kiểm. Ma trận
    /// allow/deny của NFR-05 cho endpoint này vì vậy chỉ có hai ô, không phải bốn.
    /// Lỗi: VALIDATION_FAILED · ACCOUNT_INACTIVE · PRIVACY_NOTICE_REQUIRED.
    /// </para>
    /// </remarks>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ArtifactTypeDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ArtifactTypeDto>>>> List(
        [FromQuery] ListArtifactTypesRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ListArtifactTypesQuery(request.IncludeInactive), cancellationToken));

    /// <summary>FR-EVD-06 · Thêm một tag tài liệu.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · ARTIFACT_TYPE_CODE_TAKEN · FORBIDDEN_ROLE.</remarks>
    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType<ApiResponse<ArtifactTypeDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ArtifactTypeDto>>> Create(
        [FromBody] CreateArtifactTypeRequest request,
        CancellationToken cancellationToken)
    {
        var artifactType = await sender.Send(
            new CreateArtifactTypeCommand(
                request.Code ?? string.Empty, request.Name ?? string.Empty, request.SortOrder),
            cancellationToken);

        return CreatedPayload($"/api/v1/artifact-types/{artifactType.Code}", artifactType);
    }

    /// <summary>FR-EVD-06 · Sửa hoặc VÔ HIỆU HOÁ một tag.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    [HttpPatch("{code}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType<ApiResponse<ArtifactTypeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ArtifactTypeDto>>> Update(
        string code,
        [FromBody] UpdateArtifactTypeRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new UpdateArtifactTypeCommand(code, request.Name, request.SortOrder, request.IsActive),
            cancellationToken));
}
