using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>
/// Bảng <c>AssessmentFrameworks</c> — Database Design §5.1.
/// </summary>
/// <remarks>
/// Bảng được tạo sớm, trong migration <c>AcdAcademicSetup</c>, vì
/// <c>AssessmentRounds.FrameworkId</c> trỏ tới nó. Cấu hình ở đây KHÔNG đổi so với lúc đó —
/// nó chỉ được chuyển sang file của module sở hữu khi module FWK được hiện thực.
/// </remarks>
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

/// <summary>Bảng <c>ClaimDefinitions</c> — Database Design §5.2 (FR-FWK-01).</summary>
internal sealed class ClaimDefinitionConfiguration : IEntityTypeConfiguration<ClaimDefinition>
{
    public void Configure(EntityTypeBuilder<ClaimDefinition> builder)
    {
        builder.ToTable("ClaimDefinitions", t =>
        {
            t.HasCheckConstraint(
                "CK_ClaimDefinitions_Category", EnumCheck.In("Category", ClaimCategories.All));

            t.HasCheckConstraint(
                "CK_ClaimDefinitions_ValueType", EnumCheck.In("ValueType", ClaimValueTypes.All));

            t.HasCheckConstraint("CK_ClaimDefinitions_Scope", EnumCheck.In("Scope", ClaimScopes.All));

            t.HasCheckConstraint(
                "CK_ClaimDefinitions_ConsequenceScope",
                EnumCheck.In("ConsequenceScope", ClaimConsequenceScopes.All));

            t.HasCheckConstraint(
                "CK_ClaimDefinitions_Comparator",
                $"[Comparator] IS NULL OR {EnumCheck.In("Comparator", ClaimComparators.All)}");

            foreach (var column in CeilingColumns)
            {
                t.HasCheckConstraint(
                    $"CK_ClaimDefinitions_{column}",
                    $"[{column}] IS NULL OR {EnumCheck.In(column, CeilingOutcomes.All)}");
            }

            // CAST sang REAL vì SQLite lưu decimal là TEXT, và trong SQLite mọi TEXT lớn hơn mọi
            // số — nên '0' >= 0 là FALSE và một dung sai hợp lệ bị CHECK từ chối (CLAUDE.md bẫy #11).
            t.HasCheckConstraint("CK_ClaimDefinitions_Tolerance", "CAST([Tolerance] AS REAL) >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.ValueType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Scope).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Comparator).HasMaxLength(30);
        builder.Property(x => x.ConsequenceScope).HasMaxLength(30).IsRequired();
        builder.Property(x => x.CeilingOnNotMet).HasMaxLength(30);
        builder.Property(x => x.CeilingOnNeedsRevision).HasMaxLength(30);
        builder.Property(x => x.CeilingOnFail).HasMaxLength(30);
        builder.Property(x => x.Threshold).HasPrecision(18, 4);
        builder.Property(x => x.Tolerance).HasPrecision(18, 4);

        // Khoá nghiệp vụ: mã nhận định DUY NHẤT TRONG KHUNG (FR-FWK-01). Cùng một mã ở hai phiên
        // bản khung là chuyện bình thường — đó chính là thứ FR-FWK-07 so sánh.
        builder.HasIndex(x => new { x.FrameworkId, x.Code })
            .IsUnique()
            .HasDatabaseName("UX_ClaimDefinitions_FrameworkId_Code");

        // Cascade: nhận định không sống ngoài khung của nó, và một khung Draft xoá được nên
        // không có dòng mồ côi nào ở lại.
        builder.HasOne(x => x.Framework)
            .WithMany(f => f.Claims)
            .HasForeignKey(x => x.FrameworkId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    /// <summary>Ba cột mức trần — cùng một tập giá trị nên cùng một khuôn CHECK.</summary>
    private static readonly string[] CeilingColumns =
        ["CeilingOnNotMet", "CeilingOnNeedsRevision", "CeilingOnFail"];
}

/// <summary>Bảng <c>ClaimSources</c> — Database Design §5.3 (FR-FWK-02).</summary>
internal sealed class ClaimSourceConfiguration : IEntityTypeConfiguration<ClaimSource>
{
    public void Configure(EntityTypeBuilder<ClaimSource> builder)
    {
        builder.ToTable("ClaimSources", t =>
        {
            t.HasCheckConstraint("CK_ClaimSources_Source", EnumCheck.In("Source", ClaimSourcePillars.All));

            t.HasCheckConstraint("CK_ClaimSources_Origin", EnumCheck.In("Origin", ClaimSourceOrigins.All));

            // Nguồn Derived KHÔNG có CheckKey là nguồn sẽ âm thầm không bao giờ sinh quan sát nào,
            // và nhận định đứng ở Pending mãi mà không ai biết tại sao (Database Design §5.3).
            t.HasCheckConstraint(
                "CK_ClaimSources_DerivedHasCheckKey",
                $"[Origin] <> '{ClaimSourceOrigins.Derived}' OR [CheckKey] IS NOT NULL");
        });

        // Khoá chính GHÉP chính là khoá nghiệp vụ: một nhận định không bao giờ có hai dòng cho
        // cùng một trụ.
        builder.HasKey(x => new { x.ClaimDefinitionId, x.Source });

        builder.Property(x => x.Source).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Origin).HasMaxLength(30).IsRequired();
        builder.Property(x => x.CheckKey).HasMaxLength(50);
        builder.Property(x => x.InputHint).HasMaxLength(300);
        builder.Property(x => x.PassThreshold).HasPrecision(18, 4);
        builder.Property(x => x.FailThreshold).HasPrecision(18, 4);

        builder.HasOne(x => x.ClaimDefinition)
            .WithMany(c => c.Sources)
            .HasForeignKey(x => x.ClaimDefinitionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Bảng <c>ClaimStandardRefs</c> — Database Design §5.4 (FR-FWK-03). Tập dòng của bảng này chính
/// là "standards reference register" mà phiếu v1.1 §3.2f bàn giao.
/// </summary>
internal sealed class ClaimStandardRefConfiguration : IEntityTypeConfiguration<ClaimStandardRef>
{
    public void Configure(EntityTypeBuilder<ClaimStandardRef> builder)
    {
        builder.ToTable("ClaimStandardRefs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Standard).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(500);

        // Khoá nghiệp vụ. Một nhận định neo vào nhiều tiêu chuẩn, nhưng không neo HAI LẦN vào
        // cùng một điều khoản của cùng một tiêu chuẩn.
        builder.HasIndex(x => new { x.ClaimDefinitionId, x.Standard, x.Reference })
            .IsUnique()
            .HasDatabaseName("UX_ClaimStandardRefs_ClaimDefinitionId_Standard_Reference");

        builder.HasOne(x => x.ClaimDefinition)
            .WithMany(c => c.StandardRefs)
            .HasForeignKey(x => x.ClaimDefinitionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Bảng <c>ScoreComponents</c> — Database Design §5.5 (FR-FWK-01 [v1.1]).</summary>
internal sealed class ScoreComponentConfiguration : IEntityTypeConfiguration<ScoreComponent>
{
    public void Configure(EntityTypeBuilder<ScoreComponent> builder)
    {
        builder.ToTable("ScoreComponents", t =>
        {
            t.HasCheckConstraint(
                "CK_ScoreComponents_ScoreScope", EnumCheck.In("ScoreScope", ScoreComponentScopes.All));

            // CAST sang REAL — xem ghi chú ở ClaimDefinitions (CLAUDE.md bẫy #11).
            t.HasCheckConstraint("CK_ScoreComponents_MaxScore", "CAST([MaxScore] AS REAL) > 0");

            t.HasCheckConstraint(
                "CK_ScoreComponents_WeightPercent",
                $"CAST([WeightPercent] AS REAL) > 0 AND CAST([WeightPercent] AS REAL) <= {ScoreComponentRules.TotalWeightPercent}");

            t.HasCheckConstraint(
                "CK_ScoreComponents_PassFloor",
                "[PassFloor] IS NULL OR CAST([PassFloor] AS REAL) <= CAST([MaxScore] AS REAL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.ScoreScope).HasMaxLength(30).IsRequired();
        builder.Property(x => x.MaxScore).HasPrecision(5, 2);
        builder.Property(x => x.WeightPercent).HasPrecision(5, 2);
        builder.Property(x => x.PassFloor).HasPrecision(5, 2);

        // Khoá nghiệp vụ.
        builder.HasIndex(x => new { x.FrameworkId, x.Code })
            .IsUnique()
            .HasDatabaseName("UX_ScoreComponents_FrameworkId_Code");

        builder.HasOne(x => x.Framework)
            .WithMany(f => f.ScoreComponents)
            .HasForeignKey(x => x.FrameworkId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
