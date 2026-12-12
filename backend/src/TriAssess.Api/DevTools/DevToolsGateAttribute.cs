using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace TriAssess.Api.DevTools;

/// <summary>
/// ⚠ DEV-ONLY. Cửa duy nhất của bộ công cụ: chưa bật <c>DevTools:Enabled</c>, hoặc đang chạy
/// Production, thì action trả <c>404</c> — không phải <c>403</c>.
/// </summary>
/// <remarks>
/// Trả 404 chứ không 403 là có chủ ý: một endpoint ngoài đặc tả thì tốt nhất là KHÔNG tồn tại
/// dưới mắt người gọi. 403 sẽ nói cho người lạ biết là có một bề mặt API khác đang ngủ.
/// Kiểm Production ở đây là rào chắn thứ hai, độc lập với cấu hình — người vận hành copy nhầm
/// một file appsettings có <c>Enabled: true</c> sang production vẫn không mở được gì.
/// </remarks>
public sealed class DevToolsGateAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var services = context.HttpContext.RequestServices;
        var environment = services.GetRequiredService<IHostEnvironment>();
        var options = services.GetRequiredService<IOptions<DevToolsOptions>>().Value;

        if (!options.Enabled || environment.IsProduction())
        {
            context.Result = new NotFoundResult();
            return;
        }

        await next();
    }
}
