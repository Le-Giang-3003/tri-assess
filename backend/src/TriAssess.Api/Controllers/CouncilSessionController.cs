using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using TriAssess.Api.Contracts;
using TriAssess.Application.Observations.Commands;
using TriAssess.Application.Observations.Common;
using TriAssess.Application.Observations.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// OBS · Mọi thứ diễn ra TRONG một lượt review — đánh giá External, demo, lỗi demo, điểm danh,
/// vòng đời buổi và biên bản (<c>docs/api/obs.md</c>, FR-OBS-04…07, 10, 11).
/// </summary>
/// <remarks>
/// <para>
/// <b>Mọi endpoint ở đây là <c>Lecturer +council(session)</c></b> — lớp 1 ở đây, lớp 2 ở
/// <see cref="ObservationAccess"/> qua <c>IAssignmentGuard.EnsureCouncilMemberOfSessionAsync</c>.
/// Guard trả về VAI chứ không <c>bool</c>, vì ba quy tắc hỏi <i>ở vai nào</i>: ai điều khiển buổi
/// (FR-OBS-10), ai sửa được dòng biên bản của người khác (FR-OBS-11), và
/// <c>actedByCouncilRole</c> của response.
/// </para>
/// <para>
/// <b>Thứ tự ba thao tác vòng đời không đảo được</b> (FR-OBS-10): mở → khoá đánh giá → đóng. Khoá
/// là mốc chụp <c>initialValue</c> và mở bằng chứng Industry (BR-31); đóng cần đã điểm danh và đã
/// khoá. Buổi đã đóng KHÔNG mở lại được.
/// </para>
/// <para>
/// ⚠ Biên bản ở đây là đường REST; <b>kênh realtime (SignalR) chưa hiện thực</b>, nên client phải
/// tự nạp lại để thấy dòng của người khác và ngưỡng 2 giây của <c>NFR-03</c> chưa đạt. Mọi đường
/// GHI vẫn đi qua REST theo đúng thiết kế (<c>docs/api/planned-endpoints.md</c>).
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/review-sessions/{reviewSessionId:int}")]
[Authorize(Roles = RoleNames.Lecturer)]
public sealed class CouncilSessionController(ISender sender) : ApiControllerBase
{
    // ── FR-OBS-04 · đánh giá trụ External ───────────────────────────────────────

