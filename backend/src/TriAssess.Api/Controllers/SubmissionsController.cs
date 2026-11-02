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
/// EVD · Bộ minh chứng của một nhóm ở một mốc — <c>docs/api/evd.md</c>
/// (FR-EVD-01…04, FR-EVD-08).
/// </summary>
/// <remarks>
/// <para>
/// <b>Phân quyền hai lớp</b> (NFR-05): mọi đường GHI là <c>Student</c> ở lớp 1 và
/// <c>+leader(team)</c> ở lớp 2 (BR-05). Đường ĐỌC mở hơn — thành viên nhóm, GVHD, thành viên hội
/// đồng và PM — nhưng thành viên hội đồng **chỉ thấy bộ đã niêm phong** (BR-24), và đó là một mã
/// lỗi riêng chứ không phải <c>404</c>.
/// </para>
/// <para>
/// <c>FR-EVD-05</c> (niêm phong) **không có endpoint nào ở đây**: nó là job nền chạy mỗi 5 phút.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class SubmissionsController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// FR-EVD-02 · Bộ minh chứng của một nhóm ở một mốc, kèm mọi phiên bản tài liệu.
    /// </summary>
    /// <remarks>
    /// Trả kèm <c>missingRequiredTags</c> và, khi đã niêm phong, <c>isIncomplete</c>.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpGet("rounds/{roundId:int}/teams/{teamId:int}/submission")]
    [ProducesResponseType<ApiResponse<SubmissionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SubmissionDto>>> GetSubmission(
        int roundId,
        int teamId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetSubmissionQuery(roundId, teamId), cancellationToken));

    /// <summary>
    /// FR-EVD-01 · Leader tải một tài liệu lên với MỘT tag. <c>multipart/form-data</c>.
    /// </summary>
    /// <remarks>
    /// Hệ thống tự gán số phiên bản (BR-17). Gửi <c>file</c>, hoặc <c>externalUrl</c> cho tài liệu
    /// là liên kết (ví dụ video demo).
    /// Lỗi: VALIDATION_FAILED · ARTIFACT_CONTENT_REQUIRED · ARTIFACT_TYPE_INACTIVE_FOR_UPLOAD ·
    /// ARTIFACT_SIGNATURE_MISMATCH · UNSUPPORTED_MEDIA_TYPE · PAYLOAD_TOO_LARGE ·
    /// SUBMISSION_NOT_DRAFT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED ·
    /// SUBMISSION_WINDOW_NOT_OPEN · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPost("rounds/{roundId:int}/teams/{teamId:int}/submission/artifacts")]
    [Authorize(Roles = RoleNames.Student)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<ApiResponse<SubmissionArtifactDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<SubmissionArtifactDto>>> UploadArtifact(
        int roundId,
        int teamId,
        [FromForm] string? artifactTypeCode,
        [FromForm] string? externalUrl,
        [FromForm] string? changeNote,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        // Mở stream ở đây là xử lý HÌNH DẠNG HTTP của multipart, không phải quyết định nghiệp vụ:
        // handler nhận một Stream và không biết gì về IFormFile (CLAUDE.md §2.3).
        await using var content = file is { Length: > 0 } ? file.OpenReadStream() : null;

        var command = new UploadArtifactCommand(
            roundId,
            teamId,
            artifactTypeCode ?? string.Empty,
            file?.FileName,
            content,
            externalUrl,
            changeNote);

        var artifact = await sender.Send(command, cancellationToken);

        return CreatedPayload($"/api/v1/artifacts/{artifact.Id}", artifact);
    }

    /// <summary>FR-EVD-02 · Các phiên bản tài liệu của một bộ, lọc được theo tag.</summary>
    /// <remarks>
    /// Thứ tự ĐỔI theo <c>artifactTypeCode</c>: bỏ trống thì mới nhất trước, có tag thì phiên bản
    /// cao nhất trước.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpGet("submissions/{id:int}/artifacts")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SubmissionArtifactDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SubmissionArtifactDto>>>> ListArtifacts(
        int id,
        [FromQuery] ListSubmissionArtifactsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ListSubmissionArtifactsQuery(id, request.ArtifactTypeCode), cancellationToken));

    /// <summary>
    /// FR-EVD-03 · Tải một file minh chứng, với tên do hệ thống sinh và SHA-256 đã KIỂM LẠI.
    /// </summary>
    /// <remarks>
    /// Tên file là <c>{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}</c>. File **không** được phục vụ
    /// từ web root (NFR-07); nó đi qua đây sau khi phân quyền đã kiểm.
    /// Lỗi: ARTIFACT_HAS_NO_FILE · ARTIFACT_CHECKSUM_MISMATCH · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpGet("artifacts/{id:int}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DownloadArtifact(int id, CancellationToken cancellationToken)
    {
        var download = await sender.Send(new DownloadArtifactQuery(id), cancellationToken);

        // KHÔNG dùng envelope: đây là một file, không phải một DTO (CLAUDE.md §2.6).
        return File(download.Content, download.ContentType, download.FileName);
    }

    /// <summary>
    /// FR-EVD-04 · Leader chốt danh sách tài liệu. CHỈ khoá tài liệu — commit lấy lúc niêm phong.
    /// </summary>
    /// <remarks>
    /// Thiếu tag bắt buộc **không chặn**: response trả <c>missingRequiredTags</c> để frontend cảnh
    /// báo (FR-EVD-04 [v1.1]).
    /// Lỗi: SUBMISSION_STATE_CONFLICT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED ·
    /// SUBMISSION_EMPTY · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPost("submissions/{id:int}/finalize")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<SubmissionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<SubmissionDto>>> Finalize(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new FinalizeSubmissionCommand(id), cancellationToken));

    /// <summary>FR-EVD-08 · Leader huỷ finalize để tiếp tục tải tài liệu.</summary>
    /// <remarks>
    /// Chỉ được khi đang <c>Finalized</c> và TRƯỚC <c>LockAt</c> — sau hạn thì bộ đang chờ niêm
    /// phong và mở lại nó là cho nhóm đổi tài liệu sau hạn (BR-18).
    /// Lỗi: SUBMISSION_STATE_CONFLICT · SUBMISSION_SEALED · SUBMISSION_LOCK_PASSED · NOT_FOUND ·
    /// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPost("submissions/{id:int}/unfinalize")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<SubmissionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<SubmissionDto>>> Unfinalize(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new UnfinalizeSubmissionCommand(id), cancellationToken));
}

