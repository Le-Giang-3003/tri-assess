using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Infrastructure.Persistence;

/// <summary>Cấu hình seed lúc deploy, bind từ section <c>Seed</c>.</summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    /// <summary>
    /// Email của tài khoản Admin ĐẦU TIÊN. BR-20 nói tài khoản này được seed lúc deploy — nó là
    /// cách duy nhất để có người đăng nhập được lần đầu, vì không có tự đăng ký (BR-06) và
    /// mọi tài khoản khác đến từ import.
    /// </summary>
    public string? FirstAdminEmail { get; set; }

    public string FirstAdminFullName { get; set; } = "System Administrator";

    /// <summary>
    /// Mật khẩu dự phòng cho Admin đầu tiên, CHỈ dùng khi môi trường chưa cấu hình được Google.
    /// Để trống thì Admin đăng nhập bằng Google như mọi người.
    /// </summary>
    public string? FirstAdminPassword { get; set; }

    /// <summary>
    /// Tài khoản thử theo role để xem dashboard của từng vai. CHỈ khai ở
    /// <c>appsettings.Development.json</c> (gitignored); để trống thì không seed gì.
    /// </summary>
    public List<DevAccountSeed> DevAccounts { get; set; } = [];

    /// <summary>Seed dữ liệu giả (kỳ, nhóm, hội đồng…) — xem <see cref="DemoDataSeeder"/>. Chỉ bật ở dev.</summary>
    public bool DemoData { get; set; }
}

/// <summary>Một tài khoản thử: <c>Role</c> là một trong <see cref="RoleNames"/>.</summary>
public sealed class DevAccountSeed
{
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Role { get; set; } = "";
    public string Password { get; set; } = "";
}

