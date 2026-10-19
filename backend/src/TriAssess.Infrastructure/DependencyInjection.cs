using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Infrastructure.Email;
using TriAssess.Infrastructure.Identity;
using TriAssess.Infrastructure.Persistence;
using TriAssess.Infrastructure.Persistence.Interceptors;
using TriAssess.Infrastructure.SystemConfig;

namespace TriAssess.Infrastructure;

/// <summary>Đăng ký mọi thứ của tầng Infrastructure.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Đăng ký DbContext, interceptor, và implementation của các interface mà Application khai.
    /// </summary>
    /// <param name="services">Service collection của host.</param>
    /// <param name="configuration">Cấu hình đã nạp, dùng để bind option và lấy connection string.</param>
    /// <param name="configureDbContext">
    /// Cho phép test ghi đè provider (SQLite in-memory) mà không phải sao chép lại toàn bộ
    /// phần đăng ký còn lại. <c>null</c> thì dùng SQL Server theo connection string.
    /// </param>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<DbContextOptionsBuilder>? configureDbContext = null)
    {
        services.AddMemoryCache();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<GoogleOptions>()
            .Bind(configuration.GetSection(GoogleOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<SeedOptions>()
            .Bind(configuration.GetSection(SeedOptions.SectionName))
            .ValidateOnStart();

        // Thời gian và người gọi được các interceptor dùng, nên phải đăng ký trước DbContext.
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<AuditLogInterceptor>();

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            if (configureDbContext is not null)
            {
                configureDbContext(options);
            }
            else
            {
                var connectionString = configuration.GetConnectionString("Default")
                    ?? throw new InvalidOperationException(
                        "Thiếu ConnectionStrings:Default. Copy appsettings.Example.json thành "
                        + "appsettings.Development.json và điền connection string — xem CLAUDE.md §0.2.");

                options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
            }

            options.AddInterceptors(
                serviceProvider.GetRequiredService<AuditableEntityInterceptor>(),
                serviceProvider.GetRequiredService<AuditLogInterceptor>());
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<DatabaseSeeder>();

        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
        services.AddSingleton<ISecureTokenService, Sha256SecureTokenService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IOAuthStateStore, MemoryCacheOAuthStateStore>();
        services.AddScoped<IPrivacyNoticeProvider, CachedPrivacyNoticeProvider>();

        // Chưa có SMTP: implementation hiện tại ghi ra log. KHÔNG dùng ở Production — xem lớp đó.
        services.AddScoped<IEmailSender, LoggingEmailSender>();

        // HttpClient riêng cho Google, có timeout ngắn: NFR-10 yêu cầu mọi lời gọi ra ngoài
        // phải có timeout, và một lần đăng nhập không được treo chờ Google quá lâu.
        services.AddHttpClient<IGoogleOAuthClient, GoogleOAuthClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        return services;
    }
}
