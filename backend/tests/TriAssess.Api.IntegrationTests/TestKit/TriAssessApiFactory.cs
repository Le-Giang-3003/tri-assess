using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.SystemConfig;
using TriAssess.Domain.Triangulation;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Api.IntegrationTests.TestKit;

/// <summary>
/// Dựng host thật của Api trên SQLite in-memory.
/// </summary>
/// <remarks>
/// <para>
/// Test đi qua ĐÚNG pipeline của production — xác thực JWT, màn chặn BR-38, exception handler,
/// MediatR behavior. Đó là điều kiện để nghiệm thu <c>NFR-05</c>, vốn yêu cầu test cả trường hợp
/// được phép lẫn bị từ chối: một test gọi handler trực tiếp sẽ bỏ qua đúng phần phân quyền
/// cần kiểm.
/// </para>
/// <para>
/// Ba thứ bị thay so với production: provider database (SQLite thay SQL Server),
/// <c>Database:AutoMigrate</c> bị tắt (migration của SQL Server không chạy được trên SQLite nên
/// schema dựng bằng <c>EnsureCreated</c>), và các secret được đặt bằng giá trị cố định của test.
/// </para>
/// </remarks>
public sealed class TriAssessApiFactory : WebApplicationFactory<Program>
{
    /// <summary>Khoá ký cố định của test — đủ 32 ký tự để HS256 chấp nhận.</summary>
    private const string TestSigningKey = "test-signing-key-for-integration-tests-only-32+";

    private readonly SqliteConnection _connection;
    private readonly IReadOnlyDictionary<string, string?> _settingOverrides;

