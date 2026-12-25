using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Academic.Queries;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// ACD · Kỳ học và những gì khai theo kỳ: các phần OGA, import, nhóm, chuỗi mốc —
/// api doc §4.2 (FR-ACD-01, 02, 03, 04, 06, 07, 09).
/// </summary>
/// <remarks>
/// <para>
/// <b>Phân quyền của controller này là <c>ProgramManager</c>, không phải <c>Admin</c></b> —
/// SRS 1.1 chuyển cấu hình nghiệp vụ (kỳ, OGA, khung, chuỗi mốc) từ ADM sang PM, vì phiếu v1.1
/// §3.2c giao Admin CHỈ phần vận hành kỹ thuật. Ngoại lệ duy nhất là import danh sách giảng viên:
/// FR-ACD-06 cho cả <c>Admin</c> và <c>ProgramManager</c>.
/// </para>
/// <para>
/// Các endpoint ĐỌC mở cho mọi người đã đăng nhập: GVHD cần trọng số OGA để hiểu điểm mình nhập
/// (FR-OBS-03), sinh viên cần biết mốc nào đang mở. Lọc dữ liệu vẫn áp tại chỗ sinh dữ liệu
/// (NFR-05) — ở đây không có gì để lọc vì kỳ và mốc là cấu hình công khai trong trường.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/terms")]
[Authorize]
public sealed class TermsController(ISender sender) : ApiControllerBase
{
    // ── FR-ACD-01 · Kỳ học ───────────────────────────────────────────────────────

