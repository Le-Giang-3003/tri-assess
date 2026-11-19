using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Analytics;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>
/// Bảng <c>MetricDefinitions</c> — Database Design §10.1. Lookup cố định nên seed bằng
/// <c>HasData</c>, theo đúng tiền lệ của <see cref="ArtifactTypeConfiguration"/>.
/// </summary>
/// <remarks>
/// Seed phải nằm trong MIGRATION chứ không ở <c>DatabaseSeeder</c> lúc chạy: <c>MetricValues</c>
/// có khoá ngoại tới bảng này, nên một snapshot chạy trước lần seed đầu tiên sẽ hỏng. Bảng là
/// lookup thuần — thêm một metric nghĩa là viết code tính nó, nên nó đi cùng một lần deploy.
/// </remarks>
internal sealed class MetricDefinitionConfiguration : IEntityTypeConfiguration<MetricDefinition>
{
    public void Configure(EntityTypeBuilder<MetricDefinition> builder)
    {
        builder.ToTable("MetricDefinitions", t =>
        {
            t.HasCheckConstraint(
                "CK_MetricDefinitions_Provider", EnumCheck.In("Provider", MetricProviders.All));

            t.HasCheckConstraint("CK_MetricDefinitions_Scope", EnumCheck.In("Scope", MetricScopes.All));
        });

        // Khoá chính TỰ NHIÊN (Database Design §0 — ngoại lệ dành cho lookup được seed): `Key`
        // cũng là giá trị mà PM khai ở `ClaimSources.CheckKey`, nên một khoá thay thế dạng số sẽ
        // buộc mọi chỗ tra metric phải join thêm một bảng.
        builder.HasKey(x => x.Key);
        builder.Property(x => x.Key).HasMaxLength(50).ValueGeneratedNever();

        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Unit).HasMaxLength(20);
        builder.Property(x => x.Provider).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Scope).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();

        builder.HasData(MetricCatalog.Seed.Select(m => new MetricDefinition
        {
            Key = m.Key,
            Name = m.Name,
            Unit = m.Unit,
            Provider = m.Provider,
            Scope = m.Scope,
            HigherIsBetter = m.HigherIsBetter,
            Description = m.Description,
        }));
    }
}

