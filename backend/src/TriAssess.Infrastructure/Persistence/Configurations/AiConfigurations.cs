using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Ai;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>Bảng <c>AiAssessmentRuns</c> — Report 4 §2.3 bảng 50.</summary>
internal sealed class AiAssessmentRunConfiguration : IEntityTypeConfiguration<AiAssessmentRun>
{
    public void Configure(EntityTypeBuilder<AiAssessmentRun> builder)
    {
        builder.ToTable("AiAssessmentRuns", t =>
        {
            t.HasCheckConstraint("CK_AiAssessmentRuns_Status", EnumCheck.In("Status", AiRunStatuses.All));

            // Một run Failed KHÔNG được im lặng: BR-34 nói nó hiện ra như "thiếu bằng chứng" kèm
            // lý do, nên lý do phải tồn tại trong dữ liệu chứ không chỉ trong log.
            t.HasCheckConstraint(
                "CK_AiAssessmentRuns_Error",
                $"[Status] <> '{AiRunStatuses.Failed}' OR [Error] IS NOT NULL");

            t.HasCheckConstraint(
                "CK_AiAssessmentRuns_Tokens",
                "([PromptTokens] IS NULL OR [PromptTokens] >= 0) "
                + "AND ([CompletionTokens] IS NULL OR [CompletionTokens] >= 0)");

            // CAST AS REAL: SQLite lưu decimal là TEXT và mọi TEXT lớn hơn mọi số (CLAUDE.md bẫy #11).
            t.HasCheckConstraint(
                "CK_AiAssessmentRuns_EstimatedCostUsd",
                "[EstimatedCostUsd] IS NULL OR CAST([EstimatedCostUsd] AS REAL) >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.CommitSha).HasMaxLength(40);
        builder.Property(x => x.Model).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PromptVersion).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.EstimatedCostUsd).HasPrecision(18, 6);
        builder.Property(x => x.Error).HasMaxLength(2000);

        // Khoá nghiệp vụ theo Report 4: một bộ minh chứng có NHIỀU run (chạy lại được), nhưng hai
        // run không bao giờ bắt đầu cùng một thời điểm. Việc "dùng lại run cũ" là một phép tra,
        // không phải ràng buộc — xem AiAssessmentRun.IsReusableFor.
        builder.HasIndex(x => new { x.SubmissionId, x.StartedAt })
            .IsUnique()
            .HasDatabaseName("UX_AiAssessmentRuns_BusinessKey");

        // Đường đọc nóng nhất: tìm run Succeeded gần nhất của một bộ minh chứng để dùng lại
        // (FR-AI-01).
        builder.HasIndex(x => new { x.SubmissionId, x.Status })
            .HasDatabaseName("IX_AiAssessmentRuns_SubmissionId_Status");

        builder.HasOne(x => x.Submission)
            .WithMany()
            .HasForeignKey(x => x.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TriggeredByUser)
            .WithMany()
            .HasForeignKey(x => x.TriggeredByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>AiClaimResults</c> — Report 4 §2.3 bảng 51.</summary>
internal sealed class AiClaimResultConfiguration : IEntityTypeConfiguration<AiClaimResult>
{
    public void Configure(EntityTypeBuilder<AiClaimResult> builder)
    {
        builder.ToTable("AiClaimResults", t =>
        {
            t.HasCheckConstraint(
                "CK_AiClaimResults_Confidence",
                "[Confidence] IS NULL OR CAST([Confidence] AS REAL) BETWEEN 0 AND 1");

            // NFR-15 · Nhãn AI-generated đi CÙNG dữ liệu, nên database không cho tồn tại một dòng
            // AI không mang nhãn — kể cả khi ai đó ghi thẳng bằng SQL.
            t.HasCheckConstraint("CK_AiClaimResults_IsAiGenerated", "[IsAiGenerated] = 1");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Value).HasPrecision(18, 4);
        builder.Property(x => x.Confidence).HasPrecision(5, 4);
        builder.Property(x => x.Rationale).HasMaxLength(4000);

        // BẮT BUỘC: FR-AI-02 yêu cầu ít nhất một vị trí minh chứng cho mỗi kết quả. Không có nó
        // thì người xác nhận (FR-AI-04) không kiểm lại được.
        builder.Property(x => x.EvidenceLocations).IsRequired();

        builder.HasIndex(x => new { x.RunId, x.ClaimDefinitionId })
            .IsUnique()
            .HasDatabaseName("UX_AiClaimResults_BusinessKey");

        builder.HasOne(x => x.Run)
            .WithMany(x => x.ClaimResults)
            .HasForeignKey(x => x.RunId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ClaimDefinition)
            .WithMany()
            .HasForeignKey(x => x.ClaimDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>AiFindings</c> — Report 4 §2.3 bảng 52.</summary>
internal sealed class AiFindingConfiguration : IEntityTypeConfiguration<AiFinding>
{
    public void Configure(EntityTypeBuilder<AiFinding> builder)
    {
        builder.ToTable("AiFindings", t =>
        {
            t.HasCheckConstraint(
                "CK_AiFindings_FindingType",
                EnumCheck.In("FindingType", AiFindingTypes.All));

            t.HasCheckConstraint("CK_AiFindings_Severity", EnumCheck.In("Severity", AiFindingSeverities.All));
            t.HasCheckConstraint("CK_AiFindings_Status", EnumCheck.In("Status", AiFindingStatuses.All));
            t.HasCheckConstraint("CK_AiFindings_Sequence", "[Sequence] >= 1");
            t.HasCheckConstraint("CK_AiFindings_IsAiGenerated", "[IsAiGenerated] = 1");

            // Dấu vết của FR-AI-04 là thứ NFR-22 đo, nên nó không được phép thiếu một nửa: đã xét
            // thì phải biết ai và lúc nào; chưa xét thì không được có người xét.
            t.HasCheckConstraint(
                "CK_AiFindings_Review",
                $"([Status] = '{AiFindingStatuses.Open}' AND [ReviewedByUserId] IS NULL "
                + "AND [ReviewedAt] IS NULL) "
                + $"OR ([Status] <> '{AiFindingStatuses.Open}' AND [ReviewedByUserId] IS NOT NULL "
                + "AND [ReviewedAt] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FindingType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Severity).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Detail).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.Evidence).IsRequired();
        builder.Property(x => x.ReviewNote).HasMaxLength(2000);

        builder.HasIndex(x => new { x.RunId, x.Sequence })
            .IsUnique()
            .HasDatabaseName("UX_AiFindings_BusinessKey");

        // NFR-22 đếm tỉ lệ Confirmed trên tổng đã xét của một kỳ, nên nó quét theo trạng thái.
        builder.HasIndex(x => x.Status).HasDatabaseName("IX_AiFindings_Status");

        builder.HasOne(x => x.Run)
            .WithMany(x => x.Findings)
            .HasForeignKey(x => x.RunId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ClaimDefinition)
            .WithMany()
            .HasForeignKey(x => x.ClaimDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ReviewedByUser)
            .WithMany()
            .HasForeignKey(x => x.ReviewedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
