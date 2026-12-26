using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Observations.Commands;
using TriAssess.Application.Observations.Common;
using TriAssess.Application.Observations.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// OBS · Ghi nhận theo NHÓM và MỐC — trụ Internal, bảng đóng góp, điểm OGA, hồ sơ minh chứng và
/// điều kiện cá nhân (<c>docs/api/obs.md</c>, FR-OBS-01, 02, 03, 08, 09).
/// </summary>
/// <remarks>
/// <para>
/// <b>Module này có ba chủ sở hữu khác nhau trên ba nhóm endpoint</b>, và đó là chỗ dễ sai nhất
/// của phân quyền hai lớp: đánh giá Internal và điểm OGA là của <c>Lecturer +supervisor(team)</c>,
/// còn bảng đóng góp là của <c>Student +leader(team)</c> (BR-05). Lớp 1 ở đây, lớp 2 ở
/// <see cref="ObservationAccess"/>.
/// </para>
/// <para>
/// Đường ĐỌC mở hơn đường ghi: thành viên nhóm, GVHD, thành viên hội đồng của lượt và Admin.
/// <b>Sinh viên chỉ đọc bảng đóng góp và điều kiện CỦA MÌNH; PM chỉ đọc bảng đóng góp</b>. Đánh giá
/// Internal, bảng điểm OGA (SCR-35) và hồ sơ minh chứng (SCR-41) chặn cả hai ở lớp 1.
/// </para>
/// <para>
/// Endpoint của một LƯỢT REVIEW (đánh giá External, demo, điểm danh, biên bản, vòng đời buổi) nằm
/// ở <see cref="CouncilSessionController"/>: chúng gắn với lượt, không gắn với nhóm-mốc.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class ObservationsController(ISender sender) : ApiControllerBase
{
    // ── FR-OBS-01 · đánh giá trụ Internal ───────────────────────────────────────

    /// <summary>FR-OBS-01 · Biểu mẫu đánh giá trụ Internal của một nhóm ở một mốc.</summary>
    /// <remarks>
    /// Biểu mẫu do KHUNG của mốc quyết định, nên ô chưa ghi vẫn trả về với <c>status = null</c> —
    /// người ghi cần thấy mình còn thiếu nhận định nào.
    /// <b>Sinh viên và PM KHÔNG đọc được</b>, kể cả sinh viên của chính nhóm đó (SCR-35). PM kiêm GVHD
    /// của nhóm thì đọc bằng tư cách GVHD.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpGet("rounds/{roundId:int}/teams/{teamId:int}/internal-judgments")]
    [Authorize(Roles = $"{RoleNames.Lecturer},{RoleNames.Admin}")]
    [ProducesResponseType<ApiResponse<InternalJudgmentSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<InternalJudgmentSetDto>>> GetInternalJudgments(
        int roundId,
        int teamId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetInternalJudgmentsQuery(roundId, teamId), cancellationToken));

    /// <summary>FR-OBS-01 · GVHD ghi đánh giá trụ Internal.</summary>
    /// <remarks>
    /// <b>Chỉ đọc sau khi bộ minh chứng được niêm phong</b> (BR-40) — lúc đó trả
    /// <c>423 OBSERVATION_SEALED</c>, không phải <c>403</c>: người gọi vẫn đúng vai, chỉ là dữ
    /// liệu đã đóng.
    /// Tỉ lệ dự họp làm <c>S2</c> mới không đạt thì sinh viên đó và GVHD nhận thông báo (FR-OBS-09).
    /// Lỗi: VALIDATION_FAILED · OBSERVATION_SEALED · CLAIM_NOT_IN_ROUND_FRAMEWORK ·
    /// CLAIM_VALUE_INVALID · CLAIM_STUDENT_SCOPE_MISMATCH · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPut("rounds/{roundId:int}/teams/{teamId:int}/internal-judgments")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<InternalJudgmentSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<InternalJudgmentSetDto>>> ReplaceInternalJudgments(
        int roundId,
        int teamId,
        [FromBody] ReplaceJudgmentsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceInternalJudgmentsCommand(roundId, teamId, request.Claims ?? []),
            cancellationToken));

    // ── FR-OBS-02 · bảng đóng góp ───────────────────────────────────────────────

    /// <summary>FR-OBS-02 · Bảng đóng góp nhóm đã khai cho một mốc.</summary>
    /// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</remarks>
    [HttpGet("rounds/{roundId:int}/teams/{teamId:int}/contributions")]
    [ProducesResponseType<ApiResponse<ContributionSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ContributionSetDto>>> GetContributions(
        int roundId,
        int teamId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetContributionsQuery(roundId, teamId), cancellationToken));

    /// <summary>FR-OBS-02 · Leader khai lại CẢ bảng đóng góp.</summary>
    /// <remarks>
    /// Tổng tỉ lệ phải bằng 100 và bảng phải phủ đúng danh sách thành viên. Thay cả bảng chứ không
    /// từng dòng, vì sửa lẻ sẽ để bảng ở trạng thái tổng ≠ 100 giữa hai request.
    /// Lỗi: VALIDATION_FAILED · OBSERVATION_SEALED · CONTRIBUTION_MEMBERS_MISMATCH · NOT_FOUND ·
    /// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPut("rounds/{roundId:int}/teams/{teamId:int}/contributions")]
    [Authorize(Roles = RoleNames.Student)]
    [ProducesResponseType<ApiResponse<ContributionSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<ContributionSetDto>>> ReplaceContributions(
        int roundId,
        int teamId,
        [FromBody] ReplaceContributionsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceContributionsCommand(roundId, teamId, request.Rows ?? []), cancellationToken));

    /// <summary>FR-OBS-01 · GVHD xác nhận bảng đóng góp của nhóm.</summary>
    /// <remarks>
    /// Bảng tổng khác 100 bị từ chối: nhận định <c>C4</c> so tỉ lệ khai với tỉ lệ commit thật, nên
    /// một tổng sai làm mẫu số của phép so sai.
    /// Lỗi: OBSERVATION_SEALED · CONTRIBUTION_SHARE_SUM_INVALID · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPost("rounds/{roundId:int}/teams/{teamId:int}/contributions/confirm")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<ContributionSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<ContributionSetDto>>> ConfirmContributions(
        int roundId,
        int teamId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ConfirmContributionsCommand(roundId, teamId), cancellationToken));

    // ── FR-OBS-03 · điểm OGA ────────────────────────────────────────────────────

    /// <summary>FR-OBS-03 · Điểm OGA của một nhóm, kèm OGA hiện tại và cảnh báo dưới điểm sàn.</summary>
    /// <remarks>
    /// Không gắn mốc: điểm OGA là của cả KỲ. Response nói rõ phần nào đã khoá và vì buổi nào.
    /// <b>Sinh viên và PM KHÔNG đọc được</b> (SCR-35): bảng này mang điểm của cả nhóm.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpGet("teams/{teamId:int}/oga-scores")]
    [Authorize(Roles = $"{RoleNames.Lecturer},{RoleNames.Admin}")]
    [ProducesResponseType<ApiResponse<OgaScoreSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<OgaScoreSetDto>>> GetOgaScores(
        int teamId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetOgaScoresQuery(teamId), cancellationToken));

    /// <summary>FR-OBS-03 · GVHD nhập điểm OGA.</summary>
    /// <remarks>
    /// <b>Khoá của điểm OGA KHÁC niêm phong</b>: báo cáo 1–6 sửa được tới khi buổi Hội đồng 1.1
    /// của nhóm bắt đầu, báo cáo 7 tới khi buổi Hội đồng 1.2 bắt đầu. Gửi một điểm thuộc phần đã
    /// khoá thì CẢ request bị từ chối, không phải chỉ bỏ qua điểm đó.
    /// Điểm làm <c>A3</c> hoặc <c>S1</c> mới không đạt thì sinh viên đó và GVHD nhận thông báo
    /// (FR-OBS-09).
    /// Lỗi: VALIDATION_FAILED · OGA_COMPONENTS_NOT_CONFIGURED · OGA_COMPONENT_NOT_IN_TERM ·
    /// OGA_SCORES_LOCKED · ATTENDANCE_STUDENT_NOT_IN_TEAM · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPut("teams/{teamId:int}/oga-scores")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<OgaScoreSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ApiResponse<OgaScoreSetDto>>> ReplaceOgaScores(
        int teamId,
        [FromBody] ReplaceOgaScoresRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceOgaScoresCommand(teamId, request.Scores ?? []), cancellationToken));

    // ── FR-OBS-08, 09 · hồ sơ minh chứng và điều kiện cá nhân ───────────────────

    /// <summary>FR-OBS-08 · Hồ sơ minh chứng của một bộ đã niêm phong.</summary>
    /// <remarks>
    /// <b>Phần Industry bị CHE với thành viên hội đồng tới khi họ khoá đánh giá</b> (BR-31):
    /// <c>industry = null</c> và <c>isIndustryMasked = true</c>. Họ vẫn nhận hồ sơ — chặn cả hồ sơ
    /// sẽ làm họ không chuẩn bị được buổi.
    /// <b>Sinh viên KHÔNG đọc được</b>, kể cả hồ sơ của chính nhóm mình: nó mang phát hiện của AI
    /// và quan sát đã chốt, thứ họ chỉ được thấy sau khi quyết định công bố (BR-23).
    /// <b>PM KHÔNG đọc được</b> (SCR-41): hồ sơ mang cả đánh giá Internal và OGA của nhóm.
    /// Lỗi: DOSSIER_NOT_AVAILABLE · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpGet("submissions/{submissionId:int}/dossier")]
    [Authorize(Roles = $"{RoleNames.Lecturer},{RoleNames.Admin}")]
    [ProducesResponseType<ApiResponse<EvidenceDossierDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<EvidenceDossierDto>>> GetDossier(
        int submissionId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetEvidenceDossierQuery(submissionId), cancellationToken));

    /// <summary>FR-OBS-09 · Điều kiện cá nhân <c>A3</c>, <c>S1</c>, <c>S2</c> của từng sinh viên.</summary>
    /// <remarks>
    /// Kết quả là CẢNH BÁO, không phải phán định (BR-39): sinh viên không đạt vẫn dự Hội đồng 1.1.
    /// Mỗi điều kiện có ba kết quả — đạt, không đạt, và <c>null</c> khi chưa đủ dữ liệu.
    /// <b>Sinh viên chỉ nhận dòng của chính mình</b>, kể cả leader; các vai khác nhận cả nhóm. PM
    /// KHÔNG gọi được (SCR-35).
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpGet("rounds/{roundId:int}/teams/{teamId:int}/individual-eligibility")]
    [Authorize(Roles = $"{RoleNames.Student},{RoleNames.Lecturer},{RoleNames.Admin}")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<IndividualEligibilityDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<IndividualEligibilityDto>>>>
        GetIndividualEligibility(
            int roundId,
            int teamId,
            CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new GetIndividualEligibilityQuery(roundId, teamId), cancellationToken));
}
