using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Analytics.Queries;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.UnitTests.Analytics;

/// <summary>
/// FR-ANL-02 · Chụp số đo tại thời điểm niêm phong: idempotent, ghi phiên bản công cụ, và lỗi
/// công cụ không chặn gì (BR-34, BR-19, NFR-09).
/// </summary>
public sealed class AnalyticsSnapshotTests
{
    private static readonly DateTime Week1 = new(2026, 9, 7, 9, 0, 0, DateTimeKind.Utc);

    /// <summary>Niêm phong bộ minh chứng của nhóm và trả về nó.</summary>
    private static Submission Seal(AnalyticsFixture f)
    {
        var submission = f.Db.AddSubmission(
            f.Team.Id, f.Round.Id, SubmissionStatuses.Sealed, lockAt: f.Clock.UtcNow.AddDays(-1));

        var tracked = f.Db.Context.Submissions.Single(s => s.Id == submission.Id);
        tracked.SealedAt = f.Clock.UtcNow.AddHours(-1);
        tracked.CommitSha = new string('a', 40);
        f.Db.Context.SaveChanges();

        return tracked;
    }

    private static async Task SyncCommitsAsync(AnalyticsFixture f, params GitHubCommitRecord[] commits)
    {
        f.GitHub.Commits = [.. commits];
        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);
    }

    [Fact]
    public async Task Chup_snapshot_ghi_so_do_va_phien_ban_cong_cu()
    {
        using var f = new AnalyticsFixture();
        var submission = Seal(f);

        await SyncCommitsAsync(
            f,
            FakeGitHubActivityClient.Commit("a1", "leader", Week1, "backend/A.cs"),
            FakeGitHubActivityClient.Commit("a2", "member", Week1, "frontend/B.tsx"));

        var snapshot = await f.Snapshots().CaptureForSubmissionAsync(submission.Id, default);

        snapshot.Should().NotBeNull();
        snapshot!.Status.Should().Be(AnalyticsSnapshotStatuses.Succeeded);

        // FR-ANL-02 đòi tường minh "records the tool versions": cùng commit nhưng khác phiên bản
        // công cụ thì cho hai kết quả, và không có cột này thì không ai giải thích được vì sao.
        snapshot.ToolVersions.Should().NotBeNullOrWhiteSpace();
        snapshot.SubmissionId.Should().Be(submission.Id);

        f.Db.Context.MetricValues.Where(v => v.SnapshotId == snapshot.Id)
            .Select(v => v.MetricKey).Distinct()
            .Should().Contain(FrameworkCheckKeys.MetricCommitShare);
    }

    [Fact]
    public async Task So_do_chi_tinh_tren_commit_TRUOC_moc_niem_phong()
    {
        using var f = new AnalyticsFixture();
        var submission = Seal(f);

        // BR-19 · bộ đã niêm phong không đổi. Nhóm vẫn đẩy code được sau niêm phong, và commit đó
        // KHÔNG được vào số đo mà hội đồng đọc.
        await SyncCommitsAsync(
            f,
            FakeGitHubActivityClient.Commit("before", "leader", Week1),
            FakeGitHubActivityClient.Commit("after", "member", f.Clock.UtcNow.AddMinutes(30)));

        var snapshot = await f.Snapshots().CaptureForSubmissionAsync(submission.Id, default);

        var leaderShare = f.Db.Context.MetricValues.Single(v =>
            v.SnapshotId == snapshot!.Id
            && v.MetricKey == FrameworkCheckKeys.MetricCommitShare
            && v.StudentId == f.Leader.UserId);

        leaderShare.Value.Should().Be(100m, "commit sau niêm phong không được tính");
    }

    [Fact]
    public async Task Job_chup_snapshot_la_idempotent()
    {
        using var f = new AnalyticsFixture();
        Seal(f);
        await SyncCommitsAsync(f, FakeGitHubActivityClient.Commit("a1", "leader", Week1));

        var first = await f.Snapshots().RunAsync(default);
        first.SucceededCount.Should().Be(1);

        // NFR-09 · chạy lại sau khởi động lại không được sinh bản trùng.
        var second = await f.Snapshots().RunAsync(default);

        second.SubmissionsExamined.Should().Be(0);
        f.Db.Context.AnalyticsSnapshots.Count().Should().Be(1);
    }

    [Fact]
    public async Task Bo_chua_niem_phong_thi_khong_chup_snapshot_nao()
    {
        using var f = new AnalyticsFixture();

        var draft = f.Db.AddSubmission(f.Team.Id, f.Round.Id, SubmissionStatuses.Draft);

        var snapshot = await f.Snapshots().CaptureForSubmissionAsync(draft.Id, default);

        snapshot.Should().BeNull();
        f.Db.Context.AnalyticsSnapshots.Should().BeEmpty();
    }

    [Fact]
    public async Task Nhom_chua_khai_repository_thi_khong_ghi_snapshot_Failed()
    {
        using var f = new AnalyticsFixture();

        var repository = f.Db.Context.TeamRepositories.Single();
        f.Db.Context.TeamRepositories.Remove(repository);
        await f.Db.Context.SaveChangesAsync();

        var submission = Seal(f);

        var snapshot = await f.Snapshots().CaptureForSubmissionAsync(submission.Id, default);

        // Chưa khai repository KHÔNG phải lỗi công cụ mà là một bước nhóm chưa làm, và nó đã có
        // nhận định riêng (R1-12). Ghi `Failed` ở đây sẽ làm dashboard vận hành hiện một lỗi mà
        // không ai sửa được.
        snapshot.Should().BeNull();
        f.Db.Context.AnalyticsSnapshots.Should().BeEmpty();
    }

    [Fact]
    public async Task Niem_phong_khong_lay_duoc_commit_thi_snapshot_van_chup_duoc()
    {
        using var f = new AnalyticsFixture();

        var submission = f.Db.AddSubmission(
            f.Team.Id, f.Round.Id, SubmissionStatuses.Sealed, lockAt: f.Clock.UtcNow.AddDays(-1));

        var tracked = f.Db.Context.Submissions.Single(s => s.Id == submission.Id);
        tracked.SealedAt = f.Clock.UtcNow.AddHours(-1);

        // NFR-10 · GitHub lỗi lúc niêm phong thì `CommitSha` để null, và đó là trạng thái hợp lệ.
        tracked.CommitSha = null;
        f.Db.Context.SaveChanges();

        await SyncCommitsAsync(f, FakeGitHubActivityClient.Commit("a1", "leader", Week1));

        var snapshot = await f.Snapshots().CaptureForSubmissionAsync(submission.Id, default);

        snapshot!.Status.Should().Be(AnalyticsSnapshotStatuses.Succeeded);
        snapshot.CommitSha.Should().Be(AnalyticsSnapshotService.UnknownCommitSha);
    }

    // ── Endpoint đọc snapshot ────────────────────────────────────────────────────

    [Fact]
    public async Task Doc_snapshot_tra_so_do_kem_ten_sinh_vien_va_don_vi()
    {
        using var f = new AnalyticsFixture();
        var submission = Seal(f);
        await SyncCommitsAsync(f, FakeGitHubActivityClient.Commit("a1", "leader", Week1));
        await f.Snapshots().CaptureForSubmissionAsync(submission.Id, default);

        f.AsSupervisor();
        var dto = await f.GetSnapshot().Handle(new GetAnalyticsSnapshotQuery(submission.Id), default);

        dto.Status.Should().Be(AnalyticsSnapshotStatuses.Succeeded);
        dto.ToolVersions.Should().ContainKey(MetricProviders.GitHub);

        var commitShare = dto.Values.First(v => v.MetricKey == FrameworkCheckKeys.MetricCommitShare);
        commitShare.StudentName.Should().NotBeNull();
        commitShare.Unit.Should().Be("percent");
    }

    [Fact]
    public async Task Chua_co_snapshot_thi_tra_ma_rieng_chu_khong_phai_404()
    {
        using var f = new AnalyticsFixture();
        var submission = Seal(f);

        f.AsSupervisor();
        var act = () => f.GetSnapshot().Handle(new GetAnalyticsSnapshotQuery(submission.Id), default);

        // Mã riêng để frontend hiện "đang chụp, thử lại sau" — snapshot xuất hiện vài phút SAU
        // niêm phong vì nó là một job nền riêng.
        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;
        error.Code.Should().Be(ErrorCodes.AnalyticsSnapshotNotAvailable);
    }

    [Fact]
    public async Task Doc_snapshot_tra_ban_MOI_NHAT_khi_co_nhieu_ban()
    {
        using var f = new AnalyticsFixture();
        var submission = Seal(f);
        await SyncCommitsAsync(f, FakeGitHubActivityClient.Commit("a1", "leader", Week1));

        var first = await f.Snapshots().CaptureForSubmissionAsync(submission.Id, default);

        f.Clock.Advance(TimeSpan.FromMinutes(10));
        var second = await f.Snapshots().CaptureForSubmissionAsync(submission.Id, default);

        f.AsSupervisor();
        var dto = await f.GetSnapshot().Handle(new GetAnalyticsSnapshotQuery(submission.Id), default);

        dto.SnapshotId.Should().Be(second!.Id).And.NotBe(first!.Id);
    }

    // ── FR-ANL-03 · danh mục metric ─────────────────────────────────────────────

    [Fact]
    public async Task Danh_muc_metric_tra_ve_du_sau_dinh_nghia_cong_bo()
    {
        using var f = new AnalyticsFixture();

        var definitions = await f.MetricDefinitions().Handle(new ListMetricDefinitionsQuery(), default);

        definitions.Should().HaveCount(MetricCatalog.Seed.Count);
        definitions.Should().OnlyContain(d => !string.IsNullOrWhiteSpace(d.Description));
    }

    [Fact]
    public async Task Danh_muc_metric_suy_ra_nhan_dinh_tu_khung_DA_PUBLISH()
    {
        using var f = new AnalyticsFixture();

        // Khung của fixture đã ở `Published`.
        var claim = f.Db.AddClaim(f.Framework.Id, "C4", ClaimValueTypes.Number);
        f.Db.AddDerivedSource(claim.Id, checkKey: FrameworkCheckKeys.MetricCommitShare);

        var definitions = await f.MetricDefinitions().Handle(new ListMetricDefinitionsQuery(), default);

        definitions.Single(d => d.Key == FrameworkCheckKeys.MetricCommitShare)
            .FeedsClaimCodes.Should().Contain("C4");
    }

    [Fact]
    public async Task Khung_con_Draft_khong_duoc_tinh_la_dang_dung_metric()
    {
        using var f = new AnalyticsFixture();

        var draft = f.Db.AddFramework(
            MilestoneTypes.ScopeReview, code: "SE-DRAFT", status: FrameworkStatuses.Draft);

        var claim = f.Db.AddClaim(draft.Id, "R2-05", ClaimValueTypes.Number);
        f.Db.AddDerivedSource(claim.Id, checkKey: FrameworkCheckKeys.MetricCommitShare);

        // Khung `Draft` là bản PM đang sửa; nói nó "đang dùng metric này" là sai.
        var definitions = await f.MetricDefinitions().Handle(new ListMetricDefinitionsQuery(), default);

        definitions.Single(d => d.Key == FrameworkCheckKeys.MetricCommitShare)
            .FeedsClaimCodes.Should().NotContain("R2-05");
    }
}
