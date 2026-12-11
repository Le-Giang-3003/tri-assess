using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Authorization;
using TriAssess.Api.DevTools;   // ⚠ DEV-ONLY — xoá cùng thư mục DevTools/
using TriAssess.Api.Errors;
using TriAssess.Api.Identity;
using TriAssess.Api.Startup;
using TriAssess.Application;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;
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

// ── Hạn mức theo IP cho /auth/login và /auth/password/forgot ──────────────────
builder.Services.AddTriAssessRateLimiting();

// ── MVC, và một đường ra duy nhất cho lỗi validate ───────────────────────────
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        // api doc §1.3: enum ra JSON là CHUỖI PascalCase, không phải số. Phần lớn "enum" của hệ
        // thống là hằng số chuỗi của Domain nên không cần converter, nhưng enum C# thật thì có —
        // ví dụ `status` của từng điều kiện chuyển trạng thái mốc (FR-ACD-08). Để mặc định thì
        // frontend nhận `0`, `1`, `2` và mọi thứ sẽ lệch ngay khi ai đó thêm một giá trị vào giữa.
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter());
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

// Không khai `Cors:AllowedOrigins` thì lấy origin của `Frontend:BaseUrl` — một nguồn duy nhất cho
// nơi frontend chạy. `Cors:AllowedOrigins` vẫn ghi đè được vì nó là DANH SÁCH: có lúc cần cả http
// và https, hoặc thêm một origin cho bản staging.
//
// Đọc thẳng `configuration[...]` chứ không qua FrontendOptions: phải phân biệt được "người vận
// hành ĐÃ khai BaseUrl" với "đang dùng default của class". Không khai gì cả thì CORS vẫn đóng —
// thà frontend báo lỗi rõ ràng còn hơn đoán một origin rồi mở sai chỗ.
if (allowedOrigins.Length == 0)
{
    var frontendBaseUrl = builder.Configuration[$"{FrontendOptions.SectionName}:{nameof(FrontendOptions.BaseUrl)}"];

    if (!string.IsNullOrWhiteSpace(frontendBaseUrl))
    {
        allowedOrigins = [FrontendOptions.OriginOf(frontendBaseUrl)];
    }
}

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

// ── Reverse proxy ─────────────────────────────────────────────────────────────
// Sau proxy, Connection.RemoteIpAddress là IP của proxy: hạn mức theo IP của /auth/login và
// /auth/password/forgot sẽ áp chung cho MỌI người dùng. Chỉ tin X-Forwarded-* từ proxy đã khai —
// tin từ bất kỳ ai thì kẻ dò mật khẩu tự đặt header là thoát hạn mức.
// shortcut: chỉ nhận IP đơn lẻ, chưa nhận dải CIDR (KnownNetworks) — thêm khi proxy đổi IP theo mỗi lần deploy.
var knownProxies = builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var proxy in knownProxies) options.KnownProxies.Add(IPAddress.Parse(proxy));
});

// ── ⚠ DEV-ONLY — GỠ TRƯỚC KHI NỘP ────────────────────────────────────────────
// Bộ công cụ CRUD thô dùng khi test tay, KHÔNG thuộc đặc tả. Mặc định TẮT; bật bằng
// `DevTools:Enabled` ở appsettings.Development.json, và luôn tắt ở Production.
// Gỡ: xoá dòng này, dòng `app.WarnIfDevToolsEnabled()` bên dưới, using ở đầu file, và
// thư mục `DevTools/`. Chi tiết: docs/dev-only-crud-endpoints.md.
builder.Services.AddTriAssessDevTools(builder.Configuration);

builder.Services.AddTriAssessSwagger(builder.Configuration);

var app = builder.Build();

// ⚠ DEV-ONLY — xoá cùng thư mục DevTools/ (docs/dev-only-crud-endpoints.md).
app.WarnIfDevToolsEnabled();

// ── Pipeline ──────────────────────────────────────────────────────────────────
// Đứng đầu để bắt được cả lỗi của những middleware sau nó.
app.UseExceptionHandler();

// Trước HTTPS redirection và rate limiter: cả hai cần IP và scheme THẬT của người dùng.
if (knownProxies.Length > 0) app.UseForwardedHeaders();

// Swagger bật ở Development VÀ Staging, tắt ở Production.
//
// Staging là môi trường cả nhóm dùng chung để test (docs/guides/deployment.md), nên nó cần
// đúng bộ công cụ của máy dev: không có Swagger thì mỗi lần hợp đồng API đổi lại phải dựng
// lại collection Postman. Production thì KHÔNG: Swagger ở đó công bố toàn bộ bề mặt API cho
// người lạ, kể cả những endpoint mà `NFR-05` đang chặn ở tầng dưới.
if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "TriAssess API v1"));
}

// NFR-04: chỉ phục vụ qua HTTPS, bật HSTS. Áp cho cả Staging lẫn Production — chỉ máy dev
// được miễn, vì HSTS trên localhost khoá luôn mọi project khác chạy cùng cổng.
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors(frontendCorsPolicy);
app.UseRateLimiter();

// Thứ tự ba dòng dưới là thứ tự các lớp ở api doc §2.1 — đừng đảo:
// [1] token hợp lệ → [2] tài khoản còn hoạt động + đã xác nhận notice (BR-20, BR-38) → [3] account role.
app.UseAuthentication();
app.UseMiddleware<AccountGateMiddleware>();
app.UseAuthorization();
app.MapControllers();

// NFR-28 yêu cầu có health endpoint.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

await app.ApplyMigrationsAndSeedAsync();

await app.RunAsync();

/// <summary>Điểm vào. Khai partial để integration test dựng được WebApplicationFactory.</summary>
public partial class Program;
