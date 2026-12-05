using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Academic.Queries;
using TriAssess.Application.Common.Models;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>
/// ACD · Tra cứu người để phân công — docs/api/acd.md (FR-ACD-03 bổ trợ).
/// </summary>
/// <remarks>
/// Tách khỏi <c>/users</c> có chủ ý. <c>/users</c> là danh bạ QUẢN TRỊ của Admin: nó trả role,
/// trạng thái tài khoản, GitHub username. Picker của PM chỉ cần đủ để chọn một người, nên
/// endpoint này trả bốn field <c>{ id, fullName, email, code }</c> và không mở thêm gì — mở rộng
/// nó là cấp cho PM một phần danh bạ quản trị mà <c>/users</c> đang chặn bằng lớp 1.
/// </remarks>
[ApiController]
[Route("api/v1/people-lookup")]
[Authorize(Roles = RoleNames.ProgramManager)]
public sealed class PeopleLookupController(ISender sender) : ApiControllerBase
{
    /// <summary>FR-ACD-03 · Tìm sinh viên hoặc giảng viên theo tên, email hoặc mã hồ sơ.</summary>
    /// <remarks>
    /// Chỉ tài khoản đang hoạt động và có đúng loại hồ sơ (<c>kind</c>). Trả TỐI ĐA 10 dòng, sắp
    /// theo tên rồi ID — không phân trang, vì đây là picker gõ-để-tìm chứ không phải danh sách:
    /// gõ thêm ký tự là cách thu hẹp, không phải lật trang. Không khớp thì <c>data</c> là mảng
    /// rỗng, KHÔNG phải 404.
    /// Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.
    /// </remarks>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PersonOption>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PersonOption>>>> Find(
        [FromQuery] string q, [FromQuery] string kind, CancellationToken cancellationToken)
    {
        return Payload(await sender.Send(new FindPeopleQuery(q, kind), cancellationToken));
    }
}
