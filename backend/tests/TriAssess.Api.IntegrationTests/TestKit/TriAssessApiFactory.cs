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
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.SystemConfig;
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
        builder.UseSetting("Google:AllowedRedirectUris:0", AllowedRedirectUri);
        builder.UseSetting("Google:AllowedHostedDomain", string.Empty);
        builder.UseSetting("Seed:FirstAdminEmail", string.Empty);
        builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:5173");

        // Mọi request của TestServer chung một "IP", và cả collection dùng chung một host — hạn mức
        // thật sẽ làm test sau bị 429 vì test trước. Test về hạn mức dựng host riêng với ngưỡng thấp.
        builder.UseSetting("Auth:LoginRequestsPerMinutePerIp", "100000");
        builder.UseSetting("Auth:PasswordResetRequestsPerHourPerIp", "100000");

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
        });
    }

    /// <summary>Redirect URI duy nhất được cho phép trong test — dùng để kiểm cả nhánh bị từ chối.</summary>
    public const string AllowedRedirectUri = "http://localhost:5173/auth/callback";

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
