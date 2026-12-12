using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>Bảng <c>ClaimResults</c> — Report 4 §2.3 bảng 58.</summary>
internal sealed class ClaimResultConfiguration : IEntityTypeConfiguration<ClaimResult>
{
    public void Configure(EntityTypeBuilder<ClaimResult> builder)
    {
        builder.ToTable("ClaimResults", t =>
        {
            t.HasCheckConstraint("CK_ClaimResults_Status", EnumCheck.In("Status", ClaimResultStatuses.All));

            t.HasCheckConstraint(
                "CK_ClaimResults_Verdict",
                $"[Verdict] IS NULL OR {EnumCheck.In("Verdict", ClaimVerdicts.All)}");

            t.HasCheckConstraint(
                "CK_ClaimResults_Ceiling",
                $"[Ceiling] IS NULL OR {EnumCheck.In("Ceiling", MilestoneOutcomes.All)}");

            // Hai trạng thái này KHÔNG có giá trị cuối (FR-TRI-02 bước 2 và 6): một giá trị ở đó
            // nghĩa là ai đó đã chọn thay hội đồng đúng thứ họ phải chọn (FR-TRI-04).
            t.HasCheckConstraint(
                "CK_ClaimResults_FinalValue",
                $"([Status] IN ('{ClaimResultStatuses.Pending}', '{ClaimResultStatuses.Conflict}') "
                + "AND [FinalValue] IS NULL) "
                + $"OR ([Status] NOT IN ('{ClaimResultStatuses.Pending}', '{ClaimResultStatuses.Conflict}') "
                + "AND [FinalValue] IS NOT NULL)");

            // FR-TRI-04 · Chốt xung đột BẮT BUỘC có ghi chú và người chốt: cặp InitialValue /
            // FinalValue mà không có lý do thì không giải thích được gì cho RQ2.
            t.HasCheckConstraint(
                "CK_ClaimResults_Resolution",
                $"[Status] <> '{ClaimResultStatuses.Resolved}' "
                + "OR ([ResolutionNote] IS NOT NULL AND [ResolvedByLecturerId] IS NOT NULL "
                + "AND [ResolvedAt] IS NOT NULL)");

            t.HasCheckConstraint("CK_ClaimResults_SourceCount", "[SourceCount] >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Spread).HasPrecision(18, 4);
        builder.Property(x => x.FinalValue).HasPrecision(18, 4);
        builder.Property(x => x.FinalValueSource).HasMaxLength(30);
        builder.Property(x => x.Verdict).HasMaxLength(20);
        builder.Property(x => x.Ceiling).HasMaxLength(30);
        builder.Property(x => x.ResolutionNote).HasMaxLength(2000);
        builder.Property(x => x.AlgorithmVersion).HasMaxLength(30).IsRequired();

        builder.Property(x => x.RowVersion).IsConcurrencyToken().HasDefaultValue(1);

        // Khoá nghiệp vụ: MỘT kết quả cho mỗi (nhóm, mốc, nhận định, sinh viên). Không có cột
        // Source — ba trụ đã gộp thành một dòng ở đây, khác hẳn ClaimObservations.
        builder.HasIndex(x => new { x.TeamId, x.RoundId, x.ClaimDefinitionId, x.StudentId })
            .IsUnique()
            .HasDatabaseName("UX_ClaimResults_BusinessKey");

        // Ma trận truy vết (FR-TRI-03) và gợi ý kết luận (FR-TRI-05) đều lấy MỌI kết quả của một
        // nhóm ở một mốc trong một lần — NFR-03 cho việc đó 2 giây.
        builder.HasIndex(x => new { x.TeamId, x.RoundId })
            .HasDatabaseName("IX_ClaimResults_TeamId_RoundId");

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

        builder.HasOne(x => x.ResolvedByLecturer)
            .WithMany()
            .HasForeignKey(x => x.ResolvedByLecturerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>MilestoneDecisions</c> — Report 4 §2.3 bảng 59.</summary>
internal sealed class MilestoneDecisionConfiguration : IEntityTypeConfiguration<MilestoneDecision>
{
    public void Configure(EntityTypeBuilder<MilestoneDecision> builder)
    {
        builder.ToTable("MilestoneDecisions", t =>
        {
            t.HasCheckConstraint("CK_MilestoneDecisions_Status", EnumCheck.In("Status", DecisionStatuses.All));

            t.HasCheckConstraint(
                "CK_MilestoneDecisions_SuggestedOutcome",
                $"[SuggestedOutcome] IS NULL OR {EnumCheck.In("SuggestedOutcome", MilestoneOutcomes.All)}");

            t.HasCheckConstraint(
                "CK_MilestoneDecisions_FinalOutcome",
                $"[FinalOutcome] IS NULL OR {EnumCheck.In("FinalOutcome", MilestoneOutcomes.All)}");

            t.HasCheckConstraint(
                "CK_MilestoneDecisions_EffectiveOutcome",
                $"[EffectiveOutcome] IS NULL OR {EnumCheck.In("EffectiveOutcome", MilestoneOutcomes.All)}");

            t.HasCheckConstraint(
                "CK_MilestoneDecisions_FollowUpResult",
                $"[FollowUpResult] IS NULL OR {EnumCheck.In("FollowUpResult", RevisionFollowUpResults.All)}");

            // PassWithRevisions BẮT BUỘC có hạn sửa: không có hạn thì job FR-TRI-10 không có thời
            // điểm nào để chạy, và kết luận "đạt có điều kiện" vĩnh viễn không đóng lại được.
            t.HasCheckConstraint(
                "CK_MilestoneDecisions_RevisionDueAt",
                $"[FinalOutcome] <> '{MilestoneOutcomes.PassWithRevisions}' OR [RevisionDueAt] IS NOT NULL");

            // Đã công bố thì phải biết ai công bố và lúc nào — BR-29 đo hạn công bố từ đúng mốc đó.
            t.HasCheckConstraint(
                "CK_MilestoneDecisions_Publication",
                $"[Status] <> '{DecisionStatuses.Published}' "
                + "OR ([PublishedAt] IS NOT NULL AND [PublishedByLecturerId] IS NOT NULL)");

            t.HasCheckConstraint("CK_MilestoneDecisions_FrameworkVersion", "[FrameworkVersion] >= 1");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.SuggestedOutcome).HasMaxLength(30);
        builder.Property(x => x.FinalOutcome).HasMaxLength(30);
        builder.Property(x => x.EffectiveOutcome).HasMaxLength(30);
        builder.Property(x => x.OutcomeNote).HasMaxLength(2000);
        builder.Property(x => x.FollowUpResult).HasMaxLength(20);

        builder.Property(x => x.RowVersion).IsConcurrencyToken().HasDefaultValue(1);

        // Khoá nghiệp vụ: MỘT quyết định cho mỗi (nhóm, mốc). Nhóm được chấm lại ở Council 2 thì
        // đó là một MỐC khác, nên khoá này không chặn việc đó.
        builder.HasIndex(x => new { x.TeamId, x.RoundId })
            .IsUnique()
            .HasDatabaseName("UX_MilestoneDecisions_BusinessKey");

        // Job FR-TRI-10 quét theo hạn sửa, và báo cáo tiến độ của PM quét theo mốc + trạng thái.
        builder.HasIndex(x => new { x.Status, x.RevisionDueAt })
            .HasDatabaseName("IX_MilestoneDecisions_Status_RevisionDueAt");

        builder.HasIndex(x => new { x.RoundId, x.Status })
            .HasDatabaseName("IX_MilestoneDecisions_RoundId_Status");

        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Round)
            .WithMany()
            .HasForeignKey(x => x.RoundId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Framework)
            .WithMany()
            .HasForeignKey(x => x.FrameworkId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PreparedByLecturer)
            .WithMany()
            .HasForeignKey(x => x.PreparedByLecturerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PublishedByLecturer)
            .WithMany()
            .HasForeignKey(x => x.PublishedByLecturerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>DecisionApprovals</c> — Report 4 §2.3 bảng 60.</summary>
internal sealed class DecisionApprovalConfiguration : IEntityTypeConfiguration<DecisionApproval>
{
    public void Configure(EntityTypeBuilder<DecisionApproval> builder)
    {
        builder.ToTable("DecisionApprovals", t =>
        {
            t.HasCheckConstraint(
                "CK_DecisionApprovals_Decision",
                EnumCheck.In("Decision", DecisionApprovalDecisions.All));

            // FR-TRI-08 · Từ chối BẮT BUỘC có nhận xét: nó là thứ duy nhất nói cho hội đồng biết
            // phải sửa gì trước khi gửi duyệt lại.
            t.HasCheckConstraint(
                "CK_DecisionApprovals_Comment",
                $"[Decision] <> '{DecisionApprovalDecisions.Rejected}' OR [Comment] IS NOT NULL");
        });

        // Khoá chính GHÉP chính là khoá nghiệp vụ: một thành viên không có hai chữ ký trên cùng
        // một quyết định.
        builder.HasKey(x => new { x.DecisionId, x.LecturerId });

        builder.Property(x => x.Decision).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Comment).HasMaxLength(2000);
        builder.Property(x => x.CouncilRole).HasMaxLength(20).IsRequired();

        builder.HasOne(x => x.DecisionRecord)
            .WithMany(x => x.Approvals)
            .HasForeignKey(x => x.DecisionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Lecturer)
            .WithMany()
            .HasForeignKey(x => x.LecturerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>DecisionStudentOutcomes</c> — Report 4 §2.3 bảng 61.</summary>
internal sealed class DecisionStudentOutcomeConfiguration
    : IEntityTypeConfiguration<DecisionStudentOutcome>
{
    public void Configure(EntityTypeBuilder<DecisionStudentOutcome> builder)
    {
        builder.ToTable("DecisionStudentOutcomes", t =>
        {
            t.HasCheckConstraint(
                "CK_DecisionStudentOutcomes_SuggestedOutcome",
                $"[SuggestedOutcome] IS NULL OR {EnumCheck.In("SuggestedOutcome", MilestoneOutcomes.All)}");

            t.HasCheckConstraint(
                "CK_DecisionStudentOutcomes_FinalOutcome",
                $"[FinalOutcome] IS NULL OR {EnumCheck.In("FinalOutcome", MilestoneOutcomes.All)}");

            t.HasCheckConstraint(
                "CK_DecisionStudentOutcomes_EffectiveOutcome",
                $"[EffectiveOutcome] IS NULL OR {EnumCheck.In("EffectiveOutcome", MilestoneOutcomes.All)}");

            t.HasCheckConstraint(
                "CK_DecisionStudentOutcomes_TotalScore",
                "[TotalScore] IS NULL OR CAST([TotalScore] AS REAL) >= 0");
        });

        builder.HasKey(x => new { x.DecisionId, x.StudentId });

        builder.Property(x => x.SuggestedOutcome).HasMaxLength(30);
        builder.Property(x => x.FinalOutcome).HasMaxLength(30);
        builder.Property(x => x.EffectiveOutcome).HasMaxLength(30);
        builder.Property(x => x.OutcomeNote).HasMaxLength(2000);
        builder.Property(x => x.TotalScore).HasPrecision(6, 2);
        builder.Property(x => x.ScoreFormulaVersion).HasMaxLength(30);

        builder.HasOne(x => x.Decision)
            .WithMany(x => x.StudentOutcomes)
            .HasForeignKey(x => x.DecisionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>ActionItems</c> — Report 4 §2.3 bảng 62.</summary>
internal sealed class ActionItemConfiguration : IEntityTypeConfiguration<ActionItem>
{
    public void Configure(EntityTypeBuilder<ActionItem> builder)
    {
        builder.ToTable("ActionItems", t =>
        {
            t.HasCheckConstraint(
                "CK_ActionItems_Priority",
                EnumCheck.In("Priority", ActionItemPriorities.All));

            t.HasCheckConstraint("CK_ActionItems_Status", EnumCheck.In("Status", ActionItemStatuses.All));

            // FR-TRI-12 · Từ chối BẮT BUỘC có ghi chú ⚠ SRS §5.4 #10.
            t.HasCheckConstraint(
                "CK_ActionItems_VerificationNote",
                $"[Status] <> '{ActionItemStatuses.Rejected}' OR [VerificationNote] IS NOT NULL");

            // Đã xác minh hay đã từ chối thì phải biết ai và lúc nào — dấu vết của FR-TRI-12.
            t.HasCheckConstraint(
                "CK_ActionItems_Verification",
                $"[Status] NOT IN ('{ActionItemStatuses.Verified}', '{ActionItemStatuses.Rejected}') "
                + "OR ([VerifiedByLecturerId] IS NOT NULL AND [VerifiedAt] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Priority).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(4000);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Response).HasMaxLength(4000);
        builder.Property(x => x.VerificationNote).HasMaxLength(2000);

        builder.HasIndex(x => new { x.DecisionId, x.Code })
            .IsUnique()
            .HasDatabaseName("UX_ActionItems_BusinessKey");

        // Job FR-TRI-10 đọc mọi mục BẮT BUỘC của một quyết định theo trạng thái.
        builder.HasIndex(x => new { x.DecisionId, x.Priority, x.Status })
            .HasDatabaseName("IX_ActionItems_DecisionId_Priority_Status");

        builder.HasOne(x => x.Decision)
            .WithMany(x => x.ActionItems)
            .HasForeignKey(x => x.DecisionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ClaimDefinition)
            .WithMany()
            .HasForeignKey(x => x.ClaimDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ResponseArtifact)
            .WithMany()
            .HasForeignKey(x => x.ResponseArtifactId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RespondedByUser)
            .WithMany()
            .HasForeignKey(x => x.RespondedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.VerifiedByLecturer)
            .WithMany()
            .HasForeignKey(x => x.VerifiedByLecturerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>DefenseScores</c> — Report 4 §2.3 bảng 49.</summary>
internal sealed class DefenseScoreConfiguration : IEntityTypeConfiguration<DefenseScore>
{
    public void Configure(EntityTypeBuilder<DefenseScore> builder)
    {
        // Khoảng điểm không ép ở đây được: trần là ScoreComponents.MaxScore của từng thành phần,
        // một giá trị ở bảng khác. CHECK chỉ chặn số âm; trần là quy tắc (app) ở handler.
        builder.ToTable("DefenseScores", t =>
            t.HasCheckConstraint("CK_DefenseScores_Score", "CAST([Score] AS REAL) >= 0"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Score).HasPrecision(6, 2);
        builder.Property(x => x.Note).HasMaxLength(2000);

        builder.Property(x => x.RowVersion).IsConcurrencyToken().HasDefaultValue(1);

        // Khoá nghiệp vụ: MỘT điểm cho mỗi (lượt, người chấm, sinh viên, thành phần). StudentId
        // NULL = điểm của cả nhóm, và NULL trong unique index là một giá trị nên nó vẫn bị chặn.
        builder.HasIndex(x => new
            {
                x.ReviewSessionId,
                x.ScoredByUserId,
                x.StudentId,
                x.ScoreComponentId,
            })
            .IsUnique()
            .HasDatabaseName("UX_DefenseScores_BusinessKey");

        // Trước khi đóng buổi mỗi thành viên chỉ đọc điểm của chính mình (FR-TRI-13), nên đường
        // đọc nóng nhất là (lượt, người chấm).
        builder.HasIndex(x => new { x.ReviewSessionId, x.ScoredByUserId })
            .HasDatabaseName("IX_DefenseScores_ReviewSessionId_ScoredByUserId");

        builder.HasOne(x => x.ReviewSession)
            .WithMany()
            .HasForeignKey(x => x.ReviewSessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ScoredByUser)
            .WithMany()
            .HasForeignKey(x => x.ScoredByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ScoreComponent)
            .WithMany()
            .HasForeignKey(x => x.ScoreComponentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>DefenseScoreAggregates</c> — Report 4 §2.3 bảng 63.</summary>
internal sealed class DefenseScoreAggregateConfiguration
    : IEntityTypeConfiguration<DefenseScoreAggregate>
{
    public void Configure(EntityTypeBuilder<DefenseScoreAggregate> builder)
    {
        builder.ToTable("DefenseScoreAggregates", t =>
        {
            t.HasCheckConstraint("CK_DefenseScoreAggregates_ScorerCount", "[ScorerCount] >= 1");

            t.HasCheckConstraint(
                "CK_DefenseScoreAggregates_Range",
                "CAST([MinScore] AS REAL) <= CAST([AverageScore] AS REAL) "
                + "AND CAST([AverageScore] AS REAL) <= CAST([MaxScore] AS REAL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.AverageScore).HasPrecision(6, 2);
        builder.Property(x => x.MinScore).HasPrecision(6, 2);
        builder.Property(x => x.MaxScore).HasPrecision(6, 2);

        builder.HasIndex(x => new { x.DecisionId, x.StudentId, x.ScoreComponentId })
            .IsUnique()
            .HasDatabaseName("UX_DefenseScoreAggregates_BusinessKey");

        builder.HasOne(x => x.Decision)
            .WithMany(x => x.ScoreAggregates)
            .HasForeignKey(x => x.DecisionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ScoreComponent)
            .WithMany()
            .HasForeignKey(x => x.ScoreComponentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>MilestoneCarryOvers</c> — Report 4 §2.3 bảng 64.</summary>
internal sealed class MilestoneCarryOverConfiguration : IEntityTypeConfiguration<MilestoneCarryOver>
{
    public void Configure(EntityTypeBuilder<MilestoneCarryOver> builder)
    {
        builder.ToTable("MilestoneCarryOvers", t =>
        {
            t.HasCheckConstraint(
                "CK_MilestoneCarryOvers_ItemKind",
                EnumCheck.In("ItemKind", CarryOverItemKinds.All));

            t.HasCheckConstraint("CK_MilestoneCarryOvers_Status", EnumCheck.In("Status", CarryOverStatuses.All));

            // Đã khép thì phải trỏ về quyết định Council 2 đã xử lý nó; còn mở thì không được trỏ.
            t.HasCheckConstraint(
                "CK_MilestoneCarryOvers_Resolution",
                $"([Status] IN ('{CarryOverStatuses.Resolved}', '{CarryOverStatuses.Failed}') "
                + "AND [ResolvedByDecisionId] IS NOT NULL) "
                + $"OR ([Status] NOT IN ('{CarryOverStatuses.Resolved}', '{CarryOverStatuses.Failed}') "
                + "AND [ResolvedByDecisionId] IS NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ItemKind).HasMaxLength(30).IsRequired();
        builder.Property(x => x.ItemCode).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();

        builder.HasIndex(x => new { x.TargetRoundId, x.TeamId, x.StudentId, x.ItemCode })
            .IsUnique()
            .HasDatabaseName("UX_MilestoneCarryOvers_BusinessKey");

        // PM lọc danh sách theo mốc đích và trạng thái (FR-TRI-14).
        builder.HasIndex(x => new { x.TargetRoundId, x.Status })
            .HasDatabaseName("IX_MilestoneCarryOvers_TargetRoundId_Status");

        builder.HasOne(x => x.TargetRound)
            .WithMany()
            .HasForeignKey(x => x.TargetRoundId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SourceDecision)
            .WithMany()
            .HasForeignKey(x => x.SourceDecisionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ResolvedByDecision)
            .WithMany()
            .HasForeignKey(x => x.ResolvedByDecisionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
