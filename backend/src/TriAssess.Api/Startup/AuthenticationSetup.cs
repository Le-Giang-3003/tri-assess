using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using TriAssess.Api.Errors;
using TriAssess.Application.Common.Errors;
using TriAssess.Infrastructure.Identity;

namespace TriAssess.Api.Startup;

/// <summary>Cấu hình xác thực Bearer JWT.</summary>
public static class AuthenticationSetup
{
    /// <summary>
    /// Đăng ký xác thực Bearer JWT, và nối mọi lỗi xác thực vào CÙNG envelope lỗi của hệ thống.
    /// </summary>
    /// <remarks>
    /// Hai sự kiện đáng chú ý:
    /// <list type="bullet">
    /// <item><c>OnChallenge</c> phân biệt <c>TOKEN_EXPIRED</c> với <c>UNAUTHENTICATED</c> —
    /// frontend xử lý hai thứ này khác nhau: một cái thì refresh rồi thử lại, một cái thì đăng
    /// nhập lại.</item>
    /// <item><c>OnForbidden</c> trả <c>FORBIDDEN_ROLE</c> — LỚP 1 của NFR-05. Lớp 2 (phân công)
    /// do handler ném <c>FORBIDDEN_ASSIGNMENT</c>, lớp 3 do endpoint Industry ném
    /// <c>FORBIDDEN_BEFORE_JUDGMENT_LOCK</c>.</item>
    /// </list>
    /// </remarks>
    public static IServiceCollection AddTriAssessAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        var signingKey = jwtSection["SigningKey"];

        if (string.IsNullOrWhiteSpace(signingKey))
        {
            throw new InvalidOperationException(
                "Thiếu Jwt:SigningKey. Copy appsettings.Example.json thành "
                + "appsettings.Development.json và điền các field có dấu <...> — xem CLAUDE.md §0.2.");
        }

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Giữ nguyên tên claim như lúc phát (`sub`, `sid`) thay vì để handler map sang
                // ClaimTypes.*, để token trong log đối chiếu được trực tiếp với code.
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSection["Issuer"],
                    ValidateAudience = true,
                    ValidAudience = jwtSection["Audience"],
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                    ValidateLifetime = true,

                    // Mặc định của thư viện là 5 phút — bằng 1/3 tuổi thọ của access token
                    // 15 phút, nên siết lại.
                    ClockSkew = TimeSpan.FromSeconds(30),

                    RoleClaimType = ClaimTypes.Role,
                    NameClaimType = "name",
                };

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = OnChallengeAsync,
                    OnForbidden = OnForbiddenAsync,
                };
            });

        services.AddAuthorization();

        return services;
    }

    private static async Task OnChallengeAsync(JwtBearerChallengeContext context)
    {
        context.HandleResponse();

        var isExpired = context.AuthenticateFailure is SecurityTokenExpiredException;

        var exception = new UnauthenticatedException(
            isExpired ? ErrorCodes.TokenExpired : ErrorCodes.Unauthenticated,
            isExpired ? "Phiên đã hết hạn" : "Chưa đăng nhập",
            isExpired
                ? "Access token đã hết hạn. Gọi /api/v1/auth/refresh rồi thử lại."
                : "Endpoint này yêu cầu access token hợp lệ.",
            internalReason: context.AuthenticateFailure?.GetType().Name ?? "NoTokenProvided");

        context.Response.StatusCode = exception.StatusCode;
        await context.Response.WriteAsJsonAsync(
            ApiProblemFactory.FromAppException(exception, context.HttpContext));
    }

    private static async Task OnForbiddenAsync(ForbiddenContext context)
    {
        var exception = new ForbiddenException(
            ErrorCodes.ForbiddenRole,
            "Không đủ quyền",
            "Tài khoản của bạn không có account role cần thiết cho thao tác này.",
            internalReason: "RolePolicyFailed");

        context.Response.StatusCode = exception.StatusCode;
        await context.Response.WriteAsJsonAsync(
            ApiProblemFactory.FromAppException(exception, context.HttpContext));
    }
}
