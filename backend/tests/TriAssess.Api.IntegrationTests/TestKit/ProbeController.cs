using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.IntegrationTests.TestKit;

/// <summary>
/// Endpoint CHỈ TỒN TẠI TRONG TEST, nạp qua <c>AddApplicationPart</c> ở
/// <see cref="TriAssessApiFactory"/>.
/// </summary>
/// <remarks>
/// Module AUTH không có endpoint nào giới hạn account role, nhưng thứ tự các lớp phân quyền
/// (api doc §2.1) phải được khoá lại NGAY — trước khi module USR thêm endpoint Admin đầu tiên.
/// Endpoint này không có logic gì; nó chỉ cho pipeline thật một chỗ để chạy qua.
/// </remarks>
[ApiController]
[Route("api/v1/__probe")]
public sealed class ProbeController : ControllerBase
{
    /// <summary>Lớp [3] — cần account role <c>Admin</c>, chịu đủ lớp [1] và [2].</summary>
    [HttpGet("admin-only")]
    [Authorize(Roles = RoleNames.Admin)]
    public IActionResult AdminOnly() => Ok(new { ok = true });
}