    /// <summary>FR-ACD-01 · Danh sách kỳ học. Mọi người đăng nhập đều đọc được.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED.</remarks>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TermDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TermDto>>>> List(
        [FromQuery] ListTermsRequest request,
        CancellationToken cancellationToken)
    {
        var query = new ListTermsQuery(
            request.Q, request.Status, request.Page, request.PageSize, request.Sort);

        return PagedPayload(await sender.Send(query, cancellationToken));
    }

    /// <summary>FR-ACD-01 · Chi tiết một kỳ.</summary>
    /// <remarks>Lỗi: NOT_FOUND.</remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiResponse<TermDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TermDto>>> Get(int id, CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetTermQuery(id), cancellationToken));

    /// <summary>
    /// FR-ACD-01 · Tạo một kỳ. Bảy phần OGA của syllabus được SEED luôn cho kỳ đó (FR-ACD-07).
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · TERM_CODE_TAKEN · BASELINE_DEADLINE_OUTSIDE_TERM · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPost]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<TermDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<TermDto>>> Create(
        [FromBody] CreateTermRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateTermCommand(
            request.Code ?? string.Empty,
            request.Name ?? string.Empty,
            request.StartDate,
            request.EndDate,
            request.BaselineDeadline.ToUtc(),
            request.Status);

        var term = await sender.Send(command, cancellationToken);

        return CreatedPayload(Url.Action(nameof(Get), new { id = term.Id }) ?? string.Empty, term);
    }

    /// <summary>FR-ACD-01 · Sửa một kỳ, gồm ĐẶT và GIA HẠN hạn chốt baseline.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · BASELINE_DEADLINE_OUTSIDE_TERM · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<TermDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TermDto>>> Update(
        int id,
        [FromBody] UpdateTermRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateTermCommand(
            id,
            request.Name,
            request.StartDate,
            request.EndDate,
            request.BaselineDeadline.ToUtc(),
            request.ClearBaselineDeadline,
            request.Status);

        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>FR-ACD-01 · Xoá một kỳ. CHỈ khi kỳ chưa có nhóm nào.</summary>
    /// <remarks>Lỗi: TERM_HAS_TEAMS · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteTermCommand(id), cancellationToken);
        return NoContent();
    }

    // ── FR-ACD-07 · Các phần OGA ─────────────────────────────────────────────────

    /// <summary>
    /// FR-ACD-07 · Bảy phần OGA của kỳ kèm trạng thái khoá. Mọi người đăng nhập đọc được: GVHD
    /// cần trọng số và điểm sàn để hiểu điểm mình nhập (FR-OBS-03).
    /// </summary>
    /// <remarks>Lỗi: NOT_FOUND.</remarks>
    [HttpGet("{id:int}/oga-components")]
    [ProducesResponseType<ApiResponse<OgaComponentSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<OgaComponentSetDto>>> GetOgaComponents(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetOgaComponentsQuery(id), cancellationToken));

    /// <summary>FR-ACD-07 · Thay cả bộ phần OGA. Tổng trọng số phải bằng 100.</summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · OGA_WEIGHT_SUM_INVALID · OGA_COMPONENTS_LOCKED ·
    /// FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPut("{id:int}/oga-components")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<OgaComponentSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<OgaComponentSetDto>>> ReplaceOgaComponents(
        int id,
        [FromBody] ReplaceOgaComponentsRequest request,
        CancellationToken cancellationToken)
    {
        var components = request.Components?
            .Select(c => new OgaComponentInput(
                c.ReportNo, c.Name ?? string.Empty, c.WeightPercent, c.MinPartScore))
            .ToList() ?? [];

        return Payload(await sender.Send(
            new ReplaceOgaComponentsCommand(id, components), cancellationToken));
    }

    // ── FR-ACD-02, 06 · Import ───────────────────────────────────────────────────

    /// <summary>
    /// FR-ACD-06 · Import danh sách giảng viên. BẤT ĐỒNG BỘ: trả <c>202</c> kèm id của lần import,
    /// client poll <c>GET /import-batches/{id}</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Cả <c>Admin</c> và <c>ProgramManager</c> — đây là ngoại lệ duy nhất trong controller này,
    /// theo đúng actor của FR-ACD-06.
    /// </para>
    /// <para>
    /// Cột bắt buộc trong file: <c>email</c>, <c>lecturerCode</c>, <c>fullName</c>; tuỳ chọn
    /// <c>department</c>. Tên cột được so sau khi bỏ khoảng trắng và hạ chữ thường.
    /// </para>
    /// <para>
    /// Lỗi: VALIDATION_FAILED · IMPORT_FILE_REQUIRED · UNSUPPORTED_MEDIA_TYPE ·
    /// PAYLOAD_TOO_LARGE · FORBIDDEN_ROLE · NOT_FOUND.
    /// </para>
    /// </remarks>
    [HttpPost("{id:int}/imports/lecturers")]
    [RequestSizeLimit(UploadLimits.MaxRequestBytes)]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.ProgramManager}")]
    [ProducesResponseType<ApiResponse<ImportBatchDto>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    public Task<ActionResult<ApiResponse<ImportBatchDto>>> ImportLecturers(
        int id,
        IFormFile? file,
        CancellationToken cancellationToken) =>
        StartImportAsync(ImportTypes.LecturerList, id, file, cancellationToken);

    /// <summary>
    /// FR-ACD-02 · Import danh sách nhóm của một kỳ. BẤT ĐỒNG BỘ như trên; báo lỗi THEO DÒNG và
    /// dòng hợp lệ vẫn được import.
    /// </summary>
    /// <remarks>
    /// <para>
    /// MỘT DÒNG = MỘT SINH VIÊN. Cột bắt buộc: <c>projectCode</c>, <c>nameEn</c>,
    /// <c>studentEmail</c>, <c>studentCode</c>, <c>studentFullName</c>, <c>isLeader</c>; tuỳ chọn
    /// <c>nameVi</c>, <c>description</c>, <c>major</c>, <c>cohort</c>, <c>supervisorEmail</c>,
    /// <c>secondSupervisorEmail</c>.
    /// </para>
    /// <para>
    /// GVHD phải ĐÃ được import bằng FR-ACD-06 — file nhóm không tạo tài khoản giảng viên.
    /// </para>
    /// <para>
    /// Lỗi: như endpoint trên.
    /// </para>
    /// </remarks>
    [HttpPost("{id:int}/imports/teams")]
    [RequestSizeLimit(UploadLimits.MaxRequestBytes)]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<ImportBatchDto>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    public Task<ActionResult<ApiResponse<ImportBatchDto>>> ImportTeams(
        int id,
        IFormFile? file,
        CancellationToken cancellationToken) =>
        StartImportAsync(ImportTypes.TeamList, id, file, cancellationToken);

    /// <summary>FR-ACD-02, 06 · Lịch sử import của một kỳ, mới nhất trước.</summary>
    /// <remarks>Lỗi: FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpGet("{id:int}/imports")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.ProgramManager}")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ImportBatchDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ImportBatchDto>>>> ListImports(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListImportBatchesQuery(id), cancellationToken));

    // ── FR-ACD-03 · Nhóm ─────────────────────────────────────────────────────────

    /// <summary>FR-ACD-03 · Danh sách nhóm của một kỳ.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpGet("{id:int}/teams")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TeamListItemDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TeamListItemDto>>>> ListTeams(
        int id,
        [FromQuery] ListTeamsRequest request,
        CancellationToken cancellationToken)
    {
        var query = new ListTeamsQuery(
            id,
            request.Q,
            request.Status,
            request.MissingLeader,
            request.MissingSupervisor,
            request.Page,
            request.PageSize,
            request.Sort);

        return PagedPayload(await sender.Send(query, cancellationToken));
    }

    /// <summary>FR-ACD-03 · Tạo một nhóm bằng tay. Đúng một leader, tối đa 2 GVHD.</summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · TEAM_PROJECT_CODE_TAKEN · TEAM_LEADER_REQUIRED ·
    /// TEAM_TOO_MANY_SUPERVISORS · TEAM_PRIMARY_SUPERVISOR_REQUIRED · STUDENT_ALREADY_IN_TEAM ·
    /// FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPost("{id:int}/teams")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<TeamDetailDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<TeamDetailDto>>> CreateTeam(
        int id,
        [FromBody] CreateTeamRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateTeamCommand(
            id,
            request.ProjectCode ?? string.Empty,
            request.NameEn ?? string.Empty,
            request.NameVi,
            request.Description,
            request.Members.ToInputs(),
            request.Supervisors.ToInputs());

        var team = await sender.Send(command, cancellationToken);

        return CreatedPayload($"/api/v1/teams/{team.Id}", team);
    }

    // ── FR-ACD-04 · Chuỗi mốc ────────────────────────────────────────────────────

    /// <summary>
    /// FR-ACD-04 · Chuỗi mốc của một kỳ, theo thứ tự. Mọi người đăng nhập đọc được: mỗi vai cần
    /// biết mốc nào đang mở để biết việc của mình.
    /// </summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · NOT_FOUND.</remarks>
    [HttpGet("{id:int}/rounds")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<RoundDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RoundDto>>>> ListRounds(
        int id,
        [FromQuery] string? status,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListRoundsQuery(id, status), cancellationToken));

    /// <summary>FR-ACD-04 · Tạo một mốc trong chuỗi mốc của kỳ.</summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · ROUND_SEQUENCE_TAKEN · FRAMEWORK_NOT_PUBLISHED ·
    /// FRAMEWORK_MILESTONE_TYPE_MISMATCH · FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE ·
    /// SOURCE_ROUND_REQUIRED · SOURCE_ROUND_NOT_ALLOWED · SOURCE_ROUND_NOT_IN_SAME_TERM ·
    /// SOURCE_ROUND_NOT_BINDING · ARTIFACT_TYPE_INACTIVE · FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPost("{id:int}/rounds")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<RoundDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RoundDto>>> CreateRound(
        int id,
        [FromBody] CreateRoundRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateRoundCommand(
            id,
            request.MilestoneType ?? string.Empty,
            request.Name ?? string.Empty,
            request.Sequence,
            request.OutcomeMode,
            request.FrameworkId,
            request.SourceRoundId,
            request.SlotRegistrationDeadline.ToUtc(),
            request.FinalizeCutoffHours,
            request.RequiredTeamSlots,
            request.TeamsPerCouncilSlot,
            request.MaxSessionsPerLecturer,
            request.ReviewerPolicy,
            request.DecisionPublishHours,
            request.RequiredArtifactTypes);

        var round = await sender.Send(command, cancellationToken);

        return CreatedPayload($"/api/v1/rounds/{round.Id}", round);
    }

    /// <summary>FR-ACD-09 · Xóa một hoặc nhiều mốc Nháp trong kỳ.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · ROUND_DELETE_BLOCKED · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpPost("{id:int}/rounds/delete")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteRounds(
        int id,
        [FromBody] DeleteTermRoundsRequest request,
        CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteTermRoundsCommand(id, request.RoundIds ?? []), cancellationToken);
        return NoContent();
    }

    // ── FR-ACD-09 · Clone chuỗi mốc ──────────────────────────────────────────────

    /// <summary>
    /// FR-ACD-09 · Clone chuỗi mốc từ một kỳ đã có sang kỳ này. Kỳ đích phải CHƯA CÓ MỐC nào.
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · TARGET_TERM_HAS_ROUNDS · SOURCE_TERM_HAS_NO_ROUNDS ·
    /// FRAMEWORK_NO_PUBLISHED_VERSION · FORBIDDEN_ROLE · NOT_FOUND · CONFLICT.
    /// </remarks>
    [HttpPost("{id:int}/rounds/clone")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<TermCloneResultDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<TermCloneResultDto>>> CloneRounds(
        int id,
        [FromBody] CloneTermRoundsRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CloneTermRoundsCommand(
            id, request.SourceTermId, request.FrameworkStrategy ?? string.Empty);

        var result = await sender.Send(command, cancellationToken);

        return CreatedPayload($"/api/v1/terms/{id}/rounds", result);
    }

    /// <summary>FR-ACD-09 · Xem trước cái gì được clone và cái gì KHÔNG. Không thay đổi gì.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpGet("{id:int}/rounds/clone-preview")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<CloneRoundsPreviewDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CloneRoundsPreviewDto>>> CloneRoundsPreview(
        int id,
        [FromQuery] CloneRoundsPreviewRequest request,
        CancellationToken cancellationToken)
    {
        var query = new GetCloneRoundsPreviewQuery(id, request.SourceTermId, request.FrameworkStrategy);

        return Payload(await sender.Send(query, cancellationToken));
    }

    /// <summary>
    /// Phần dùng chung của hai endpoint import: kiểm có file, mở stream, gọi command.
    /// </summary>
    /// <remarks>
    /// Đây là xử lý HÌNH DẠNG HTTP (multipart có file hay không), không phải quyết định nghiệp vụ,
    /// nên nó được phép ở controller (CLAUDE.md §2.4).
    /// </remarks>
    private async Task<ActionResult<ApiResponse<ImportBatchDto>>> StartImportAsync(
        string importType,
        int termId,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw Application.Common.Errors.AcademicErrors.ImportFileRequired();
        }

        await using var content = file.OpenReadStream();

        var command = new StartImportCommand(importType, termId, file.FileName, content);

        return AcceptedPayload(await sender.Send(command, cancellationToken));
    }
}
