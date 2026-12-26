using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Registration.Commands;
using TriAssess.Application.Registration.Common;
using TriAssess.Application.Registration.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// REG · Một phiên bản phiếu đăng ký — api doc §4.3 (FR-REG-02…05).
/// </summary>
/// <remarks>
/// Tách khỏi <see cref="TeamRegistrationController"/> vì api doc đặt bốn endpoint này ở
/// <c>/registration-versions/{id}</c>: chúng tác động lên MỘT phiên bản, và nhóm của phiên bản
/// được suy ra từ chính nó. Phân quyền vẫn áp theo NHÓM — id phiên bản là số tuần tự đoán được
/// (api doc §1.7).
/// </remarks>
[ApiController]
[Route("api/v1/registration-versions")]
[Authorize]
public sealed class RegistrationVersionsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-REG-01…05 · Một phiên bản kèm tính năng và Record of Changes.</summary>
    /// <remarks>Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.</remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiResponse<RegistrationVersionDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<RegistrationVersionDetailDto>>> Get(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetRegistrationVersionQuery(id), cancellationToken));

    /// <summary>
    /// FR-REG-04 · Tải file phiếu của một phiên bản, để GVHD đọc trước khi duyệt hoặc trả lại.
    /// </summary>
    /// <remarks>
    /// Ai xem được phiên bản thì tải được file của nó. Trả CHÍNH file, không có envelope; tên file
    /// là tên gốc lúc gửi, và SHA-256 được kiểm lại trước khi phục vụ (NFR-12).
    /// Lỗi: REGISTRATION_VERSION_HAS_NO_FILE · REGISTRATION_FILE_CHECKSUM_MISMATCH ·
    /// FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </remarks>
    [HttpGet("{id:int}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DownloadFile(int id, CancellationToken cancellationToken)
    {
        var download = await sender.Send(new DownloadRegistrationFormQuery(id), cancellationToken);

        return File(download.Content, download.ContentType, download.FileName);
    }

    /// <summary>FR-REG-02 · Leader sửa tính năng và Record of Changes của một bản <c>Draft</c>.</summary>
    /// <remarks>
    /// Mỗi dòng Record of Changes phải gắn với một action item của Review 1
    /// (<c>reasonActionItemId</c>) hoặc ghi một căn cứ khác (<c>reference</c>) — FR-REG-02.
    /// <para>
    /// Hai mã lỗi khác nhau cho hai lý do không sửa được:
    /// <c>REGISTRATION_INITIAL_VERSION_IMMUTABLE</c> (<c>423</c>, bản v1.0 — thử lại vô ích) và
    /// <c>REGISTRATION_VERSION_NOT_DRAFT</c> (<c>409</c>, bản đã gửi — GVHD trả lại là sửa được
    /// tiếp).
    /// </para>
    /// <para>
    /// Lỗi: VALIDATION_FAILED · REGISTRATION_CHANGE_REASON_REQUIRED ·
    /// REGISTRATION_INITIAL_VERSION_IMMUTABLE · REGISTRATION_VERSION_NOT_DRAFT · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </para>
    /// </remarks>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<RegistrationVersionDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<RegistrationVersionDetailDto>>> Update(
        int id,
        [FromBody] UpdateRegistrationVersionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateRegistrationVersionCommand(
            id,
            request.Features?.ToInputs(),
            request.Changes?.ToInputs());

        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>FR-REG-03 · Leader gửi phiên bản cho GVHD. <c>multipart/form-data</c>.</summary>
    /// <remarks>
    /// Bắt buộc có file; server lưu SHA-256 của nó (NFR-12) để về sau trả lời được câu "bản GVHD
    /// duyệt có đúng là bản nhóm gửi không".
    /// <para>
    /// Lỗi: VALIDATION_FAILED · REGISTRATION_FILE_REQUIRED · PAYLOAD_TOO_LARGE ·
    /// UNSUPPORTED_MEDIA_TYPE · REGISTRATION_INITIAL_VERSION_IMMUTABLE ·
    /// REGISTRATION_VERSION_NOT_DRAFT · REGISTRATION_FEATURES_REQUIRED · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </para>
    /// </remarks>
    [HttpPost("{id:int}/submit")]
    [RequestSizeLimit(UploadLimits.MaxRequestBytes)]
    [Authorize(Roles = RoleNames.Student)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<ApiResponse<RegistrationVersionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<RegistrationVersionDto>>> Submit(
        int id,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw Application.Common.Errors.RegistrationErrors.FileRequired();
        }

        await using var content = file.OpenReadStream();

        var command = new SubmitRegistrationVersionCommand(id, file.FileName, content);

        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>FR-REG-04 · GVHD duyệt một phiên bản đã gửi.</summary>
    /// <remarks>
    /// Lỗi: REGISTRATION_VERSION_NOT_SUBMITTED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </remarks>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<RegistrationVersionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RegistrationVersionDto>>> Approve(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ApproveRegistrationVersionCommand(id), cancellationToken));

    /// <summary>FR-REG-04 · GVHD trả lại một phiên bản đã gửi. BẮT BUỘC kèm nhận xét.</summary>
    /// <remarks>
    /// Nhận xét có mã lỗi riêng <c>REGISTRATION_RETURN_COMMENT_REQUIRED</c>, không gộp vào
    /// <c>VALIDATION_FAILED</c>: nó là một quy tắc nghiệp vụ của FR-REG-04, không phải một lỗi
    /// hình dạng đầu vào (CLAUDE.md §3.2).
    /// <para>
    /// Lỗi: VALIDATION_FAILED · REGISTRATION_RETURN_COMMENT_REQUIRED ·
    /// REGISTRATION_VERSION_NOT_SUBMITTED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </para>
    /// </remarks>
    [HttpPost("{id:int}/return")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<RegistrationVersionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RegistrationVersionDto>>> Return(
        int id,
        [FromBody] ReturnRegistrationVersionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ReturnRegistrationVersionCommand(id, request.Comment);

        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>FR-REG-05 · GVHD chốt một phiên bản đã duyệt làm baseline.</summary>
    /// <remarks>
    /// Chỉ TRƯỚC <c>Terms.BaselineDeadline</c>, và mỗi nhóm đúng một baseline (BR-25). Kỳ chưa
    /// đặt hạn thì bị từ chối bằng mã riêng <c>BASELINE_DEADLINE_NOT_SET</c> — coi "không có hạn"
    /// là "lúc nào cũng được" sẽ bỏ hẳn một nửa của BR-25.
    /// <para>Sau khi chốt, nhóm được thông báo và KHÔNG tạo được phiên bản phiếu nào nữa.</para>
    /// <para>
    /// Lỗi: REGISTRATION_VERSION_NOT_APPROVED · REGISTRATION_FEATURES_REQUIRED · BASELINE_DEADLINE_NOT_SET ·
    /// BASELINE_DEADLINE_PASSED · REGISTRATION_BASELINE_EXISTS · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.
    /// </para>
    /// </remarks>
    [HttpPost("{id:int}/baseline")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<RegistrationVersionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RegistrationVersionDto>>> SetBaseline(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new SetRegistrationBaselineCommand(id), cancellationToken));
}
