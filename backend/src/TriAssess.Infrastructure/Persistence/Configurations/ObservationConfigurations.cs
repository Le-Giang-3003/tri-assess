using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>Bảng <c>ClaimObservations</c> — Database Design §8.1.</summary>
internal sealed class ClaimObservationConfiguration : IEntityTypeConfiguration<ClaimObservation>
{
    public void Configure(EntityTypeBuilder<ClaimObservation> builder)
    {
        builder.ToTable("ClaimObservations", t =>
        {
            t.HasCheckConstraint("CK_ClaimObservations_Source", EnumCheck.In("Source", ClaimSourcePillars.All));
            t.HasCheckConstraint("CK_ClaimObservations_Origin", EnumCheck.In("Origin", ClaimSourceOrigins.All));

            t.HasCheckConstraint(
                "CK_ClaimObservations_Status",
                EnumCheck.In("Status", ClaimObservationStatuses.All));

            // "Không có giá trị" phải nói ra bằng Unavailable, không phải bằng một Value bỏ trống
            // (BR-34): một dòng Recorded mà Value NULL sẽ bị TRI-2 đọc như số 0.
            t.HasCheckConstraint(
                "CK_ClaimObservations_Value",
                $"[Status] = '{ClaimObservationStatuses.Unavailable}' OR [Value] IS NOT NULL");

            // InitialValue chỉ có nghĩa với trụ External — nó là ảnh của đánh giá hội đồng tại
            // JudgmentLockedAt (BR-31). Một dòng Internal hay Industry có InitialValue là dữ liệu
            // RQ2 bị làm bẩn.
            t.HasCheckConstraint(
                "CK_ClaimObservations_InitialValue",
                $"[Source] = '{ClaimSourcePillars.External}' OR [InitialValue] IS NULL");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Source).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Origin).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Value).HasPrecision(18, 4);
        builder.Property(x => x.InitialValue).HasPrecision(18, 4);
        builder.Property(x => x.Note).HasMaxLength(2000);

        // Concurrency token — xem IVersioned để biết vì sao là int chứ không phải rowversion.
        builder.Property(x => x.RowVersion).IsConcurrencyToken().HasDefaultValue(1);

        // Khoá nghiệp vụ: MỘT dòng cho mỗi (nhóm, mốc, nhận định, sinh viên, trụ). StudentId NULL
        // nghĩa là dòng cấp nhóm, và trong unique index NULL được coi là một giá trị nên hai dòng
        // cấp nhóm của cùng một nhận định vẫn bị chặn.
        builder.HasIndex(x => new { x.TeamId, x.RoundId, x.ClaimDefinitionId, x.StudentId, x.Source })
            .IsUnique()
            .HasDatabaseName("UX_ClaimObservations_BusinessKey");

