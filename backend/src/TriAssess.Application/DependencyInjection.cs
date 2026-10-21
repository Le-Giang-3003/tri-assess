using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Application.Auth.Commands;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Behaviors;
using TriAssess.Application.Common.Options;

namespace TriAssess.Application;

/// <summary>Đăng ký mọi thứ của tầng Application.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Đăng ký MediatR, FluentValidation, pipeline behavior và các option của Application.
    /// </summary>
    /// <remarks>
    /// Thứ tự behavior có ý nghĩa: <see cref="PerformanceBehavior{TRequest,TResponse}"/> bọc
    /// NGOÀI để đo cả thời gian validate, <see cref="ValidationBehavior{TRequest,TResponse}"/>
    /// chạy TRƯỚC handler để handler không bao giờ nhận đầu vào sai hình dạng.
    /// </remarks>
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(PerformanceBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        services.AddOptions<AuthOptions>()
            .Bind(configuration.GetSection(AuthOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<GoogleSignInPolicy>()
            .Bind(configuration.GetSection(GoogleSignInPolicy.SectionName))
            .ValidateOnStart();

        // Dùng chung bởi ba command đăng nhập — không phải interface vì chỉ có một
        // implementation và không cần fake trong test (CLAUDE.md §2.4).
        services.AddScoped<SessionIssuer>();
        services.AddScoped<AccountGate>();
        services.AddScoped<Users.Common.UserDetailReader>();
        services.AddScoped<PrivacyNotice.Common.PrivacyNoticeVersionReader>();

        return services;
    }
}
