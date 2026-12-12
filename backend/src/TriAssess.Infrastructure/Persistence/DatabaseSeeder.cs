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
    /// Đồng ý nâng thông báo xử lý dữ liệu BẢN NHÁP cũ (do seeder ghi ở các phiên bản trước) lên bản
    /// chính thức. Mặc định <c>false</c>: nâng là đăng phiên bản MỚI, và theo BR-38 mọi người dùng
    /// của database đó phải xác nhận lại, nên không được tự làm lúc khởi động. Database mới (bảng còn
    /// trống) không cần cờ này — nó nhận thẳng bản chính thức.
    /// </summary>
    public bool UpgradePrivacyNotice { get; set; }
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
    /// Seed thông báo xử lý dữ liệu (FR-USR-05) và khoá <c>ai.enabled</c> nếu chưa có.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Bảng trống → ghi phiên bản 1 là bản chính thức. Không có gì để nâng nên không cần xác nhận.</item>
    /// <item>Phiên bản mới nhất vẫn là BẢN NHÁP cũ do seeder ghi → CHỈ nâng khi
    /// <see cref="SeedOptions.UpgradePrivacyNotice"/> bật, vì phiên bản mới buộc mọi người dùng xác
    /// nhận lại (BR-38). Chưa bật thì chỉ ghi log nói cách bật.</item>
    /// <item>Phiên bản mới nhất do Admin tự đăng → không đụng: bản đó là của họ.</item>
    /// </list>
    /// </remarks>
    private async Task SeedPrivacyNoticeAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var latest = await db.PrivacyNoticeVersions
            .OrderByDescending(v => v.Version)
            .FirstOrDefaultAsync(cancellationToken);

        if (latest is null)
        {
            db.PrivacyNoticeVersions.Add(BuildOfficialNotice(1, now));
            logger.LogInformation("Đã seed thông báo xử lý dữ liệu phiên bản 1.");
        }
        else if (latest.ContentMarkdown.Contains(LegacyDraftMarker, StringComparison.Ordinal))
        {
            if (_seed.UpgradePrivacyNotice)
            {
                db.PrivacyNoticeVersions.Add(BuildOfficialNotice(latest.Version + 1, now));
                logger.LogWarning(
                    "Đã đăng thông báo xử lý dữ liệu phiên bản {Version} thay bản nháp. "
                    + "Mọi người dùng sẽ phải xác nhận lại (BR-38).", latest.Version + 1);
            }
            else
            {
                logger.LogInformation(
                    "Database đang dùng thông báo xử lý dữ liệu BẢN NHÁP (phiên bản {Version}). Có bản chính thức; "
                    + "đặt Seed:UpgradePrivacyNotice = true để áp dụng — mọi người dùng sẽ phải xác nhận lại.",
                    latest.Version);
            }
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

    /// <summary>Dấu của bản nháp cũ — chỉ để NHẬN RA bản đó trong database, không còn dùng để ghi.</summary>
    private const string LegacyDraftMarker = "[BẢN NHÁP do hệ thống seed";

    private static PrivacyNoticeVersion BuildOfficialNotice(int version, DateTime now) => new()
    {
        Version = version,
        DataCollected = NoticeDataCollected,
        Purposes = NoticePurposes,
        Retention = NoticeRetention,
        LlmDisclosure = NoticeLlmDisclosure,
        Contact = NoticeContact,
        ContentMarkdown = PrivacyNoticeVersion.ComposeMarkdown(
            NoticeDataCollected, NoticePurposes, NoticeRetention, NoticeLlmDisclosure, NoticeContact),
        EffectiveAt = now,
        PublishedAt = now,
    };

    // Mỗi mục ≤ 2000 ký tự (cột của PrivacyNoticeVersions). Không nêu con số nào nhà trường chưa chốt.
    private const string NoticeDataCollected = """
        - **Tài khoản:** họ tên, email, mã sinh viên hoặc mã giảng viên, ngành, khoá — chỉ lấy từ tệp import của nhà trường.
        - **Hoạt động đồ án:** nhóm và vai trò, hồ sơ đăng ký, use case, workflow demo, bảng đóng góp, điểm quá trình (OGA), tài liệu nhóm nộp (báo cáo, mã nguồn, video, slide).
        - **Kho mã nguồn GitHub:** tên đăng nhập GitHub do chính sinh viên khai, commit, pull request và số liệu hoạt động tổng hợp của kho.
        - **Đánh giá:** nhận định của giảng viên hướng dẫn, phản biện và hội đồng; điểm danh, kết quả demo, biên bản buổi họp, quyết định của hội đồng.
        - **Kỹ thuật:** địa chỉ IP và nhật ký thao tác (ai làm gì, lúc nào, giá trị cũ và mới) phục vụ kiểm toán.
        """;

    private const string NoticePurposes = """
        Dữ liệu chỉ dùng để vận hành quy trình đánh giá đồ án tốt nghiệp: kiểm tra minh chứng, xếp lịch, đối chiếu ba nguồn đánh giá và ra quyết định của hội đồng. Mỗi người chỉ thấy phần dữ liệu thuộc vai trò và nhóm được phân công cho mình.

        Nghiên cứu đi kèm là việc **tách riêng và tuỳ chọn**: chỉ dùng dữ liệu đã ẩn danh của người đồng ý ở mục *Tài khoản của tôi*. Không đồng ý hoặc rút lại đồng ý đều không ảnh hưởng quyền sử dụng hệ thống hay kết quả đánh giá.
        """;

    private const string NoticeRetention = """
        Thời hạn lưu dữ liệu **chưa được nhà trường quy định cụ thể**. Trong thời gian chờ quy định, dữ liệu được giữ trong suốt kỳ học và các mốc đánh giá liên quan; nhật ký thao tác và bản xác nhận thông báo này được giữ để làm bằng chứng.

        Khi có quy định, thông báo sẽ được đăng lại thành phiên bản mới và bạn sẽ được yêu cầu xác nhận lại.
        """;

    private const string NoticeLlmDisclosure = """
        Khi chức năng AI được bật cho kỳ học, tài liệu và mã nguồn nhóm đã nộp có thể được gửi tới **Anthropic** (dịch vụ mô hình ngôn ngữ Claude) để tạo gợi ý đánh giá.

        - Email và mã số sinh viên bị loại khỏi nội dung trước khi gửi.
        - Kết quả của AI chỉ là **gợi ý có gắn nhãn**; giảng viên hoặc hội đồng xác nhận hay bác bỏ, AI không tự quyết định kết quả.
        - Quản trị có thể tắt AI theo từng kỳ; khi tắt, không có dữ liệu nào được gửi đi.
        """;

    private const string NoticeContact = """
        Nếu có thắc mắc về dữ liệu của mình hoặc muốn rút lại đồng ý nghiên cứu, hãy liên hệ Program Manager của kỳ học hoặc Quản trị viên hệ thống. Việc rút đồng ý nghiên cứu bạn tự thực hiện được ở mục *Tài khoản của tôi*.
        """;
}
