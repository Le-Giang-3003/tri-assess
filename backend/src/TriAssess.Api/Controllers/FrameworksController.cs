using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Frameworks.Commands;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Application.Frameworks.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// FWK · Khung đánh giá: nhận định, nguồn bằng chứng, ma trận điểm, publish và lịch sử phiên bản
/// — <c>docs/api/fwk.md</c> (FR-FWK-01…05, 07).
/// </summary>
/// <remarks>
/// <para>
/// <b>Chủ sở hữu là <c>ProgramManager</c></b>, không còn <c>Admin</c>: SRS 1.1 chuyển cấu hình
/// nghiệp vụ sang người điều phối đồ án, Admin chỉ vận hành kỹ thuật (phiếu v1.1 §3.2c). Mọi
/// endpoint GHI ở đây là PM.
/// </para>
/// <para>
/// <b>Đọc mở thêm cho <c>Lecturer</c></b> vì GVHD và thành viên hội đồng phải xem được bộ tiêu chí
/// họ sắp chấm theo (Screen Authorization: SCR-19 cho PM, SUP, CNC). <c>Lecturer</c> là account
/// ROLE NỀN của cả hai phân công đó — supervisor và council member là PHÂN CÔNG, không phải role
/// (BR-01). KHÔNG mở cho <c>Student</c>: SCR-17, 18, 19 đều không có Student, và nội dung nhóm cần
/// biết (<c>guidanceForTeams</c>) đến với họ qua màn hình ghi nhận của module OBS.
/// </para>
/// <para>
/// <b>Không có lớp 2 của NFR-05 ở module này.</b> Một khung không thuộc nhóm hay mốc nào — nó là
/// cấu hình toàn hệ thống, nên không có phân công nào để kiểm. Lớp 2 xuất hiện khi dữ liệu gắn với
/// một nhóm hoặc một lượt cụ thể, như <c>PATCH /teams/{id}/description</c> của FR-ACD-05.
/// </para>
/// <para>
/// <b>BR-31 cũng không áp ở đây</b>, dù module có nói tới trụ Industry. BR-31 chặn việc XEM MINH
/// CHỨNG Industry của một nhóm trước khi lượt khoá đánh giá; <c>ClaimSources</c> chỉ khai
/// <i>trụ nào xác minh nhận định này và đo bằng phép tính nào</i> — không có giá trị quan sát nào
/// của nhóm nào trong đó. Lớp 3 sẽ xuất hiện ở OBS và TRI, nơi có <c>ClaimObservations</c> thật.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/frameworks")]
[Authorize(Roles = ReadRoles)]
public sealed class FrameworksController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// Ai được GHI cấu hình khung (SRS 1.1). Thuộc tính này ĐI KÈM cái ở cấp controller, không
    /// thay nó: ASP.NET ghép nhiều <c>[Authorize]</c> bằng AND, nên action nào có nó thì người gọi
    /// phải thoả CẢ HAI — và vì <see cref="ReadRoles"/> bao <see cref="WriteRole"/>, kết quả đúng
    /// là "chỉ ProgramManager".
    /// </summary>
    private const string WriteRole = RoleNames.ProgramManager;

    /// <summary>Ai được ĐỌC cấu hình khung — xem ghi chú của lớp.</summary>
    private const string ReadRoles = $"{RoleNames.ProgramManager},{RoleNames.Lecturer}";

    // ── FR-FWK-01 · Khung ───────────────────────────────────────────────────────

    /// <summary>FR-FWK-01 · Danh sách khung, lọc theo loại mốc và trạng thái (SCR-17).</summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.</remarks>
    [HttpGet]
    [Authorize(Roles = WriteRole)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<FrameworkListItemDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<FrameworkListItemDto>>>> List(
        [FromQuery] ListFrameworksRequest request,
        CancellationToken cancellationToken)
    {
        var query = new ListFrameworksQuery(
            request.Q,
            request.MilestoneType,
            request.Status,
            request.Page,
            request.PageSize,
            request.Sort);

        return PagedPayload(await sender.Send(query, cancellationToken));
    }

    /// <summary>FR-FWK-01 · Một khung kèm toàn bộ nhận định và ma trận điểm (SCR-18).</summary>
    /// <remarks>Lỗi: FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiResponse<FrameworkDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FrameworkDto>>> Get(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetFrameworkQuery(id), cancellationToken));

    /// <summary>
    /// FR-FWK-01 · Tạo một khung NHÁP. Luôn ra phiên bản 1 ở <c>Draft</c>; phiên bản sau tạo qua
    /// <c>POST /frameworks/{id}/versions</c> (FR-FWK-05).
    /// </summary>
    /// <remarks>
    /// <c>milestoneType</c> KHÔNG nhận <c>SecondDefense</c>: mốc Council 2 kế thừa tiêu chí từ mốc
    /// nguồn (SRS §5.5.1).
    /// Lỗi: VALIDATION_FAILED · FRAMEWORK_CODE_VERSION_TAKEN ·
    /// FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpPost]
    [Authorize(Roles = WriteRole)]
    [ProducesResponseType<ApiResponse<FrameworkDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<FrameworkDto>>> Create(
        [FromBody] CreateFrameworkRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateFrameworkCommand(
            request.Code ?? string.Empty,
            request.MilestoneType ?? string.Empty,
            request.Name ?? string.Empty,
            request.SourceDocument,
            request.PassScoreThreshold);

        var framework = await sender.Send(command, cancellationToken);

        return CreatedPayload($"/api/v1/frameworks/{framework.Id}", framework);
    }

    /// <summary>
    /// FR-FWK-01 · Sửa tên, văn bản căn cứ và ngưỡng điểm tổng của một khung còn <c>Draft</c>.
    /// </summary>
    /// <remarks>
    /// Mã và loại mốc KHÔNG sửa được — tạo khung mới thay vì sửa.
    /// Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE ·
    /// FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED · FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = WriteRole)]
    [ProducesResponseType<ApiResponse<FrameworkDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<FrameworkDto>>> Update(
        int id,
        [FromBody] UpdateFrameworkRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateFrameworkCommand(
            id,
            request.Name,
            request.SourceDocument,
            request.ClearSourceDocument,
            request.PassScoreThreshold,
            request.ClearPassScoreThreshold);

        return Payload(await sender.Send(command, cancellationToken));
    }

    // ── FR-FWK-01, 02 · Nhận định ───────────────────────────────────────────────

    /// <summary>FR-FWK-01 · Bộ nhận định của khung, kèm nguồn và neo tiêu chuẩn (SCR-18).</summary>
    /// <remarks>Không phân trang — một khung có nhiều nhất vài chục nhận định. Lỗi: FORBIDDEN_ROLE · NOT_FOUND.</remarks>
    [HttpGet("{id:int}/claims")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ClaimDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ClaimDto>>>> ListClaims(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListClaimsQuery(id), cancellationToken));

    /// <summary>
    /// FR-FWK-01 · Thêm một nhận định vào khung còn <c>Draft</c>, kèm cả tập nguồn (FR-FWK-02).
    /// </summary>
    /// <remarks>
    /// Mức trần CHỈ khai được ở khung <c>EligibilityCommittee</c> (FR-FWK-04); nhận định
    /// <c>Individual</c> KHÔNG được có nguồn Industry AI (BR-22).
    /// Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · CLAIM_CODE_TAKEN ·
    /// CLAIM_CEILING_NOT_ALLOWED · CLAIM_SOURCE_CHECK_KEY_REQUIRED ·
    /// CLAIM_SOURCE_CHECK_KEY_UNKNOWN · CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL ·
    /// FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPost("{id:int}/claims")]
    [Authorize(Roles = WriteRole)]
    [ProducesResponseType<ApiResponse<ClaimDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<ClaimDto>>> CreateClaim(
        int id,
        [FromBody] ClaimRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateClaimCommand(id, request.ToInput(), request.Sources.ToInputs());
        var claim = await sender.Send(command, cancellationToken);

        return CreatedPayload($"/api/v1/claims/{claim.Id}", claim);
    }

    // ── FR-FWK-01 [v1.1] · Ma trận điểm ─────────────────────────────────────────

    /// <summary>
    /// FR-FWK-01 [v1.1] · Ma trận điểm của khung, kèm tổng trọng số và trạng thái khoá.
    /// </summary>
    /// <remarks>
    /// Khung không phải <c>DefenseCommittee</c> trả bộ RỖNG chứ không trả lỗi — đọc
    /// <c>allowsScoreComponents</c> của khung để biết có hiện tab này không.
    /// Lỗi: FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpGet("{id:int}/score-components")]
    [ProducesResponseType<ApiResponse<ScoreComponentSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ScoreComponentSetDto>>> GetScoreComponents(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetScoreComponentsQuery(id), cancellationToken));

    /// <summary>
    /// FR-FWK-01 [v1.1] · Thay CẢ BỘ thành phần điểm. Chỉ khung <c>DefenseCommittee</c>, và tổng
    /// <c>weightPercent</c> phải bằng 100.
    /// </summary>
    /// <remarks>
    /// ⚠ Bộ thành phần cụ thể của Council 1.2 chưa được văn bản nào quy định (SRS §5.4 #3); vì nó
    /// là dữ liệu nên PM sửa được ở đây mà không cần redeploy (NFR-21).
    /// Lỗi: VALIDATION_FAILED · FRAMEWORK_NOT_EDITABLE · SCORE_COMPONENTS_NOT_ALLOWED ·
    /// SCORE_COMPONENT_WEIGHT_SUM_INVALID · FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPut("{id:int}/score-components")]
    [Authorize(Roles = WriteRole)]
    [ProducesResponseType<ApiResponse<ScoreComponentSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<ScoreComponentSetDto>>> ReplaceScoreComponents(
        int id,
        [FromBody] ReplaceScoreComponentsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceScoreComponentsCommand(id, request.Components.ToInputs()), cancellationToken));

    // ── FR-FWK-04 · Publish ─────────────────────────────────────────────────────

    /// <summary>
    /// FR-FWK-04 · Liệt kê mọi lý do khung chưa publish được. CHỈ ĐỌC, gọi bao nhiêu lần cũng được.
    /// </summary>
    /// <remarks>
    /// Dùng ngay ở màn hình soạn khung để hiện danh sách việc còn thiếu, không chờ người dùng bấm
    /// Publish rồi nhận <c>400</c>. Cùng bộ luật với <c>POST .../publish</c>.
    /// Lỗi: FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpGet("{id:int}/publish/preflight")]
    [Authorize(Roles = WriteRole)]
    [ProducesResponseType<ApiResponse<FrameworkPublishPreflightDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FrameworkPublishPreflightDto>>> PreflightPublish(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new PreflightPublishFrameworkQuery(id), cancellationToken));

    /// <summary>
    /// FR-FWK-04 · Publish khung. CỬA MỘT CHIỀU: sau đó khung là CHỈ ĐỌC vĩnh viễn (BR-21).
    /// </summary>
    /// <remarks>
    /// Chỉ khung <c>Published</c> mới gán được cho một mốc (FR-ACD-04). Muốn đổi tiêu chí sau khi
    /// publish thì tạo phiên bản mới (FR-FWK-05).
    /// Lỗi: FRAMEWORK_ALREADY_PUBLISHED · FRAMEWORK_NOT_READY_TO_PUBLISH (kèm <c>blockers</c>) ·
    /// FORBIDDEN_ROLE · NOT_FOUND · CONFLICT.
    /// </remarks>
    [HttpPost("{id:int}/publish")]
    [Authorize(Roles = WriteRole)]
    [ProducesResponseType<ApiResponse<FrameworkDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<FrameworkDto>>> Publish(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new PublishFrameworkCommand(id), cancellationToken));

    // ── FR-FWK-05 · Phiên bản mới ───────────────────────────────────────────────

    /// <summary>
    /// FR-FWK-05 · Tạo phiên bản mới từ khung này: sao chép SÂU, <c>version + 1</c>, về
    /// <c>Draft</c>, <c>supersedesFrameworkId</c> trỏ về bản nguồn.
    /// </summary>
    /// <remarks>
    /// Đây là đường DUY NHẤT để đổi tiêu chí sau khi publish.
    /// Lỗi: VALIDATION_FAILED · FRAMEWORK_DRAFT_VERSION_EXISTS · FORBIDDEN_ROLE · NOT_FOUND ·
    /// CONFLICT.
    /// </remarks>
    [HttpPost("{id:int}/versions")]
    [Authorize(Roles = WriteRole)]
    [ProducesResponseType<ApiResponse<FrameworkVersionCreatedDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<FrameworkVersionCreatedDto>>> CreateVersion(
        int id,
        [FromBody] CreateFrameworkVersionRequest? request,
        CancellationToken cancellationToken)
    {
        var command = new CreateFrameworkVersionCommand(id, request?.Name, request?.SourceDocument);
        var result = await sender.Send(command, cancellationToken);

        return CreatedPayload($"/api/v1/frameworks/{result.Framework.Id}", result);
    }

    // ── FR-FWK-07 · Lịch sử phiên bản tiêu chí ──────────────────────────────────

    /// <summary>
    /// FR-FWK-07 · Mọi phiên bản của một MÃ khung, kèm người publish và chuỗi kế thừa (SCR-19).
    /// </summary>
    /// <remarks>
    /// Route tuyệt đối vì tài nguyên ở đây là MÃ khung, không phải một phiên bản cụ thể.
    /// CHỈ ĐỌC — mọi thay đổi vẫn phải qua FR-FWK-05.
    /// Lỗi: FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpGet("/api/v1/framework-codes/{code}/history")]
    [ProducesResponseType<ApiResponse<FrameworkHistoryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FrameworkHistoryDto>>> GetHistory(
        string code,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetFrameworkHistoryQuery(code), cancellationToken));

    /// <summary>
    /// FR-FWK-07 · So sánh hai phiên bản của cùng một mã khung: nhận định thêm / bỏ / đổi, và với
    /// mỗi nhận định đổi thì CỘT NÀO đổi (SCR-19).
    /// </summary>
    /// <remarks>
    /// Hai phía được sắp lại theo <c>version</c>, nên <c>5/diff?against=3</c> và
    /// <c>3/diff?against=5</c> cho cùng kết quả.
    /// Lỗi: FRAMEWORK_DIFF_SAME_VERSION · FRAMEWORK_DIFF_CODE_MISMATCH · FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpGet("{id:int}/diff")]
    [ProducesResponseType<ApiResponse<FrameworkDiffDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FrameworkDiffDto>>> GetDiff(
        int id,
        [FromQuery] int against,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetFrameworkDiffQuery(id, against), cancellationToken));

    /// <summary>
    /// FR-FWK-07 · Phiên bản khung này đã được dùng ở đâu: mốc nào, và quyết định nào (SCR-19).
    /// </summary>
    /// <remarks>
    /// <c>decisions</c> LUÔN rỗng và <c>decisionsNotAvailableYet = true</c> tới khi module TRI
    /// được hiện thực — bảng <c>MilestoneDecisions</c> chưa tồn tại. Hợp đồng không đổi khi TRI lên.
    /// Lỗi: FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpGet("{id:int}/usages")]
    [ProducesResponseType<ApiResponse<FrameworkUsageDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FrameworkUsageDto>>> GetUsages(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetFrameworkUsagesQuery(id), cancellationToken));
}
