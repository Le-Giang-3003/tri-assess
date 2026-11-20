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
/// TRI · Chuyển hạng mục trượt sang mốc bảo vệ lần hai (<c>docs/api/tri.md</c>, FR-TRI-14).
/// </summary>
/// <remarks>
/// <para>
/// <b>Council 2 không có tiêu chí riêng.</b> Nó đánh giá lại ĐÚNG các hạng mục đã trượt, theo
/// khung của mốc NGUỒN — mỗi dòng mang theo <c>sourceFrameworkId</c> và phiên bản của nó, đọc qua
/// quyết định nguồn.
/// </para>
/// <para>
/// <b>Chuỗi minh chứng được GIỮ, không chép</b>: hồ sơ Council 2 đọc lại bộ minh chứng đã niêm
/// phong của mốc nguồn, và niêm phong cũ không bao giờ được mở (BR-19).
/// </para>
/// <para>
/// ⚠ Report 3 §5.4 #7 còn mở: Council 2 nhận hạng mục từ HAI mốc nguồn trong khi
/// <c>AssessmentRounds.SourceRoundId</c> chỉ trỏ MỘT. Hiện thực không dựa vào cột đó — mỗi hạng
/// mục mang <c>sourceDecisionId</c> riêng, nên khi GVHD chốt thì không phải đổi schema.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/rounds/{roundId:int}")]
[Authorize]
public sealed class CarryOversController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-TRI-14 · Các ứng viên CHƯA chuyển sang Council 2, lọc theo lý do.</summary>
    /// <remarks>
    /// Quét các quyết định ĐÃ CÔNG BỐ của cùng kỳ và tìm hai nguồn hợp lệ: kết luận
    /// <c>RetakeDefense2</c> ở Council 1.1, và kết quả <c>RetakeDefense2</c> theo ma trận điểm ở
    /// Council 1.2. Dòng đã chuyển rồi vẫn hiện ra với <c>alreadyTransferred = true</c> — bỏ hẳn
    /// sẽ làm Program Manager không biết nó đã được xử lý hay chưa bao giờ xuất hiện.
    /// Lỗi: ROUND_NOT_SECOND_DEFENSE · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="roundId">Mốc Council 2 sẽ nhận.</param>
    /// <param name="reason">
    /// Lọc theo <c>EligibilityRetake</c> · <c>DefenseRetake</c> · <c>FailedRevisionFollowUp</c>.
    /// </param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("carry-over-candidates")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CarryOverCandidateDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CarryOverCandidateDto>>>> GetCandidates(
        int roundId,
        [FromQuery] string? reason,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(
            new ListCarryOverCandidatesQuery(roundId, reason), cancellationToken));

    /// <summary>FR-TRI-14 · Các hạng mục ĐÃ chuyển sang một mốc Council 2.</summary>
    /// <remarks>
    /// Program Manager quản danh sách; hội đồng của mốc Council 2 cũng đọc được để biết họ đánh
    /// giá lại những gì.
    /// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="roundId">Mốc Council 2.</param>
    /// <param name="status">
    /// Lọc theo <c>Pending</c> · <c>Scheduled</c> · <c>Resolved</c> · <c>Failed</c>.
    /// </param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpGet("carry-overs")]
    [Authorize(Roles = $"{RoleNames.ProgramManager},{RoleNames.Lecturer}")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CarryOverDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CarryOverDto>>>> List(
        int roundId,
        [FromQuery] string? status,
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new ListCarryOversQuery(roundId, status), cancellationToken));

    /// <summary>FR-TRI-14 · Chuyển các hạng mục trượt sang mốc Council 2.</summary>
    /// <remarks>
    /// Chỉ <c>ProgramManager</c>: chuyển hạng mục là quyết định vận hành của chương trình, không
    /// phải của một hội đồng cụ thể. Nguồn phải là một quyết định ĐÃ CÔNG BỐ — trước khi công bố
    /// thì kết luận còn sửa được. Trạng thái ban đầu là <c>Pending</c>, hoặc <c>Scheduled</c> nếu
    /// nhóm đã có lượt ở mốc đích. Nhóm và GVHD được thông báo.
    /// Lỗi: ROUND_NOT_SECOND_DEFENSE · SOURCE_DECISION_NOT_PUBLISHED ·
    /// CARRY_OVER_ALREADY_EXISTS · VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.
    /// </remarks>
    /// <param name="roundId">Mốc Council 2 nhận hạng mục.</param>
    /// <param name="request">Các hạng mục cần chuyển.</param>
    /// <param name="cancellationToken">Token huỷ.</param>
    [HttpPost("carry-overs")]
    [Authorize(Roles = RoleNames.ProgramManager)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CarryOverDto>>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CarryOverDto>>>> Create(
        int roundId,
        [FromBody] CreateCarryOversRequest request,
        CancellationToken cancellationToken)
    {
        var carryOvers = await sender.Send(
            new CreateCarryOversCommand(roundId, request.Items), cancellationToken);

        return CreatedPayload($"/api/v1/rounds/{roundId}/carry-overs", carryOvers);
    }
}

/// <summary>Body của <c>POST /rounds/{roundId}/carry-overs</c>.</summary>
/// <param name="Items">Các hạng mục Program Manager chọn chuyển.</param>
public sealed record CreateCarryOversRequest(IReadOnlyList<CarryOverInput> Items);
