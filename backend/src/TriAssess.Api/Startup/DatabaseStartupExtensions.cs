using Microsoft.EntityFrameworkCore;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Api.Startup;

/// <summary>Việc phải làm với database lúc khởi động.</summary>
public static class DatabaseStartupExtensions
{
    /// <summary>
    /// Áp migration và seed dữ liệu tối thiểu, CHỈ ở môi trường Development.
    /// </summary>
    /// <remarks>
    /// Ở Staging và Production, migration được chạy có kiểm soát bằng
    /// <c>dotnet ef database update</c> trong bước deploy. Tự migrate lúc khởi động ở đó là cách
    /// dễ mất dữ liệu nhất khi nhiều instance cùng khởi động.
    /// </remarks>
    public static async Task ApplyMigrationsAndSeedAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;

        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<WebApplication>>();

        try
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Database.MigrateAsync();

            var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
            await seeder.SeedAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Không áp được migration hoặc seed. Kiểm ConnectionStrings:Default trong "
                + "appsettings.Development.json — xem CLAUDE.md §0.2.");
            throw;
        }
    }
}
