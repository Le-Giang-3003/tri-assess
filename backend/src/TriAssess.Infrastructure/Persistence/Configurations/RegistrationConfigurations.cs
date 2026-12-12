using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Registration;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>Bảng <c>RegistrationFormVersions</c> — Database Design §4.1.</summary>
internal sealed class RegistrationFormVersionConfiguration
    : IEntityTypeConfiguration<RegistrationFormVersion>
{
    public void Configure(EntityTypeBuilder<RegistrationFormVersion> builder)
    {
        builder.ToTable("RegistrationFormVersions", t =>
        {
            t.HasCheckConstraint(
                "CK_RegistrationFormVersions_Status",
                EnumCheck.In("Status", RegistrationVersionStatuses.All));

            t.HasCheckConstraint("CK_RegistrationFormVersions_Sequence", "[Sequence] >= 1");

            // Bản đã gửi mà không có file là dòng dữ liệu vô dụng: FR-REG-03 bắt buộc có file, và
            // NFR-12 bắt buộc có SHA-256 để về sau chứng minh được bản GVHD duyệt đúng là bản
            // nhóm gửi. Ép ở database vì nó là bất biến của MỘT dòng.
            t.HasCheckConstraint(
                "CK_RegistrationFormVersions_SubmittedHasFile",
                $"[Status] = '{RegistrationVersionStatuses.Draft}'"
                + " OR ([FileName] IS NOT NULL AND [StorageKey] IS NOT NULL AND [Sha256] IS NOT NULL"
                + " AND [SubmittedAt] IS NOT NULL)");

            // FR-REG-04: trả lại BẮT BUỘC có nhận xét. Diễn đạt ngược lại được ở đây — bản đang
            // Draft mà có SubmittedAt thì nó là bản ĐÃ BỊ TRẢ LẠI, nên phải có ReturnComment.
            t.HasCheckConstraint(
                "CK_RegistrationFormVersions_ReturnedHasComment",
                $"NOT ([Status] = '{RegistrationVersionStatuses.Draft}' AND [SubmittedAt] IS NOT NULL)"
                + " OR [ReturnComment] IS NOT NULL");

            t.HasCheckConstraint(
                "CK_RegistrationFormVersions_ApprovedMetadata",
                $"[Status] NOT IN ('{RegistrationVersionStatuses.Approved}',"
                + $" '{RegistrationVersionStatuses.Baseline}')"
                + " OR ([ApprovedAt] IS NOT NULL AND [ApprovedByLecturerId] IS NOT NULL)");

            // Viết dài dòng thay vì so sánh hai biểu thức boolean với nhau: SQL Server KHÔNG có
            // kiểu boolean nên `(a = b) = (c IS NOT NULL)` là lỗi cú pháp ở đó, dù SQLite chấp nhận.
            t.HasCheckConstraint(
                "CK_RegistrationFormVersions_BaselineAt",
                $"([Status] = '{RegistrationVersionStatuses.Baseline}' AND [BaselineAt] IS NOT NULL)"
                + $" OR ([Status] <> '{RegistrationVersionStatuses.Baseline}' AND [BaselineAt] IS NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.VersionLabel).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(255);
        builder.Property(x => x.StorageKey).HasMaxLength(500);

        // char(64) chứ không nvarchar: SHA-256 hex luôn đúng 64 ký tự ASCII (Database Design §4.1).
        builder.Property(x => x.Sha256).HasMaxLength(64).IsFixedLength().IsUnicode(false);

        builder.Property(x => x.ReturnComment).HasMaxLength(2000);

        // Hai khoá nghiệp vụ. (TeamId, Sequence) là thứ làm cho "phiên bản mới = max + 1" đúng
        // được khi hai request của cùng một nhóm vào cùng lúc (CLAUDE.md §2.5).
        builder.HasIndex(x => new { x.TeamId, x.VersionLabel })
            .IsUnique()
            .HasDatabaseName("UX_RegistrationFormVersions_TeamId_VersionLabel");

        builder.HasIndex(x => new { x.TeamId, x.Sequence })
            .IsUnique()
            .HasDatabaseName("UX_RegistrationFormVersions_TeamId_Sequence");

        // BR-25: mỗi nhóm NHIỀU NHẤT MỘT baseline. Unique CÓ ĐIỀU KIỆN vì mọi bản chưa chốt đều
        // không ở trạng thái này — và vì hai GVHD của cùng nhóm có thể cùng bấm chốt (BR-13 cho
        // phép 2 GVHD), nên một lần kiểm trong code là không đủ.
        builder.HasIndex(x => x.TeamId)
            .IsUnique()
            .HasFilter($"[Status] = '{RegistrationVersionStatuses.Baseline}'")
            .HasDatabaseName("UX_RegistrationFormVersions_TeamId_Baseline");

        // Restrict, KHÔNG Cascade: phiếu đăng ký là căn cứ phạm vi mà hội đồng đối chiếu, nên nó
        // không được biến mất vì một dòng Teams bị xoá (Database Design §0 — không xoá cứng dữ
        // liệu đánh giá). Nó còn chặn một lỗi chỉ lộ trên SQL Server: Cascade ở đây cộng với
        // Cascade của RegisteredFeatures và SetNull của UseCases.FeatureId tạo ra NHIỀU ĐƯỜNG
        // cascade cùng tới Teams, và SQL Server từ chối tạo bảng với lỗi 1785 — SQLite của test
        // thì không, nên test sẽ xanh trong khi migration production đỏ.
        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        // Restrict: cũng không bị xoá kéo theo vì một tài khoản giảng viên bị xoá.
        builder.HasOne(x => x.ApprovedByLecturer)
            .WithMany()
            .HasForeignKey(x => x.ApprovedByLecturerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>RegistrationFormChanges</c> — Database Design §4.2.</summary>
internal sealed class RegistrationFormChangeConfiguration
    : IEntityTypeConfiguration<RegistrationFormChange>
{
    public void Configure(EntityTypeBuilder<RegistrationFormChange> builder)
    {
        builder.ToTable("RegistrationFormChanges", t =>
        {
            t.HasCheckConstraint(
                "CK_RegistrationFormChanges_ChangeType",
                EnumCheck.In("ChangeType", RegistrationChangeTypes.All));

            t.HasCheckConstraint("CK_RegistrationFormChanges_Sequence", "[Sequence] >= 1");

            // FR-REG-02: mỗi dòng Record of Changes phải gắn với một mục cần xử lý của Review 1,
            // hoặc ghi một căn cứ khác. Ép ở database vì đó là CÂU TRẢ LỜI mà Hội đồng 1.1 hỏi —
            // "góp ý nào dẫn tới thay đổi nào" — và một dòng không có căn cứ làm cả bảng vô dụng.
            t.HasCheckConstraint(
                "CK_RegistrationFormChanges_HasReason",
                "[ReasonActionItemId] IS NOT NULL OR [Reference] IS NOT NULL");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ChangeType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(200);

        // Khoá nghiệp vụ.
        builder.HasIndex(x => new { x.FormVersionId, x.Sequence })
            .IsUnique()
            .HasDatabaseName("UX_RegistrationFormChanges_FormVersionId_Sequence");

        builder.HasOne(x => x.FormVersion)
            .WithMany(v => v.Changes)
            .HasForeignKey(x => x.FormVersionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Khoá ngoại tới ActionItems của module TRI. Restrict chứ không Cascade: một dòng
        // Record of Changes là CĂN CỨ của thay đổi phạm vi, nên xoá mục cần xử lý không được
        // phép xoá kèm câu trả lời cho Hội đồng 1.1 (FR-REG-02).
        builder.HasOne(x => x.ReasonActionItem)
            .WithMany()
            .HasForeignKey(x => x.ReasonActionItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>RegisteredFeatures</c> — Database Design §4.3.</summary>
internal sealed class RegisteredFeatureConfiguration : IEntityTypeConfiguration<RegisteredFeature>
{
    public void Configure(EntityTypeBuilder<RegisteredFeature> builder)
    {
        builder.ToTable("RegisteredFeatures", t =>
            t.HasCheckConstraint(
                "CK_RegisteredFeatures_Priority", EnumCheck.In("Priority", FeaturePriorities.All)));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.ActorName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Priority).HasMaxLength(30).IsRequired();
        builder.Property(x => x.IsOutOfScope).HasDefaultValue(false);

        // Khoá nghiệp vụ.
        builder.HasIndex(x => new { x.FormVersionId, x.Code })
            .IsUnique()
            .HasDatabaseName("UX_RegisteredFeatures_FormVersionId_Code");

        builder.HasOne(x => x.FormVersion)
            .WithMany(v => v.Features)
            .HasForeignKey(x => x.FormVersionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Bảng <c>UseCases</c> — Database Design §4.4.</summary>
internal sealed class UseCaseConfiguration : IEntityTypeConfiguration<UseCase>
{
    public void Configure(EntityTypeBuilder<UseCase> builder)
    {
        builder.ToTable("UseCases", t =>
        {
            t.HasCheckConstraint(
                "CK_UseCases_TeamStatus", EnumCheck.In("TeamStatus", UseCaseTeamStatuses.All));

            t.HasCheckConstraint(
                "CK_UseCases_DemoResult", EnumCheck.In("DemoResult", UseCaseDemoResults.All));

            t.HasCheckConstraint(
                "CK_UseCases_AiCodeEvidence",
                EnumCheck.In("AiCodeEvidence", AiCodeEvidenceStates.All));

            t.HasCheckConstraint("CK_UseCases_TransactionCount", "[TransactionCount] >= 1");

            // FR-REG-06: use case bị BỎ phải có ghi chú. Ép ở database vì một use case biến mất
            // khỏi phạm vi mà không ai giải thích là đúng thứ chuỗi truy vết tồn tại để chặn.
            t.HasCheckConstraint(
                "CK_UseCases_DroppedHasChangeNote",
                $"[TeamStatus] <> '{UseCaseTeamStatuses.Dropped}' OR [ChangeNote] IS NOT NULL");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(300).IsRequired();
        builder.Property(x => x.TeamStatus).HasMaxLength(30).IsRequired();
        builder.Property(x => x.ChangeNote).HasMaxLength(1000);
        builder.Property(x => x.RegisteredInReport3).HasDefaultValue(true);
        builder.Property(x => x.TransactionCount).HasDefaultValue(1);

        builder.Property(x => x.DemoResult)
            .HasMaxLength(30)
            .IsRequired()
            .HasDefaultValue(UseCaseDemoResults.NotDemoed);

        builder.Property(x => x.AiCodeEvidence)
            .HasMaxLength(30)
            .IsRequired()
            .HasDefaultValue(AiCodeEvidenceStates.Unknown);

        // Khoá nghiệp vụ.
        builder.HasIndex(x => new { x.TeamId, x.Code })
            .IsUnique()
            .HasDatabaseName("UX_UseCases_TeamId_Code");

        // Restrict — cùng lý do với RegistrationFormVersions.TeamId ở trên.
        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        // SetNull chứ không Cascade: một phiên bản phiếu bị xoá (chỉ bản Draft xoá được) không
        // được kéo theo use case — sổ use case là dữ liệu của NHÓM, không của phiên bản phiếu.
        builder.HasOne(x => x.Feature)
            .WithMany(f => f.UseCases)
            .HasForeignKey(x => x.FeatureId)
            .OnDelete(DeleteBehavior.SetNull);

        // Restrict: AiRunId là căn cứ của AiCodeEvidence. SetNull sẽ để lại một kết luận AI mà
        // không truy được nó đến từ lần chạy nào, và Cascade sẽ xoá cả use case của nhóm vì một
        // lần chạy AI bị dọn — cả hai đều tệ hơn việc chặn lệnh xoá (NFR-13).
        builder.HasOne(x => x.AiRun)
            .WithMany()
            .HasForeignKey(x => x.AiRunId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>DemoWorkflows</c> — Database Design §4.5.</summary>
internal sealed class DemoWorkflowConfiguration : IEntityTypeConfiguration<DemoWorkflow>
{
    public void Configure(EntityTypeBuilder<DemoWorkflow> builder)
    {
        builder.ToTable("DemoWorkflows", t =>
        {
            t.HasCheckConstraint(
                "CK_DemoWorkflows_DemoResult", EnumCheck.In("DemoResult", UseCaseDemoResults.All));

            t.HasCheckConstraint(
                "CK_DemoWorkflows_DurationMinutes",
                $"[DurationMinutes] BETWEEN 1 AND {DemoWorkflowRules.MaxDurationMinutes}");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Actors).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Preconditions).HasMaxLength(1000);
        builder.Property(x => x.ExpectedResult).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.DemoNote).HasMaxLength(1000);

        builder.Property(x => x.DemoResult)
            .HasMaxLength(30)
            .IsRequired()
            .HasDefaultValue(UseCaseDemoResults.NotDemoed);

        // Khoá nghiệp vụ.
        builder.HasIndex(x => new { x.TeamId, x.Code })
            .IsUnique()
            .HasDatabaseName("UX_DemoWorkflows_TeamId_Code");

        // Restrict — cùng lý do với RegistrationFormVersions.TeamId.
        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PresenterStudent)
            .WithMany()
            .HasForeignKey(x => x.PresenterStudentId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

/// <summary>Bảng nối <c>DemoWorkflowUseCases</c> — Database Design §4.6.</summary>
internal sealed class DemoWorkflowUseCaseConfiguration
    : IEntityTypeConfiguration<DemoWorkflowUseCase>
{
    public void Configure(EntityTypeBuilder<DemoWorkflowUseCase> builder)
    {
        builder.ToTable("DemoWorkflowUseCases");

        // Khoá chính phức hợp LÀ khoá nghiệp vụ — một workflow không bao phủ một use case hai lần.
        builder.HasKey(x => new { x.WorkflowId, x.UseCaseId });

        builder.HasOne(x => x.Workflow)
            .WithMany(w => w.UseCaseLinks)
            .HasForeignKey(x => x.WorkflowId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict: use case không bao giờ bị xoá cứng (FR-REG-06 dùng trạng thái Dropped), nên
        // nhánh này không bao giờ chạy — khai Restrict để một lần xoá do nhầm bị chặn ở database
        // thay vì âm thầm làm rỗng danh sách bao phủ của một workflow đã chốt.
        builder.HasOne(x => x.UseCase)
            .WithMany(u => u.WorkflowLinks)
            .HasForeignKey(x => x.UseCaseId)
            .OnDelete(DeleteBehavior.Restrict);

        // Dùng khi dựng ma trận truy vết từ phía use case (FR-REG-10).
        builder.HasIndex(x => x.UseCaseId)
            .HasDatabaseName("IX_DemoWorkflowUseCases_UseCaseId");
    }
}
