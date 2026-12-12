using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace TriAssess.Api.DevTools;

/// <summary>
/// ⚠ DEV-ONLY. Nối bộ công cụ vào ứng dụng. Gỡ bộ công cụ = xoá thư mục này và hai dòng gọi
/// <see cref="AddTriAssessDevTools"/> / <see cref="WarnIfDevToolsEnabled"/> ở <c>Program.cs</c>.
/// </summary>
public static class DevToolsSetup
{
    /// <summary>⚠ DEV-ONLY. Đọc section <c>DevTools</c> và ẩn <c>/api/v1/dev/*</c> khỏi Swagger khi tắt.</summary>
    public static IServiceCollection AddTriAssessDevTools(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<DevToolsOptions>(configuration.GetSection(DevToolsOptions.SectionName));

        // ConfigureSwaggerGen chứ không sửa SwaggerSetup: cả phần nối Swagger của bộ công cụ cũng
        // nằm trong thư mục này, nên gỡ đi không để lại dấu vết ở file nào khác.
        services.ConfigureSwaggerGen(options => options.DocumentFilter<DevToolsDocumentFilter>());

        return services;
    }

    /// <summary>
    /// ⚠ DEV-ONLY. In một cảnh báo lúc khởi động khi bộ công cụ đang BẬT, để không ai chạy một
    /// bản có nó mà không biết.
    /// </summary>
    public static WebApplication WarnIfDevToolsEnabled(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<DevToolsOptions>>().Value;

        if (!options.Enabled || app.Environment.IsProduction()) return app;

        app.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("TriAssess.DevTools")
            .LogWarning(
                "⚠ DevTools ĐANG BẬT: /api/v1/dev/* cho Admin xoá và sửa trực tiếp mọi bảng, "
                + "KHÔNG qua quy tắc nghiệp vụ. Chỉ dùng trên máy dev. "
                + "Gỡ trước khi nộp — docs/dev-only-crud-endpoints.md.");

        return app;
    }
}

/// <summary>
/// ⚠ DEV-ONLY. Gỡ <c>/api/v1/dev/*</c> khỏi mô tả OpenAPI khi bộ công cụ tắt, để Swagger và mọi
/// client sinh từ OpenAPI chỉ thấy đúng bề mặt API của đặc tả.
/// </summary>
internal sealed class DevToolsDocumentFilter(
    IOptions<DevToolsOptions> options,
    IHostEnvironment environment) : IDocumentFilter
{
    private const string Prefix = "/api/v1/dev";

    public void Apply(OpenApiDocument document, DocumentFilterContext context)
    {
        if (options.Value.Enabled && !environment.IsProduction()) return;

        foreach (var path in document.Paths.Keys
                     .Where(key => key.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
                     .ToList())
        {
            document.Paths.Remove(path);
        }
    }
}
