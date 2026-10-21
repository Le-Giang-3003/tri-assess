using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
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

    private const string DraftMarker = "[BẢN NHÁP do hệ thống seed — Admin phải thay trước pilot] ";

    private const string DraftDataCollected = DraftMarker
        + "Tài liệu nhóm nộp, mã nguồn và lịch sử commit, điểm quá trình, biên bản, nhận định của các nguồn đánh giá.";

    private const string DraftPurposes = DraftMarker
        + "Phục vụ quy trình đánh giá đồ án tốt nghiệp và nghiên cứu kèm theo (chỉ với người đồng ý).";

    private const string DraftRetention = DraftMarker + "Chưa chốt — xem SRS §5.3 #28.";

    private const string DraftLlmDisclosure = DraftMarker
        + "Nêu đúng tên nhà cung cấp LLM nhận tài liệu và mã nguồn. Email và mã số sinh viên bị loại khỏi dữ liệu gửi đi (NFR-26).";

    private const string DraftContact = DraftMarker + "Nêu người hoặc đơn vị liên hệ khi có thắc mắc hoặc muốn rút lại đồng ý.";
}