    /// <summary>FR-OBS-04 · Biểu mẫu đánh giá trụ External, kèm bằng chứng Industry nếu đã tới lúc.</summary>
    /// <remarks>
    /// <b>Cùng URL trả hai hình dạng cho hai nhóm người</b> (BR-31): thành viên hội đồng chưa khoá
    /// đánh giá nhận <c>industryEvidence = null</c> và <c>isIndustryVisible = false</c>; GVHD và
    /// PM luôn nhận đầy đủ. <c>null</c> khác mảng rỗng — rỗng là "công cụ chưa tìm thấy gì".
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpGet("external-judgments")]
    [Authorize]
    [ProducesResponseType<ApiResponse<ExternalJudgmentSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ExternalJudgmentSetDto>>> GetExternalJudgments(
        int reviewSessionId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetExternalJudgmentsQuery(reviewSessionId), cancellationToken));

    /// <summary>FR-OBS-04 · Hội đồng ghi đánh giá trụ External.</summary>
    /// <remarks>
    /// Ghi được cả trước và sau khi khoá, nhưng hai bên khác nhau: trước khi khoá là ghi tự do,
    /// <b>sau khi khoá mỗi lần đổi giá trị phải kèm ghi chú</b> và <c>initialValue</c> được giữ
    /// nguyên — đó là dữ liệu của RQ2.
    /// Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · CLAIM_NOT_IN_ROUND_FRAMEWORK · CLAIM_VALUE_INVALID ·
    /// CLAIM_STUDENT_SCOPE_MISMATCH · JUDGMENT_NOTE_REQUIRED · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPut("external-judgments")]
    [ProducesResponseType<ApiResponse<ExternalJudgmentSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ExternalJudgmentSetDto>>> ReplaceExternalJudgments(
        int reviewSessionId,
        [FromBody] ReplaceJudgmentsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceExternalJudgmentsCommand(reviewSessionId, request.Claims ?? []),
            cancellationToken));

    // ── FR-OBS-05 · kết quả demo ────────────────────────────────────────────────

    /// <summary>FR-OBS-05 · Kết quả demo của lượt, kèm ba use case được chọn kiểm transaction.</summary>
    /// <remarks>
    /// <c>transactionCheckUseCaseIds</c> CỐ ĐỊNH cho một lượt: nhóm không đoán trước được, nhưng
    /// hai phản biện của cùng buổi luôn thấy cùng một bộ ba.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpGet("demo-results")]
    [Authorize]
    [ProducesResponseType<ApiResponse<DemoResultSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DemoResultSetDto>>> GetDemoResults(
        int reviewSessionId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetDemoResultsQuery(reviewSessionId), cancellationToken));

    /// <summary>FR-OBS-05 · Hội đồng ghi kết quả demo theo workflow và theo use case.</summary>
    /// <remarks>
    /// <b>Lệch SHA KHÔNG bị chặn</b> (BR-42): response trả <c>isCommitMismatch</c> để hội đồng hỏi
    /// nhóm, nhưng họ vẫn phải ghi được thứ họ thấy.
    /// Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM ·
    /// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPut("demo-results")]
    [ProducesResponseType<ApiResponse<DemoResultSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DemoResultSetDto>>> ReplaceDemoResults(
        int reviewSessionId,
        [FromBody] ReplaceDemoResultsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceDemoResultsCommand(
                reviewSessionId,
                request.DemoBuildSha,
                request.Workflows ?? [],
                request.UseCases ?? []),
            cancellationToken));

    // ── FR-OBS-06 · lỗi demo ────────────────────────────────────────────────────

    /// <summary>FR-OBS-06 · Danh sách lỗi demo, kèm số đếm nuôi <c>B3</c> và <c>B4</c>.</summary>
    /// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</remarks>
    [HttpGet("demo-issues")]
    [Authorize]
    [ProducesResponseType<ApiResponse<DemoIssueSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DemoIssueSetDto>>> ListDemoIssues(
        int reviewSessionId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListDemoIssuesQuery(reviewSessionId), cancellationToken));

    /// <summary>FR-OBS-06 · Ghi một lỗi phát hiện trong buổi demo.</summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM ·
    /// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · CONFLICT.
    /// </remarks>
    [HttpPost("demo-issues")]
    [ProducesResponseType<ApiResponse<DemoIssueDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DemoIssueDto>>> CreateDemoIssue(
        int reviewSessionId,
        [FromBody] DemoIssueRequest request,
        CancellationToken cancellationToken)
    {
        var issue = await sender.Send(
            new CreateDemoIssueCommand(
                reviewSessionId,
                request.Severity ?? string.Empty,
                request.Title ?? string.Empty,
                request.StepsToReproduce,
                request.ScreenshotStorageKey,
                request.WorkflowId),
            cancellationToken);

        return CreatedPayload($"/api/v1/review-sessions/{reviewSessionId}/demo-issues", issue);
    }

    /// <summary>FR-OBS-06 · Sửa một lỗi demo đã ghi.</summary>
    /// <remarks>
    /// Mọi thành viên hội đồng của lượt sửa được, không chỉ người đã ghi — một buổi demo diễn ra
    /// nhanh, và nâng mức độ một lỗi sau khi thấy nó lặp lại là chuyện thường.
    /// Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · DEMO_TARGET_NOT_IN_TEAM ·
    /// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPatch("demo-issues/{issueId:int}")]
    [ProducesResponseType<ApiResponse<DemoIssueDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DemoIssueDto>>> UpdateDemoIssue(
        int reviewSessionId,
        int issueId,
        [FromBody] DemoIssueRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new UpdateDemoIssueCommand(
                issueId,
                request.Severity ?? string.Empty,
                request.Title ?? string.Empty,
                request.StepsToReproduce,
                request.ScreenshotStorageKey,
                request.WorkflowId),
            cancellationToken));

    /// <summary>FR-OBS-06 · Xoá một lỗi demo ghi nhầm.</summary>
    /// <remarks>
    /// Xoá CỨNG, khác dòng biên bản: một lỗi ghi nhầm chưa bao giờ là phán định, và giữ nó lại sẽ
    /// làm số đếm của <c>B3</c>/<c>B4</c> sai. Nội dung vẫn còn trong <c>AuditLogs</c> (NFR-13).
    /// Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpDelete("demo-issues/{issueId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteDemoIssue(
        int reviewSessionId,
        int issueId,
        CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteDemoIssueCommand(issueId), cancellationToken);

        return NoContent();
    }

    // ── FR-OBS-07 · điểm danh ───────────────────────────────────────────────────

    /// <summary>FR-OBS-07 · Điểm danh của lượt; <c>isComplete</c> là điều kiện đóng buổi.</summary>
    /// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</remarks>
    [HttpGet("attendance")]
    [Authorize]
    [ProducesResponseType<ApiResponse<AttendanceSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<AttendanceSetDto>>> GetAttendance(
        int reviewSessionId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetAttendanceQuery(reviewSessionId), cancellationToken));

    /// <summary>FR-OBS-07 · Hội đồng điểm danh.</summary>
    /// <remarks>
    /// Lý do vắng là TUỲ CHỌN — vắng không lý do vẫn phải ghi nhận được, vì đó chính là thông tin
    /// hội đồng cần.
    /// Lỗi: VALIDATION_FAILED · REVIEW_SESSION_NOT_IN_PROGRESS · ATTENDANCE_STUDENT_NOT_IN_TEAM ·
    /// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPut("attendance")]
    [ProducesResponseType<ApiResponse<AttendanceSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<AttendanceSetDto>>> ReplaceAttendance(
        int reviewSessionId,
        [FromBody] ReplaceAttendanceRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReplaceAttendanceCommand(reviewSessionId, request.Rows ?? []), cancellationToken));

    // ── FR-OBS-10 · vòng đời buổi ───────────────────────────────────────────────

    /// <summary>FR-OBS-10 · Mở buổi review.</summary>
    /// <remarks>
    /// Yêu cầu bộ minh chứng đã NIÊM PHONG (BR-19). Ở mốc có vai Chủ tịch thì chỉ Chủ tịch mở
    /// được; ở Review 1 và Review 2 thì mọi thành viên hội đồng.
    /// Lỗi: REVIEW_SESSION_NOT_OPENABLE · SUBMISSION_NOT_SEALED · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPost("open")]
    [ProducesResponseType<ApiResponse<ReviewSessionStateDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ReviewSessionStateDto>>> Open(
        int reviewSessionId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new OpenReviewSessionCommand(reviewSessionId), cancellationToken));

    /// <summary>FR-OBS-10 · Khoá đánh giá ban đầu của hội đồng.</summary>
    /// <remarks>
    /// <b>Thao tác quan trọng nhất của module, và nó chỉ xảy ra MỘT LẦN.</b> Nó ghi mốc khoá, chụp
    /// <c>initialValue</c> của mọi quan sát External, rồi MỚI mở bằng chứng Industry (BR-31). Sau
    /// khi gọi, client nạp lại ma trận, dashboard Analytics và kết quả AI.
    /// Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · JUDGMENTS_ALREADY_LOCKED · NOT_FOUND ·
    /// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPost("lock-judgments")]
    [ProducesResponseType<ApiResponse<ReviewSessionStateDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ReviewSessionStateDto>>> LockJudgments(
        int reviewSessionId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new LockJudgmentsCommand(reviewSessionId), cancellationToken));

    /// <summary>FR-OBS-10 · Đóng buổi review.</summary>
    /// <remarks>
    /// Yêu cầu đã điểm danh đủ nhóm và đã khoá đánh giá. <b>Buổi đã đóng KHÔNG mở lại được</b> —
    /// frontend nên hỏi lại trước khi gọi.
    /// Lỗi: REVIEW_SESSION_NOT_IN_PROGRESS · JUDGMENTS_NOT_LOCKED · ATTENDANCE_INCOMPLETE ·
    /// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPost("close")]
    [ProducesResponseType<ApiResponse<ReviewSessionStateDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ReviewSessionStateDto>>> Close(
        int reviewSessionId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new CloseReviewSessionCommand(reviewSessionId), cancellationToken));

    // ── FR-OBS-11 · biên bản ────────────────────────────────────────────────────

    /// <summary>FR-OBS-11 · Biên bản của lượt — danh sách DÒNG có thứ tự.</summary>
    /// <remarks>
    /// Mỗi dòng mang <c>rowVersion</c> để gửi lại qua <c>If-Match</c> khi sửa, và <c>canEdit</c>
    /// tính sẵn ở server theo vai của người đọc.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpGet("minutes")]
    [ProducesResponseType<ApiResponse<MinuteSetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<MinuteSetDto>>> GetMinutes(
        int reviewSessionId,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetMinutesQuery(reviewSessionId), cancellationToken));

    /// <summary>FR-OBS-11 · Thêm một dòng biên bản.</summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · MINUTES_READ_ONLY · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT · CONFLICT.
    /// </remarks>
    [HttpPost("minutes")]
    [ProducesResponseType<ApiResponse<MinuteEntryDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<MinuteEntryDto>>> AddMinuteEntry(
        int reviewSessionId,
        [FromBody] MinuteEntryRequest request,
        CancellationToken cancellationToken)
    {
        var entry = await sender.Send(
            new AddMinuteEntryCommand(reviewSessionId, request.Content ?? string.Empty),
            cancellationToken);

        return CreatedPayload($"/api/v1/minutes/{entry.Id}", entry);
    }
}

