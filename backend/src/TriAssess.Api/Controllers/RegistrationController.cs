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
/// REG · Phạm vi và truy vết của MỘT NHÓM — api doc §4.3 (FR-REG-01…10).
/// </summary>
/// <remarks>
/// <para>
/// Mọi endpoint ở đây là LỚP 2 của NFR-05: role mở cửa, phân công quyết định. Ba luật phân quyền
/// khác nhau và đừng trộn:
/// </para>
/// <para>
/// • <b>Đọc</b> — thành viên nhóm, GVHD của nhóm, hoặc <c>ProgramManager</c>
/// (<c>RegistrationAccess.EnsureCanReadAsync</c>). Nội dung phiếu đăng ký là dữ liệu riêng của
/// nhóm, nên sinh viên nhóm khác nhận <c>403 FORBIDDEN_ASSIGNMENT</c>.
/// </para>
/// <para>
/// • <b>Ghi của nhóm</b> — chỉ LEADER (<c>BR-05</c>): tạo phiên bản, sửa, gửi, khai use case,
/// đăng ký workflow.
/// </para>
/// <para>
/// • <b>Ghi của GVHD</b> — chỉ GVHD CỦA CHÍNH NHÓM ĐÓ (<c>BR-01</c>): duyệt, trả lại, chốt
/// baseline, xác nhận use case, chốt danh sách workflow.
/// </para>
/// <para>
/// <c>[Authorize(Roles = ...)]</c> ở đây là lớp 1 và nó KHÔNG đủ — handler luôn gọi thêm
/// assignment guard, và hai lớp trả hai mã lỗi khác nhau: <c>FORBIDDEN_ROLE</c> và
/// <c>FORBIDDEN_ASSIGNMENT</c> (NFR-05 yêu cầu test phủ cả hai).
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/teams")]
[Authorize]
public sealed class TeamRegistrationController(ISender sender) : ApiControllerBase
{
    // ── FR-REG-01…05 · Phiên bản phiếu đăng ký ───────────────────────────────────