/// <summary>Bảng <c>RepoCommits</c> — Database Design §10.2.</summary>
internal sealed class RepoCommitConfiguration : IEntityTypeConfiguration<RepoCommit>
{
    public void Configure(EntityTypeBuilder<RepoCommit> builder)
    {
        builder.ToTable("RepoCommits", t =>
        {
            t.HasCheckConstraint("CK_RepoCommits_Additions", "[Additions] >= 0");
            t.HasCheckConstraint("CK_RepoCommits_Deletions", "[Deletions] >= 0");
        });

        // Khoá chính GHÉP (repository, sha) — và đó chính là cách đồng bộ tăng dần của FR-ANL-01
        // trở nên idempotent: chạy lại trên một khoảng đã đồng bộ thì đụng khoá chính thay vì
        // nhân đôi commit.
        builder.HasKey(x => new { x.RepositoryId, x.Sha });

        builder.Property(x => x.Sha).HasMaxLength(40).IsFixedLength();
        builder.Property(x => x.AuthorLogin).HasMaxLength(100);
        builder.Property(x => x.AuthorEmail).HasMaxLength(256);
        builder.Property(x => x.Message).HasMaxLength(1000);
        builder.Property(x => x.IsMerge).HasDefaultValue(false);

        // Mọi metric đóng góp quét theo "commit của repository này trong khoảng thời gian này".
        builder.HasIndex(x => new { x.RepositoryId, x.CommittedAt })
            .HasDatabaseName("IX_RepoCommits_RepositoryId_CommittedAt");

        // Ghép commit với sinh viên theo GitHub username (FR-ANL-03); không có khoá ngoại — xem
        // phần ghi chú của RepoCommit để biết vì sao.
        builder.HasIndex(x => new { x.RepositoryId, x.AuthorLogin })
            .HasDatabaseName("IX_RepoCommits_RepositoryId_AuthorLogin");

        builder.HasOne(x => x.Repository)
            .WithMany()
            .HasForeignKey(x => x.RepositoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Bảng <c>RepoCommitFiles</c> — bảng THÊM NGOÀI Report 4 §2.3 bản nộp Review 2, xem
/// <see cref="RepoCommitFile"/> để biết vì sao nhận định <c>A1</c> không tính được mà thiếu nó.
/// </summary>
internal sealed class RepoCommitFileConfiguration : IEntityTypeConfiguration<RepoCommitFile>
{
    public void Configure(EntityTypeBuilder<RepoCommitFile> builder)
    {
        builder.ToTable("RepoCommitFiles");

        builder.HasKey(x => new { x.RepositoryId, x.Sha, x.Path });

        builder.Property(x => x.Sha).HasMaxLength(40).IsFixedLength();
        builder.Property(x => x.Path).HasMaxLength(400);

        // Cascade từ commit: xoá một repository thì commit và danh sách file của nó đi cùng. Dữ
        // liệu này đồng bộ lại được từ GitHub nên nó KHÔNG thuộc diện "không xoá cứng" của NFR-13
        // — nó là bản sao, không phải bản ghi đánh giá.
        builder.HasOne(x => x.Commit)
            .WithMany()
            .HasForeignKey(x => new { x.RepositoryId, x.Sha })
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Bảng <c>RepoPullRequests</c> — Database Design §10.3.</summary>
internal sealed class RepoPullRequestConfiguration : IEntityTypeConfiguration<RepoPullRequest>
{
    public void Configure(EntityTypeBuilder<RepoPullRequest> builder)
    {
        builder.ToTable("RepoPullRequests", t =>
        {
            t.HasCheckConstraint("CK_RepoPullRequests_State", EnumCheck.In("State", PullRequestStates.All));
            t.HasCheckConstraint("CK_RepoPullRequests_ReviewCount", "[ReviewCount] >= 0");
            t.HasCheckConstraint("CK_RepoPullRequests_CommentCount", "[CommentCount] >= 0");

            // `Merged` mà không có `MergedAt` thì metric nào đọc thời điểm merge cũng sai âm thầm.
            t.HasCheckConstraint(
                "CK_RepoPullRequests_MergedAt",
                $"[State] <> '{PullRequestStates.Merged}' OR [MergedAt] IS NOT NULL");
        });

        builder.HasKey(x => new { x.RepositoryId, x.Number });

        builder.Property(x => x.Number).ValueGeneratedNever();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.AuthorLogin).HasMaxLength(100);
        builder.Property(x => x.State).HasMaxLength(30).IsRequired();

        builder.HasIndex(x => new { x.RepositoryId, x.CreatedAt })
            .HasDatabaseName("IX_RepoPullRequests_RepositoryId_CreatedAt");

        builder.HasOne(x => x.Repository)
            .WithMany()
            .HasForeignKey(x => x.RepositoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Bảng <c>AnalyticsSnapshots</c> — Database Design §10.4.</summary>
internal sealed class AnalyticsSnapshotConfiguration : IEntityTypeConfiguration<AnalyticsSnapshot>
{
    public void Configure(EntityTypeBuilder<AnalyticsSnapshot> builder)
    {
        builder.ToTable("AnalyticsSnapshots", t =>
        {
            t.HasCheckConstraint(
                "CK_AnalyticsSnapshots_Status", EnumCheck.In("Status", AnalyticsSnapshotStatuses.All));

            // `Failed` phải nói VÌ SAO: snapshot hỏng mà không có lý do thì hội đồng thấy nhận
            // định "thiếu bằng chứng" mà không ai giải thích được (BR-34).
            t.HasCheckConstraint(
                "CK_AnalyticsSnapshots_ErrorMessage",
                $"[Status] <> '{AnalyticsSnapshotStatuses.Failed}' OR [ErrorMessage] IS NOT NULL");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.CommitSha).HasMaxLength(40).IsFixedLength().IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();

        // Khoá nghiệp vụ gồm cả CollectedAt: chụp lại cùng một commit là việc hợp lệ, và mỗi lần
        // chụp phải còn truy được (xem phần ghi chú của AnalyticsSnapshot).
        builder.HasIndex(x => new { x.RepositoryId, x.CommitSha, x.CollectedAt })
            .IsUnique()
            .HasDatabaseName("UX_AnalyticsSnapshots_RepositoryId_CommitSha_CollectedAt");

        // FR-ANL-02: tra "snapshot của bộ minh chứng này". Có điều kiện vì phần lớn snapshot là
        // chụp theo yêu cầu và không gắn bộ nào.
        builder.HasIndex(x => x.SubmissionId)
            .HasDatabaseName("IX_AnalyticsSnapshots_SubmissionId")
            .HasFilter("[SubmissionId] IS NOT NULL");

        builder.HasOne(x => x.Repository)
            .WithMany()
            .HasForeignKey(x => x.RepositoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Restrict: snapshot lúc niêm phong là bằng chứng của một mốc đã chấm (BR-19), nên nó
        // không được biến mất cùng bộ minh chứng.
        builder.HasOne(x => x.Submission)
            .WithMany()
            .HasForeignKey(x => x.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>MetricValues</c> — Database Design §10.5.</summary>
internal sealed class MetricValueConfiguration : IEntityTypeConfiguration<MetricValue>
{
    public void Configure(EntityTypeBuilder<MetricValue> builder)
    {
        builder.ToTable("MetricValues");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.MetricKey).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Value).HasPrecision(18, 4);

        // Khoá nghiệp vụ. `StudentId` NULL nghĩa là dòng CẤP NHÓM, và vì unique index của SQL
        // Server coi NULL là một giá trị, nó vẫn chặn được hai dòng cấp nhóm của cùng metric —
        // cùng cơ chế với UX_ClaimObservations_BusinessKey.
        builder.HasIndex(x => new { x.SnapshotId, x.MetricKey, x.StudentId })
            .IsUnique()
            .HasDatabaseName("UX_MetricValues_SnapshotId_MetricKey_StudentId");

        // Dashboard của FR-ANL-03 đọc theo "mọi giá trị của metric này cho sinh viên này".
        builder.HasIndex(x => new { x.MetricKey, x.StudentId })
            .HasDatabaseName("IX_MetricValues_MetricKey_StudentId");

        builder.HasOne(x => x.Snapshot)
            .WithMany(s => s.Values)
            .HasForeignKey(x => x.SnapshotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Metric)
            .WithMany()
            .HasForeignKey(x => x.MetricKey)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
