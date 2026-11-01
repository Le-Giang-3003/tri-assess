using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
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
