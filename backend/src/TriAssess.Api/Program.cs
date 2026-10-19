using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Authorization;
using TriAssess.Api.Errors;
using TriAssess.Api.Identity;
using TriAssess.Api.Startup;
using TriAssess.Application;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ── Application và Infrastructure ─────────────────────────────────────────────
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

// ── Người gọi của request hiện tại ────────────────────────────────────────────
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

// ── Xác thực và phân quyền ────────────────────────────────────────────────────
builder.Services.AddTriAssessAuthentication(builder.Configuration);

// ── MVC, màn chặn BR-38, và một đường ra duy nhất cho lỗi validate ────────────
builder.Services.AddScoped<PrivacyNoticeGateFilter>();

builder.Services
    .AddControllers(options =>
    {
        // BR-38 áp cho MỌI endpoint; chỉ controller đánh [SkipPrivacyNoticeGate] được miễn.
        options.Filters.AddService<PrivacyNoticeGateFilter>();
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // Lỗi model binding (JSON sai cú pháp, sai kiểu dữ liệu) đi qua cùng envelope RFC 9457
        // với mọi lỗi khác — frontend chỉ phải xử lý một hình dạng response lỗi.
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value is { Errors.Count: > 0 })
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors
                        .Select(error => string.IsNullOrEmpty(error.ErrorMessage)
                            ? "Giá trị không hợp lệ."
                            : error.ErrorMessage)
                        .ToArray());

            var problem = ApiProblemFactory.FromModelState(errors, context.HttpContext);

            return new BadRequestObjectResult(problem)
            {
                ContentTypes = { "application/problem+json" },
            };
        };
    });

builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddProblemDetails();

// ── CORS cho frontend ─────────────────────────────────────────────────────────
const string frontendCorsPolicy = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options => options.AddPolicy(frontendCorsPolicy, policy =>
{
    // Không cấu hình origin nào thì KHÔNG mở CORS — thà frontend báo lỗi rõ ràng còn hơn mở
    // AllowAnyOrigin rồi quên đóng.
    if (allowedOrigins.Length == 0) return;

    policy.WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
}));

builder.Services.AddTriAssessSwagger();

var app = builder.Build();

// ── Pipeline ──────────────────────────────────────────────────────────────────
// Đứng đầu để bắt được cả lỗi của những middleware sau nó.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "TriAssess API v1"));
}
else
{
    // NFR-04: chỉ phục vụ qua HTTPS, bật HSTS.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors(frontendCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// NFR-28 yêu cầu có health endpoint.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

await app.ApplyMigrationsAndSeedAsync();

await app.RunAsync();

/// <summary>Điểm vào. Khai partial để integration test dựng được WebApplicationFactory.</summary>
public partial class Program;
