using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Application.Scheduling.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// SCH · Khuôn giờ của một ngày review — <c>docs/api/sch.md</c> (FR-SCH-01, BR-10).
/// </summary>
/// <remarks>
/// <para>
/// Ghi là của <b>Admin</b>, không phải PM: giờ làm việc của cơ sở là cấu hình VẬN HÀNH KỸ THUẬT,
/// không phải cấu hình nghiệp vụ đánh giá (phiếu v1.1 §3.2c). Đây là một trong rất ít chỗ của hệ
/// thống mà Admin ghi dữ liệu nghiệp vụ.
/// </para>
/// <para>
/// Đọc mở cho mọi người đăng nhập: PM cần biết khuôn nào đang bật để chọn ngày review
/// (FR-SCH-02), và giảng viên thấy giờ của từng slot khi khai lịch rảnh.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/slot-templates")]
[Authorize]
public sealed class SlotTemplatesController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-SCH-01 · Khuôn slot trong ngày, kể cả khuôn đã tắt.</summary>
    /// <remarks>
    /// <para>
    /// Không nhận tham số nào nên không có <c>400</c>.
    /// </para>
    /// <para>
    /// Không có <c>FORBIDDEN_ROLE</c> và cũng không có <c>FORBIDDEN_ASSIGNMENT</c>: endpoint mở cho
    /// mọi người đã đăng nhập nên lớp 1 không chặn ai, và không có phân công nào để kiểm. Ma trận
    /// allow/deny của NFR-05 cho endpoint này vì vậy chỉ có hai ô, không phải bốn.
    /// Lỗi: ACCOUNT_INACTIVE · PRIVACY_NOTICE_REQUIRED.
    /// </para>
    /// </remarks>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SlotTemplateDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SlotTemplateDto>>>> List(
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListSlotTemplatesQuery(), cancellationToken));

    /// <summary>
    /// FR-SCH-01 · Thay CẢ khuôn slot. Slot ĐÃ SINH không bị ảnh hưởng.
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · SLOT_TEMPLATE_OVERLAP · FORBIDDEN_ROLE · PRIVACY_NOTICE_REQUIRED.
    /// </remarks>
    [HttpPut]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SlotTemplateDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SlotTemplateDto>>>> Replace(
        [FromBody] ReplaceSlotTemplatesRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceSlotTemplatesCommand(request.Slots.ToInputs()), cancellationToken));
}