    /// <summary>
    /// FR-REG-01 · Nạp phiếu đăng ký v1.0 của nhóm kèm danh sách tính năng.
    /// <c>multipart/form-data</c>.
    /// </summary>
    /// <remarks>
    /// Bản v1.0 được tạo thẳng ở trạng thái <c>Approved</c> và <b>không bao giờ sửa được</b>
    /// (BR-25): nó là tờ phiếu đã đăng ký với Nhà trường, không phải thứ nhóm soạn trong hệ thống.
    /// <para>
    /// Người thực hiện: <c>ProgramManager</c> (nạp hàng loạt), hoặc GVHD của chính nhóm đó.
    /// </para>
    /// <para>
    /// Lỗi: VALIDATION_FAILED · REGISTRATION_FILE_REQUIRED · PAYLOAD_TOO_LARGE ·
    /// UNSUPPORTED_MEDIA_TYPE · REGISTRATION_INITIAL_VERSION_EXISTS · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </para>
    /// </remarks>
    [HttpPost("{id:int}/registration-versions/v1")]
    [Authorize(Roles = $"{RoleNames.ProgramManager},{RoleNames.Lecturer}")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<ApiResponse<RegistrationVersionDetailDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<ApiResponse<RegistrationVersionDetailDto>>> LoadInitialVersion(
        int id,
        [FromForm] LoadInitialRegistrationVersionRequest request,
        CancellationToken cancellationToken)
    {
        // Kiểm "có file hay không" là xử lý HÌNH DẠNG HTTP của multipart, không phải quyết định
        // nghiệp vụ, nên nó được phép ở controller (CLAUDE.md §2.4) — cùng cách TermsController
        // làm với endpoint import.
        if (request.File is null || request.File.Length == 0)
        {
            throw Application.Common.Errors.RegistrationErrors.FileRequired();
        }

        await using var content = request.File.OpenReadStream();

        var command = new LoadInitialRegistrationVersionCommand(
            id,
            request.File.FileName,
            content,
            (request.Features ?? []).ToInputs());

        var version = await sender.Send(command, cancellationToken);

        return CreatedPayload($"/api/v1/registration-versions/{version.Version.Id}", version);
    }

    /// <summary>FR-REG-01…05 · Chuỗi phiên bản phiếu đăng ký của nhóm, mới nhất trước.</summary>
    /// <remarks>Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.</remarks>
    [HttpGet("{id:int}/registration-versions")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<RegistrationVersionDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RegistrationVersionDto>>>> ListVersions(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListRegistrationVersionsQuery(id), cancellationToken));

    /// <summary>FR-REG-02 · Leader tạo phiên bản phiếu mới từ bản gần nhất.</summary>
    /// <remarks>
    /// Tính năng được CHÉP từ bản trước; sửa chúng và viết Record of Changes là việc của
    /// <c>PATCH /registration-versions/{id}</c>. Bị chặn khi nhóm đã có baseline (BR-25).
    /// <para>
    /// Lỗi: REGISTRATION_INITIAL_VERSION_MISSING · REGISTRATION_BASELINE_EXISTS ·
    /// REGISTRATION_VERSION_PENDING · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.
    /// </para>
    /// </remarks>
    [HttpPost("{id:int}/registration-versions")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<RegistrationVersionDetailDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RegistrationVersionDetailDto>>> CreateVersion(
        int id,
        CancellationToken cancellationToken)
    {
        var version = await sender.Send(new CreateRegistrationVersionCommand(id), cancellationToken);

        return CreatedPayload($"/api/v1/registration-versions/{version.Version.Id}", version);
    }

    // ── FR-REG-06, 07 · Sổ use case ──────────────────────────────────────────────

    /// <summary>FR-REG-06 · Sổ use case của nhóm.</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · FORBIDDEN_ASSIGNMENT · NOT_FOUND.</remarks>
    [HttpGet("{id:int}/use-cases")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<UseCaseDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UseCaseDto>>>> ListUseCases(
        int id,
        [FromQuery] ListUseCasesRequest request,
        CancellationToken cancellationToken)
    {
        var query = new ListUseCasesQuery(id, request.TeamStatus, request.IncludeDropped);

        return Payload(await sender.Send(query, cancellationToken));
    }

    /// <summary>FR-REG-06 · Leader thêm một use case vào sổ use case của nhóm.</summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · USE_CASE_CODE_TAKEN · USE_CASE_FEATURE_NOT_IN_BASELINE ·
    /// USE_CASE_CHANGE_NOTE_REQUIRED · USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT ·
    /// NOT_FOUND.
    /// </remarks>
    [HttpPost("{id:int}/use-cases")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<UseCaseDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<UseCaseDto>>> CreateUseCase(
        int id,
        [FromBody] CreateUseCaseRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateUseCaseCommand(
            id,
            request.Code ?? string.Empty,
            request.Name ?? string.Empty,
            request.FeatureId,
            request.RegisteredInReport3,
            request.TransactionCount,
            request.TeamStatus,
            request.ChangeNote);

        var useCase = await sender.Send(command, cancellationToken);

        return CreatedPayload($"/api/v1/use-cases/{useCase.Id}", useCase);
    }

    /// <summary>FR-REG-07 · GVHD xác nhận trạng thái use case — từng cái hoặc hàng loạt.</summary>
    /// <remarks>
    /// Để trống <c>useCaseIds</c> là xác nhận MỌI use case chưa bị bỏ của nhóm. Use case đã
    /// <c>Dropped</c> bị bỏ qua: thứ cần GVHD xem ở chúng là ghi chú lý do, không phải trạng thái.
    /// <para>
    /// Xác nhận bị XOÁ nếu nhóm đổi trạng thái sau đó (FR-REG-07).
    /// </para>
    /// <para>Lỗi: USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
    /// </remarks>
    [HttpPost("{id:int}/use-cases/confirm")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<UseCaseDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UseCaseDto>>>> ConfirmUseCases(
        int id,
        [FromBody] ConfirmUseCasesRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ConfirmUseCasesCommand(id, request.UseCaseIds);

        return Payload(await sender.Send(command, cancellationToken));
    }

    // ── FR-REG-08, 09 · Demo workflow ────────────────────────────────────────────

    /// <summary>
    /// FR-REG-08, 09 · Danh sách demo workflow của nhóm, kèm trạng thái chốt và lý do chưa chốt
    /// được.
    /// </summary>
    /// <remarks>
    /// Trả kèm <c>freezeBlockers</c> (điều kiện BR-26 còn thiếu) và <c>uncoveredActors</c>
    /// (main actor chưa workflow nào có — BR-26 chỉ CẢNH BÁO, không chặn), để màn hình của leader
    /// thấy ngay còn thiếu gì thay vì chờ GVHD bấm chốt mới biết.
    /// <para>Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
    /// </remarks>
    [HttpGet("{id:int}/demo-workflows")]
    [ProducesResponseType<ApiResponse<DemoWorkflowSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DemoWorkflowSetDto>>> ListDemoWorkflows(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListDemoWorkflowsQuery(id), cancellationToken));

    /// <summary>FR-REG-08 · Leader đăng ký một demo workflow.</summary>
    /// <remarks>
    /// Trần <b>7 workflow</b> được áp ngay ở đây; sàn <b>4 workflow</b> và luật "ít nhất một
    /// nhánh ngoại lệ" chỉ áp LÚC CHỐT (BR-26) — nhóm phải tạo được cái thứ nhất trước khi có cái
    /// thứ tư.
    /// <para>
    /// Lỗi: VALIDATION_FAILED · DEMO_WORKFLOW_CODE_TAKEN · DEMO_WORKFLOW_LIMIT_REACHED ·
    /// DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM · DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </para>
    /// </remarks>
    [HttpPost("{id:int}/demo-workflows")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<DemoWorkflowDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<DemoWorkflowDto>>> CreateDemoWorkflow(
        int id,
        [FromBody] CreateDemoWorkflowRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateDemoWorkflowCommand(
            id,
            request.Code ?? string.Empty,
            request.Title ?? string.Empty,
            request.Actors ?? string.Empty,
            request.Preconditions,
            request.ExpectedResult ?? string.Empty,
            request.HasExceptionBranch,
            request.DurationMinutes,
            request.PresenterStudentId,
            request.SortOrder,
            request.UseCaseIds ?? []);

        var workflow = await sender.Send(command, cancellationToken);

        return CreatedPayload($"/api/v1/demo-workflows/{workflow.Id}", workflow);
    }

    /// <summary>FR-REG-09 · Chốt danh sách demo workflow của nhóm.</summary>
    /// <remarks>
    /// Kiểm BR-26 trước khi chốt — 4–7 workflow, ít nhất một nhánh ngoại lệ, mỗi workflow bao phủ
    /// ít nhất một use case — và trả về danh sách thiếu gì nếu chưa đủ.
    /// <para>
    /// Hiện chỉ GVHD của nhóm chốt bằng tay. Đường TỰ ĐỘNG khi quyết định Review 2 được công bố
    /// thuộc <c>FR-TRI-06</c> và sẽ gọi chính lệnh này; nhánh của phản biện mở được khi module SCH
    /// có <c>CouncilMembers</c>.
    /// </para>
    /// <para>
    /// Lỗi: DEMO_WORKFLOWS_ALREADY_FROZEN · DEMO_WORKFLOWS_NOT_READY_TO_FREEZE · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT · NOT_FOUND · CONFLICT.
    /// </para>
    /// </remarks>
    [HttpPost("{id:int}/demo-workflows/freeze")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<DemoWorkflowSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DemoWorkflowSetDto>>> FreezeDemoWorkflows(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new FreezeDemoWorkflowsCommand(id), cancellationToken));

    // ── FR-REG-10 · Ma trận truy vết ─────────────────────────────────────────────

    /// <summary>
    /// FR-REG-10 · Ma trận truy vết: tính năng baseline → use case → workflow → kết quả demo.
    /// </summary>
    /// <remarks>
    /// Kèm danh sách tính năng <b>chưa có use case hoàn thành</b>. "Hoàn thành" theo BR-33 —
    /// chỉ khi demo đạt, không theo lời khai của nhóm; khoảng cách giữa hai thứ đó nằm ở
    /// <c>claimedButNotVerifiedCount</c>.
    /// <para>
    /// Nhóm chưa chốt baseline thì ma trận dựng trên phiên bản mới nhất và
    /// <c>baselineVersionLabel</c> là <c>null</c>.
    /// </para>
    /// <para>Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
    /// </remarks>
    [HttpGet("{id:int}/traceability-matrix")]
    [ProducesResponseType<ApiResponse<TraceabilityMatrixDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TraceabilityMatrixDto>>> GetTraceabilityMatrix(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetTraceabilityMatrixQuery(id), cancellationToken));

    /// <summary>FR-REG-10 · Xuất ma trận truy vết ra <c>.xlsx</c> để đưa vào hồ sơ minh chứng.</summary>
    /// <remarks>
    /// <b>Endpoint này KHÔNG dùng envelope <c>{success, data, meta}</c></b>, và đó là có chủ ý:
    /// nó trả về một TỆP, không phải JSON. Bọc một file xlsx trong envelope sẽ buộc client giải
    /// base64 trước khi mở được, và <c>204 No Content</c> cũng không có envelope vì cùng lý do —
    /// hình dạng do ngữ nghĩa HTTP quyết định (api doc §1.4a).
    /// <para>Lỗi: FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
    /// </remarks>
    [HttpGet("{id:int}/traceability-matrix/export")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportTraceabilityMatrix(
        int id,
        CancellationToken cancellationToken)
    {
        var file = await sender.Send(new ExportTraceabilityMatrixQuery(id), cancellationToken);

        return File(file.Content, file.ContentType, file.FileName);
    }
}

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
    /// REGISTRATION_VERSION_NOT_DRAFT · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </para>
    /// </remarks>
    [HttpPost("{id:int}/submit")]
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
    /// Lỗi: REGISTRATION_VERSION_NOT_APPROVED · BASELINE_DEADLINE_NOT_SET ·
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

/// <summary>REG · Một use case — api doc §4.3 (FR-REG-06).</summary>
[ApiController]
[Route("api/v1/use-cases")]
[Authorize]
public sealed class UseCasesController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-REG-06 · Leader sửa một use case.</summary>
    /// <remarks>
    /// <c>code</c> KHÔNG sửa được: nó là khoá nghiệp vụ và đã in trong Report 3 mà hội đồng đọc.
    /// <c>demoResult</c> và <c>aiCodeEvidence</c> cũng không: chúng là trụ External và Industry,
    /// do hội đồng và công cụ AI ghi (FR-OBS-05, FR-AI-02).
    /// <para>Đổi <c>teamStatus</c> thì xác nhận của GVHD bị XOÁ (FR-REG-07).</para>
    /// <para>
    /// Lỗi: VALIDATION_FAILED · USE_CASE_FEATURE_NOT_IN_BASELINE · USE_CASE_CHANGE_NOTE_REQUIRED ·
    /// USE_CASES_LOCKED · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </para>
    /// </remarks>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<UseCaseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<UseCaseDto>>> Update(
        int id,
        [FromBody] UpdateUseCaseRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateUseCaseCommand(
            id,
            request.Name,
            request.FeatureId,
            request.ClearFeature,
            request.RegisteredInReport3,
            request.TransactionCount,
            request.TeamStatus,
            request.ChangeNote);

        return Payload(await sender.Send(command, cancellationToken));
    }
}

/// <summary>REG · Một demo workflow — api doc §4.3 (FR-REG-08, FR-REG-09).</summary>
[ApiController]
[Route("api/v1/demo-workflows")]
[Authorize]
public sealed class DemoWorkflowsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-REG-08, 09 · Sửa một demo workflow.</summary>
    /// <remarks>
    /// <b>Người được sửa đổi theo trạng thái chốt.</b> Trước khi chốt: chỉ leader (BR-05). Sau
    /// khi chốt: leader nhận <c>423 DEMO_WORKFLOWS_FROZEN</c>, còn GVHD của nhóm <b>hoặc phản biện
    /// của nhóm</b> sửa được nhưng phải kèm <c>changeNote</c> — đúng FR-REG-09 ("sau đó chỉ đổi
    /// khi có ghi chú của GVHD hoặc phản biện"), và ghi chú đó đi vào <c>AuditLogs</c>.
    /// <para>
    /// Phản biện = giảng viên có vai <c>Reviewer</c> ở hội đồng của một lượt review nào của nhóm
    /// (<c>CouncilMembers</c> của module SCH). Giảng viên không thuộc hai vai đó nhận
    /// <c>403 FORBIDDEN_ASSIGNMENT</c>.
    /// </para>
    /// <para>
    /// Lỗi: VALIDATION_FAILED · DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM ·
    /// DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED · DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT · NOT_FOUND.
    /// </para>
    /// </remarks>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Student},{RoleNames.Lecturer}")]
    [ProducesResponseType<ApiResponse<DemoWorkflowDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<DemoWorkflowDto>>> Update(
        int id,
        [FromBody] UpdateDemoWorkflowRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateDemoWorkflowCommand(
            id,
            request.Title,
            request.Actors,
            request.Preconditions,
            request.ExpectedResult,
            request.HasExceptionBranch,
            request.DurationMinutes,
            request.PresenterStudentId,
            request.ClearPresenter,
            request.SortOrder,
            request.UseCaseIds,
            request.ChangeNote);

        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>FR-REG-08 · Leader xoá một demo workflow CHƯA chốt.</summary>
    /// <remarks>
    /// Xoá cứng — khác use case, vốn dùng trạng thái <c>Dropped</c> (FR-REG-06): một workflow
    /// chưa chốt thì chưa ai ngoài nhóm nhìn thấy nó.
    /// <para>
    /// Sau khi chốt thì KHÔNG xoá được, kể cả GVHD: danh sách đã chốt là tập hạng mục mà quyết
    /// định Review 2 công bố dựa trên, nên bỏ một workflow khỏi nó là làm hẹp phạm vi sau khi đã
    /// công bố. Sửa cho đúng thì được (<c>PATCH</c>), bỏ đi thì không.
    /// </para>
    /// <para>Lỗi: DEMO_WORKFLOWS_FROZEN · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · NOT_FOUND.</para>
    /// </remarks>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteDemoWorkflowCommand(id), cancellationToken);

        return NoContent();
    }
}