        // Đường đọc nóng nhất: ma trận truy vết và hồ sơ minh chứng lấy MỌI quan sát của một nhóm
        // ở một mốc trong một lần (FR-OBS-08, FR-TRI-03).
        builder.HasIndex(x => new { x.TeamId, x.RoundId })
            .HasDatabaseName("IX_ClaimObservations_TeamId_RoundId");

        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Round)
            .WithMany()
            .HasForeignKey(x => x.RoundId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ClaimDefinition)
            .WithMany()
            .HasForeignKey(x => x.ClaimDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RecordedByUser)
            .WithMany()
            .HasForeignKey(x => x.RecordedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ConfirmedByLecturer)
            .WithMany()
            .HasForeignKey(x => x.ConfirmedByLecturerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Hai cột XUẤT XỨ của dòng Industry. Restrict như mọi khoá ngoại khác của bảng này: một
        // dòng Derived trỏ vào lần chạy AI hoặc snapshot không còn tồn tại là một con số không
        // giải thích được, và BR-31 dựng cả cánh cửa Industry trên giả định nó giải thích được.
        builder.HasOne(x => x.AiRun)
            .WithMany()
            .HasForeignKey(x => x.AiRunId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Snapshot)
            .WithMany()
            .HasForeignKey(x => x.SnapshotId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>ContributionDeclarations</c> — Database Design §8.2.</summary>
internal sealed class ContributionDeclarationConfiguration
    : IEntityTypeConfiguration<ContributionDeclaration>
{
    public void Configure(EntityTypeBuilder<ContributionDeclaration> builder)
    {
        builder.ToTable("ContributionDeclarations", t =>
        {
            // CAST AS REAL: SQLite lưu decimal là TEXT và mọi TEXT lớn hơn mọi số, nên so sánh
            // trực tiếp sẽ từ chối cả giá trị hợp lệ (CLAUDE.md bẫy #11).
            t.HasCheckConstraint(
                "CK_ContributionDeclarations_SharePercent",
                "CAST([SharePercent] AS REAL) BETWEEN 0 AND 100");

            t.HasCheckConstraint(
                "CK_ContributionDeclarations_ManHours",
                "CAST([ManHours] AS REAL) >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RoleTitle).HasMaxLength(100).IsRequired();
        builder.Property(x => x.DevelopmentWork).HasMaxLength(1000);
        builder.Property(x => x.DocumentationWork).HasMaxLength(1000);
        builder.Property(x => x.OwnedPaths).HasMaxLength(1000);
        builder.Property(x => x.ManHours).HasPrecision(7, 1);
        builder.Property(x => x.SharePercent).HasPrecision(5, 2);
        builder.Property(x => x.Note).HasMaxLength(1000);

        // Khoá nghiệp vụ: một sinh viên một dòng mỗi mốc.
        builder.HasIndex(x => new { x.TeamId, x.RoundId, x.StudentId })
            .IsUnique()
            .HasDatabaseName("UX_ContributionDeclarations_TeamId_RoundId_StudentId");

        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Round)
            .WithMany()
            .HasForeignKey(x => x.RoundId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>DemoIssues</c> — Database Design §8.3.</summary>
internal sealed class DemoIssueConfiguration : IEntityTypeConfiguration<DemoIssue>
{
    public void Configure(EntityTypeBuilder<DemoIssue> builder)
    {
        builder.ToTable("DemoIssues", t =>
        {
            t.HasCheckConstraint("CK_DemoIssues_Severity", EnumCheck.In("Severity", DemoIssueSeverities.All));
            t.HasCheckConstraint("CK_DemoIssues_Sequence", "[Sequence] >= 1");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Severity).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.StepsToReproduce).HasMaxLength(2000);
        builder.Property(x => x.ScreenshotStorageKey).HasMaxLength(500);

        builder.HasIndex(x => new { x.ReviewSessionId, x.Sequence })
            .IsUnique()
            .HasDatabaseName("UX_DemoIssues_ReviewSessionId_Sequence");

        builder.HasOne(x => x.ReviewSession)
            .WithMany()
            .HasForeignKey(x => x.ReviewSessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Workflow)
            .WithMany()
            .HasForeignKey(x => x.WorkflowId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RecordedByLecturer)
            .WithMany()
            .HasForeignKey(x => x.RecordedByLecturerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>AttendanceRecords</c> — Database Design §8.6.</summary>
internal sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("AttendanceRecords", t =>
        {
            // Lý do vắng chỉ có nghĩa khi người đó VẮNG. Sinh viên có mặt mà vẫn mang lý do vắng
            // là dấu hiệu một lần sửa điểm danh để lại dữ liệu cũ.
            t.HasCheckConstraint(
                "CK_AttendanceRecords_AbsenceReason",
                "[IsPresent] = 0 OR [AbsenceReason] IS NULL");
        });

        // Khoá chính GHÉP chính là khoá nghiệp vụ — bảng không cần cột Id riêng.
        builder.HasKey(x => new { x.ReviewSessionId, x.StudentId });

        builder.Property(x => x.AbsenceReason).HasMaxLength(500);

        builder.HasOne(x => x.ReviewSession)
            .WithMany()
            .HasForeignKey(x => x.ReviewSessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RecordedByLecturer)
            .WithMany()
            .HasForeignKey(x => x.RecordedByLecturerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>SessionMinuteEntries</c> — Database Design §8.7.</summary>
internal sealed class SessionMinuteEntryConfiguration : IEntityTypeConfiguration<SessionMinuteEntry>
{
    public void Configure(EntityTypeBuilder<SessionMinuteEntry> builder)
    {
        builder.ToTable("SessionMinuteEntries", t =>
        {
            t.HasCheckConstraint("CK_SessionMinuteEntries_Sequence", "[Sequence] >= 1");

            // Xoá mềm phải luôn biết AI xoá: một dòng mất khỏi biên bản mà không ai chịu trách
            // nhiệm là đúng thứ NFR-14 cấm.
            t.HasCheckConstraint(
                "CK_SessionMinuteEntries_Deleted",
                "([DeletedAt] IS NULL AND [DeletedByUserId] IS NULL) "
                + "OR ([DeletedAt] IS NOT NULL AND [DeletedByUserId] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Content).HasMaxLength(4000).IsRequired();

        builder.Property(x => x.RowVersion).IsConcurrencyToken().HasDefaultValue(1);

        builder.HasIndex(x => new { x.ReviewSessionId, x.Sequence })
            .IsUnique()
            .HasDatabaseName("UX_SessionMinuteEntries_ReviewSessionId_Sequence");

        // Đường đọc của màn hình biên bản: mọi dòng CÒN LẠI của một lượt (FR-OBS-11).
        builder.HasIndex(x => x.ReviewSessionId)
            .HasFilter("[DeletedAt] IS NULL")
            .HasDatabaseName("IX_SessionMinuteEntries_ReviewSessionId_Active");

        builder.HasOne(x => x.ReviewSession)
            .WithMany()
            .HasForeignKey(x => x.ReviewSessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AuthorUser)
            .WithMany()
            .HasForeignKey(x => x.AuthorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.LastEditedByUser)
            .WithMany()
            .HasForeignKey(x => x.LastEditedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.DeletedByUser)
            .WithMany()
            .HasForeignKey(x => x.DeletedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
