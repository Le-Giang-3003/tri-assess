using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;

namespace TriAssess.Api.Startup;

/// <summary>Cấu hình OpenAPI — NFR-18 yêu cầu có mô tả OpenAPI.</summary>
public static class SwaggerSetup
{
    /// <summary>Đăng ký Swagger kèm security scheme Bearer và XML comment của controller.</summary>
    public static IServiceCollection AddTriAssessSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "TriAssess API",
                Version = "v1",
                Description =
                    "Hợp đồng đầy đủ ở docs/triassess-api-v1.0.md. "
                    + "Module đang hiện thực: AUTH (9 endpoint) và hai endpoint privacy notice của FR-USR-05.",
            });

            var bearerScheme = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Dán access token nhận được từ /api/v1/auth/google/callback.",
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = JwtBearerDefaults.AuthenticationScheme,
                },
            };

            options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, bearerScheme);
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [bearerScheme] = new List<string>(),
            });

            // XML comment của controller thành mô tả endpoint trong Swagger — đây là lý do
            // Directory.Build.props bật GenerateDocumentationFile.
            var xmlPath = Path.Combine(AppContext.BaseDirectory, "TriAssess.Api.xml");
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }
        });

        return services;
    }
}
