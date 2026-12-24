using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Reporting.Queries;
using TriAssess.Application.Reporting.Common;
using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Academic.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// ACD · Cấu hình và vòng đời của một mốc — api doc §4.2 (FR-ACD-04, FR-ACD-08).
/// </summary>
/// <remarks>
/// <para>
/// Ghi là của <c>ProgramManager</c> (SRS 1.1: cấu hình nghiệp vụ thuộc PM, Admin chỉ vận hành kỹ
/// thuật). Đọc mở cho mọi người đăng nhập, vì "mốc nào đang mở" là thứ mọi vai cần biết.
/// </para>
/// <para>
/// Vòng đời mốc áp dụng NGUYÊN VẸN cho cả 5 loại mốc (FR-ACD-08 [v1.1]): không có endpoint nào ở
/// đây rẽ nhánh theo <c>MilestoneType</c>.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/rounds")]
[Authorize]
public sealed class RoundsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-ACD-04 · Chi tiết một mốc kèm vai hội đồng, tài liệu bắt buộc và khung.</summary>
    /// <remarks>Lỗi: NOT_FOUND.</remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ApiResponse<RoundDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<RoundDto>>> Get(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetRoundQuery(id), cancellationToken));

    /// <summary>
    /// FR-ACD-04 · Sửa cấu hình một mốc. CHỈ khi mốc còn <c>Draft</c> hoặc <c>SlotRegistration</c>.
    /// </summary>
    /// <remarks>
    /// Mốc <c>SecondDefense</c> KHÔNG có <c>frameworkId</c> mà có <c>sourceRoundId</c>
    /// (SRS §5.5.1) ⚠ SRS §5.4 #7.
    /// Lỗi: VALIDATION_FAILED · ROUND_NOT_CONFIGURABLE · ROUND_CLOSED · ROUND_SEQUENCE_TAKEN ·
    /// FRAMEWORK_NOT_PUBLISHED · FRAMEWORK_MILESTONE_TYPE_MISMATCH ·
    /// FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE · SOURCE_ROUND_REQUIRED ·
    /// SOURCE_ROUND_NOT_ALLOWED · SOURCE_ROUND_NOT_IN_SAME_TERM · SOURCE_ROUND_NOT_BINDING ·
    /// FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<RoundDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<RoundDto>>> Update(
        int id,
        [FromBody] UpdateRoundRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateRoundCommand(
            id,
            request.Name,
            request.Sequence,
            request.OutcomeMode,
            request.FrameworkId,
            request.SourceRoundId,
            request.SlotRegistrationDeadline.ToUtc(),
            request.ClearSlotRegistrationDeadline,
            request.FinalizeCutoffHours,
            request.RequiredTeamSlots,
            request.TeamsPerCouncilSlot,
            request.MaxSessionsPerLecturer,
            request.ClearMaxSessionsPerLecturer,
            request.ReviewerPolicy,
            request.DecisionPublishHours);

        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>
    /// FR-ACD-04 · Thay cả thành phần hội đồng của mốc — chỗ hiện thực <i>"hội đồng động"</i>.
    /// </summary>
    /// <remarks>
    /// Mốc mới nhận mặc định của BR-09: Review 1 và Review 2 hai phản biện, Council 1.1 ba phản
    /// biện, Council 1.2 và Council 2 một Chủ tịch, một Thư ký và ba phản biện. Đó là dữ liệu nên PM
    /// sửa được ở đây mà không cần redeploy (NFR-21).
    /// Lỗi: VALIDATION_FAILED · ROUND_NOT_CONFIGURABLE · ROUND_CLOSED · FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPut("{id:int}/council-roles")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<RoundDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<RoundDto>>> ReplaceCouncilRoles(
        int id,
        [FromBody] ReplaceCouncilRolesRequest request,
        CancellationToken cancellationToken)
    {
        var roles = request.Roles?
            .Select(r => new CouncilRoleInput(r.CouncilRole ?? string.Empty, r.MemberCount))
            .ToList() ?? [];

        return Payload(await sender.Send(
            new ReplaceRoundCouncilRolesCommand(id, roles), cancellationToken));
    }

    /// <summary>
    /// FR-ACD-04 · Tập tài liệu bắt buộc của mốc, kèm danh mục tag đang hoạt động để chọn.
    /// </summary>
    /// <remarks>Lỗi: NOT_FOUND.</remarks>
    [HttpGet("{id:int}/required-artifact-types")]
    [ProducesResponseType<ApiResponse<RoundRequiredArtifactTypesDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<RoundRequiredArtifactTypesDto>>> GetRequiredArtifactTypes(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetRoundRequiredArtifactTypesQuery(id), cancellationToken));

    /// <summary>
    /// FR-ACD-04 [v1.1] · Thay CẢ tập tài liệu bắt buộc của mốc. Chỉ tag đang hoạt động.
    /// </summary>
    /// <remarks>
    /// Tập này quyết định <c>Submissions.IsIncomplete</c> tại <c>LockAt</c> (FR-EVD-05), nên nó
    /// chỉ sửa được khi mốc còn <c>Draft</c>/<c>SlotRegistration</c> ⚠ SRS §5.4 #6.
    /// Lỗi: VALIDATION_FAILED · ARTIFACT_TYPE_INACTIVE · ROUND_NOT_CONFIGURABLE · ROUND_CLOSED ·
    /// FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPut("{id:int}/required-artifact-types")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<RoundDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<RoundDto>>> ReplaceRequiredArtifactTypes(
        int id,
        [FromBody] ReplaceRequiredArtifactTypesRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ReplaceRoundRequiredArtifactTypesCommand(
            id, request.ArtifactTypeCodes ?? []);

        return Payload(await sender.Send(command, cancellationToken));
    }

    // ── FR-ACD-08 · Vòng đời mốc ─────────────────────────────────────────────────

    /// <summary>
    /// FR-ACD-08 · Kiểm TRƯỚC điều kiện chuyển trạng thái. KHÔNG chuyển gì.
    /// </summary>
    /// <remarks>
    /// Trả về các bước đi được từ trạng thái hiện tại, mỗi bước kèm danh sách điều kiện. Mục có
    /// <c>status = Deferred</c> là điều kiện CHƯA KIỂM ĐƯỢC vì thuộc module SCH hoặc TRI chưa hiện
    /// thực — chúng không chặn bước chuyển, và <c>pendingFunction</c> nói FR nào sẽ cấp dữ liệu.
    /// Lỗi: FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpGet("{id:int}/transitions/preflight")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<RoundTransitionPreflightDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<RoundTransitionPreflightDto>>> PreflightTransition(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new PreflightRoundTransitionQuery(id), cancellationToken));

    /// <summary>
    /// FR-ACD-08 · Chuyển trạng thái mốc. KHÔNG nhảy cóc; quay lui chỉ
    /// <c>SlotRegistration → Draft</c> và phải có lý do.
    /// </summary>
    /// <remarks>
    /// Ba lý do từ chối có ba mã riêng: <c>423 ROUND_CLOSED</c> (mốc đã khoá sổ),
    /// <c>409 TRANSITION_NOT_ALLOWED</c> (nhảy cóc), và
    /// <c>409 TRANSITION_PRECONDITIONS_NOT_MET</c> kèm <c>blockers</c> liệt kê mục còn thiếu.
    /// Lỗi: VALIDATION_FAILED · ROUND_CLOSED · TRANSITION_NOT_ALLOWED ·
    /// TRANSITION_PRECONDITIONS_NOT_MET · FORBIDDEN_ROLE · NOT_FOUND.
    /// </remarks>
    [HttpPost("{id:int}/transitions")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<RoundTransitionResultDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<RoundTransitionResultDto>>> Transition(
        int id,
        [FromBody] TransitionRoundRequest request,
        CancellationToken cancellationToken)
    {
        var command = new TransitionRoundCommand(id, request.To ?? string.Empty, request.Reason);

        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>
    /// FR-RPT-01 · Bảng tiến độ của một mốc: slot, bộ minh chứng, quan sát, xung đột, quyết định,
    /// kết luận (<c>SCR-27</c>).
    /// </summary>
    /// <remarks>
    /// Chỉ <c>ProgramManager</c> — <c>SCR-27</c> trong bảng Screen Authorization chỉ có một dấu X.
    /// Không có lớp 2 của <c>NFR-05</c>, và đó là đúng: bảng tiến độ là cái nhìn toàn mốc, không
    /// thuộc nhóm hay hội đồng nào, nên không có phân công nào để kiểm.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpGet("{id:int}/progress")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<RoundProgressDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<RoundProgressDto>>> GetProgress(
        int id, CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetRoundProgressQuery(id), cancellationToken));
}