    /// <param name="settingOverrides">
    /// Cấu hình ghi đè lên mặc định của test — dùng khi một test cần host riêng với ngưỡng khác,
    /// ví dụ hạ hạn mức theo IP xuống vài request để kiểm <c>429</c>.
    /// </param>
    public TriAssessApiFactory(IReadOnlyDictionary<string, string?>? settingOverrides = null)
    {
        _settingOverrides = settingOverrides ?? new Dictionary<string, string?>();

        // Giữ connection mở suốt đời factory: SQLite in-memory xoá database ngay khi
        // connection cuối cùng đóng lại.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Staging);

        builder.UseSetting("Database:AutoMigrate", "false");
        builder.UseSetting("ConnectionStrings:Default", "DataSource=:memory:");
        builder.UseSetting("Jwt:Issuer", "TriAssess.Tests");
        builder.UseSetting("Jwt:Audience", "TriAssess.Tests");
        builder.UseSetting("Jwt:SigningKey", TestSigningKey);
        builder.UseSetting("Google:ClientId", "test-client-id.apps.googleusercontent.com");
        builder.UseSetting("Google:ClientSecret", "test-client-secret");
        builder.UseSetting("Google:AllowedHostedDomain", string.Empty);
        builder.UseSetting("Seed:FirstAdminEmail", string.Empty);

        // Khai ĐÚNG MỘT origin và để allow-list callback của Google cùng origin của CORS dẫn xuất
        // từ nó — giống hệt cách production được cấu hình. Khai thẳng hai key dẫn xuất ở đây sẽ
        // làm mọi test đi vòng qua đường dẫn xuất, tức phần dễ hỏng nhất lại là phần không ai thử:
        // `AllowedRedirectUri` dưới đây phải khớp giá trị dẫn xuất, nên luồng Google của
        // `SignInWithGoogleCommand` sẽ đỏ ngay nếu dẫn xuất sai.
        builder.UseSetting("Frontend:BaseUrl", FrontendBaseUrl);

        // Mọi request của TestServer chung một "IP", và cả collection dùng chung một host — hạn mức
        // thật sẽ làm test sau bị 429 vì test trước. Test về hạn mức dựng host riêng với ngưỡng thấp.
        builder.UseSetting("Auth:LoginRequestsPerMinutePerIp", "100000");
        builder.UseSetting("Auth:PasswordResetRequestsPerHourPerIp", "100000");

        // FR-EVD-05 · TẮT job niêm phong trong test. Nó chạy nền với một DbContext riêng, và host
        // test dùng MỘT SqliteConnection cho cả host — hai context cùng mở trên một connection sẽ
        // chặn nhau (CLAUDE.md bẫy #13). Nghiệp vụ niêm phong được nghiệm thu ở unit test, nơi gọi
        // thẳng SubmissionSealer và điều khiển được đồng hồ.
        builder.UseSetting("Sealing:Enabled", "false");

        // FR-ANL-01, FR-ANL-02 · TẮT hai job của Analytics trong test, cùng lý do bẫy #13 với job
        // niêm phong. Thêm một lý do nữa ở đây: job đồng bộ gọi GitHub THẬT qua mạng, nên để nó
        // chạy trong test là một lời gọi ra ngoài không ai muốn và nó tiêu hạn mức API.
        builder.UseSetting("Analytics:JobsEnabled", "false");

        // TRI · hai job nền (tính lại kết quả nhận định, theo dõi hạn sửa) bị TẮT: chúng ghi vào
        // ClaimObservations, ClaimResults và MilestoneDecisions theo chu kỳ, nên để chúng chạy sẽ
        // làm dữ liệu đổi dưới chân test. Nghiệp vụ của chúng được nghiệm thu ở unit test, nơi
        // đồng hồ điều khiển được.
        builder.UseSetting("Triangulation:JobsEnabled", "false");

        // RPT · job nhắc việc bị TẮT, cùng lý do. Nghiệp vụ được nghiệm thu ở ReminderServiceTests.
        builder.UseSetting("Reminders:JobsEnabled", "false");

        foreach (var (key, value) in _settingOverrides)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureServices(services =>
        {
            // Nạp các controller CHỈ CÓ TRONG TEST (TestKit/ProbeController.cs) — endpoint giả để
            // kiểm hành vi của pipeline phân quyền khi chưa module nào có endpoint thật cần đến.
            services.AddControllers().AddApplicationPart(typeof(TriAssessApiFactory).Assembly);

            // Thay DbContextOptions bằng SQLite. Mọi phần đăng ký khác của AddInfrastructure —
            // interceptor, service, HttpClient — được giữ nguyên.
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions>();

            services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
            {
                options.UseSqlite(_connection);
                options.AddInterceptors(
                    serviceProvider.GetRequiredService<
                        Infrastructure.Persistence.Interceptors.AuditableEntityInterceptor>(),
                    serviceProvider.GetRequiredService<
                        Infrastructure.Persistence.Interceptors.ConcurrencyTokenInterceptor>(),
                    serviceProvider.GetRequiredService<
                        Infrastructure.Persistence.Interceptors.AuditLogInterceptor>());
            });

            // Import (FR-ACD-02, FR-ACD-06): hàng đợi chạy NGAY và file nằm trong bộ nhớ, để test
            // không phụ thuộc thời điểm và không ghi ra đĩa. ImportBatchProcessor, hai trình nhập
            // và SpreadsheetReader vẫn là code thật — xem ImportTestDoubles.cs.
            services.RemoveAll<IBackgroundJobQueue>();
            services.AddSingleton<ImmediateBackgroundJobQueue>();
            services.AddSingleton<IBackgroundJobQueue>(
                sp => sp.GetRequiredService<ImmediateBackgroundJobQueue>());

            services.RemoveAll<IImportFileStore>();
            services.AddSingleton<IImportFileStore, InMemoryImportFileStore>();

            // REG (FR-REG-01, FR-REG-03): cùng lý do — file phiếu đăng ký nằm trong bộ nhớ, còn
            // SHA-256 vẫn được tính thật để NFR-12 được nghiệm thu.
            services.RemoveAll<IRegistrationFormStore>();
            services.AddSingleton<IRegistrationFormStore, InMemoryRegistrationFormStore>();

            // EVD (FR-EVD-01, 03, 07): file minh chứng nằm trong bộ nhớ (SHA-256 vẫn tính thật để
            // NFR-12 được nghiệm thu), và GitHub là stub — test phải chạy offline.
            services.RemoveAll<IArtifactStore>();
            services.AddSingleton<IArtifactStore, InMemoryArtifactStore>();

            services.RemoveAll<IGitHubRepositoryClient>();
            services.AddSingleton<StubGitHubRepositoryClient>();
            services.AddSingleton<IGitHubRepositoryClient>(
                sp => sp.GetRequiredService<StubGitHubRepositoryClient>());

            // AI · client thật gọi API của nhà cung cấp qua mạng và tiêu token thật, nên nó được
            // thay bằng fake. Đăng ký hai lần như StubGitHubRepositoryClient: một lần làm kiểu cụ
            // thể cho test điều khiển, một lần làm interface cho handler.
            services.RemoveAll<IAiAssessmentClient>();
            services.AddSingleton<StubAiAssessmentClient>();
            services.AddSingleton<IAiAssessmentClient>(
                sp => sp.GetRequiredService<StubAiAssessmentClient>());
        });
    }

    /// <summary>Redirect URI duy nhất được cho phép trong test — dùng để kiểm cả nhánh bị từ chối.</summary>
    /// <summary>Nơi frontend chạy — nguồn duy nhất của origin trong host test.</summary>
    public const string FrontendBaseUrl = "http://localhost:5173";

    /// <summary>
    /// URL callback hợp lệ duy nhất. Phải bằng <see cref="FrontendBaseUrl"/> +
    /// <c>Frontend:OAuthCallbackPath</c>, vì host test không khai
    /// <c>Google:AllowedRedirectUris</c> mà để nó dẫn xuất.
    /// </summary>
    public const string AllowedRedirectUri = FrontendBaseUrl + "/auth/callback";

    /// <summary>Phiên bản thông báo xử lý dữ liệu mà test seed — hiệu lực từ trước khi test chạy.</summary>
    public const int PrivacyNoticeVersion = 1;

    /// <summary>
    /// Dựng schema và seed dữ liệu tối thiểu. Gọi một lần trước test đầu tiên.
    /// </summary>
    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // EnsureCreated áp cả HasData, nên bốn Role có sẵn sau lệnh này.
        await db.Database.EnsureCreatedAsync();

        var now = DateTime.UtcNow;

        db.PrivacyNoticeVersions.Add(new PrivacyNoticeVersion
        {
            Version = PrivacyNoticeVersion,
            DataCollected = "Dữ liệu dùng cho test",
            Purposes = "Chạy test",
            Retention = "Tới khi test xong",
            LlmDisclosure = "Không gửi đi đâu",
            Contact = "Nhóm phát triển",
            ContentMarkdown = "## Thông báo xử lý dữ liệu dùng cho test",
            EffectiveAt = now.AddDays(-1),
            PublishedAt = now.AddDays(-1),
        });

        await db.SaveChangesAsync();
    }

    /// <summary>Tạo một tài khoản để test, kèm role và tuỳ chọn mật khẩu.</summary>
    public async Task<User> CreateUserAsync(
        string email,
        string? password = null,
        bool isActive = true,
        int roleId = RoleNames.Ids.Student,
        bool acknowledgePrivacyNotice = false)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var now = DateTime.UtcNow;

        var existing = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (existing is not null)
        {
            if (password is not null) existing.SetPassword(hasher.Hash(password), now);
            existing.IsActive = isActive;
            await db.SaveChangesAsync();
            return existing;
        }

        var user = new User
        {
            Email = email,
            FullName = email.Split('@')[0],
            IsActive = isActive,
        };

        if (password is not null) user.SetPassword(hasher.Hash(password), now);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId, AssignedAt = now });

        if (acknowledgePrivacyNotice)
        {
            db.PrivacyNoticeAcknowledgements.Add(new PrivacyNoticeAcknowledgement
            {
                UserId = user.Id,
                NoticeVersion = PrivacyNoticeVersion,
                AcknowledgedAt = now,
            });
        }

        await db.SaveChangesAsync();

        return user;
    }

    /// <summary>Cấp thêm role cho một tài khoản — cho các ca một người mang hai role.</summary>
    public async Task AddRoleAsync(int userId, int roleId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId, AssignedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
    }

    /// <summary>Thêm hồ sơ sinh viên cho một tài khoản — cần cho các endpoint của FR-USR-04.</summary>
    public async Task AddStudentProfileAsync(int userId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.Students.Add(new Student { UserId = userId, StudentCode = "SE" + userId.ToString("D6") });
        await db.SaveChangesAsync();
    }

    /// <summary>Thêm hồ sơ giảng viên cho một tài khoản — cần cho phân công GVHD (FR-ACD-03).</summary>
    public async Task AddLecturerProfileAsync(int userId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.Lecturers.Add(new Lecturer { UserId = userId, LecturerCode = "LEC" + userId.ToString("D4") });
        await db.SaveChangesAsync();
    }

    // ── ACD ──────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Thêm một kỳ kèm bảy phần OGA của syllabus — giống hệ quả của <c>POST /terms</c>, nhưng
    /// không đi qua HTTP nên test nào cần một kỳ sẵn có không phải tự dựng nó.
    /// </summary>
    public async Task<Term> CreateTermAsync(string code, string status = TermStatuses.Active)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var term = new Term
        {
            Code = code,
            Name = $"Kỳ {code}",
            StartDate = new DateOnly(2026, 9, 1),
            EndDate = new DateOnly(2026, 12, 31),
            Status = status,
        };

        foreach (var seed in OgaSyllabus.Seed)
        {
            term.OgaComponents.Add(new OgaComponent
            {
                ReportNo = seed.ReportNo,
                Name = seed.Name,
                WeightPercent = seed.WeightPercent,
                MinPartScore = OgaSyllabus.DefaultMinPartScore,
            });
        }

        db.Terms.Add(term);
        await db.SaveChangesAsync();

        return term;
    }

    /// <summary>
    /// Thêm một khung đánh giá đã <c>Published</c> — trạng thái duy nhất gán được cho một mốc
    /// (FR-ACD-04, BR-21). Module FWK chưa có endpoint nào, nên test seed thẳng vào database.
    /// </summary>
    public async Task<AssessmentFramework> CreateFrameworkAsync(
        string milestoneType,
        string? code = null,
        int version = 1,
        string status = FrameworkStatuses.Published)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var anyUserId = await db.Users.Select(u => u.Id).FirstAsync();

        var framework = new AssessmentFramework
        {
            Code = code ?? $"SE-{milestoneType}-{Guid.NewGuid():N}"[..28],
            Version = version,
            MilestoneType = milestoneType,
            Name = $"Khung {milestoneType}",
            Status = status,
            PublishedAt = status == FrameworkStatuses.Published ? DateTime.UtcNow : null,
            PublishedByUserId = status == FrameworkStatuses.Published ? anyUserId : null,
            CreatedByUserId = anyUserId,
        };

        db.AssessmentFrameworks.Add(framework);
        await db.SaveChangesAsync();

        return framework;
    }

    /// <summary>Thêm một mốc kèm vai hội đồng mặc định của loại mốc.</summary>
    public async Task<AssessmentRound> CreateRoundAsync(
        int termId,
        string milestoneType = MilestoneTypes.ScopeReview,
        int sequence = 1,
        int? frameworkId = null,
        string status = RoundStatuses.Draft,
        DateTime? slotRegistrationDeadline = null)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var defaults = AcademicDefaults.ByMilestoneType[milestoneType];

        var round = new AssessmentRound
        {
            TermId = termId,
            MilestoneType = milestoneType,
            OutcomeMode = defaults.OutcomeMode,
            Name = $"{milestoneType} #{sequence}",
            Sequence = sequence,
            FrameworkId = frameworkId,
            SlotRegistrationDeadline = slotRegistrationDeadline,
            ReviewerPolicy = defaults.ReviewerPolicy,
            Status = status,
        };

        foreach (var (councilRole, memberCount) in defaults.CouncilRoleCounts)
        {
            round.CouncilRoles.Add(new RoundCouncilRole
            {
                CouncilRole = councilRole,
                MemberCount = memberCount,
            });
        }

        db.AssessmentRounds.Add(round);
        await db.SaveChangesAsync();

        return round;
    }

    /// <summary>Thêm một nhóm kèm leader, để test lớp 2 của NFR-05 (FR-ACD-05).</summary>
    public async Task<Team> CreateTeamAsync(int termId, string projectCode, int leaderStudentId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var team = new Team
        {
            TermId = termId,
            ProjectCode = projectCode,
            NameEn = $"Project {projectCode}",
            Status = TeamStatuses.Active,
        };

        team.Members.Add(new TeamMember
        {
            StudentId = leaderStudentId,
            IsLeader = true,
            JoinedAt = DateTime.UtcNow,
        });

        db.Teams.Add(team);
        await db.SaveChangesAsync();

        return team;
    }

    // ── REG ──────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Đặt hạn chốt baseline của một kỳ — điều kiện của FR-REG-05. Dựng trực tiếp thay vì gọi
    /// <c>PATCH /terms/{id}</c> để test của REG không phụ thuộc vào một endpoint của ACD.
    /// </summary>
    public async Task SetBaselineDeadlineAsync(int termId, DateTime baselineDeadline)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var term = await db.Terms.FirstAsync(t => t.Id == termId);
        term.BaselineDeadline = baselineDeadline;

        await db.SaveChangesAsync();
    }

    /// <summary>Id của một tính năng theo mã, trong một phiên bản phiếu.</summary>
    public async Task<int> GetFeatureIdAsync(int formVersionId, string code)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.RegisteredFeatures
            .Where(f => f.FormVersionId == formVersionId && f.Code == code)
            .Select(f => f.Id)
            .FirstAsync();
    }

    /// <summary>Id của một use case theo mã, trong một nhóm.</summary>
    public async Task<int> GetUseCaseIdAsync(int teamId, string code)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.UseCases
            .Where(u => u.TeamId == teamId && u.Code == code)
            .Select(u => u.Id)
            .FirstAsync();
    }

    /// <summary>Phân công một giảng viên làm GVHD của một nhóm — lớp 2 của NFR-05 cho REG.</summary>
    public async Task AddTeamSupervisorAsync(int teamId, int lecturerUserId, bool isPrimary = true)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.TeamSupervisors.Add(new TeamSupervisor
        {
            TeamId = teamId,
            LecturerId = lecturerUserId,
            IsPrimary = isPrimary,
        });

        await db.SaveChangesAsync();
    }

    /// <summary>Thêm một thành viên nhóm KHÔNG phải leader — để test nhánh bị từ chối của BR-05.</summary>
    public async Task AddTeamMemberAsync(int teamId, int studentUserId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.TeamMembers.Add(new TeamMember
        {
            TeamId = teamId,
            StudentId = studentUserId,
            IsLeader = false,
            JoinedAt = DateTime.UtcNow,
        });

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Đổi trạng thái một mốc TRỰC TIẾP, không qua FR-ACD-08.
    /// </summary>
    /// <remarks>
    /// Đi tắt có chủ ý: test của module SCH cần mốc ở <c>SlotRegistration</c> hay
    /// <c>Scheduling</c> làm TIỀN ĐỀ, còn các điều kiện của từng bước chuyển đã có test riêng ở
    /// FR-ACD-08. Đi qua đường chính thức ở đây chỉ làm mỗi test SCH phải dựng thêm nửa tá dữ liệu
    /// không liên quan tới thứ nó đang kiểm.
    /// </remarks>
    public async Task SetRoundStatusAsync(int roundId, string status)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var round = await db.AssessmentRounds.FirstAsync(r => r.Id == roundId);
        round.Status = status;

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Một mục cần xử lý THẬT của nhóm: mốc Review 1 đã công bố quyết định, quyết định có một mục.
    /// </summary>
    /// <remarks>
    /// Dùng cho tiêu chí <c>reasonActionItemId</c> của FR-REG-02: dòng Record of Changes phải dẫn
    /// về một mục cần xử lý của CHÍNH nhóm, nên tiền đề là cả chuỗi mốc → quyết định → mục.
    /// Ghi thẳng qua DbContext: chuỗi API của TRI đã được nghiệm thu ở <c>TriEndpointTests</c>.
    /// </remarks>
    public async Task<int> CreateActionItemAsync(
        int termId,
        int teamId,
        int lecturerId,
        string priority = ActionItemPriorities.Mandatory)
    {
        var framework = await CreateFrameworkAsync(
            MilestoneTypes.ScopeReview, $"SE-AI-{Guid.NewGuid():N}"[..20]);

        var round = await CreateRoundAsync(
            termId,
            MilestoneTypes.ScopeReview,
            sequence: 9,
            frameworkId: framework.Id,
            status: RoundStatuses.Closed);

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var decision = new MilestoneDecision
        {
            TeamId = teamId,
            RoundId = round.Id,
            FrameworkId = framework.Id,
            FrameworkVersion = framework.Version,
            Status = DecisionStatuses.Published,
            PreparedByLecturerId = lecturerId,
            PublishedByLecturerId = lecturerId,
            PublishedAt = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        db.MilestoneDecisions.Add(decision);
        await db.SaveChangesAsync();

        var item = new ActionItem
        {
            DecisionId = decision.Id,
            Code = "AI-01",
            Priority = priority,
            Title = "Thu hẹp phạm vi theo góp ý của Hội đồng Review 1",
            Status = ActionItemStatuses.Open,
            SortOrder = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        db.ActionItems.Add(item);
        await db.SaveChangesAsync();

        return item.Id;
    }

    /// <summary>Sinh slot cho một mốc bằng khuôn của BR-10 (FR-SCH-02).</summary>
    public async Task<List<TimeSlot>> CreateTimeSlotsAsync(int roundId, int dayCount = 2)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var slots = new List<TimeSlot>();
        var firstDay = new DateOnly(2026, 11, 10);

        for (var day = 0; day < dayCount; day++)
        {
            foreach (var template in SlotTemplateSeed.Slots)
            {
                var date = firstDay.AddDays(day);

                var slot = new TimeSlot
                {
                    RoundId = roundId,
                    SlotNumber = template.SlotNumber,
                    StartAt = DateTime.SpecifyKind(
                        date.ToDateTime(template.Start) - ReviewScheduleMath.CampusUtcOffset,
                        DateTimeKind.Utc),
                    EndAt = DateTime.SpecifyKind(
                        date.ToDateTime(template.End) - ReviewScheduleMath.CampusUtcOffset,
                        DateTimeKind.Utc),
                    CreatedAt = DateTime.UtcNow,
                };

                db.TimeSlots.Add(slot);
                slots.Add(slot);
            }
        }

        await db.SaveChangesAsync();

        return slots.OrderBy(s => s.StartAt).ToList();
    }

    /// <summary>Khai một giảng viên rảnh ở các slot cho trước (FR-SCH-03).</summary>
    public async Task AddLecturerAvailabilityAsync(int lecturerUserId, IEnumerable<int> timeSlotIds)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        foreach (var timeSlotId in timeSlotIds)
        {
            db.LecturerAvailabilities.Add(new LecturerAvailability
            {
                LecturerId = lecturerUserId,
                TimeSlotId = timeSlotId,
                CreatedAt = DateTime.UtcNow,
            });
        }

        await db.SaveChangesAsync();
    }

    /// <summary>Khai một nhóm rảnh ở các slot cho trước (FR-SCH-04).</summary>
    public async Task AddTeamAvailabilityAsync(
        int teamId,
        int registeredByStudentId,
        IEnumerable<int> timeSlotIds)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        foreach (var timeSlotId in timeSlotIds)
        {
            db.TeamAvailabilities.Add(new TeamAvailability
            {
                TeamId = teamId,
                TimeSlotId = timeSlotId,
                RegisteredByStudentId = registeredByStudentId,
                CreatedAt = DateTime.UtcNow,
            });
        }

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Thêm một bộ minh chứng cho một nhóm ở một mốc (EVD §7.2).
    /// </summary>
    /// <remarks>
    /// Đi tắt có chủ ý: bộ minh chứng được tạo khi lịch được áp dụng (FR-SCH-06), và dựng cả chuỗi
    /// slot → lịch rảnh → lần chạy → áp dụng cho mỗi test EVD là nửa tá dữ liệu không liên quan
    /// tới thứ nó đang kiểm. Đường chính thức đã có test riêng ở SCH.
    /// </remarks>
    public async Task<Submission> CreateSubmissionAsync(
        int teamId,
        int roundId,
        string status = SubmissionStatuses.Draft,
        DateTime? lockAt = null)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var now = DateTime.UtcNow;

        var submission = new Submission
        {
            TeamId = teamId,
            RoundId = roundId,
            Status = status,
            LockAt = lockAt ?? now.AddDays(7),
            FinalizedAt = status == SubmissionStatuses.Draft ? null : now,
            SealedAt = status == SubmissionStatuses.Sealed ? now : null,
        };

        db.Submissions.Add(submission);
        await db.SaveChangesAsync();

        return submission;
    }

    /// <summary>Khai tài liệu BẮT BUỘC của một mốc (FR-ACD-04).</summary>
    public async Task AddRequiredArtifactTypesAsync(int roundId, params string[] codes)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        foreach (var code in codes)
        {
            db.RoundRequiredArtifactTypes.Add(new RoundRequiredArtifactType
            {
                RoundId = roundId,
                ArtifactTypeCode = code,
            });
        }

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Dựng nội dung <c>multipart/form-data</c> để tải một tài liệu minh chứng lên (FR-EVD-01).
    /// </summary>
    /// <param name="fileBytes">
    /// <c>null</c> = không gửi file; dùng để test nhánh <c>externalUrl</c> và nhánh thiếu nội dung.
    /// </param>
    public static MultipartFormDataContent ArtifactUpload(
        string artifactTypeCode,
        byte[]? fileBytes,
        string fileName = "report.pdf",
        string? externalUrl = null,
        string? changeNote = null)
    {
        var content = new MultipartFormDataContent
        {
            { new StringContent(artifactTypeCode), "artifactTypeCode" },
        };

        if (externalUrl is not null) content.Add(new StringContent(externalUrl), "externalUrl");
        if (changeNote is not null) content.Add(new StringContent(changeNote), "changeNote");

        if (fileBytes is not null)
        {
            var file = new ByteArrayContent(fileBytes);
            file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
                "application/octet-stream");

            content.Add(file, "file", fileName);
        }

        return content;
    }

    /// <summary>Nội dung PDF hợp lệ — chữ ký <c>%PDF</c> là thứ NFR-07 kiểm.</summary>
    public static byte[] PdfBytes(int sizeBytes = 2048)
    {
        var bytes = new byte[sizeBytes];
        "%PDF-1.7\n"u8.CopyTo(bytes);

        return bytes;
    }

    /// <summary>Thêm một phòng (FR-SCH-08).</summary>
    public async Task<Room> CreateRoomAsync(string code, string? building = "Beta")
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var room = new Room { Code = code, Building = building, IsActive = true };

        db.Rooms.Add(room);
        await db.SaveChangesAsync();

        return room;
    }

    /// <summary>
    /// Thêm một phiên bản phiếu đăng ký kèm tính năng. Mặc định là bản v1.0 ở <c>Approved</c> —
    /// trạng thái mà FR-REG-01 tạo ra, và tiền đề của mọi test FR-REG-02…05.
    /// </summary>
    public async Task<RegistrationFormVersion> CreateRegistrationVersionAsync(
        int teamId,
        int approvedByLecturerId,
        int sequence = RegistrationVersionLabels.InitialSequence,
        string? status = null,
        params string[] featureCodes)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        status ??= sequence == RegistrationVersionLabels.InitialSequence
            ? RegistrationVersionStatuses.Approved
            : RegistrationVersionStatuses.Draft;

        var isDraft = status == RegistrationVersionStatuses.Draft;
        var isReviewed = status is RegistrationVersionStatuses.Approved
            or RegistrationVersionStatuses.Baseline;
        var now = DateTime.UtcNow;

        var version = new RegistrationFormVersion
        {
            TeamId = teamId,
            Sequence = sequence,
            VersionLabel = sequence == RegistrationVersionLabels.InitialSequence
                ? RegistrationVersionLabels.InitialLabel
                : RegistrationVersionLabels.ForSequence(sequence),
            Status = status,

            // CHECK constraint đòi bản không-Draft phải có đủ file + SHA-256 + SubmittedAt.
            FileName = isDraft ? null : "phieu.pdf",
            StorageKey = isDraft ? null : "seed.pdf",
            Sha256 = isDraft ? null : new string('a', 64),
            SubmittedAt = isDraft ? null : now,
            ApprovedAt = isReviewed ? now : null,
            ApprovedByLecturerId = isReviewed ? approvedByLecturerId : null,
            BaselineAt = status == RegistrationVersionStatuses.Baseline ? now : null,
        };

        foreach (var code in featureCodes)
        {
            version.Features.Add(new RegisteredFeature
            {
                Code = code,
                Title = $"Tính năng {code}",
                ActorName = "Student",
                Priority = FeaturePriorities.Must,
            });
        }

        db.RegistrationFormVersions.Add(version);
        await db.SaveChangesAsync();

        return version;
    }

    /// <summary>Thêm một use case vào sổ use case của một nhóm.</summary>
    public async Task<UseCase> CreateUseCaseAsync(
        int teamId,
        string code,
        int? featureId = null,
        string teamStatus = UseCaseTeamStatuses.NotStarted,
        string demoResult = UseCaseDemoResults.NotDemoed)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var useCase = new UseCase
        {
            TeamId = teamId,
            Code = code,
            Name = $"Use case {code}",
            FeatureId = featureId,
            RegisteredInReport3 = true,
            TransactionCount = 3,
            TeamStatus = teamStatus,
            DemoResult = demoResult,
        };

        db.UseCases.Add(useCase);
        await db.SaveChangesAsync();

        return useCase;
    }

    /// <summary>Thêm một demo workflow kèm use case nó bao phủ.</summary>
    public async Task<DemoWorkflow> CreateDemoWorkflowAsync(
        int teamId,
        string code,
        bool hasExceptionBranch = false,
        DateTime? frozenAt = null,
        params int[] useCaseIds)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var workflow = new DemoWorkflow
        {
            TeamId = teamId,
            Code = code,
            Title = $"Workflow {code}",
            Actors = "Student",
            ExpectedResult = "Quan sát được kết quả",
            HasExceptionBranch = hasExceptionBranch,
            DurationMinutes = 10,
            SortOrder = await db.DemoWorkflows.CountAsync(w => w.TeamId == teamId) + 1,
            FrozenAt = frozenAt,
        };

        foreach (var useCaseId in useCaseIds)
        {
            workflow.UseCaseLinks.Add(new DemoWorkflowUseCase { UseCaseId = useCaseId });
        }

        db.DemoWorkflows.Add(workflow);
        await db.SaveChangesAsync();

        return workflow;
    }

    /// <summary>
    /// Dựng body <c>multipart/form-data</c> của FR-REG-01: một file cộng danh sách tính năng theo
    /// cú pháp form lồng của ASP.NET (<c>features[0].code</c>, …).
    /// </summary>
    public static MultipartFormDataContent RegistrationFormUpload(
        string fileName = "phieu-dang-ky.pdf",
        string content = "noi dung phieu dang ky",
        params string[] featureCodes)
    {
        var file = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(content));
        file.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");

        var form = new MultipartFormDataContent { { file, "file", fileName } };

        for (var index = 0; index < featureCodes.Length; index++)
        {
            form.Add(new StringContent(featureCodes[index]), $"features[{index}].code");
            form.Add(
                new StringContent($"Tính năng {featureCodes[index]}"), $"features[{index}].title");
            form.Add(new StringContent("Student"), $"features[{index}].actorName");
            form.Add(new StringContent("Must"), $"features[{index}].priority");
            form.Add(new StringContent("false"), $"features[{index}].isOutOfScope");
        }

        return form;
    }

    /// <summary>
    /// Chạy các việc nền đang chờ (hiện chỉ có xử lý import). Gọi sau khi endpoint trả <c>202</c>
    /// và TRƯỚC khi poll trạng thái — xem <see cref="ImmediateBackgroundJobQueue"/>.
    /// </summary>
    public Task RunPendingJobsAsync() =>
        Services.GetRequiredService<ImmediateBackgroundJobQueue>().RunPendingAsync();

    /// <summary>
    /// Dựng nội dung CSV để gửi qua <c>multipart/form-data</c> — endpoint import nhận cả
    /// <c>.xlsx</c> và <c>.csv</c>, và CSV đọc được bằng mắt khi test đỏ.
    /// </summary>
    public static MultipartFormDataContent CsvUpload(string csv, string fileName = "danh-sach.csv")
    {
        var content = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(csv));
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/csv");

        return new MultipartFormDataContent { { content, "file", fileName } };
    }

    /// <summary>
    /// Phát access token THẬT cho một tài khoản, qua đúng <see cref="IJwtTokenService"/> mà
    /// production dùng.
    /// </summary>
    /// <remarks>
    /// Tạo kèm một <c>RefreshTokens</c> để claim <c>sid</c> trỏ tới bản ghi tồn tại — nếu không,
    /// các endpoint phụ thuộc phiên hiện tại (đăng xuất, đổi mật khẩu) sẽ không tìm thấy gì.
    /// </remarks>
    public async Task<string> IssueAccessTokenAsync(int userId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var tokens = scope.ServiceProvider.GetRequiredService<ISecureTokenService>();

        var user = await db.Users.FirstAsync(u => u.Id == userId);
        var roles = await db.UserRoles
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.Role.Name)
            .ToListAsync();

        var refreshToken = new RefreshToken
        {
            UserId = userId,
            TokenHash = tokens.HashToken(tokens.GenerateToken()),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
        };

        db.RefreshTokens.Add(refreshToken);
        await db.SaveChangesAsync();

        return jwt.CreateAccessToken(user.Id, user.Email, user.FullName, roles, refreshToken.Id).Value;
    }

    /// <summary>HttpClient đã gắn Bearer token của một tài khoản.</summary>
    public async Task<HttpClient> CreateAuthenticatedClientAsync(int userId)
    {
        var client = CreateClient();
        var token = await IssueAccessTokenAsync(userId);

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}
