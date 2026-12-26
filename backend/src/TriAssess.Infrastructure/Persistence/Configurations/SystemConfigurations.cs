using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>Bảng <c>SystemSettings</c> — khoá tự nhiên là <c>Key</c>.</summary>
internal sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.ToTable("SystemSettings");
        builder.HasKey(s => s.Key);

        builder.Property(s => s.Key).HasMaxLength(100).ValueGeneratedNever();
        builder.Property(s => s.Value).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(500);
    }
}

/// <summary>
/// Bảng <c>PrivacyNoticeAcknowledgements</c> — khoá chính phức hợp
/// (<c>UserId</c>, <c>NoticeVersion</c>) vì mỗi người xác nhận TỪNG phiên bản (BR-38).
/// </summary>
internal sealed class PrivacyNoticeAcknowledgementConfiguration
    : IEntityTypeConfiguration<PrivacyNoticeAcknowledgement>
{
    public void Configure(EntityTypeBuilder<PrivacyNoticeAcknowledgement> builder)
    {
        builder.ToTable("PrivacyNoticeAcknowledgements");
        builder.HasKey(a => new { a.UserId, a.NoticeVersion });

        builder.Property(a => a.IpAddress).HasMaxLength(45);

        // Restrict: phiên bản đã có người xác nhận là bằng chứng, không bao giờ được xoá.
        builder.HasOne(a => a.Notice)
            .WithMany()
            .HasForeignKey(a => a.NoticeVersion)
            .OnDelete(DeleteBehavior.Restrict);

        // Default ở database để các dòng đã có trước migration thành "chưa đồng ý" — không suy
        // diễn sự đồng ý từ việc im lặng.
        builder.Property(a => a.ResearchConsent).HasDefaultValue(false);

        builder.HasOne(a => a.User)
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Bảng <c>PrivacyNoticeVersions</c> — mọi phiên bản thông báo xử lý dữ liệu (Database Design v3.8 §12.5).
/// </summary>
internal sealed class PrivacyNoticeVersionConfiguration : IEntityTypeConfiguration<PrivacyNoticeVersion>
{
    public void Configure(EntityTypeBuilder<PrivacyNoticeVersion> builder)
    {
        builder.ToTable("PrivacyNoticeVersions", t =>
        {
            t.HasCheckConstraint(
                "CK_PrivacyNoticeVersions_Withdrawn",
                "([WithdrawnAt] IS NULL AND [WithdrawnByUserId] IS NULL) OR ([WithdrawnAt] IS NOT NULL AND [WithdrawnByUserId] IS NOT NULL)");
            t.HasCheckConstraint(
                "CK_PrivacyNoticeVersions_WithdrawnBeforeEffective",
                "[WithdrawnAt] IS NULL OR [WithdrawnAt] < [EffectiveAt]");
        });

        builder.HasKey(v => v.Version);

        // Số phiên bản do handler cấp (max + 1 trong transaction), không để database tự sinh:
        // PK là thứ chặn hai lần đăng song song cùng số (CLAUDE.md §2.5).
        builder.Property(v => v.Version).ValueGeneratedNever();

        builder.Property(v => v.DataCollected).HasMaxLength(2000).IsRequired();
        builder.Property(v => v.Purposes).HasMaxLength(2000).IsRequired();
        builder.Property(v => v.Retention).HasMaxLength(1000).IsRequired();
        builder.Property(v => v.LlmDisclosure).HasMaxLength(2000).IsRequired();
        builder.Property(v => v.Contact).HasMaxLength(500).IsRequired();
        builder.Property(v => v.ContentMarkdown).IsRequired();

        builder.HasIndex(v => v.EffectiveAt)
            .HasFilter("[WithdrawnAt] IS NULL")
            .HasDatabaseName("IX_PrivacyNoticeVersions_EffectiveAt");

        builder.HasOne<User>().WithMany().HasForeignKey(v => v.PublishedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(v => v.WithdrawnByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>AuditLogs</c> — CHỈ GHI THÊM, khoá <c>bigint IDENTITY</c> vì bảng này lớn.</summary>
internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Action).HasMaxLength(50).IsRequired();
        builder.Property(a => a.EntityType).HasMaxLength(100).IsRequired();
        builder.Property(a => a.EntityId).HasMaxLength(AuditLog.EntityIdMaxLength).IsRequired();
        builder.Property(a => a.IpAddress).HasMaxLength(45);

        builder.HasIndex(a => new { a.EntityType, a.EntityId }).HasDatabaseName("IX_AuditLogs_Entity");
        builder.HasIndex(a => new { a.UserId, a.CreatedAt }).HasDatabaseName("IX_AuditLogs_UserId_CreatedAt");
        // FR-USR-03: màn Audit log lọc theo khoảng CreatedAt rồi sắp CreatedAt, Id giảm dần. Thiếu chỉ mục này
        // SQL Server quét cả bảng (cột JSON nvarchar(max) làm dòng rất nặng) và sắp xếp lại ở cả COUNT lẫn trang.
        builder.HasIndex(a => new { a.CreatedAt, a.Id })
            .IsDescending(true, true)
            .HasDatabaseName("IX_AuditLogs_CreatedAt_Id");

        // KHÔNG khai navigation sang User: audit log phải sống sót cả khi dữ liệu liên quan đổi,
        // và UserId = null là hợp lệ (hành động của hệ thống).
    }
}

/// <summary>Bảng <c>GeneratedReports</c> — Database Design §11.8.</summary>
internal sealed class GeneratedReportConfiguration : IEntityTypeConfiguration<GeneratedReport>
{
    public void Configure(EntityTypeBuilder<GeneratedReport> builder)
    {
        builder.ToTable("GeneratedReports", t =>
        {
            t.HasCheckConstraint("CK_GeneratedReports_ReportType", EnumCheck.In("ReportType", GeneratedReportTypes.All));
            t.HasCheckConstraint("CK_GeneratedReports_Status", EnumCheck.In("Status", GeneratedReportStatuses.All));

            // Dòng Succeeded mà không trỏ được tới file là dòng không tải được — chặn ở database.
            t.HasCheckConstraint(
                "CK_GeneratedReports_SucceededHasFile",
                $"[Status] <> '{GeneratedReportStatuses.Succeeded}' OR ([StorageKey] IS NOT NULL AND [FileName] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ReportType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(255);
        builder.Property(x => x.StorageKey).HasMaxLength(500);

        builder.HasOne(x => x.Team).WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Round).WithMany().HasForeignKey(x => x.RoundId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.GeneratedByUser).WithMany().HasForeignKey(x => x.GeneratedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Dùng khi liệt kê các lần xuất của một loại báo cáo, mới nhất trước.
        builder.HasIndex(x => new { x.ReportType, x.CreatedAt })
            .HasDatabaseName("IX_GeneratedReports_ReportType_CreatedAt");
    }
}

/// <summary>Bảng <c>Notifications</c> — thông báo trong ứng dụng (<c>FR-RPT-04</c>, <c>FR-ANL-04</c>).</summary>
internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications", t =>
            t.HasCheckConstraint("CK_Notifications_Type", EnumCheck.In("Type", NotificationTypes.All)));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Body).HasMaxLength(1000);
        builder.Property(x => x.LinkUrl).HasMaxLength(500);

        // Cascade, khác Restrict của GeneratedReports: một thông báo KHÔNG phải bằng chứng. Nó chỉ
        // nói "đã nhắc người này"; xoá người thì cái nhắc không còn ai đọc. Bằng chứng ai làm gì
        // nằm ở AuditLogs, và bảng đó chủ ý không có khoá ngoại trên UserId.
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

        // Truy vấn duy nhất của FR-RPT-04: thông báo CỦA TÔI, lọc theo đã đọc, mới nhất trước.
        builder.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt })
            .HasDatabaseName("IX_Notifications_UserId_IsRead_CreatedAt");
    }
}
