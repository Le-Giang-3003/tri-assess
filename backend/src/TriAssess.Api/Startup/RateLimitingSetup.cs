using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using TriAssess.Api.Errors;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;

namespace TriAssess.Api.Startup;

/// <summary>
/// Hạn mức theo IP cho hai endpoint công khai dễ bị lạm dụng của AUTH.
/// </summary>
/// <remarks>
/// <para>
/// Hạn mức theo IP trả <c>429</c> được, khác với hạn mức theo email ở FR-AUTH-05: nó áp như nhau
/// cho mọi request bất kể email có tồn tại hay không, nên không rò rỉ gì.
/// </para>
/// <para>
/// Ngưỡng đọc từ <see cref="AuthOptions"/> lúc tạo partition chứ không lúc đăng ký service —
/// NFR-21, và để integration test đổi được bằng <c>UseSetting</c>.
/// </para>
/// <para>
/// IP lấy từ <c>Connection.RemoteIpAddress</c>. Khi deploy sau reverse proxy KHÁC máy, phải khai
/// IP proxy ở <c>ForwardedHeaders:KnownProxies</c> — <c>Program.cs</c> khi đó bật
/// <c>UseForwardedHeaders</c>; nếu không, mọi người dùng chung IP của proxy và chung một hạn mức.
/// </para>
/// </remarks>
public static class RateLimitingSetup
{
    /// <summary>Chính sách cho <c>POST /auth/login</c>.</summary>
    public const string LoginPolicy = "auth-login-per-ip";

    /// <summary>Chính sách cho <c>POST /auth/password/forgot</c>.</summary>
    public const string PasswordResetPolicy = "auth-password-forgot-per-ip";

    public static IServiceCollection AddTriAssessRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(LoginPolicy, httpContext =>
            {
                var auth = GetAuthOptions(httpContext);
                return FixedWindowPerIp(httpContext, auth.LoginRequestsPerMinutePerIp, TimeSpan.FromMinutes(1));
            });

            options.AddPolicy(PasswordResetPolicy, httpContext =>
            {
                var auth = GetAuthOptions(httpContext);
                return FixedWindowPerIp(httpContext, auth.PasswordResetRequestsPerHourPerIp, TimeSpan.FromHours(1));
            });

            options.OnRejected = OnRejectedAsync;
        });

        return services;
    }

    private static AuthOptions GetAuthOptions(HttpContext httpContext) =>
        httpContext.RequestServices.GetRequiredService<IOptions<AuthOptions>>().Value;

    private static RateLimitPartition<string> FixedWindowPerIp(
        HttpContext httpContext,
        int permitLimit,
        TimeSpan window)
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0,
        });
    }

    /// <summary>
    /// Trả <c>429 RATE_LIMITED</c> theo cùng envelope RFC 9457 với mọi lỗi khác, kèm
    /// <c>Retry-After</c>.
    /// </summary>
    private static async ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var value)
            ? value
            : TimeSpan.FromMinutes(1);

        var exception = new RateLimitedException(retryAfter);
        var httpContext = context.HttpContext;

        httpContext.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(RateLimitingSetup))
            .LogWarning(
                "RATE_LIMITED ở {Method} {Path} từ IP {Ip}",
                httpContext.Request.Method, httpContext.Request.Path, httpContext.Connection.RemoteIpAddress);

        httpContext.Response.StatusCode = exception.StatusCode;
        httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

        await httpContext.Response.WriteAsJsonAsync(
            ApiProblemFactory.FromAppException(exception, httpContext), cancellationToken);
    }
}
