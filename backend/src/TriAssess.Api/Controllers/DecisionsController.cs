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
/// TRI · Quyết định mốc, mục cần xử lý và bảng điểm (<c>docs/api/tri.md</c>, FR-TRI-06…09,
/// FR-TRI-11…13).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là nơi BR-28 được ép</b>: hội đồng chọn kết luận BẰNG hoặc XẤU HƠN gợi ý, không bao giờ
/// tốt hơn — SRS §3.12 nói nguyên văn <i>"enforced by the backend"</i>. Phép kiểm sống ở
/// <c>DecisionWriteGuard</c>, cùng với BR-32 (nhận định bắt buộc chưa chốt) và BR-35 (kết luận
/// sinh viên không tốt hơn kết luận nhóm).
/// </para>
/// <para>
/// <b>Vòng đời <c>Draft → PendingApproval → Approved → Published</c> không có đường đi ngược từ
/// <c>Published</c></b>: một quyết định đã công bố là bản ghi cuối. Kết luận đổi được về sau chỉ
/// qua <c>effectiveOutcome</c> (BR-30, job FR-TRI-10) hoặc qua một mốc Council 2 riêng (FR-TRI-14).
/// </para>
/// <para>
/// <b>Sinh viên chỉ thấy quyết định ĐÃ CÔNG BỐ</b> (BR-23), và quyết định chưa công bố trả
/// <c>404</c> với họ — biết rằng "đang có một quyết định nhưng bạn chưa được xem" đã là một phần
/// thông tin về kết quả.
/// </para>
/// <para>
/// <b>Hai action khai template TUYỆT ĐỐI, nằm ngoài prefix của class</b>: <c>GET</c> và
/// <c>POST /api/v1/review-sessions/{id}/decision</c> (FR-TRI-06). Tạo một quyết định phải đi qua
/// LƯỢT vì lúc đó quyết định chưa có id — cùng khuôn với <c>POST /decisions/{id}/action-items</c>
/// ở dưới. Chúng ở lại đây chứ không sang <c>ReviewSessionsController</c>,
/// <c>CouncilSessionController</c> hay <c>TriangulationController</c> (ba class còn lại cũng phục
/// vụ <c>review-sessions</c>): cả mười action ở đây ghi <c>MilestoneDecisions</c> qua cùng một
/// <c>DecisionWriteGuard</c>, tách ra là tách luôn chỗ ép BR-28. Precedent của template tuyệt đối:
/// <c>FrameworksController</c> (<c>/api/v1/framework-codes/{code}/history</c>).
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/decisions")]
[Authorize]
public sealed class DecisionsController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-TRI-06 · Quyết định của một lượt review.</summary>
    /// <remarks>
    /// Thành viên hội đồng, GVHD, Program Manager đọc mọi trạng thái; sinh viên của nhóm chỉ đọc
    /// được sau khi công bố (BR-23), và <c>studentOutcomes</c> chỉ có dòng của chính họ (SCR-57).
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="id">Lượt review.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("/api/v1/review-sessions/{id:int}/decision")]
    [ProducesResponseType<ApiResponse<DecisionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DecisionDto>>> GetDecision(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetDecisionQuery(id), cancellationToken));

    /// <summary>FR-TRI-06 · Tạo nháp quyết định cho một lượt review.</summary>
    /// <remarks>
    /// Nháp được tạo với gợi ý đã tính sẵn (FR-TRI-05) và biên bản đã ghép từ các dòng biên bản
    /// kèm tên tác giả (FR-OBS-11). Ở mốc không ra kết luận thì mọi cột kết luận trống và BR-28
    /// không áp.
    /// Lỗi: DECISION_ALREADY_EXISTS · CONFLICT · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Lượt review.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("/api/v1/review-sessions/{id:int}/decision")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<DecisionDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DecisionDto>>> CreateDecision(
        int id,
        CancellationToken cancellationToken)
    {
        var decision = await sender.Send(new CreateDecisionDraftCommand(id), cancellationToken);

        return CreatedPayload($"/api/v1/review-sessions/{id}/decision", decision);
    }

    /// <summary>FR-TRI-06 · Điền hoặc sửa nháp quyết định.</summary>
    /// <remarks>
    /// <b>Chỗ BR-28 chặn.</b> Kết luận tốt hơn gợi ý bị từ chối; xấu hơn thì phải có lý do; kết
    /// luận của từng sinh viên không được tốt hơn kết luận của nhóm (BR-35). Gợi ý được đọc LẠI từ
    /// dữ liệu hiện tại, không dùng giá trị đã lưu ở nháp.
    /// Lỗi: DECISION_NOT_EDITABLE · OUTCOME_BETTER_THAN_SUGGESTED · OUTCOME_NOTE_REQUIRED ·
    /// STUDENT_OUTCOME_BETTER_THAN_TEAM · REVISION_PLAN_REQUIRED ·
    /// OUTCOME_MODE_NOT_CLAIM_CEILING · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Quyết định đang ở <c>Draft</c>.</param>
    /// <param name="request">Kết luận của nhóm và của từng sinh viên.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<DecisionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DecisionDto>>> UpdateDecision(
        int id,
        [FromBody] UpdateDecisionRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new UpdateDecisionDraftCommand(
                id,
                request.FinalOutcome,
                request.OutcomeNote,
                request.RevisionDueAt,
                request.StudentOutcomes ?? []),
            cancellationToken));

    /// <summary>FR-TRI-06 · Gửi quyết định cho hội đồng duyệt.</summary>
    /// <remarks>
    /// <b>Chỗ BR-32 chặn</b>: ở mốc ràng buộc, còn nhận định bắt buộc ở <c>Pending</c> hoặc
    /// <c>Conflict</c> thì không gửi duyệt được; ở Review 1 và Review 2 đó chỉ là cảnh báo. Ở mốc
    /// ma trận điểm còn phải đủ điểm của MỌI thành viên hội đồng (MSG-TRI-05). Gửi duyệt lại sau
    /// một lần từ chối bắt đầu từ bảng chữ ký TRỐNG (BR-09).
    /// Lỗi: DECISION_NOT_EDITABLE · MANDATORY_CLAIMS_UNSETTLED · STUDENT_OUTCOMES_INCOMPLETE ·
    /// REVISION_PLAN_REQUIRED · DEFENSE_SCORES_INCOMPLETE · PASS_THRESHOLD_NOT_CONFIGURED ·
    /// ROUND_CRITERIA_NOT_CONFIGURED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Quyết định đang ở <c>Draft</c>.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("{id:int}/submit-for-approval")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<DecisionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DecisionDto>>> SubmitForApproval(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new SubmitDecisionForApprovalCommand(id), cancellationToken));

    /// <summary>FR-TRI-08 · Duyệt quyết định.</summary>
    /// <remarks>
    /// Quyết định thành <c>Approved</c> khi MỌI thành viên hội đồng đã duyệt (BR-09) — không phải
    /// khi Chủ tịch duyệt, và không theo đa số.
    /// Lỗi: DECISION_STATUS_INVALID · DECISION_ALREADY_SIGNED · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Quyết định đang ở <c>PendingApproval</c>.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<DecisionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DecisionDto>>> Approve(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new SignDecisionCommand(id, Approve: true, Comment: null), cancellationToken));

    /// <summary>FR-TRI-08 · Từ chối quyết định kèm nhận xét.</summary>
    /// <remarks>
    /// Một lần từ chối XOÁ SẠCH mọi chữ ký và trả quyết định về <c>Draft</c>: một chữ ký là chữ ký
    /// trên MỘT nội dung cụ thể. Nhận xét là BẮT BUỘC — nó là thứ duy nhất nói cho hội đồng biết
    /// phải sửa gì.
    /// Lỗi: DECISION_STATUS_INVALID · REJECTION_COMMENT_REQUIRED · VALIDATION_FAILED ·
    /// NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Quyết định đang ở <c>PendingApproval</c>.</param>
    /// <param name="request">Nhận xét.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<DecisionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DecisionDto>>> Reject(
        int id,
        [FromBody] RejectDecisionRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new SignDecisionCommand(id, Approve: false, request.Comment), cancellationToken));

    /// <summary>FR-TRI-09 · Công bố quyết định.</summary>
    /// <remarks>
    /// Thao tác KHÔNG hoàn lại. Nó đặt kết luận hiệu lực, (ở mốc ma trận điểm) chụp bảng điểm và
    /// kết quả từng sinh viên, (ở Review 2) chốt danh sách demo workflow (FR-REG-09), khép các
    /// hạng mục Council 2 đã xử lý, rồi thông báo cho nhóm. Công bố muộn hơn hạn của mốc vẫn thành
    /// công nhưng cảnh báo Program Manager (BR-29).
    /// Lỗi: DECISION_STATUS_INVALID · PASS_THRESHOLD_NOT_CONFIGURED ·
    /// ROUND_CRITERIA_NOT_CONFIGURED · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Quyết định đang ở <c>Approved</c>.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("{id:int}/publish")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<DecisionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DecisionDto>>> Publish(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new PublishDecisionCommand(id), cancellationToken));

    /// <summary>FR-TRI-09 · Biên bản và bảng yêu cầu chỉnh sửa của một quyết định.</summary>
    /// <remarks>
    /// Trả văn bản đã dựng để frontend hiện và in; sinh viên chỉ đọc được sau khi công bố (BR-23).
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="id">Quyết định.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("{id:int}/minutes-document")]
    [ProducesResponseType<ApiResponse<DecisionDocumentDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DecisionDocumentDto>>> GetMinutesDocument(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetDecisionDocumentQuery(id), cancellationToken));

    /// <summary>FR-TRI-13 · Bảng điểm của một quyết định đã công bố.</summary>
    /// <remarks>
    /// Đọc từ bảng điểm ĐÃ CHỤP lúc công bố, không tính lại — nhờ vậy con số trên tay sinh viên và
    /// con số trong hệ thống là một. Sinh viên chỉ thấy điểm của CHÍNH MÌNH, và không thấy từng
    /// thành viên hội đồng đã cho bao nhiêu (BR-23).
    /// Lỗi: DECISION_STATUS_INVALID · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="id">Quyết định đã công bố.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("{id:int}/score-sheet")]
    [ProducesResponseType<ApiResponse<DefenseScoreAggregateDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DefenseScoreAggregateDto>>> GetScoreSheet(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetScoreSheetQuery(id), cancellationToken));

    /// <summary>FR-TRI-09 · Tải biên bản và bảng yêu cầu chỉnh sửa ra tệp Word.</summary>
    /// <remarks>
    /// Cùng dữ liệu và cùng quyền với <c>GET /decisions/{id}/minutes-document</c>. Trả TỆP nên không
    /// có envelope. Quyết định chưa công bố thì tệp ghi rõ là chưa có hiệu lực.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="id">Quyết định.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("{id:int}/minutes-document/file")]
    [Produces("application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadMinutesDocument(int id, CancellationToken cancellationToken)
    {
        var file = await sender.Send(new ExportDecisionDocumentQuery(id), cancellationToken);

        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>FR-TRI-13 · Tải phiếu điểm của một quyết định đã công bố ra tệp Excel.</summary>
    /// <remarks>
    /// Cùng dữ liệu và cùng quyền với <c>GET /decisions/{id}/score-sheet</c>: tệp của sinh viên chỉ
    /// có dòng của chính họ (BR-23). Trả TỆP nên không có envelope.
    /// Lỗi: DECISION_STATUS_INVALID · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="id">Quyết định đã công bố.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("{id:int}/score-sheet/file")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DownloadScoreSheet(int id, CancellationToken cancellationToken)
    {
        var file = await sender.Send(new ExportScoreSheetQuery(id), cancellationToken);

        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>FR-TRI-07 · Thêm một mục cần xử lý vào nháp quyết định.</summary>
    /// <remarks>
    /// Mã của mục do server sinh (<c>AI-01</c>, <c>AI-02</c>…): nó là khoá nghiệp vụ cùng quyết
    /// định, nên để client chọn nghĩa là hai người thêm mục cùng lúc sẽ đụng khoá. Chỉ mục
    /// <c>Mandatory</c> quyết định kết quả theo dõi hạn sửa (BR-30).
    /// Lỗi: DECISION_NOT_EDITABLE · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_ASSIGNMENT.
    /// </remarks>
    /// <param name="id">Quyết định đang ở <c>Draft</c>.</param>
    /// <param name="request">Nội dung mục.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("{id:int}/action-items")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<ActionItemDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ActionItemDto>>> CreateActionItem(
        int id,
        [FromBody] CreateActionItemRequest request,
        CancellationToken cancellationToken)
    {
        var item = await sender.Send(
            new CreateActionItemCommand(
                id,
                request.Priority,
                request.Title,
                request.Description,
                request.ClaimDefinitionId,
                request.DueAt),
            cancellationToken);

        return CreatedPayload($"/api/v1/action-items/{item.Id}", item);
    }
}

/// <summary>Body của <c>PATCH /decisions/{id}</c>.</summary>
/// <param name="FinalOutcome">Kết luận của nhóm; không được tốt hơn gợi ý (BR-28).</param>
/// <param name="OutcomeNote">Lý do, BẮT BUỘC khi chọn xấu hơn gợi ý.</param>
/// <param name="RevisionDueAt">Hạn sửa, BẮT BUỘC với <c>PassWithRevisions</c>.</param>
/// <param name="StudentOutcomes">Kết luận của từng sinh viên; bỏ trống thì không sửa ai.</param>
public sealed record UpdateDecisionRequest(
    string? FinalOutcome,
    string? OutcomeNote,
    DateTime? RevisionDueAt,
    IReadOnlyList<StudentOutcomeInput>? StudentOutcomes);

/// <summary>Body của <c>POST /decisions/{id}/reject</c>.</summary>
/// <param name="Comment">Nhận xét — BẮT BUỘC (FR-TRI-08).</param>
public sealed record RejectDecisionRequest(string? Comment);

/// <summary>Body của <c>POST /decisions/{id}/action-items</c>.</summary>
/// <param name="Priority"><c>Mandatory</c> hoặc <c>Recommended</c>.</param>
/// <param name="Title">Nội dung ngắn.</param>
/// <param name="Description">Chi tiết.</param>
/// <param name="ClaimDefinitionId">Nhận định liên quan; bỏ trống khi không thuộc nhận định nào.</param>
/// <param name="DueAt">Hạn riêng; bỏ trống thì theo hạn sửa của quyết định.</param>
public sealed record CreateActionItemRequest(
    string Priority,
    string Title,
    string? Description,
    int? ClaimDefinitionId,
    DateTime? DueAt);
