using System.Data;
using System.Reflection;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.SystemConfig;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Infrastructure.Persistence;

/// <summary>
/// DbContext duy nhất của hệ thống. Application chỉ thấy <see cref="IApplicationDbContext"/>.
/// </summary>
/// <remarks>
/// Quy ước dữ liệu (Database Design §0): khoá chính <c>int IDENTITY</c> · enum là
/// <c>nvarchar(30)</c> + CHECK · thời gian là <c>datetime2</c> UTC, tên cột kết thúc bằng <c>At</c> ·
/// mọi bảng nghiệp vụ có một KHOÁ NGHIỆP VỤ được ép bằng UNIQUE index · không xoá cứng dữ liệu
/// đánh giá.
/// </remarks>
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Lecturer> Lecturers => Set<Lecturer>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<PrivacyNoticeAcknowledgement> PrivacyNoticeAcknowledgements => Set<PrivacyNoticeAcknowledgement>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<PrivacyNoticeVersion> PrivacyNoticeVersions => Set<PrivacyNoticeVersion>();
    public DbSet<GeneratedReport> GeneratedReports => Set<GeneratedReport>();
    public DbSet<Notification> Notifications => Set<Notification>();

    // ── ACD — Thiết lập học vụ ────────────────────────────────────────────────
    public DbSet<Term> Terms => Set<Term>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<TeamSupervisor> TeamSupervisors => Set<TeamSupervisor>();
    public DbSet<AssessmentRound> AssessmentRounds => Set<AssessmentRound>();
    public DbSet<RoundCouncilRole> RoundCouncilRoles => Set<RoundCouncilRole>();
    public DbSet<RoundRequiredArtifactType> RoundRequiredArtifactTypes => Set<RoundRequiredArtifactType>();
    public DbSet<TermClone> TermClones => Set<TermClone>();

    // ── REG — Phạm vi và truy vết ─────────────────────────────────────────────
    public DbSet<RegistrationFormVersion> RegistrationFormVersions => Set<RegistrationFormVersion>();
    public DbSet<RegistrationFormChange> RegistrationFormChanges => Set<RegistrationFormChange>();
    public DbSet<RegisteredFeature> RegisteredFeatures => Set<RegisteredFeature>();
    public DbSet<UseCase> UseCases => Set<UseCase>();
    public DbSet<DemoWorkflow> DemoWorkflows => Set<DemoWorkflow>();
    public DbSet<DemoWorkflowUseCase> DemoWorkflowUseCases => Set<DemoWorkflowUseCase>();

    // ── FWK — Khung đánh giá ───────────────────────────────────────────────────
    public DbSet<AssessmentFramework> AssessmentFrameworks => Set<AssessmentFramework>();
    public DbSet<ClaimDefinition> ClaimDefinitions => Set<ClaimDefinition>();
    public DbSet<ClaimSource> ClaimSources => Set<ClaimSource>();
    public DbSet<ClaimStandardRef> ClaimStandardRefs => Set<ClaimStandardRef>();
    public DbSet<ScoreComponent> ScoreComponents => Set<ScoreComponent>();

    // ── SCH — Xếp lịch ─────────────────────────────────────────────
    public DbSet<DailySlotTemplate> DailySlotTemplates => Set<DailySlotTemplate>();
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<LecturerAvailability> LecturerAvailabilities => Set<LecturerAvailability>();
    public DbSet<TeamAvailability> TeamAvailabilities => Set<TeamAvailability>();
    public DbSet<ScheduleRun> ScheduleRuns => Set<ScheduleRun>();
    public DbSet<Council> Councils => Set<Council>();
    public DbSet<CouncilMember> CouncilMembers => Set<CouncilMember>();
    public DbSet<CouncilSlot> CouncilSlots => Set<CouncilSlot>();
    public DbSet<ReviewSession> ReviewSessions => Set<ReviewSession>();
    public DbSet<Submission> Submissions => Set<Submission>();

    // ── EVD — Minh chứng ───────────────────────────────────────────
    public DbSet<SubmissionArtifact> SubmissionArtifacts => Set<SubmissionArtifact>();
    public DbSet<TeamRepository> TeamRepositories => Set<TeamRepository>();

    // ── OBS — Ghi nhận của các nguồn ───────────────────────────────────────────
    public DbSet<ClaimObservation> ClaimObservations => Set<ClaimObservation>();

    public DbSet<ContributionDeclaration> ContributionDeclarations =>
        Set<ContributionDeclaration>();

    public DbSet<DemoIssue> DemoIssues => Set<DemoIssue>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<SessionMinuteEntry> SessionMinuteEntries => Set<SessionMinuteEntry>();
    public DbSet<OgaScore> OgaScores => Set<OgaScore>();

    // ── ANL — Analytics Engine ─────────────────────────────────────────────────
    public DbSet<MetricDefinition> MetricDefinitions => Set<MetricDefinition>();
    public DbSet<RepoCommit> RepoCommits => Set<RepoCommit>();
    public DbSet<RepoCommitFile> RepoCommitFiles => Set<RepoCommitFile>();
    public DbSet<RepoPullRequest> RepoPullRequests => Set<RepoPullRequest>();
    public DbSet<AnalyticsSnapshot> AnalyticsSnapshots => Set<AnalyticsSnapshot>();
    public DbSet<MetricValue> MetricValues => Set<MetricValue>();

    // ── AI — AI Assessment ─────────────────────────────────────────────────────
    public DbSet<AiAssessmentRun> AiAssessmentRuns => Set<AiAssessmentRun>();
    public DbSet<AiClaimResult> AiClaimResults => Set<AiClaimResult>();
    public DbSet<AiFinding> AiFindings => Set<AiFinding>();

    // ── TRI — Triangulation & Decision ─────────────────────────────────────────
    public DbSet<ClaimResult> ClaimResults => Set<ClaimResult>();
    public DbSet<MilestoneDecision> MilestoneDecisions => Set<MilestoneDecision>();
    public DbSet<DecisionApproval> DecisionApprovals => Set<DecisionApproval>();
    public DbSet<DecisionStudentOutcome> DecisionStudentOutcomes => Set<DecisionStudentOutcome>();
    public DbSet<ActionItem> ActionItems => Set<ActionItem>();
    public DbSet<DefenseScore> DefenseScores => Set<DefenseScore>();
    public DbSet<DefenseScoreAggregate> DefenseScoreAggregates => Set<DefenseScoreAggregate>();
    public DbSet<MilestoneCarryOver> MilestoneCarryOvers => Set<MilestoneCarryOver>();

    // ── Bảng của module khác mà ACD phải đọc hoặc trỏ tới ─────────────────────
    public DbSet<ArtifactType> ArtifactTypes => Set<ArtifactType>();
    public DbSet<OgaComponent> OgaComponents => Set<OgaComponent>();

    /// <inheritdoc />
    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken)
    {
        // Production bật EnableRetryOnFailure: transaction do người dùng mở PHẢI chạy trong
        // execution strategy, nếu không EF ném InvalidOperationException ngay lần đầu.
        var strategy = Database.CreateExecutionStrategy();
        var attempt = 0;

        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                // Strategy coi deadlock (1205) là lỗi tạm thời và CHẠY LẠI operation. Lần chạy hỏng để
                // lại entity đã Add/sửa (và AuditLog do interceptor thêm) trong change tracker: không
                // xoá thì lần sau lưu cả chúng (trùng khoá), hoặc truy vấn trả lại entity đã sửa dở thay
                // vì dòng thật trong DB. Vì vậy operation phải tự đọc mọi thứ nó ghi (CLAUDE.md bẫy #9).
                if (attempt++ > 0) ChangeTracker.Clear();

                await using var transaction = await Database.BeginTransactionAsync(isolationLevel, cancellationToken);
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            });
        }
        catch (Exception exception) when (IsDeadlockVictim(exception))
        {
            // Hai transaction Serializable cùng đọc rồi cùng ghi một vùng dữ liệu: SQL Server chọn một
            // bên làm nạn nhân. Đó đúng là xung đột đồng thời mà transaction được mở ra để chặn —
            // người gọi thử lại là được, nên ra 409 chứ không 500.
            throw new ConflictException(
                "Dữ liệu vừa bị một thao tác khác thay đổi cùng lúc. Hãy tải lại rồi thử lại.");
        }
    }

    /// <summary>SQL Server lỗi 1205 — có thể nằm sâu trong <c>DbUpdateException</c>.</summary>
    private static bool IsDeadlockVictim(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: 1205 }) return true;
        }

        return false;
    }

    // SaveChangesAsync của DbContext đã khớp IApplicationDbContext nên không cần khai lại.

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // datetime2 không lưu Kind: đọc lên là Unspecified và System.Text.Json in ra KHÔNG có "Z", nên
        // frontend hiểu nhầm thành giờ địa phương. Mọi thời gian trong DB là UTC (Database Design §0).
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }
}
