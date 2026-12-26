using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Triangulation.Commands;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.Triangulation.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// TRI · Ma trận truy vết, chốt xung đột, gợi ý kết luận và ma trận điểm
/// (<c>docs/api/tri.md</c>, FR-TRI-02…05, FR-TRI-13).
/// </summary>
/// <remarks>
/// <para>
/// <b>Ba luật của module, và cả ba được ép ở backend</b> (SRS §3.12): không bình quân ba trụ ·
/// giá trị External thắng khi các nguồn đồng thuận (BR-33) · hội đồng không chọn kết luận tốt hơn
/// gợi ý (BR-28). Luật thứ ba sống ở <c>DecisionWriteGuard</c> và thuộc
/// <see cref="DecisionsController"/>.
/// </para>
/// <para>
/// <b>Cột Industry bị che với thành viên hội đồng tới khi khoá đánh giá</b> (BR-31) — ô vẫn được
/// trả ra với <c>masked = true</c> để họ biết có một trụ sẽ hiện sau đó.
/// </para>
/// <para>
/// <c>FR-TRI-01</c>, <c>FR-TRI-02</c> phần tính lại và <c>FR-TRI-10</c> <b>không có endpoint</b>:
/// chúng là hai job nền (tính lại mỗi 5 phút, theo dõi hạn sửa mỗi 15 phút).
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class TriangulationController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-TRI-03 · Ma trận truy vết của một lượt: nhận định × nguồn.</summary>
    /// <remarks>
    /// Thành viên hội đồng, GVHD của nhóm, Program Manager và Admin đọc được; <b>sinh viên thì không</b>
    /// (SCR-42, BR-23), vì ma trận mang đánh giá của GVHD và điểm OGA của cả nhóm. Cột
    /// Industry bị che theo BR-31, và mỗi ô mang sẵn tham chiếu minh chứng (NFR-14). <b>PM không hướng
    /// dẫn nhóm thì cột Internal bị che</b> (SCR-35), trừ khi họ ngồi hội đồng của lượt.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Lượt review.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("review-sessions/{id:int}/triangulation-matrix")]
    [Authorize(Roles = $"{RoleNames.Lecturer},{RoleNames.ProgramManager},{RoleNames.Admin}")]
    [ProducesResponseType<ApiResponse<TriangulationMatrixDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TriangulationMatrixDto>>> GetMatrix(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetTriangulationMatrixQuery(id), cancellationToken));

    /// <summary>FR-TRI-02 · Kết quả nhận định đã gộp của một lượt, kèm phiên bản thuật toán.</summary>
    /// <remarks>
    /// Rẻ hơn ma trận nhiều: dùng cho dashboard và cho nút gửi duyệt, nơi chỉ cần biết còn bao
    /// nhiêu xung đột. PM không phụ trách nhóm không nhận kết quả lấy từ trụ Internal (SCR-35);
    /// sinh viên không đọc được (SCR-42).
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Lượt review.</param>
    /// <param name="status">
    /// Lọc theo <c>Pending</c> · <c>SingleSource</c> · <c>Consistent</c> · <c>Conflict</c> ·
    /// <c>Resolved</c>.
    /// </param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("review-sessions/{id:int}/claim-results")]
    [Authorize(Roles = $"{RoleNames.Lecturer},{RoleNames.ProgramManager},{RoleNames.Admin}")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ClaimResultDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ClaimResultDto>>>> GetClaimResults(
        int id,
        [FromQuery] string? status,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetClaimResultsQuery(id, status), cancellationToken));

    /// <summary>FR-TRI-04 · Hội đồng chốt giá trị cuối của một nhận định đang xung đột.</summary>
    /// <remarks>
    /// <b>Chỉ SAU khi lượt khoá đánh giá</b> (BR-31), và giá trị chốt phải nằm trong khoảng các
    /// trụ đã ghi (BR-41): hội đồng chọn GIỮA các bằng chứng, không đưa thêm một giá trị thứ tư.
    /// Ghi chú là BẮT BUỘC — cặp giá trị trước/sau mà không có lý do thì không giải thích được gì.
    /// Lỗi: CLAIM_RESULT_NOT_IN_CONFLICT · RESOLUTION_VALUE_OUT_OF_RANGE · CLAIM_VALUE_INVALID ·
    /// CONFLICT · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT ·
    /// FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    /// <param name="id">Kết quả nhận định đang ở <c>Conflict</c>.</param>
    /// <param name="request">Giá trị chốt và lý do.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("claim-results/{id:int}/resolve")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<ClaimResultDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ClaimResultDto>>> ResolveConflict(
        int id,
        [FromBody] ResolveClaimConflictRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ResolveClaimConflictCommand(
                id,
                request.RowVersion,
                request.Level,
                request.YesNo,
                request.Number,
                request.Note),
            cancellationToken));

    /// <summary>FR-TRI-05 · Kết luận GỢI Ý của nhóm và của từng sinh viên.</summary>
    /// <remarks>
    /// Chỉ mốc <c>outcomeMode = ClaimCeiling</c> (BR-27), và chỉ thành viên hội đồng của lượt: gợi
    /// ý nói trước kết quả của nhóm, nên sinh viên không được thấy nó trước khi công bố (BR-23).
    /// Response kèm danh sách nhận định bắt buộc chưa chốt và cờ <c>unsettledBlocksApproval</c> —
    /// ở Review 1 và Review 2 đó chỉ là cảnh báo (BR-32).
    /// Lỗi: OUTCOME_MODE_NOT_CLAIM_CEILING · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Lượt review.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("review-sessions/{id:int}/suggested-outcome")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<SuggestedOutcomeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<SuggestedOutcomeDto>>> GetSuggestedOutcome(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetSuggestedOutcomeQuery(id), cancellationToken));

    /// <summary>FR-TRI-13 · Ma trận điểm của một lượt, đã lọc theo người gọi.</summary>
    /// <remarks>
    /// Chỉ mốc <c>outcomeMode = ScoreMatrix</c> và chỉ SAU khi khoá đánh giá — FR-TRI-13 nói rõ
    /// <i>"so that scores are not anchored on tool evidence"</i>. Trước khi buổi đóng, mỗi thành
    /// viên chỉ thấy điểm của chính mình; Chủ tịch thấy cả ma trận.
    /// Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT ·
    /// FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    /// <param name="id">Lượt review.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("review-sessions/{id:int}/defense-scores")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<DefenseScoreMatrixDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DefenseScoreMatrixDto>>> GetDefenseScores(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetDefenseScoresQuery(id), cancellationToken));

    /// <summary>FR-TRI-13 · Nhập hoặc sửa điểm của CHÍNH người gọi.</summary>
    /// <remarks>
    /// <c>scoredByUserId</c> lấy từ access token, không từ body: một field trong body nghĩa là một
    /// thành viên ghi được điểm thay người khác.
    /// Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · DEFENSE_SCORE_OUT_OF_RANGE ·
    /// SCORE_COMPONENT_NOT_IN_FRAMEWORK · SCORE_COMPONENT_SCOPE_MISMATCH · VALIDATION_FAILED ·
    /// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    /// <param name="id">Lượt review.</param>
    /// <param name="request">Các ô điểm.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPut("review-sessions/{id:int}/defense-scores")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<DefenseScoreMatrixDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DefenseScoreMatrixDto>>> SaveDefenseScores(
        int id,
        [FromBody] SaveDefenseScoresRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new SaveDefenseScoresCommand(id, request.Scores), cancellationToken));

    /// <summary>FR-TRI-13 · Điểm tổng hợp của một lượt, kèm phiên bản công thức.</summary>
    /// <remarks>
    /// Hẹp hơn đường đọc ma trận: chỉ Chủ tịch và Program Manager, vì tổng hợp cho thấy kết quả
    /// cuối của từng sinh viên trước khi quyết định được công bố.
    /// Lỗi: OUTCOME_MODE_NOT_SCORE_MATRIX · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT ·
    /// FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    /// <param name="id">Lượt review.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("review-sessions/{id:int}/defense-scores/aggregate")]
    [Authorize(Roles = $"{RoleNames.Lecturer},{RoleNames.ProgramManager}")]
    [ProducesResponseType<ApiResponse<DefenseScoreAggregateDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DefenseScoreAggregateDto>>> GetDefenseScoreAggregate(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetDefenseScoreAggregateQuery(id), cancellationToken));
}

/// <summary>Body của <c>POST /claim-results/{id}/resolve</c>.</summary>
/// <param name="RowVersion">Phiên bản đang nhìn — chặn việc ghi đè lần chốt của người khác.</param>
/// <param name="Level">Mức, chỉ với nhận định <c>Level</c>.</param>
/// <param name="YesNo">Có/không, chỉ với nhận định <c>YesNo</c>.</param>
/// <param name="Number">Giá trị số, chỉ với nhận định <c>Number</c>.</param>
/// <param name="Note">Lý do chốt — BẮT BUỘC (FR-TRI-04).</param>
public sealed record ResolveClaimConflictRequest(
    int RowVersion,
    string? Level,
    bool? YesNo,
    decimal? Number,
    string Note);

/// <summary>Body của <c>PUT /review-sessions/{id}/defense-scores</c>.</summary>
/// <param name="Scores">Các ô điểm của chính người gọi.</param>
public sealed record SaveDefenseScoresRequest(IReadOnlyList<DefenseScoreInput> Scores);
