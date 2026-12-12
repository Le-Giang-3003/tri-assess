using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>
/// Bảng <c>Submissions</c> — Database Design §7.2. Thuộc module EVD, tạo cùng SCH vì
/// <c>LockAt</c> là tiêu chí chấp nhận của FR-SCH-06, 07 và 12 (xem <see cref="Submission"/>).
/// </summary>
internal sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.ToTable("Submissions", t =>
        {
            t.HasCheckConstraint("CK_Submissions_Status", EnumCheck.In("Status", SubmissionStatuses.All));

            t.HasCheckConstraint(
                "CK_Submissions_FinalizedAt",
                $"[Status] <> '{SubmissionStatuses.Finalized}' OR [FinalizedAt] IS NOT NULL");

            t.HasCheckConstraint(
                "CK_Submissions_SealedAt",
                $"[Status] <> '{SubmissionStatuses.Sealed}' OR [SealedAt] IS NOT NULL");

            // IsIncomplete chỉ có nghĩa trên bản đã niêm phong (FR-EVD-05 [v1.1]).
            t.HasCheckConstraint(
                "CK_Submissions_IsIncomplete",
                $"[IsIncomplete] = 0 OR [Status] = '{SubmissionStatuses.Sealed}'");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.IsAutoFinalized).HasDefaultValue(false);
        builder.Property(x => x.IsIncomplete).HasDefaultValue(false);
        builder.Property(x => x.CommitSha).HasMaxLength(40).IsFixedLength();
        builder.Property(x => x.Note).HasMaxLength(1000);

        // Concurrency token — xem IVersioned để biết vì sao là int chứ không phải rowversion.
        builder.Property(x => x.RowVersion).IsConcurrencyToken().HasDefaultValue(1);

        // Khoá nghiệp vụ: đúng MỘT bộ minh chứng mỗi nhóm mỗi mốc.
        builder.HasIndex(x => new { x.TeamId, x.RoundId })
            .IsUnique()
            .HasDatabaseName("UX_Submissions_TeamId_RoundId");

        // Index của job niêm phong (FR-EVD-05): nó quét theo "còn chưa Sealed và đã quá LockAt".
        builder.HasIndex(x => new { x.Status, x.LockAt })
            .HasDatabaseName("IX_Submissions_Status_LockAt");

        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Round)
            .WithMany()
            .HasForeignKey(x => x.RoundId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.FinalizedByStudent)
            .WithMany()
            .HasForeignKey(x => x.FinalizedByStudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>SubmissionArtifacts</c> — Database Design §7.3.</summary>
internal sealed class SubmissionArtifactConfiguration : IEntityTypeConfiguration<SubmissionArtifact>
{
    public void Configure(EntityTypeBuilder<SubmissionArtifact> builder)
    {
        builder.ToTable("SubmissionArtifacts", t =>
        {
            t.HasCheckConstraint("CK_SubmissionArtifacts_Version", "[Version] >= 1");

            // Một tài liệu phải ở ĐÂU ĐÓ: hoặc trong kho file của hệ thống, hoặc ở một liên kết
            // ngoài (video demo). Không có cả hai thì dòng đó không chứng minh được gì.
            t.HasCheckConstraint(
                "CK_SubmissionArtifacts_HasContent",
                "[StorageKey] IS NOT NULL OR [ExternalUrl] IS NOT NULL");

            t.HasCheckConstraint(
                "CK_SubmissionArtifacts_SizeBytes",
                $"[SizeBytes] IS NULL OR [SizeBytes] BETWEEN 0 AND {ArtifactFileRules.MaxFileBytes}");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ArtifactTypeCode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(255);
        builder.Property(x => x.StorageKey).HasMaxLength(500);
        builder.Property(x => x.ExternalUrl).HasMaxLength(500);
        builder.Property(x => x.ContentType).HasMaxLength(100);
        builder.Property(x => x.Sha256).HasMaxLength(64).IsFixedLength();
        builder.Property(x => x.ChangeNote).HasMaxLength(500);

        // Khoá nghiệp vụ — và cách BR-17 ("version = max + 1 theo tag") được ép ở database: hai
        // lần tải lên song song cùng một tag thì một bên bị từ chối thay vì cả hai nhận cùng số.
        builder.HasIndex(x => new { x.SubmissionId, x.ArtifactTypeCode, x.Version })
            .IsUnique()
            .HasDatabaseName("UX_SubmissionArtifacts_SubmissionId_ArtifactTypeCode_Version");

        // Dùng bởi FR-EVD-02 khi KHÔNG lọc theo tag: "mới nhất trước".
        builder.HasIndex(x => new { x.SubmissionId, x.CreatedAt })
            .HasDatabaseName("IX_SubmissionArtifacts_SubmissionId_CreatedAt");

        builder.HasOne(x => x.Submission)
            .WithMany(s => s.Artifacts)
            .HasForeignKey(x => x.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict: tag chỉ VÔ HIỆU HOÁ, không xoá (FR-EVD-06).
        builder.HasOne(x => x.ArtifactType)
            .WithMany()
            .HasForeignKey(x => x.ArtifactTypeCode)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.UploadedByStudent)
            .WithMany()
            .HasForeignKey(x => x.UploadedByStudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>TeamRepositories</c> — Database Design §7.4.</summary>
internal sealed class TeamRepositoryConfiguration : IEntityTypeConfiguration<TeamRepository>
{
    public void Configure(EntityTypeBuilder<TeamRepository> builder)
    {
        builder.ToTable("TeamRepositories", t =>
            t.HasCheckConstraint(
                "CK_TeamRepositories_Provider", EnumCheck.In("Provider", RepositoryProviders.All)));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Provider).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Owner).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.DefaultBranch).HasMaxLength(100).IsRequired();

        // Khoá nghiệp vụ: hai nhóm khai cùng một repository TRONG MỘT KỲ là dấu hiệu sao chép sản
        // phẩm. Có TermId vì khoá phải chặn trong phạm vi kỳ — cùng repository ở kỳ sau là nhóm làm
        // tiếp đề tài cũ, không phải gian lận.
        builder.HasIndex(x => new { x.TermId, x.Provider, x.Owner, x.Name })
            .IsUnique()
            .HasDatabaseName("UX_TeamRepositories_Term_Provider_Owner_Name");

        // Mỗi nhóm MỘT repository đang hoạt động (FR-EVD-07).
        builder.HasIndex(x => x.TeamId)
            .IsUnique()
            .HasFilter("[IsActive] = 1")
            .HasDatabaseName("UX_TeamRepositories_TeamId_Active");

        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Term>()
            .WithMany()
            .HasForeignKey(x => x.TermId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RegisteredByStudent)
            .WithMany()
            .HasForeignKey(x => x.RegisteredByStudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
