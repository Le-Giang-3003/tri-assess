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

        services.AddOptions<SchedulingOptions>()
            .Bind(configuration.GetSection(SchedulingOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<AcademicOptions>()
            .Bind(configuration.GetSection(AcademicOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<ReminderOptions>()
            .Bind(configuration.GetSection(ReminderOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<AuditLogsOptions>()
            .Bind(configuration.GetSection(AuditLogsOptions.SectionName))
            .ValidateOnStart();

        // Nơi frontend chạy — nguồn DUY NHẤT của origin, dẫn xuất ra `Cors:AllowedOrigins`
        // (Program.cs) và `Google:AllowedRedirectUris` (Infrastructure).
        services.AddOptions<FrontendOptions>()
            .Bind(configuration.GetSection(FrontendOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<GoogleSignInPolicy>()
            .Bind(configuration.GetSection(GoogleSignInPolicy.SectionName))
            .ValidateOnStart();

        // ANL · chu kỳ job và chặn trên số bản ghi (FR-ANL-01). Mặc định đã là giá trị của đặc
        // tả, nên thiếu section `Analytics` thì hệ thống vẫn chạy đúng.
        services.AddOptions<AnalyticsOptions>()
            .Bind(configuration.GetSection(AnalyticsOptions.SectionName))
            .ValidateOnStart();

        // Dùng chung bởi ba command đăng nhập — không phải interface vì chỉ có một
        // implementation và không cần fake trong test (CLAUDE.md §2.4).
        services.AddScoped<SessionIssuer>();
        services.AddScoped<AccountGate>();
        services.AddScoped<Users.Common.UserDetailReader>();
        services.AddScoped<PrivacyNotice.Common.PrivacyNoticeVersionReader>();

        // ── ACD ───────────────────────────────────────────────────────────────
        // IAssignmentGuard là LỚP 2 của NFR-05 và dùng chung bởi mọi module sau. Có interface vì
        // các module khác phải fake được nó trong unit test (CLAUDE.md §2.4 điều kiện (b)).
        services.AddScoped<Common.Abstractions.IAssignmentGuard, Academic.Common.AssignmentGuard>();

        services.AddScoped<Academic.Common.RoundTransitionPreflight>();

        // TeamIdentifierVisibility là cửa DUY NHẤT che mã sinh viên / mã giảng viên / email của
        // một nhóm (FR-ACD-03, NFR-05). GET /teams/{id} mở cho mọi người đăng nhập, nên nếu không
        // có nó thì một endpoint mở trả về danh bạ của cả trường — id nhóm là số tuần tự.
        services.AddScoped<Academic.Common.TeamIdentifierVisibility>();

        // Import (FR-ACD-02, FR-ACD-06). Processor được việc nền lấy ra từ scope riêng của nó, nên
        // cả ba phải đăng ký — không phải interface vì mỗi thứ chỉ có một hiện thực và unit test
        // dựng chúng trực tiếp với SQLite in-memory (CLAUDE.md §2.4).
        services.AddScoped<Academic.Common.ImportBatchProcessor>();
        services.AddScoped<Academic.Common.LecturerListImporter>();
        services.AddScoped<Academic.Common.TeamListImporter>();

        // ── REG ───────────────────────────────────────────────────────────────
        // Bốn service dùng chung bởi nhiều handler của REG, không phải interface vì mỗi thứ chỉ
        // có một hiện thực và unit test dựng chúng trực tiếp với SQLite in-memory (CLAUDE.md §2.4).
        services.AddScoped<Registration.Common.RegistrationAccess>();
        services.AddScoped<Registration.Common.UseCaseEditWindow>();
        services.AddScoped<Registration.Common.DemoWorkflowFreezeCheck>();
        services.AddScoped<Registration.Common.TraceabilityMatrixBuilder>();

        // ── FWK ───────────────────────────────────────────────────────────────
        // FrameworkEditGuard là cửa duy nhất mà tám command ghi của FWK đi qua để ép BR-21; viết
        // lại lần kiểm đó ở từng handler là bảo đảm sẽ có một handler quên. FrameworkPublishPreflight
        // dùng chung bởi endpoint preflight và command publish, nên hai bên không bao giờ lệch.
        services.AddScoped<Frameworks.Common.FrameworkEditGuard>();
        services.AddScoped<Frameworks.Common.FrameworkPublishPreflight>();

        // ── SCH ───────────────────────────────────────────────────────────────
        // Bốn service dùng chung của module xếp lịch. SubmissionLockAt là chỗ DUY NHẤT tính
        // LockAt (BR-18) cho ba function; ScheduleNotifier là chỗ duy nhất biết "ai liên quan tới
        // một lượt review" cho ba function khác. ScheduleRunProcessor được việc nền lấy ra từ
        // scope riêng của nó, nên nó phải đăng ký như ImportBatchProcessor.
        services.AddScoped<Scheduling.Common.AvailabilityReader>();
        services.AddScoped<Scheduling.Common.SubmissionLockAt>();
        services.AddScoped<Scheduling.Common.ScheduleNotifier>();
        services.AddScoped<Scheduling.Common.ScheduleRunProcessor>();

        // SchedulePublishReadiness là bộ điều kiện công bố lịch của FR-SCH-10, dùng chung với mục
        // `schedule.published` của preflight FR-ACD-08 — nên preflight của ACD và FR-SCH-10 không
        // bao giờ trả lời khác nhau.
        services.AddScoped<Scheduling.Common.SchedulePublishReadiness>();

        // ── EVD ───────────────────────────────────────────────────────
        // SubmissionWriteGuard là cửa duy nhất mà ba command ghi đi qua để ép BR-18 và BR-19 — cùng
        // lý do với FrameworkEditGuard của FWK. SubmissionSealer là job nền (FR-EVD-05), đăng ký ở
        // đây để bộ hẽn giờ của Infrastructure lấy ra từ scope riêng của nó.
        services.AddScoped<Evidence.Common.EvidenceAccess>();
        services.AddScoped<Evidence.Queries.ArtifactFileReader>();
        services.AddScoped<Evidence.Common.SubmissionWriteGuard>();
        services.AddScoped<Evidence.Common.SubmissionReader>();
        services.AddScoped<Evidence.Common.SubmissionSealer>();

        // ── OBS ───────────────────────────────────────────────────────────────
        // ObservationAccess là cửa phân quyền duy nhất của module: ba nhóm chủ sở hữu khác nhau
        // (GVHD, leader, thành viên hội đồng theo VAI) cộng hai khoá ngược chiều BR-40 và BR-31 —
        // viết lại ở từng handler là bảo đảm một đường ghi sẽ lọt qua một trong hai khoá.
        // ManualJudgmentWriter là đường ghi DUY NHẤT của hai trụ ghi tay, nên hai trụ không bao
        // giờ nhận hai bộ luật khác nhau cho cùng một giá trị.
        services.AddScoped<Observations.Common.ObservationAccess>();
        services.AddScoped<Observations.Common.ClaimSlotReader>();
        services.AddScoped<Observations.Common.ManualJudgmentWriter>();
        services.AddScoped<Observations.Common.OgaReader>();
        services.AddScoped<Observations.Common.IndividualEligibilityCalculator>();
        services.AddScoped<Observations.Common.EligibilityWarningNotifier>();
        services.AddScoped<Observations.Common.EvidenceDossierBuilder>();
        services.AddScoped<Observations.Commands.DemoResultReader>();
        services.AddScoped<Observations.Commands.DemoIssueReader>();
        services.AddScoped<Observations.Commands.MinuteReader>();

        // ── ANL ───────────────────────────────────────────────────────────────
        // AnalyticsAccess là chỗ DUY NHẤT hiện thực lớp thứ ba của NFR-05 (BR-31: hội đồng chờ
        // khoá đánh giá) — viết lại nó ở từng query là bảo đảm một query sẽ để lộ số liệu sớm.
        // MetricCalculator là cửa duy nhất giữa dữ liệu đã đồng bộ và các công thức ở Domain, nên
        // snapshot, dashboard và cảnh báo sớm không bao giờ cho ba con số khác nhau.
        // RepositorySyncService và AnalyticsSnapshotService là job nền, đăng ký ở đây để bộ hẹn
        // giờ của Infrastructure lấy ra từ scope riêng của nó — cùng mẫu với SubmissionSealer.
        services.AddScoped<Analytics.Common.AnalyticsAccess>();
        services.AddScoped<Analytics.Common.CommitFactReader>();
        services.AddScoped<Analytics.Common.MetricCalculator>();
        services.AddScoped<Analytics.Common.EarlyWarningThresholds>();
        services.AddScoped<Analytics.Common.EarlyWarningReader>();
        services.AddScoped<Analytics.Common.RepositorySyncService>();
        services.AddScoped<Analytics.Common.AnalyticsSnapshotService>();

        // ── AI ────────────────────────────────────────────────────────────────
        // AI · hạn mức token theo mốc, model, timeout (FR-AI-01, NFR-27). Mặc định đã là giá trị
        // dùng được, nên thiếu section `Ai` thì hệ thống vẫn chạy — khi đó nhà cung cấp coi như
        // chưa nối và quan sát Industry AI là Unavailable (BR-34).
        services.AddOptions<AiOptions>()
            .Bind(configuration.GetSection(AiOptions.SectionName))
            .ValidateOnStart();

        // AiAccess là cửa phân quyền duy nhất của module, và nó mang một bất đối xứng mà không
        // handler nào được tự hiện thực lại: GVHD đọc kết quả ngay (BR-40 đã đóng trụ của họ), còn
        // hội đồng chỉ thấy `status` tới khi khoá đánh giá (BR-31). AiPromptBuilder là chỗ duy nhất
        // lọc dữ liệu cá nhân trước khi gửi ra ngoài (NFR-26). AiRunService là việc nền, đăng ký ở
        // đây để hàng đợi lấy ra từ scope riêng của nó — cùng mẫu với SubmissionSealer của EVD.
        services.AddScoped<AiAssessment.Common.AiAccess>();
        services.AddScoped<AiAssessment.Common.AiPromptBuilder>();
        services.AddScoped<AiAssessment.Common.AiRunService>();

        // ── TRI ───────────────────────────────────────────────────────────────
        // TriangulationAccess là cửa phân quyền duy nhất: bốn nhóm chủ sở hữu, cộng việc che cột
        // Industry theo BR-31 và che quyết định chưa công bố theo BR-23.
        // DecisionWriteGuard là cửa duy nhất mà các command ghi quyết định đi qua để ép BR-28,
        // BR-32 và BR-35 — viết lại ở từng handler là bảo đảm một handler sẽ cho hội đồng nới kết
        // luận. Cùng lý do với FrameworkEditGuard của FWK.
        // DerivedObservationEngine là chủ sở hữu DUY NHẤT của quan sát dẫn xuất; ClaimResultEngine
        // là chỗ duy nhất gọi thuật toán TRI-2. Hai job nền đăng ký ở đây để bộ hẹn giờ của
        // Infrastructure lấy ra từ scope riêng.
        services.AddScoped<Triangulation.Common.TriangulationAccess>();
        services.AddScoped<Triangulation.Common.DecisionWriteGuard>();
        services.AddScoped<Triangulation.Common.DerivedObservationEngine>();
        services.AddScoped<Triangulation.Common.ClaimResultEngine>();
        services.AddScoped<Triangulation.Common.SuggestedOutcomeReader>();
        services.AddScoped<Triangulation.Common.DefenseScoreAggregator>();
        services.AddScoped<Triangulation.Common.DecisionNotifier>();
        services.AddScoped<Triangulation.Common.ClaimResultRecomputeService>();
        services.AddScoped<Triangulation.Common.RevisionFollowUpService>();
        services.AddScoped<Triangulation.Queries.DecisionReader>();
        services.AddScoped<Triangulation.Queries.DecisionDocumentReader>();
        services.AddScoped<Triangulation.Queries.ScoreSheetReader>();
        services.AddScoped<Triangulation.Queries.CarryOverReader>();

        // ── USR · Báo cáo phân quyền (FR-USR-06) ─────────────────────────────
        // Builder dùng chung bởi job xuất file và endpoint xem xung đột của PM, nên hai bên luôn là
        // MỘT phép kiểm. Processor được việc nền lấy ra từ scope riêng của nó.
        services.AddScoped<PermissionReports.Common.PermissionReportBuilder>();
        services.AddScoped<PermissionReports.Common.PermissionReportExportProcessor>();

        // ── RPT · Báo cáo (FR-RPT-01…05) ─────────────────────────────────────
        // NotificationWriter là đường GHI DUY NHẤT của thông báo trong ứng dụng, và nó được
        // ScheduleNotifier (SCH) cùng DecisionNotifier (TRI) dùng — nên nó phải đăng ký ở đây chứ
        // không ở một khối riêng của RPT: hai module kia nạp nó qua DI, không qua RPT.
        services.AddScoped<Reporting.Common.NotificationWriter>();
        services.AddScoped<Reporting.Common.ReminderService>();
        services.AddScoped<Reporting.Common.RoundSummaryBuilder>();
        services.AddScoped<Reporting.Common.ResearchDatasetBuilder>();
        services.AddScoped<Reporting.Common.RoundSummaryExportProcessor>();
        services.AddScoped<Reporting.Common.ResearchDatasetExportProcessor>();

        return services;
    }
}
