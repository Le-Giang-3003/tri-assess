using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;
using TriAssess.Infrastructure.Email;
using TriAssess.Infrastructure.Identity;
using TriAssess.Infrastructure.Imports;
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

        // Không khai `Google:AllowedRedirectUris` thì lấy đúng MỘT URL callback dẫn xuất từ
        // `Frontend:BaseUrl` + `Frontend:OAuthCallbackPath`. Vẫn khai riêng được vì đây là DANH
        // SÁCH allow-list và có lúc cần nhiều hơn một giá trị.
        //
        // Dẫn xuất KHÔNG nới lỏng gì: danh sách vẫn là so khớp chính xác, chỉ là giá trị của nó
        // đến từ nơi đã khai frontend chạy ở đâu. Không khai BaseUrl thì danh sách vẫn RỖNG và
        // luồng Google bị từ chối như trước.
        var frontendSection = configuration.GetSection(FrontendOptions.SectionName);
        var frontendBaseUrlDeclared = !string.IsNullOrWhiteSpace(frontendSection[nameof(FrontendOptions.BaseUrl)]);

        var frontend = new FrontendOptions();
        frontendSection.Bind(frontend);

        services.AddOptions<GoogleOptions>()
            .Bind(configuration.GetSection(GoogleOptions.SectionName))
            .PostConfigure(options =>
            {
                if (options.AllowedRedirectUris.Length > 0 || !frontendBaseUrlDeclared) return;

                options.AllowedRedirectUris = [frontend.OAuthCallbackUrl];
            })
            .ValidateOnStart();

        services.AddOptions<SeedOptions>()
            .Bind(configuration.GetSection(SeedOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<ImportStorageOptions>()
            .Bind(configuration.GetSection(ImportStorageOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<Registration.RegistrationFormStorageOptions>()
            .Bind(configuration.GetSection(Registration.RegistrationFormStorageOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<Evidence.ArtifactStorageOptions>()
            .Bind(configuration.GetSection(Evidence.ArtifactStorageOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<Evidence.GitHubOptions>()
            .Bind(configuration.GetSection(Evidence.GitHubOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<Evidence.SealingOptions>()
            .Bind(configuration.GetSection(Evidence.SealingOptions.SectionName))
            .ValidateOnStart();

        // Cùng section `Analytics` với AnalyticsOptions của tầng Application — người vận hành chỉ
        // sửa một chỗ, còn hai lớp tách ra vì Application không được biết có job nền nào tồn tại.
        services.AddOptions<Analytics.AnalyticsJobOptions>()
            .Bind(configuration.GetSection(Analytics.AnalyticsJobOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<Reports.GeneratedReportStorageOptions>()
            .Bind(configuration.GetSection(Reports.GeneratedReportStorageOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .Validate(
                o => string.IsNullOrWhiteSpace(o.SmtpHost) || !string.IsNullOrWhiteSpace(o.FromAddress),
                "Đã khai Email:SmtpHost thì phải khai cả Email:FromAddress.")
            .ValidateOnStart();

        // Thời gian và người gọi được các interceptor dùng, nên phải đăng ký trước DbContext.
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<AuditLogInterceptor>();
        services.AddSingleton<ConcurrencyTokenInterceptor>();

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
                        + "appsettings.Development.json và điền connection string — xem AGENTS.md §0.2.");

                options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
            }

            options.AddInterceptors(
                serviceProvider.GetRequiredService<AuditableEntityInterceptor>(),
                serviceProvider.GetRequiredService<ConcurrencyTokenInterceptor>(),
                serviceProvider.GetRequiredService<AuditLogInterceptor>());
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<DatabaseSeeder>();

        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
        services.AddSingleton<ISecureTokenService, Sha256SecureTokenService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IOAuthStateStore, MemoryCacheOAuthStateStore>();
        services.AddScoped<IPrivacyNoticeProvider, CachedPrivacyNoticeProvider>();

        // Khai `Email:SmtpHost` thì gửi thật; để trống thì ghi ra log. Chọn ở đây chứ không bằng
        // một cờ riêng: cấu hình SMTP có mặt hay không CHÍNH LÀ câu trả lời, và một cờ thứ hai chỉ
        // thêm một cách để hai thứ lệch nhau. Production phải khai SmtpHost — LoggingEmailSender
        // ghi link đặt lại mật khẩu vào log.
        if (string.IsNullOrWhiteSpace(configuration[$"{EmailOptions.SectionName}:SmtpHost"]))
        {
            services.AddScoped<IEmailSender, LoggingEmailSender>();
        }
        else
        {
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        }

        // ── Import danh sách (FR-ACD-02, FR-ACD-06) ───────────────────────────
        services.AddSingleton<ISpreadsheetReader, SpreadsheetReader>();
        services.AddSingleton<IImportFileStore, FileSystemImportFileStore>();

        // ── REG · Phiếu đăng ký và ma trận truy vết (FR-REG-03, FR-REG-10) ────
        services.AddSingleton<IRegistrationFormStore, Registration.FileSystemRegistrationFormStore>();

        // Kho file minh chứng — RIÊNG với kho file phiều đăng ký và kho file import, vì nó là thứ
        // sống lâu nhất và lớn nhất của hệ thống (xem IArtifactStore).
        services.AddSingleton<IArtifactStore, Evidence.FileSystemArtifactStore>();
        services.AddSingleton<ITraceabilityMatrixExporter,
            Registration.ClosedXmlTraceabilityMatrixExporter>();
        services.AddSingleton<IDecisionDocumentExporter, Reports.DecisionDocumentExporter>();

        // ── USR · Báo cáo phân quyền (FR-USR-06) ─────────────────────────────
        services.AddSingleton<IGeneratedReportStore, Reports.FileSystemGeneratedReportStore>();
        services.AddSingleton<IPermissionReportExporter, Reports.PermissionReportExporter>();

        // RPT · Hai exporter của FR-RPT-02 và FR-RPT-05. Singleton như exporter của USR: cả hai
        // không giữ trạng thái, chỉ nhận một DTO và trả byte.
        services.AddSingleton<IRoundSummaryExporter, Reports.RoundSummaryExporter>();
        services.AddSingleton<IResearchDatasetExporter, Reports.ResearchDatasetExporter>();

        // Hàng đợi là Singleton (một kho việc duy nhất của tiến trình) và được đăng ký hai lần có
        // chủ ý: một lần làm interface cho handler, một lần làm kiểu cụ thể cho worker đọc nó.
        services.AddSingleton<BackgroundJobQueue>();
        services.AddSingleton<IBackgroundJobQueue>(sp => sp.GetRequiredService<BackgroundJobQueue>());
        services.AddHostedService<BackgroundJobWorker>();

        // FR-EVD-05 · job niêm phong mỗi 5 phút. Lớp này chỉ là bộ hẽn giờ; nghiệp vụ nằm ở
        // SubmissionSealer của tầng Application, nên test gọi thẳng sealer mà không cần dựng host.
        services.AddHostedService<Evidence.SubmissionSealingService>();

        // HttpClient riêng cho Google, có timeout ngắn: NFR-10 yêu cầu mọi lời gọi ra ngoài
        // phải có timeout, và một lần đăng nhập không được treo chờ Google quá lâu.
        services.AddHttpClient<IGoogleOAuthClient, GoogleOAuthClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        // Hạn mức GitHub tính theo TÀI KHOẢN nên trạng thái của nó là SINGLETON, dùng chung cho
        // cả hai client: hai bộ đếm riêng không bao giờ biết bên kia đã tiêu bao nhiêu.
        services.AddSingleton<GitHub.GitHubRateLimitGate>();

        // GitHub — timeout và retry nằm trong chính client (NFR-10).
        services.AddHttpClient<IGitHubRepositoryClient, Evidence.GitHubRepositoryClient>();

        // ANL · đọc commit và pull request (FR-ANL-01). HttpClient RIÊNG dù cùng cấu hình
        // GitHubOptions: hai client có hợp đồng khác nhau (một cái không bao giờ ném, một cái phải
        // báo lỗi được), nên gộp chúng vào một lớp sẽ buộc một bên phá cam kết của mình.
        // Phải bật nén: chi tiết commit mang theo cả nội dung thay đổi, tải thô thì chậm và dễ quá giờ.
        services.AddHttpClient<IGitHubActivityClient, Analytics.GitHubActivityClient>()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.All,
            });

        // FR-ANL-01 và FR-ANL-02 · hai job nền. Như SubmissionSealingService, hai lớp này chỉ là
        // bộ hẹn giờ; nghiệp vụ nằm ở tầng Application nên test gọi thẳng service.
        services.AddHostedService<Analytics.RepositorySyncBackgroundService>();
        services.AddHostedService<Analytics.AnalyticsSnapshotBackgroundService>();

        // AI · gọi nhà cung cấp LLM (FR-AI-02). HttpClient riêng vì nó có timeout và header riêng;
        // khoá API đọc từ configuration trong chính client, không qua options (NFR-08). Client
        // KHÔNG BAO GIỜ ném — một lần chạy lỗi là "thiếu bằng chứng", không phải lỗi hệ thống
        // (BR-34).
        //
        // Chọn hiện thực theo Ai:Provider, đọc thẳng từ configuration chứ không qua IOptions: ở
        // đây container chưa dựng xong nên chưa resolve được IOptions, và dù resolve được thì
        // đăng ký DI vẫn phải quyết định MỘT LẦN lúc khởi động. Mặc định là Claude, nên một cấu
        // hình đã chạy không đổi hành vi khi nâng cấp.
        var aiProvider = configuration[$"{AiOptions.SectionName}:Provider"];

        if (string.Equals(aiProvider, AiProviders.OpenAiCompatible, StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IAiAssessmentClient, Ai.OpenAiCompatibleAiAssessmentClient>();
        }
        else if (string.IsNullOrWhiteSpace(aiProvider)
            || string.Equals(aiProvider, AiProviders.Claude, StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IAiAssessmentClient, Ai.ClaudeAiAssessmentClient>();
        }
        else
        {
            // Rơi về Claude ở đây sẽ gửi khoá của nhà cung cấp khác sang Anthropic.
            throw new InvalidOperationException(
                $"Ai:Provider = \"{aiProvider}\" không hợp lệ. Chỉ nhận \"{AiProviders.Claude}\" hoặc "
                + $"\"{AiProviders.OpenAiCompatible}\" — xem docs/plans/ai-enable-guide.md.");
        }

        // AI · trích nội dung tài liệu đã niêm phong để gửi kèm prompt (FR-AI-02). Ở Infrastructure
        // vì nó cần package đọc .docx và .pdf; nó cũng KHÔNG BAO GIỜ ném — một file hỏng chỉ làm
        // kiểm tương ứng thiếu bằng chứng (BR-34), không làm cả lần chạy thất bại. Việc LỌC dữ liệu
        // cá nhân vẫn ở AiPromptBuilder (NFR-26), không ở đây.
        services.AddScoped<IDocumentTextExtractor, Ai.DocumentTextExtractor>();

        // TRI · chu kỳ hai job nền. Cùng ranh giới với AnalyticsJobOptions: tham số hạ tầng ở
        // Infrastructure, ngưỡng nghiệp vụ ở dữ liệu (NFR-21).
        services.AddOptions<Triangulation.TriangulationJobOptions>()
            .Bind(configuration.GetSection(Triangulation.TriangulationJobOptions.SectionName))
            .ValidateOnStart();

        // FR-TRI-01, FR-TRI-02 và FR-TRI-10 · hai job nền, cũng chỉ là bộ hẹn giờ.
        services.AddHostedService<Triangulation.ClaimResultRecomputeBackgroundService>();
        services.AddHostedService<Triangulation.RevisionFollowUpBackgroundService>();

        // FR-RPT-04, FR-ANL-04 · job nhắc việc. Ngưỡng nghiệp vụ (nhắc trước bao lâu) nằm ở
        // ReminderOptions của Application, cùng section cấu hình.
        services.AddOptions<Reporting.ReminderJobOptions>()
            .Bind(configuration.GetSection(ReminderOptions.SectionName))
            .ValidateOnStart();
        services.AddHostedService<Reporting.ReminderBackgroundService>();

        return services;
    }
}