/// <summary>
/// Seed dữ liệu tối thiểu để hệ thống chạy được: tài khoản Admin đầu tiên, phiên bản 1 của thông
/// báo xử lý dữ liệu, và khoá cấu hình <c>ai.enabled</c>.
/// </summary>
/// <remarks>
/// <para>
/// IDEMPOTENT: chạy lại nhiều lần không tạo trùng. Khớp dòng theo KHOÁ NGHIỆP VỤ (email, key)
/// chứ không theo <c>Id</c> — EF Core không có <c>Id</c> trước <c>SaveChanges</c>, và id không
/// bao giờ được khớp giữa các môi trường (Database Design v3.8 §0).
/// </para>
/// <para>
/// Bốn <c>Roles</c> được seed bằng <c>HasData</c> trong migration vì chúng là lookup cố định.
/// </para>
/// </remarks>
public sealed class DatabaseSeeder(
    ApplicationDbContext db,
    IPasswordHasher passwordHasher,
    IDateTimeProvider clock,
    IOptions<SeedOptions> seedOptions,
    ILogger<DatabaseSeeder> logger)
{
    private readonly SeedOptions _seed = seedOptions.Value;

    /// <summary>Chạy toàn bộ seed. Gọi một lần lúc khởi động.</summary>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedPrivacyNoticeAsync(cancellationToken);
        await SeedFirstAdminAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await SeedDevAccountsAsync(cancellationToken);

        // Sau SaveChanges vì khung cần một Users.Id thật làm CreatedByUserId.
        await SeedAssessmentFrameworksAsync(cancellationToken);
    }

    /// <summary>
    /// FR-FWK-06 · Seed bộ khung đánh giá của Fall 2026: <c>SE-REVIEW-1 v1</c> ·
    /// <c>SE-REVIEW-2 v1</c> · <c>SE-COMMITTEE-1.1 v1</c>, kèm nhận định, nguồn bằng chứng và neo
    /// tiêu chuẩn (FR-FWK-01, 02, 03).
    /// </summary>
    /// <remarks>
    /// <para>
    /// IDEMPOTENT theo KHOÁ NGHIỆP VỤ <c>(Code, Version)</c>: khung đã có thì BỎ QUA HẲN, không
    /// cập nhật. Cập nhật sẽ ghi đè những gì PM đã sửa, và với khung đã publish thì nó còn vi phạm
    /// BR-21 — kết quả của một kỳ đã đóng không còn giải thích được bằng bộ ngưỡng đã dùng để ra nó.
    /// </para>
    /// <para>
    /// Seed ra <c>Draft</c>, KHÔNG phải <c>Published</c>: bốn việc còn mở của SRS §5.4 (#2 mức
    /// trần A1/A2 · #3 bộ thành phần điểm 1.2 · #4 ngưỡng và dung sai · #5 tên <c>CheckKey</c> của
    /// C1a và C3) ăn thẳng vào dữ liệu của hai khung Council. Publish là cửa một chiều, nên seed ra
    /// <c>Published</c> sẽ khoá cứng những con số chưa ai chốt — xem <see cref="FrameworkCatalog"/>.
    /// PM tự publish khi GVHD đã chốt, và <c>GET /frameworks/{id}/publish/preflight</c> liệt kê
    /// đúng những ô còn trống.
    /// </para>
    /// </remarks>
    private async Task SeedAssessmentFrameworksAsync(CancellationToken cancellationToken)
    {
        var createdByUserId = await db.Users
            .OrderBy(u => u.Id)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (createdByUserId is null)
        {
            logger.LogWarning(
                "Chưa có tài khoản nào nên không seed khung đánh giá (FR-FWK-06). "
                + "Cấu hình Seed:FirstAdminEmail rồi khởi động lại — xem CLAUDE.md §0.2.");
            return;
        }

        var seededCodes = new List<string>();

        foreach (var seed in FrameworkCatalog.Seed)
        {
            var exists = await db.AssessmentFrameworks.AnyAsync(
                f => f.Code == seed.Code && f.Version == FrameworkSeed.SeedVersion,
                cancellationToken);

            if (exists) continue;

            db.AssessmentFrameworks.Add(ToEntity(seed, createdByUserId.Value));
            seededCodes.Add($"{seed.Code} v{FrameworkSeed.SeedVersion}");
        }

        if (seededCodes.Count == 0) return;

        // Cả ba khung và toàn bộ cây con trong MỘT SaveChangesAsync: EF tự sắp thứ tự insert và
        // tự điền khoá ngoại, nên không có lúc nào tồn tại một khung chưa có nhận định.
        await db.SaveChangesAsync(cancellationToken);

        logger.LogWarning(
            "Đã seed {Count} khung đánh giá ở trạng thái Draft: {Codes}. "
            + "Program Manager phải rà ngưỡng và mức trần rồi tự publish — SRS §5.4 việc còn mở #2, #4, #5. "
            + "Khung SE-DEFENSE-1.2 chưa seed vì bộ thành phần điểm chưa được chốt (#3).",
            seededCodes.Count,
            string.Join(", ", seededCodes));
    }

    /// <summary>Dựng cả cây entity của một khung từ bộ seed.</summary>
    private static AssessmentFramework ToEntity(FrameworkSeed seed, int createdByUserId)
    {
        var framework = new AssessmentFramework
        {
            Code = seed.Code,
            Version = FrameworkSeed.SeedVersion,
            MilestoneType = seed.MilestoneType,
            Name = seed.Name,
            SourceDocument = seed.SourceDocument,
            Status = FrameworkStatuses.Draft,
            CreatedByUserId = createdByUserId,
        };

        var sortOrder = 0;

        foreach (var claimSeed in seed.Claims)
        {
            var claim = new ClaimDefinition
            {
                Code = claimSeed.Code,
                Category = claimSeed.Category,
                Title = claimSeed.Title,
                Description = claimSeed.Description,
                GuidanceForTeams = claimSeed.GuidanceForTeams,
                ValueType = claimSeed.ValueType,
                Scope = claimSeed.Scope,
                Comparator = claimSeed.Comparator,
                Threshold = claimSeed.Threshold,
                Tolerance = claimSeed.Tolerance,
                IsCritical = claimSeed.IsCritical,
                ConsequenceScope = claimSeed.ConsequenceScope,
                CeilingOnNotMet = claimSeed.CeilingOnNotMet,
                CeilingOnNeedsRevision = claimSeed.CeilingOnNeedsRevision,
                CeilingOnFail = claimSeed.CeilingOnFail,

                // Thứ tự trong bộ seed CHÍNH LÀ thứ tự hiển thị: nó theo đúng thứ tự của SRS §5.5.5,
                // và người đọc hội đồng quen với dãy A1, A2, A3, B1… theo thứ tự đó.
                SortOrder = ++sortOrder,
            };

            foreach (var sourceSeed in claimSeed.Sources)
            {
                claim.Sources.Add(new ClaimSource
                {
                    Source = sourceSeed.Source,
                    IsRequired = sourceSeed.IsRequired,
                    Origin = sourceSeed.Origin,
                    CheckKey = sourceSeed.CheckKey,
                    PassThreshold = sourceSeed.PassThreshold,
                    FailThreshold = sourceSeed.FailThreshold,
                    InputHint = sourceSeed.InputHint,
                });
            }

            foreach (var refSeed in claimSeed.StandardRefs)
            {
                claim.StandardRefs.Add(new ClaimStandardRef
                {
                    Standard = refSeed.Standard,
                    Reference = refSeed.Reference,
                    Note = refSeed.Note,
                });
            }

            framework.Claims.Add(claim);
        }

        return framework;
    }

    /// <summary>
    /// Seed phiên bản 1 của thông báo xử lý dữ liệu nếu bảng còn trống, và khoá <c>ai.enabled</c>
    /// nếu chưa có. Nội dung là BẢN NHÁP có đánh dấu rõ — Admin phải đăng phiên bản thật trước
    /// pilot, vì FR-USR-05 yêu cầu nêu đúng nhà cung cấp LLM nào nhận tài liệu và mã nguồn.
    /// </summary>
    private async Task SeedPrivacyNoticeAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        if (!await db.PrivacyNoticeVersions.AnyAsync(cancellationToken))
        {
            db.PrivacyNoticeVersions.Add(new PrivacyNoticeVersion
            {
                Version = 1,
                DataCollected = DraftDataCollected,
                Purposes = DraftPurposes,
                Retention = DraftRetention,
                LlmDisclosure = DraftLlmDisclosure,
                Contact = DraftContact,
                ContentMarkdown = PrivacyNoticeVersion.ComposeMarkdown(
                    DraftDataCollected, DraftPurposes, DraftRetention, DraftLlmDisclosure, DraftContact),
                EffectiveAt = now,
                PublishedAt = now,
            });

            logger.LogWarning(
                "Đã seed thông báo xử lý dữ liệu phiên bản 1 (BẢN NHÁP). "
                + "Admin phải đăng phiên bản thật trước pilot — FR-USR-05 yêu cầu nêu rõ nhà cung cấp LLM nào nhận dữ liệu.");
        }

        if (!await db.SystemSettings.AnyAsync(s => s.Key == SystemSettingKeys.AiEnabled, cancellationToken))
        {
            db.SystemSettings.Add(new SystemSetting
            {
                Key = SystemSettingKeys.AiEnabled,
                Value = "true",
                Description = "Giá trị mặc định của Terms.AiEnabled khi tạo kỳ mới. Công tắc AI theo kỳ nằm ở Terms (FR-AI-05, BR-34).",
                IsRequired = true,
                UpdatedAt = now,
            });
        }
    }

    /// <summary>
    /// Seed tài khoản Admin đầu tiên theo <c>Seed:FirstAdminEmail</c> (BR-20).
    /// Bỏ qua nếu không cấu hình, hoặc nếu đã có bất kỳ tài khoản Admin nào.
    /// </summary>
    private async Task SeedFirstAdminAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_seed.FirstAdminEmail))
        {
            logger.LogWarning(
                "Chưa cấu hình Seed:FirstAdminEmail nên không seed Admin. "
                + "Không có tài khoản nào đăng nhập được cho tới khi cấu hình nó — xem CLAUDE.md §0.2.");
            return;
        }

        var email = _seed.FirstAdminEmail.Trim();
        var normalizedEmail = email.ToLowerInvariant();

        var existingAdmin = await db.UserRoles
            .AnyAsync(ur => ur.RoleId == RoleNames.Ids.Admin, cancellationToken);

        if (existingAdmin) return;

        var now = clock.UtcNow;

        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

        if (user is null)
        {
            user = new User
            {
                Email = email,
                FullName = _seed.FirstAdminFullName,
                IsActive = true,
            };

            if (!string.IsNullOrWhiteSpace(_seed.FirstAdminPassword))
            {
                user.SetPassword(passwordHasher.Hash(_seed.FirstAdminPassword), now);
            }

            db.Users.Add(user);
            await db.SaveChangesAsync(cancellationToken);
        }

        db.UserRoles.Add(new UserRole
        {
            UserId = user.Id,
            RoleId = RoleNames.Ids.Admin,
            AssignedAt = now,
        });

        logger.LogInformation("Đã seed tài khoản Admin đầu tiên: {Email}", email);
    }

    /// <summary>
    /// Seed tài khoản thử theo <c>Seed:DevAccounts</c>. Idempotent theo email: đã có thì bỏ qua,
    /// không đụng role hay mật khẩu đã sửa. Student/Lecturer được tạo kèm hồ sơ vì dashboard
    /// của hai vai đó đọc từ bảng hồ sơ.
    /// </summary>
    private async Task SeedDevAccountsAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        foreach (var acc in _seed.DevAccounts)
        {
            var roleId = acc.Role switch
            {
                RoleNames.Admin => RoleNames.Ids.Admin,
                RoleNames.ProgramManager => RoleNames.Ids.ProgramManager,
                RoleNames.Lecturer => RoleNames.Ids.Lecturer,
                RoleNames.Student => RoleNames.Ids.Student,
                _ => 0,
            };

            if (roleId == 0 || string.IsNullOrWhiteSpace(acc.Email) || string.IsNullOrWhiteSpace(acc.Password))
            {
                logger.LogWarning("Bỏ qua DevAccount không hợp lệ: {Email} / {Role}", acc.Email, acc.Role);
                continue;
            }

            var email = acc.Email.Trim();
            var lower = email.ToLowerInvariant();
            if (await db.Users.AnyAsync(u => u.Email.ToLower() == lower, cancellationToken)) continue;

            var code = lower.Split('@')[0].ToUpperInvariant();
            var user = new User { Email = email, FullName = acc.FullName, IsActive = true };
            user.SetPassword(passwordHasher.Hash(acc.Password), now);
            user.UserRoles.Add(new UserRole { RoleId = roleId, AssignedAt = now });

            if (roleId == RoleNames.Ids.Student) user.Student = new Student { StudentCode = code };
            if (roleId == RoleNames.Ids.Lecturer) user.Lecturer = new Lecturer { LecturerCode = code };

            db.Users.Add(user);
            logger.LogInformation("Đã seed tài khoản thử {Role}: {Email}", acc.Role, email);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private const string DraftMarker ="[BẢN NHÁP do hệ thống seed — Admin phải thay trước pilot] ";

    private const string DraftDataCollected = DraftMarker
        + "Tài liệu nhóm nộp, mã nguồn và lịch sử commit, điểm quá trình, biên bản, nhận định của các nguồn đánh giá.";

    private const string DraftPurposes = DraftMarker
        + "Phục vụ quy trình đánh giá đồ án tốt nghiệp và nghiên cứu kèm theo (chỉ với người đồng ý).";

    private const string DraftRetention = DraftMarker + "Chưa chốt — xem SRS §5.4 #11.";

    private const string DraftLlmDisclosure = DraftMarker
        + "Nêu đúng tên nhà cung cấp LLM nhận tài liệu và mã nguồn. Email và mã số sinh viên bị loại khỏi dữ liệu gửi đi (NFR-26).";

    private const string DraftContact = DraftMarker + "Nêu người hoặc đơn vị liên hệ khi có thắc mắc hoặc muốn rút lại đồng ý.";
}
