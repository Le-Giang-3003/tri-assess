using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Academic;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>
/// Dựng CHECK constraint cho các cột enum. Nguồn giá trị là chính danh sách hằng số của Domain,
/// nên thêm một giá trị enum mà quên sửa constraint là chuyện không xảy ra được.
/// </summary>
internal static class EnumCheck
{
    /// <summary>
    /// <c>[MilestoneType] IN (N'ScopeReview', …)</c>. Tiền tố <c>N</c> hợp lệ trên SQL Server;
    /// SQLite coi <c>N'x'</c> là nối chuỗi nên ở đây dùng dạng trung tính cho cả hai provider.
    /// </summary>
    public static string In(string column, IReadOnlyList<string> allowedValues) =>
        $"[{column}] IN ({string.Join(", ", allowedValues.Select(v => $"'{v}'"))})";
}

/// <summary>Bảng <c>Terms</c> — Database Design §3.1.</summary>
internal sealed class TermConfiguration : IEntityTypeConfiguration<Term>
{
    public void Configure(EntityTypeBuilder<Term> builder)
    {
        builder.ToTable("Terms", t =>
        {
            // FR-ACD-01: tiêu chí chấp nhận đầu tiên. Ở tầng database vì đây là bất biến của một
            // dòng, không phụ thuộc dữ liệu khác — chặn được ở đây thì không request nào lọt.
            t.HasCheckConstraint("CK_Terms_EndDateAfterStartDate", "[EndDate] > [StartDate]");
            t.HasCheckConstraint("CK_Terms_Status", EnumCheck.In("Status", TermStatuses.All));
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.AiEnabled).HasDefaultValue(true);

        // Khoá nghiệp vụ.
        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UX_Terms_Code");
    }
}

/// <summary>Bảng <c>ImportBatches</c> — Database Design §3.2.</summary>
internal sealed class ImportBatchConfiguration : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.ToTable("ImportBatches", t =>
        {
            // Danh sách giảng viên không thuộc kỳ nào; danh sách nhóm thì BẮT BUỘC thuộc một kỳ.
            t.HasCheckConstraint(
                "CK_ImportBatches_TermRequiredForTeamList",
                $"[ImportType] = '{ImportTypes.LecturerList}' OR [TermId] IS NOT NULL");

            t.HasCheckConstraint("CK_ImportBatches_ImportType", EnumCheck.In("ImportType", ImportTypes.All));
            t.HasCheckConstraint("CK_ImportBatches_Status", EnumCheck.In("Status", ImportBatchStatuses.All));
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ImportType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();

        builder.HasOne(x => x.Term)
            .WithMany()
            .HasForeignKey(x => x.TermId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ImportedByUser)
            .WithMany()
            .HasForeignKey(x => x.ImportedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Dùng khi liệt kê các lần import của một kỳ, mới nhất trước.
        builder.HasIndex(x => new { x.TermId, x.CreatedAt })
            .HasDatabaseName("IX_ImportBatches_TermId_CreatedAt");
    }
}

/// <summary>Bảng <c>Teams</c> — Database Design §3.3.</summary>
internal sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("Teams", t =>
            t.HasCheckConstraint("CK_Teams_Status", EnumCheck.In("Status", TeamStatuses.All)));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProjectCode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.NameEn).HasMaxLength(300).IsRequired();
        builder.Property(x => x.NameVi).HasMaxLength(300);
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();

        // Khoá nghiệp vụ: import khớp dòng theo (kỳ, mã đề tài), nên nó phải là unique thật —
        // đây là thứ làm cho FR-ACD-02 idempotent được (CLAUDE.md §2.5).
        builder.HasIndex(x => new { x.TermId, x.ProjectCode })
            .IsUnique()
            .HasDatabaseName("UX_Teams_TermId_ProjectCode");

