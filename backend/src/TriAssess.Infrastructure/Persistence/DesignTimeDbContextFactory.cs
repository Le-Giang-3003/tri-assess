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
        var configuration = new ConfigurationBuilder()
            .SetBasePath(FindApiProjectDirectory() ?? Directory.GetCurrentDirectory())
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

    /// <summary>
    /// Tìm thư mục project Api để đọc <c>appsettings.Development.json</c> của nó. Trả <c>null</c>
    /// nếu không thấy.
    /// </summary>
    /// <remarks>
    /// Phải TÌM NGƯỢC LÊN chứ không ghép đường dẫn tương đối: thư mục hiện tại lúc chạy design time
    /// phụ thuộc chỗ người ta gọi lệnh. CLAUDE.md §4 bảo chạy <c>dotnet ef</c> từ <c>backend/</c>,
    /// còn Package Manager Console của Visual Studio chạy từ thư mục solution. Cách ghép
    /// <c>"../TriAssess.Api"</c> chỉ đúng với một trong hai, và khi sai thì nó im lặng rơi về
    /// connection string dự phòng — tức <c>database update</c> ghi vào LocalDB thay vì server mà
    /// người đó đã cấu hình. Đó là loại lỗi tốn cả buổi để lần ra.
    /// </remarks>
    private static string? FindApiProjectDirectory()
    {
        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
             directory is not null;
             directory = directory.Parent)
        {
            foreach (var candidate in new[]
                     {
                         directory.FullName,
                         Path.Combine(directory.FullName, "TriAssess.Api"),
                         Path.Combine(directory.FullName, "src", "TriAssess.Api"),
                         Path.Combine(directory.FullName, "backend", "src", "TriAssess.Api"),
                     })
            {
                if (File.Exists(Path.Combine(candidate, "appsettings.json")))
                {
                    return candidate;
                }
            }
        }

        return null;
    }
}
