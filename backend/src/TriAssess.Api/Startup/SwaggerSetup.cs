using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;

namespace TriAssess.Api.Startup;

/// <summary>Cấu hình OpenAPI — NFR-18 yêu cầu có mô tả OpenAPI.</summary>
public static class SwaggerSetup
{
    /// <summary>Đăng ký Swagger kèm security scheme Bearer và XML comment của controller.</summary>
    /// <remarks>
    /// Mặc định ghi chú của endpoint bị gỡ khỏi tài liệu (<see cref="SwaggerNotesFilter"/>); chúng
    /// được gom ở <c>docs/api/endpoint-notes.md</c>. Đặt <c>Swagger:ShowOperationNotes</c> =
    /// <c>true</c> để hiện lại ngay trên Swagger.
    /// </remarks>
    public static IServiceCollection AddTriAssessSwagger(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var showOperationNotes = configuration.GetValue("Swagger:ShowOperationNotes", false);

        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "TriAssess API",
                Version = "v1",
                Description =
                    "Hợp đồng đầy đủ ở docs/api/README.md, một file cho mỗi module. "
                    + "Mọi response thành công có body dùng envelope {success, data, meta} (api doc §1.3); "
                    + "lỗi dùng RFC 9457 Problem Details (§1.4b). "
                    + "Cả 12 module đã hiện thực: AUTH, USR, ACD, REG, FWK, SCH, EVD, OBS, ANL, AI, TRI, RPT. "
                    + "Ghi chú của từng endpoint (mã FR, quy tắc BR, danh sách mã lỗi) KHÔNG hiện ở đây "
                    + "để danh sách endpoint đọc được bằng mắt — chúng ở docs/api/endpoint-notes.md.",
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

            // XML comment của controller thành mô tả trong Swagger — đây là lý do
            // Directory.Build.props bật GenerateDocumentationFile. VẪN BẬT kể cả khi gỡ ghi chú
            // của endpoint: nó còn sinh mô tả cho THAM SỐ và SCHEMA, thứ người gọi API cần để
            // điền đúng request. SwaggerNotesFilter chỉ gỡ ba chỗ văn xuôi, không gỡ hai thứ đó.
            var xmlPath = Path.Combine(AppContext.BaseDirectory, "TriAssess.Api.xml");
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }

            // Đăng ký SAU IncludeXmlComments: document filter chạy sau khi XML comment đã điền
            // summary/description, nên nó gỡ được những gì vừa điền vào.
            if (!showOperationNotes)
            {
                options.DocumentFilter<SwaggerNotesFilter>();
            }
        });

        return services;
    }
}
