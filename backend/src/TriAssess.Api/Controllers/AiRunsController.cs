using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.AiAssessment.Commands;
using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.AiAssessment.Queries;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// AI · AI Assessment — tư vấn, chạy trên bộ minh chứng đã niêm phong, mọi nhận xét do người chốt
/// (<c>docs/api/ai.md</c>, FR-AI-01…05).
/// </summary>
/// <remarks>
/// <para>
/// <b>Hai nhóm người dùng chịu hai luật khác nhau</b>, và đó là cốt lõi của mô hình
/// blind-then-reveal: GVHD đọc kết quả ngay sau khi chạy (trụ Internal của họ đã đóng ở niêm
/// phong — BR-40), còn thành viên hội đồng chỉ thấy <c>status</c> tới khi lượt khoá đánh giá
/// (BR-31). Phép kiểm đó sống ở <see cref="AiAccess"/>, không ở controller.
/// </para>
/// <para>
/// <c>FR-AI-02</c> và <c>FR-AI-03</c> phần thực thi <b>không có endpoint</b>: chúng chạy trong
/// <c>AiRunService</c> ở hàng đợi nền. Ở đây chỉ có đường kích hoạt và các đường đọc.
/// </para>
/// <para>
/// <b>Một lần chạy lỗi KHÔNG phải lỗi HTTP.</b> Run về <c>Failed</c> kèm lý do, quan sát Industry
/// thành <i>thiếu bằng chứng</i>, và nhận định vẫn được đối chiếu bằng các nguồn còn lại (BR-34,
/// MSG-AI-01). Vì vậy không endpoint nào ở đây trả <c>503</c>.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class AiRunsController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// FR-AI-01 · Kích hoạt một lần chạy AI trên bộ minh chứng đã niêm phong.
    /// </summary>
    /// <remarks>
    /// GVHD của nhóm hoặc thành viên hội đồng của lượt. Trả <c>202</c> và chạy nền — một lời gọi
    /// LLM mất hàng chục giây tới vài phút. Một lần chạy <c>Succeeded</c> cùng model và cùng phiên
    /// bản prompt được DÙNG LẠI (<c>reused = true</c>) trừ khi gửi <c>forceRerun</c>.
    /// Lỗi: AI_DISABLED_FOR_TERM · AI_PROVIDER_NOT_CONFIGURED · AI_SUBMISSION_NOT_SEALED ·
    /// AI_RUN_IN_PROGRESS · AI_BUDGET_EXCEEDED · AI_NO_CHECKS_IN_FRAMEWORK · NOT_FOUND ·
    /// FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="id">Bộ minh chứng.</param>
    /// <param name="request">Tuỳ chọn chạy lại.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("submissions/{id:int}/ai-runs")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<AiRunDto>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<AiRunDto>>> TriggerRun(
        int id,
        [FromBody] TriggerAiRunRequest? request,
        CancellationToken cancellationToken) =>
        AcceptedPayload(await sender.Send(
            new TriggerAiRunCommand(id, request?.ForceRerun ?? false), cancellationToken));

    /// <summary>
    /// FR-AI-01 · Các lần chạy của một bộ minh chứng, mới nhất trước.
    /// </summary>
    /// <remarks>
    /// Thành viên hội đồng ĐƯỢC đọc danh sách này trước khi khoá đánh giá: nó chỉ mang trạng thái,
    /// không mang kết quả nào (BR-31), và họ cần biết kết quả đã sẵn sàng chưa khi buổi bắt đầu.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="id">Bộ minh chứng.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("submissions/{id:int}/ai-runs")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<AiRunDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AiRunDto>>>> ListRuns(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListAiRunsQuery(id), cancellationToken));

    /// <summary>FR-AI-01 · Trạng thái của một lần chạy.</summary>
    /// <remarks>
    /// Đường mà frontend poll sau khi nhận <c>202</c>.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="id">Lần chạy.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("ai-runs/{id:int}")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<AiRunDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<AiRunDto>>> GetRun(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetAiRunQuery(id), cancellationToken));

    /// <summary>
    /// FR-AI-02 · Kết quả nhận định của một lần chạy, kèm lý do, độ tự tin và vị trí minh chứng.
    /// </summary>
    /// <remarks>
    /// <b>Bị BR-31 che</b>: thành viên hội đồng nhận <c>403 FORBIDDEN_BEFORE_JUDGMENT_LOCK</c> tới
    /// khi lượt của nhóm khoá đánh giá. GVHD đọc được ngay. Mỗi dòng mang nhãn
    /// <c>isAiGenerated</c> (NFR-15).
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    /// <param name="id">Lần chạy.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("ai-runs/{id:int}/claim-results")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<AiClaimResultDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AiClaimResultDto>>>> GetClaimResults(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetAiClaimResultsQuery(id), cancellationToken));

    /// <summary>FR-AI-05 · "AI đã làm gì": dữ liệu đã gửi, kiểm được hỏi hoặc bị bỏ, và kết luận code từng use case.</summary>
    /// <remarks>
    /// Bị BR-31 che giống endpoint kết quả nhận định: nó tiết lộ kết luận của AI về từng use case.
    /// Chỉ trả mã và cờ, không trả nội dung tài liệu hay đường dẫn code.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    /// <param name="id">Lần chạy.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("ai-runs/{id:int}/process")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<AiRunProcessDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<AiRunProcessDto>>> GetProcess(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetAiRunProcessQuery(id), cancellationToken));

    /// <summary>FR-AI-03 · Nhận xét của một lần chạy, nặng trước.</summary>
    /// <remarks>
    /// Bị BR-31 che giống endpoint kết quả nhận định.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    /// <param name="id">Lần chạy.</param>
    /// <param name="status">Lọc theo <c>Open</c> · <c>Confirmed</c> · <c>Dismissed</c>.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("ai-runs/{id:int}/findings")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<AiFindingDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AiFindingDto>>>> GetFindings(
        int id,
        [FromQuery] string? status,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetAiFindingsQuery(id, status), cancellationToken));

    /// <summary>FR-AI-04 · Xác nhận một nhận xét của AI.</summary>
    /// <remarks>
    /// <b>Đây là vòng người-chốt mà cả mô hình AI đứng trên</b>: tỉ lệ nhận xét được xác nhận trên
    /// tổng số đã xét là số đo độ chính xác của NFR-22. Một lần đã xét thì không xét lại.
    /// Lỗi: AI_FINDING_ALREADY_REVIEWED · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    /// <param name="id">Nhận xét.</param>
    /// <param name="request">Ghi chú tuỳ chọn.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("ai-findings/{id:int}/confirm")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<AiFindingDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<AiFindingDto>>> ConfirmFinding(
        int id,
        [FromBody] ReviewAiFindingRequest? request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReviewAiFindingCommand(id, Confirm: true, request?.Note), cancellationToken));

    /// <summary>FR-AI-04 · Bỏ qua một nhận xét của AI.</summary>
    /// <remarks>
    /// Ghi chú KHÔNG bắt buộc, khác với việc từ chối một trả lời (FR-TRI-12): bỏ qua một nhận xét
    /// tư vấn không hạ kết luận của ai, nên bắt ghi chú mỗi lần sẽ làm người dùng bỏ hẳn việc xét
    /// và NFR-22 mất dữ liệu.
    /// Lỗi: AI_FINDING_ALREADY_REVIEWED · NOT_FOUND · FORBIDDEN_ROLE ·
    /// FORBIDDEN_BEFORE_JUDGMENT_LOCK.
    /// </remarks>
    /// <param name="id">Nhận xét.</param>
    /// <param name="request">Ghi chú tuỳ chọn.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("ai-findings/{id:int}/dismiss")]
    [Authorize(Roles = RoleNames.Lecturer)]
    [ProducesResponseType<ApiResponse<AiFindingDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<AiFindingDto>>> DismissFinding(
        int id,
        [FromBody] ReviewAiFindingRequest? request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ReviewAiFindingCommand(id, Confirm: false, request?.Note), cancellationToken));

    /// <summary>FR-AI-05 · Cấu hình AI của một kỳ, kèm danh sách dữ liệu được gửi.</summary>
    /// <remarks>
    /// Chỉ <c>Admin</c>: bật AI là quyết định về việc gửi dữ liệu ra một dịch vụ ngoài, không phải
    /// một tham số học vụ — FR-AI-05 cột Actor ghi <c>ADM</c>.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="id">Kỳ.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("terms/{id:int}/ai-settings")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType<ApiResponse<TermAiSettingsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TermAiSettingsDto>>> GetTermAiSettings(
        int id,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetTermAiSettingsQuery(id), cancellationToken));

    /// <summary>FR-AI-05 · Bật hoặc tắt AI cho một kỳ.</summary>
    /// <remarks>
    /// Tắt AI KHÔNG xoá gì: các lần chạy đã có vẫn đọc được vì chúng là bằng chứng của một đợt
    /// chấm đã xảy ra. Hệ quả là quan sát Industry do AI cung cấp thành <i>thiếu bằng chứng</i> ở
    /// những lần tính sau (BR-34).
    /// Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="id">Kỳ.</param>
    /// <param name="request">Công tắc.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPut("terms/{id:int}/ai-settings")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType<ApiResponse<TermAiSettingsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TermAiSettingsDto>>> UpdateTermAiSettings(
        int id,
        [FromBody] UpdateTermAiSettingsRequest request,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new UpdateTermAiSettingsCommand(id, request.AiEnabled), cancellationToken));
}

/// <summary>Body của <c>POST /submissions/{id}/ai-runs</c>.</summary>
/// <param name="ForceRerun">
/// Chạy mới dù đã có một lần chạy dùng lại được (FR-AI-01 <i>"unless a rerun is forced"</i>).
/// </param>
public sealed record TriggerAiRunRequest(bool ForceRerun = false);

/// <summary>Body của <c>POST /ai-findings/{id}/confirm</c> và <c>/dismiss</c>.</summary>
/// <param name="Note">Ghi chú của người xét; tuỳ chọn ở cả hai hướng.</param>
public sealed record ReviewAiFindingRequest(string? Note);

/// <summary>Body của <c>PUT /terms/{id}/ai-settings</c>.</summary>
/// <param name="AiEnabled">Bật hoặc tắt AI cho kỳ.</param>
public sealed record UpdateTermAiSettingsRequest(bool AiEnabled);
