using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Users.Commands;
using TriAssess.Application.Users.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// USR · Cấu hình hệ thống (<c>docs/api/usr.md</c>, FR-USR-02).
/// </summary>
/// <remarks>
/// <para>
/// <b>Danh mục khoá là ĐÓNG</b> (<c>SystemSettingCatalog</c>): không có endpoint tạo hay xoá khoá,
/// chỉ sửa giá trị của khoá đã khai trong code. Một endpoint nhận khoá bất kỳ nghĩa là người vận
/// hành gõ sai một chữ và tạo ra một khoá chết mà không code nào đọc.
/// </para>
/// <para>
/// <b>Không khoá nào ở đây là secret</b> (NFR-08): khoá API, connection string và signing key sống
/// ở <c>appsettings.Development.json</c> hoặc kho bí mật của môi trường. Vì vậy cả ba endpoint trả
/// giá trị ra ngoài mà không che gì.
/// </para>
/// <para>
/// Chỉ <c>Admin</c>: FR-USR-02 cột Actor ghi <c>ADM</c>. Công tắc AI THẬT là của từng kỳ
/// (<c>PUT /terms/{id}/ai-settings</c>, FR-AI-05) — khoá <c>ai.enabled</c> ở đây chỉ là giá trị
/// mặc định cho kỳ mới tạo.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/settings")]
[Authorize(Roles = RoleNames.Admin)]
public sealed class SystemSettingsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-USR-02 · Mọi khoá cấu hình của hệ thống.</summary>
    /// <remarks>
    /// Trả theo DANH MỤC, không theo nội dung bảng: một khoá chưa ai sửa vẫn hiện ra với giá trị
    /// mặc định (<c>isStored = false</c>), còn một dòng còn sót của phiên bản cũ thì không.
    /// Lỗi: FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SystemSettingDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SystemSettingDto>>>> List(
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListSystemSettingsQuery(), cancellationToken));

    /// <summary>FR-USR-02 · Một khoá cấu hình theo tên.</summary>
    /// <remarks>Lỗi: SETTING_NOT_FOUND · FORBIDDEN_ROLE.</remarks>
    /// <param name="key">Tên khoá, ví dụ <c>ai.enabled</c>.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("{key}")]
    [ProducesResponseType<ApiResponse<SystemSettingDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SystemSettingDto>>> Get(
        string key,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetSystemSettingQuery(key), cancellationToken));

    /// <summary>FR-USR-02 · Sửa giá trị của một khoá cấu hình.</summary>
    /// <remarks>
    /// Giá trị được KIỂM và CHUẨN HOÁ theo dạng của khoá trước khi lưu: <c>True</c>, <c>true</c> và
    /// <c>TRUE</c> đều hợp lệ nhưng chỉ một dạng được lưu, nên code đọc khoá không phải so chuỗi
    /// theo nhiều cách.
    /// Lỗi: SETTING_NOT_FOUND · SETTING_VALUE_INVALID · VALIDATION_FAILED · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="key">Tên khoá.</param>
    /// <param name="request">Giá trị mới.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPut("{key}")]
    [ProducesResponseType<ApiResponse<SystemSettingDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SystemSettingDto>>> Update(
        string key,
        [FromBody] UpdateSystemSettingRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new UpdateSystemSettingCommand(key, request.Value), cancellationToken));
}

/// <summary>Body của <c>PUT /settings/{key}</c>.</summary>
/// <param name="Value">Giá trị mới, dạng chuỗi — server chuẩn hoá theo dạng của khoá.</param>
public sealed record UpdateSystemSettingRequest(string? Value);