/// <summary>
/// EVD · Repository mã nguồn của một nhóm — <c>docs/api/evd.md</c> (FR-EVD-07).
/// </summary>
[ApiController]
[Route("api/v1/teams/{teamId:int}/repository")]
[Authorize]
public sealed class TeamRepositoryController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-EVD-07 · Repository đang hoạt động của nhóm.</summary>
    /// <remarks>
    /// Trả <c>data: null</c> khi nhóm chưa khai — **không** phải <c>404</c>: "chưa khai" là trạng
    /// thái bình thường mà frontend phải vẽ được.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpGet]
    [ProducesResponseType<ApiResponse<TeamRepositoryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TeamRepositoryDto?>>> Get(
        int teamId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetTeamRepositoryQuery(teamId), cancellationToken));

    /// <summary>
    /// FR-EVD-07 · Leader đăng ký repository GitHub của nhóm. Hệ thống kiểm quyền truy cập trước
    /// khi lưu.
    /// </summary>
    /// <remarks>
    /// Mỗi nhóm MỘT repository đang hoạt động; đăng ký lần nữa thì bản cũ bị vô hiệu hoá, không bị
    /// xoá.
    /// Lỗi: VALIDATION_FAILED · REPOSITORY_URL_INVALID · REPOSITORY_NOT_ACCESSIBLE ·
    /// REPOSITORY_TAKEN_BY_ANOTHER_TEAM · DEPENDENCY_UNAVAILABLE · NOT_FOUND ·
    /// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPost]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<TeamRepositoryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ApiResponse<TeamRepositoryDto>>> Register(
        int teamId,
        [FromBody] RegisterTeamRepositoryRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new RegisterTeamRepositoryCommand(
                teamId, request.Repository ?? string.Empty, request.DefaultBranch),
            cancellationToken));
}
