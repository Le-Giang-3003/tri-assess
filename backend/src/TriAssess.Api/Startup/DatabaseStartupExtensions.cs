using Microsoft.EntityFrameworkCore;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Api.Startup;

/// <summary>Việc phải làm với database lúc khởi động.</summary>
public static class DatabaseStartupExtensions
{
    /// <summary>
    /// Tự động kiểm tra và áp dụng migration (nếu có migration chưa áp dụng) kèm seed dữ liệu tối thiểu.
    /// Mặc định chạy ở môi trường Development hoặc khi cấu hình Database:AutoMigrate = true.
    /// </summary>
    /// <remarks>
    /// Ở Staging và Production, migration nên được chạy có kiểm soát bằng
    /// <c>dotnet ef database update</c> trong pipeline deploy. Tự migrate lúc khởi động ở đó là cách
    /// dễ mất dữ liệu hoặc xung đột khi nhiều instance cùng khởi động.
    /// </remarks>
    public static async Task ApplyMigrationsAndSeedAsync(this WebApplication app)
    {
        var autoMigrate = app.Configuration.GetValue<bool?>("Database:AutoMigrate")
            ?? app.Environment.IsDevelopment();

        if (!autoMigrate) return;

        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("TriAssess.DatabaseStartup");

        try
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var pendingMigrations = (await db.Database.GetPendingMigrationsAsync()).ToList();
            if (pendingMigrations.Count > 0)
            {
                logger.LogInformation(
                    "Phát hiện {Count} migration chưa được áp dụng: [{Migrations}]. Đang tiến hành migrate database...",
                    pendingMigrations.Count,
                    string.Join(", ", pendingMigrations));

                await db.Database.MigrateAsync();

                logger.LogInformation("Áp dụng migration thành công.");
            }
            else
            {
                logger.LogInformation("Cơ sở dữ liệu đã ở trạng thái mới nhất, không có migration nào cần áp dụng.");
            }

            var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
            await seeder.SeedAsync();

            if (app.Configuration.GetValue<bool>("Seed:DemoData"))
            {
                // Dữ liệu giả hỏng không được làm API không khởi động được.
                try { await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(); }
                catch (Exception ex) { logger.LogError(ex, "Seed dữ liệu giả thất bại — API vẫn chạy."); }
            }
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
