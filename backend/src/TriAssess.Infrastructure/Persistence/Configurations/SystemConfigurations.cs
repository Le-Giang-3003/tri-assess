using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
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

        builder.Property(a => a.NoticeVersion).HasMaxLength(20);
        builder.Property(a => a.IpAddress).HasMaxLength(45);

        // Default ở database để các dòng đã có trước migration thành "chưa đồng ý" — không suy
        // diễn sự đồng ý từ việc im lặng.
        builder.Property(a => a.ResearchConsent).HasDefaultValue(false);

        builder.HasOne(a => a.User)
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);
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
        builder.Property(a => a.EntityId).HasMaxLength(64).IsRequired();
        builder.Property(a => a.IpAddress).HasMaxLength(45);

        builder.HasIndex(a => new { a.EntityType, a.EntityId }).HasDatabaseName("IX_AuditLogs_Entity");
        builder.HasIndex(a => new { a.UserId, a.CreatedAt }).HasDatabaseName("IX_AuditLogs_UserId_CreatedAt");

        // KHÔNG khai navigation sang User: audit log phải sống sót cả khi dữ liệu liên quan đổi,
        // và UserId = null là hợp lệ (hành động của hệ thống).
    }
}
