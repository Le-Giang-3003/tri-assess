using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace TriAssess.Infrastructure.Persistence;

/// <summary>
/// Dựng <see cref="ApplicationDbContext"/> cho các lệnh <c>dotnet ef</c> ở design time.
/// </summary>
/// <remarks>
/// <para>
/// Không có lớp này thì <c>dotnet ef</c> phải khởi động cả host của Api, kéo theo việc đòi đủ
/// <c>Jwt:SigningKey</c> và <c>Google:ClientSecret</c> — nghĩa là không ai tạo được migration
/// trước khi cấu hình xong mọi secret. Với lớp này thì chỉ cần connection string.
/// </para>
/// <para>
/// Lệnh <c>migrations add</c> KHÔNG kết nối database, nên nó chạy được ngay cả khi connection
/// string trỏ tới một server không tồn tại. Chỉ <c>database update</c> mới cần server thật.
/// </para>
/// </remarks>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    /// <summary>
    /// Dùng khi chưa có cấu hình nào — đủ để sinh migration, không đủ để chạy
    /// <c>database update</c>.
    /// </summary>
    private const string DesignTimeFallbackConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=TriAssess;Trusted_Connection=True;TrustServerCertificate=True";

    public ApplicationDbContext CreateDbContext(string[] args)
    {
        // Đọc cấu hình của project Api nếu tìm được, để `database update` dùng đúng connection
        // string mà người đó đã khai trong appsettings.Development.json.
        var apiProjectPath = Path.Combine(
            Directory.GetCurrentDirectory(), "..", "TriAssess.Api");

        var basePath = Directory.Exists(apiProjectPath)
            ? Path.GetFullPath(apiProjectPath)
            : Directory.GetCurrentDirectory();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("Default")
            ?? DesignTimeFallbackConnectionString;

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }
}