/// <summary>
/// OBS · Sửa và xoá MỘT dòng biên bản (<c>docs/api/obs.md</c>, FR-OBS-11).
/// </summary>
/// <remarks>
/// <para>
/// Tách khỏi <see cref="CouncilSessionController"/> vì tài nguyên ở đây là <b>dòng</b>, không phải
/// lượt: id của dòng đã xác định lượt, nên bắt client gửi lại <c>reviewSessionId</c> trong đường
/// dẫn chỉ tạo ra một cách để hai giá trị mâu thuẫn nhau.
/// </para>
/// <para>
/// <b><c>If-Match</c> là BẮT BUỘC ở cả hai thao tác.</b> Nhiều thành viên hội đồng ghi cùng lúc,
/// nên không có nó thì không phân biệt được "sửa trên bản mới nhất" với "ghi đè bản của người
/// khác" — thiếu header thì <c>428</c>, lệch phiên bản thì <c>409</c> kèm nội dung hiện hành.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/minutes")]
[Authorize(Roles = RoleNames.Lecturer)]
public sealed class MinutesController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-OBS-11 · Sửa nội dung một dòng biên bản.</summary>
    /// <remarks>
    /// Tác giả sửa dòng của mình; Chủ tịch và Thư ký sửa được mọi dòng, và mỗi lần như vậy được
    /// ghi lại ở <c>lastEditedByUserId</c> — quyền đó không được là quyền vô hình.
    /// Lỗi: VALIDATION_FAILED · PRECONDITION_REQUIRED · MINUTE_ENTRY_CONFLICT · MINUTES_READ_ONLY ·
    /// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpPatch("{entryId:int}")]
    [ProducesResponseType<ApiResponse<MinuteEntryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<ActionResult<ApiResponse<MinuteEntryDto>>> UpdateMinuteEntry(
        int entryId,
        [FromBody] MinuteEntryRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new UpdateMinuteEntryCommand(entryId, request.Content ?? string.Empty, ReadIfMatch()),
            cancellationToken));

    /// <summary>FR-OBS-11 · Xoá MỀM một dòng biên bản.</summary>
    /// <remarks>
    /// Xoá mềm vì một dòng đã bị người khác đọc trong buổi không được biến mất khỏi dấu vết
    /// (Report 4 §2, NFR-13).
    /// Lỗi: PRECONDITION_REQUIRED · MINUTE_ENTRY_CONFLICT · MINUTES_READ_ONLY · NOT_FOUND ·
    /// FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    [HttpDelete("{entryId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> DeleteMinuteEntry(
        int entryId,
        CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteMinuteEntryCommand(entryId, ReadIfMatch()), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Đọc <c>rowVersion</c> từ header <c>If-Match</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Đây là xử lý HÌNH DẠNG HTTP, không phải quyết định nghiệp vụ (CLAUDE.md §2.4): handler nhận
    /// một <c>int?</c> và không biết gì về header. Thiếu hoặc sai dạng đều trả <c>null</c>, và
    /// handler biến nó thành <c>428 PRECONDITION_REQUIRED</c> — một header sai dạng cũng là
    /// "không có điều kiện hợp lệ".
    /// </para>
    /// <para>
    /// Chấp nhận cả dạng có nháy kép (<c>"3"</c>) lẫn không, vì RFC 7232 định nghĩa ETag có nháy
    /// còn nhiều client HTTP gửi giá trị trần.
    /// </para>
    /// </remarks>
    private int? ReadIfMatch()
    {
        var raw = Request.Headers[HeaderNames.IfMatch].ToString();

        if (string.IsNullOrWhiteSpace(raw)) return null;

        return int.TryParse(raw.Trim().Trim('"', 'W', '/'), out var rowVersion) ? rowVersion : null;
    }
}
