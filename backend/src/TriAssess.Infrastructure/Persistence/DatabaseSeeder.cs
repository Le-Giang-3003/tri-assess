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
/// Seed dữ liệu tối thiểu để hệ thống chạy được: tài khoản Admin đầu tiên và thông báo xử lý
/// dữ liệu.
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
    /// Seed thông báo xử lý dữ liệu nếu chưa có. Nội dung mặc định là BẢN NHÁP có đánh dấu rõ —
    /// Admin phải thay bằng nội dung thật trước pilot, vì FR-USR-05 yêu cầu nêu đúng nhà cung cấp
    /// LLM nào nhận tài liệu và mã nguồn.
    /// </summary>
    private async Task SeedPrivacyNoticeAsync(CancellationToken cancellationToken)
    {
        var existing = await db.SystemSettings
            .AnyAsync(s => s.Key == SystemSettingKeys.PrivacyNoticeVersion, cancellationToken);

        if (existing) return;

        var now = clock.UtcNow;

        db.SystemSettings.AddRange(
            new SystemSetting
            {
                Key = SystemSettingKeys.PrivacyNoticeVersion,
                Value = "0.1-draft",
                Description = "Phiên bản thông báo xử lý dữ liệu đang hiệu lực (FR-USR-05, BR-38).",
                IsRequired = true,
                UpdatedAt = now,
            },
            new SystemSetting
            {
                Key = SystemSettingKeys.PrivacyNoticeText,
                Value = DraftPrivacyNoticeMarkdown,
                Description = "Nội dung thông báo xử lý dữ liệu, định dạng Markdown.",
                IsRequired = true,
                UpdatedAt = now,
            },
            new SystemSetting
            {
                Key = SystemSettingKeys.PrivacyNoticeEffectiveAt,
                Value = now.ToString("O"),
                Description = "Thời điểm phiên bản thông báo hiện hành bắt đầu hiệu lực.",
                IsRequired = false,
                UpdatedAt = now,
            },
            new SystemSetting
            {
                Key = SystemSettingKeys.AiEnabled,
                Value = "true",
                Description = "Giá trị mặc định của Terms.AiEnabled khi tạo kỳ mới. Công tắc AI theo kỳ nằm ở Terms (FR-AI-05, BR-34).",
                IsRequired = true,
                UpdatedAt = now,
            });

        logger.LogWarning(
            "Đã seed thông báo xử lý dữ liệu BẢN NHÁP (0.1-draft). "
            + "Admin phải soạn nội dung thật trước pilot — FR-USR-05 yêu cầu nêu rõ nhà cung cấp LLM nào nhận dữ liệu.");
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

    private const string DraftPrivacyNoticeMarkdown = """
        ## Thông báo xử lý dữ liệu — BẢN NHÁP

        > **Đây là bản nháp do hệ thống seed.** Admin phải thay bằng nội dung thật trước pilot.

        Nội dung chính thức phải nêu đủ các mục mà FR-USR-05 yêu cầu:

        1. **Lưu những gì** — tài liệu nhóm nộp, mã nguồn, commit, điểm, biên bản, nhận định.
        2. **Để làm gì** — phục vụ quy trình đánh giá đồ án tốt nghiệp và nghiên cứu kèm theo.
        3. **Lưu bao lâu**.
        4. **Tài liệu và mã nguồn được gửi cho nhà cung cấp LLM nào** — nêu đúng tên nhà cung cấp.
        5. **Liên hệ ai** khi có thắc mắc hoặc muốn rút lại đồng ý.
        """;
}
