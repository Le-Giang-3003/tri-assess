using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>
/// Bảng <c>AssessmentFrameworks</c> — Database Design §5.1. Thuộc module FWK, tạo cùng ACD vì
/// <c>AssessmentRounds.FrameworkId</c> trỏ tới nó (xem ghi chú của <see cref="AssessmentFramework"/>).
/// </summary>
internal sealed class AssessmentFrameworkConfiguration : IEntityTypeConfiguration<AssessmentFramework>
{
    public void Configure(EntityTypeBuilder<AssessmentFramework> builder)
    {
        builder.ToTable("AssessmentFrameworks", t =>
        {
            t.HasCheckConstraint("CK_AssessmentFrameworks_Version", "[Version] >= 1");

            t.HasCheckConstraint(
                "CK_AssessmentFrameworks_MilestoneType",
                EnumCheck.In("MilestoneType", MilestoneTypes.WithOwnFramework));

            t.HasCheckConstraint(
                "CK_AssessmentFrameworks_Status", EnumCheck.In("Status", FrameworkStatuses.All));

            // FR-FWK-07 liệt kê người publish và thời điểm publish của từng phiên bản, nên một
            // khung đã Published mà thiếu hai cột đó là dòng dữ liệu vô dụng.
            t.HasCheckConstraint(
                "CK_AssessmentFrameworks_PublishedMetadata",
                $"[Status] <> '{FrameworkStatuses.Published}'"
                + " OR ([PublishedAt] IS NOT NULL AND [PublishedByUserId] IS NOT NULL)");

            // Ngưỡng điểm tổng chỉ có nghĩa với khung ra kết quả bằng ma trận điểm.
            t.HasCheckConstraint(
                "CK_AssessmentFrameworks_PassScoreThreshold",
                $"[MilestoneType] = '{MilestoneTypes.DefenseCommittee}' OR [PassScoreThreshold] IS NULL");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.MilestoneType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.SourceDocument).HasMaxLength(300);
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.PassScoreThreshold).HasPrecision(18, 4);

        // Khoá nghiệp vụ.
        builder.HasIndex(x => new { x.Code, x.Version })
            .IsUnique()
            .HasDatabaseName("UX_AssessmentFrameworks_Code_Version");

        // FR-ACD-09 chiến lược LatestPublished: tìm phiên bản mới nhất đã Published của một loại mốc.
        builder.HasIndex(x => new { x.MilestoneType, x.Status, x.Version })
            .HasDatabaseName("IX_AssessmentFrameworks_MilestoneType_Status_Version");

        builder.HasOne(x => x.SupersedesFramework)
            .WithMany()
            .HasForeignKey(x => x.SupersedesFrameworkId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Bảng <c>ArtifactTypes</c> — Database Design §7.1. Thuộc module EVD, tạo cùng ACD vì
/// <c>RoundRequiredArtifactTypes</c> trỏ tới nó. Lookup cố định nên seed bằng <c>HasData</c>.
/// </summary>
internal sealed class ArtifactTypeConfiguration : IEntityTypeConfiguration<ArtifactType>
{
    public void Configure(EntityTypeBuilder<ArtifactType> builder)
    {
        builder.ToTable("ArtifactTypes");

        // Khoá chính TỰ NHIÊN (Database Design §0 — ngoại lệ dành cho lookup được seed).
        builder.HasKey(x => x.Code);
        builder.Property(x => x.Code).HasMaxLength(20).ValueGeneratedNever();

        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);

        // HasData chỉ dùng cho lookup cố định (Database Design v3.8 §0). CreatedAt / UpdatedAt
        // phải là hằng số: giá trị của HasData đi vào migration nên không được phụ thuộc đồng hồ.
        var seedTimestamp = new DateTime(2026, 10, 23, 0, 0, 0, DateTimeKind.Utc);

        builder.HasData(ArtifactTypeCodes.Seed.Select((entry, index) => new ArtifactType
        {
            Code = entry.Code,
            Name = entry.Name,
            SortOrder = index + 1,
            IsActive = true,
            CreatedAt = seedTimestamp,
            UpdatedAt = seedTimestamp,
        }));
    }
}

/// <summary>Bảng <c>OgaComponents</c> — Database Design §8.4. Chủ sở hữu: PM (FR-ACD-07).</summary>
internal sealed class OgaComponentConfiguration : IEntityTypeConfiguration<OgaComponent>
{
    public void Configure(EntityTypeBuilder<OgaComponent> builder)
    {
        builder.ToTable("OgaComponents", t =>
        {
            t.HasCheckConstraint(
                "CK_OgaComponents_ReportNo",
                $"[ReportNo] BETWEEN {OgaSyllabus.MinReportNo} AND {OgaSyllabus.MaxReportNo}");

            // CAST sang REAL là BẮT BUỘC để constraint đúng trên cả hai provider: SQL Server lưu
            // decimal là số, nhưng SQLite (dùng ở test) lưu nó là TEXT, và trong SQLite mọi giá
            // trị TEXT đều LỚN HƠN mọi số — nên `'2' BETWEEN 0 AND 10` là FALSE. Không CAST thì
            // constraint này chặn đúng những dòng hợp lệ, và chỉ chặn ở test.
            t.HasCheckConstraint("CK_OgaComponents_WeightPercent", "CAST([WeightPercent] AS REAL) >= 0");
            t.HasCheckConstraint(
                "CK_OgaComponents_MinPartScore", "CAST([MinPartScore] AS REAL) BETWEEN 0 AND 10");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.WeightPercent).HasPrecision(5, 2);
        builder.Property(x => x.MinPartScore).HasPrecision(4, 2).HasDefaultValue(OgaSyllabus.DefaultMinPartScore);

        // Khoá nghiệp vụ.
        builder.HasIndex(x => new { x.TermId, x.ReportNo })
            .IsUnique()
            .HasDatabaseName("UX_OgaComponents_TermId_ReportNo");

        builder.HasOne(x => x.Term)
            .WithMany(t => t.OgaComponents)
            .HasForeignKey(x => x.TermId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Bảng <c>OgaScores</c> — Database Design §8.5. Thuộc module OBS, tạo cùng ACD vì FR-ACD-07
/// khoá cấu hình OGA của kỳ lại khi đã có ĐIỂM OGA ĐẦU TIÊN (xem ghi chú của <see cref="OgaScore"/>).
/// </summary>
internal sealed class OgaScoreConfiguration : IEntityTypeConfiguration<OgaScore>
{
    public void Configure(EntityTypeBuilder<OgaScore> builder)
    {
        builder.ToTable("OgaScores", t =>
        {
            t.HasCheckConstraint(
                "CK_OgaScores_ReportNo",
                $"[ReportNo] BETWEEN {OgaSyllabus.MinReportNo} AND {OgaSyllabus.MaxReportNo}");

            // CAST sang REAL — cùng lý do với CK_OgaComponents_MinPartScore ở trên.
            t.HasCheckConstraint("CK_OgaScores_Score", "CAST([Score] AS REAL) BETWEEN 0 AND 10");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Score).HasPrecision(4, 2);

        // Khoá nghiệp vụ.
        builder.HasIndex(x => new { x.TeamId, x.StudentId, x.ReportNo })
            .IsUnique()
            .HasDatabaseName("UX_OgaScores_TeamId_StudentId_ReportNo");

        // Restrict ở cả ba: điểm là DỮ LIỆU ĐÁNH GIÁ, không bao giờ bị xoá kéo theo (Database
        // Design §0 — không xoá cứng dữ liệu đánh giá).
        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.EnteredByLecturer)
            .WithMany()
            .HasForeignKey(x => x.EnteredByLecturerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