        builder.HasOne(x => x.Term)
            .WithMany(t => t.Teams)
            .HasForeignKey(x => x.TermId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ImportBatch)
            .WithMany()
            .HasForeignKey(x => x.ImportBatchId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

/// <summary>Bảng <c>TeamMembers</c> — Database Design §3.4.</summary>
internal sealed class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("TeamMembers");
        builder.HasKey(x => new { x.TeamId, x.StudentId });

        // BR-05: mỗi nhóm ĐÚNG MỘT leader, và leader là thứ mở mọi thao tác ghi của nhóm. Ép bằng
        // unique index CÓ ĐIỀU KIỆN chứ không kiểm trong code: hai request cùng đặt leader mới sẽ
        // cùng vượt qua một lần kiểm trong code (CLAUDE.md §2.5).
        builder.HasIndex(x => x.TeamId)
            .IsUnique()
            .HasFilter("[IsLeader] = 1")
            .HasDatabaseName("UX_TeamMembers_TeamId_Leader");

        // Dùng khi tra "sinh viên này thuộc nhóm nào" — assignment guard gọi mỗi request (NFR-05).
        builder.HasIndex(x => x.StudentId).HasDatabaseName("IX_TeamMembers_StudentId");

        builder.HasOne(x => x.Team)
            .WithMany(t => t.Members)
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>TeamSupervisors</c> — Database Design §3.5.</summary>
internal sealed class TeamSupervisorConfiguration : IEntityTypeConfiguration<TeamSupervisor>
{
    public void Configure(EntityTypeBuilder<TeamSupervisor> builder)
    {
        builder.ToTable("TeamSupervisors");
        builder.HasKey(x => new { x.TeamId, x.LecturerId });

        // BR-13: tối đa 2 GVHD, trong đó tối đa MỘT người là chính. Phần "một người là chính" ép
        // được bằng index; phần "tối đa 2" cần đếm nên nằm ở validator.
        builder.HasIndex(x => x.TeamId)
            .IsUnique()
            .HasFilter("[IsPrimary] = 1")
            .HasDatabaseName("UX_TeamSupervisors_TeamId_Primary");

        // Dùng bởi assignment guard và bởi BR-02 (GVHD không ngồi hội đồng của nhóm mình).
        builder.HasIndex(x => x.LecturerId).HasDatabaseName("IX_TeamSupervisors_LecturerId");

        builder.HasOne(x => x.Team)
            .WithMany(t => t.Supervisors)
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Lecturer)
            .WithMany()
            .HasForeignKey(x => x.LecturerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>AssessmentRounds</c> — Database Design §3.6.</summary>
internal sealed class AssessmentRoundConfiguration : IEntityTypeConfiguration<AssessmentRound>
{
    public void Configure(EntityTypeBuilder<AssessmentRound> builder)
    {
        builder.ToTable("AssessmentRounds", t =>
        {
            // Bất biến quan trọng nhất của bảng này (SRS §5.5.1): mốc SecondDefense KHÔNG có khung
            // riêng mà trỏ về mốc nguồn; mọi mốc khác thì ngược lại. Ở tầng database vì nó quyết
            // định ý nghĩa của hai cột và không được phép có dòng nào vi phạm.
            t.HasCheckConstraint(
                "CK_AssessmentRounds_FrameworkOrSourceRound",
                $"([MilestoneType] = '{MilestoneTypes.SecondDefense}' AND [FrameworkId] IS NULL AND [SourceRoundId] IS NOT NULL)"
                + $" OR ([MilestoneType] <> '{MilestoneTypes.SecondDefense}' AND [FrameworkId] IS NOT NULL AND [SourceRoundId] IS NULL)");

            t.HasCheckConstraint(
                "CK_AssessmentRounds_MilestoneType", EnumCheck.In("MilestoneType", MilestoneTypes.All));
            t.HasCheckConstraint(
                "CK_AssessmentRounds_OutcomeMode", EnumCheck.In("OutcomeMode", OutcomeModes.All));
            t.HasCheckConstraint(
                "CK_AssessmentRounds_ReviewerPolicy", EnumCheck.In("ReviewerPolicy", ReviewerPolicies.All));
            t.HasCheckConstraint(
                "CK_AssessmentRounds_Status", EnumCheck.In("Status", RoundStatuses.All));

            t.HasCheckConstraint("CK_AssessmentRounds_Sequence", "[Sequence] >= 1");
            t.HasCheckConstraint("CK_AssessmentRounds_RequiredTeamSlots", "[RequiredTeamSlots] >= 1");
            t.HasCheckConstraint("CK_AssessmentRounds_TeamsPerCouncilSlot", "[TeamsPerCouncilSlot] >= 1");
            t.HasCheckConstraint("CK_AssessmentRounds_FinalizeCutoffHours", "[FinalizeCutoffHours] >= 0");
            t.HasCheckConstraint("CK_AssessmentRounds_DecisionPublishHours", "[DecisionPublishHours] >= 1");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.MilestoneType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.OutcomeMode).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ReviewerPolicy).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();

        builder.Property(x => x.FinalizeCutoffHours).HasDefaultValue(0);
        builder.Property(x => x.RequiredTeamSlots).HasDefaultValue(AcademicDefaults.RequiredTeamSlots);
        builder.Property(x => x.TeamsPerCouncilSlot).HasDefaultValue(AcademicDefaults.TeamsPerCouncilSlot);
        builder.Property(x => x.DecisionPublishHours).HasDefaultValue(AcademicDefaults.DecisionPublishHours);

        // Khoá nghiệp vụ: thứ tự trong chuỗi mốc của kỳ là duy nhất. Đây cũng là thứ chặn hai lần
        // clone song song tạo ra hai chuỗi mốc chồng nhau (FR-ACD-09).
        builder.HasIndex(x => new { x.TermId, x.Sequence })
            .IsUnique()
            .HasDatabaseName("UX_AssessmentRounds_TermId_Sequence");

        builder.HasOne(x => x.Term)
            .WithMany(t => t.Rounds)
            .HasForeignKey(x => x.TermId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict: mốc đã trỏ tới một khung thì khung đó không được xoá — BR-21 yêu cầu quyết
        // định cũ vẫn truy ngược được về đúng phiên bản đã dùng.
        builder.HasOne(x => x.Framework)
            .WithMany()
            .HasForeignKey(x => x.FrameworkId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tự tham chiếu: mốc SecondDefense trỏ về mốc nguồn cùng kỳ.
        builder.HasOne(x => x.SourceRound)
            .WithMany()
            .HasForeignKey(x => x.SourceRoundId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>RoundCouncilRoles</c> — Database Design §3.7.</summary>
internal sealed class RoundCouncilRoleConfiguration : IEntityTypeConfiguration<RoundCouncilRole>
{
    public void Configure(EntityTypeBuilder<RoundCouncilRole> builder)
    {
        builder.ToTable("RoundCouncilRoles", t =>
        {
            t.HasCheckConstraint("CK_RoundCouncilRoles_MemberCount", "[MemberCount] >= 1");
            t.HasCheckConstraint(
                "CK_RoundCouncilRoles_CouncilRole", EnumCheck.In("CouncilRole", CouncilRoles.All));
        });

        builder.HasKey(x => new { x.RoundId, x.CouncilRole });
        builder.Property(x => x.CouncilRole).HasMaxLength(30).IsRequired();

        builder.HasOne(x => x.Round)
            .WithMany(r => r.CouncilRoles)
            .HasForeignKey(x => x.RoundId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Bảng <c>RoundRequiredArtifactTypes</c> — Database Design §3.8.</summary>
internal sealed class RoundRequiredArtifactTypeConfiguration
    : IEntityTypeConfiguration<RoundRequiredArtifactType>
{
    public void Configure(EntityTypeBuilder<RoundRequiredArtifactType> builder)
    {
        builder.ToTable("RoundRequiredArtifactTypes");
        builder.HasKey(x => new { x.RoundId, x.ArtifactTypeCode });

        builder.Property(x => x.ArtifactTypeCode).HasMaxLength(20).IsRequired();

        builder.HasOne(x => x.Round)
            .WithMany(r => r.RequiredArtifactTypes)
            .HasForeignKey(x => x.RoundId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict: tag đã là tài liệu bắt buộc của một mốc thì không xoá được — và ArtifactTypes
        // vốn CHỈ vô hiệu hoá, không xoá.
        builder.HasOne(x => x.ArtifactType)
            .WithMany()
            .HasForeignKey(x => x.ArtifactTypeCode)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>TermClones</c> — Database Design §3.9.</summary>
internal sealed class TermCloneConfiguration : IEntityTypeConfiguration<TermClone>
{
    public void Configure(EntityTypeBuilder<TermClone> builder)
    {
        builder.ToTable("TermClones", t =>
        {
            t.HasCheckConstraint("CK_TermClones_DifferentTerms", "[SourceTermId] <> [TargetTermId]");
            t.HasCheckConstraint(
                "CK_TermClones_FrameworkStrategy",
                EnumCheck.In("FrameworkStrategy", FrameworkStrategies.All));
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FrameworkStrategy).HasMaxLength(30).IsRequired();
        builder.Property(x => x.CreatedRoundIds).IsRequired();

        // Khoá nghiệp vụ: kỳ đích phải chưa có mốc nào, nên mỗi kỳ được clone vào ĐÚNG MỘT LẦN.
        // Unique index này là cơ chế RẺ NHẤT mà vẫn đúng cho một thao tác kiểm-rồi-ghi: hai lần
        // clone song song thì một bên nhận lỗi trùng khoá thay vì cả hai cùng tạo mốc.
        builder.HasIndex(x => x.TargetTermId).IsUnique().HasDatabaseName("UX_TermClones_TargetTermId");

        builder.HasOne(x => x.SourceTerm)
            .WithMany()
            .HasForeignKey(x => x.SourceTermId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TargetTerm)
            .WithMany()
            .HasForeignKey(x => x.TargetTermId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ClonedByUser)
            .WithMany()
            .HasForeignKey(x => x.ClonedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
