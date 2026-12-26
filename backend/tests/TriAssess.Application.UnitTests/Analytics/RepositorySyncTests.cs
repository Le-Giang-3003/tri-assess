using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Analytics.Commands;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Analytics;

/// <summary>
/// FR-ANL-01 · Đồng bộ commit và pull request: tăng dần, idempotent, biết hạn mức, và lỗi nhà
/// cung cấp không chặn hệ thống.
/// </summary>
/// <remarks>
/// Ba tính chất đầu là tiêu chí chấp nhận tường minh của FR-ANL-01; tính chất thứ tư là NFR-10
/// cộng BR-34. Mỗi tính chất có ít nhất một test ở đây, vì cả bốn đều là loại lỗi mà bản thân
/// dữ liệu trông vẫn "hợp lý" khi hiện thực sai.
/// </remarks>
public sealed class RepositorySyncTests
{
    private static readonly DateTime Week1 = new(2026, 9, 7, 9, 0, 0, DateTimeKind.Utc);

    // ── Ghi dữ liệu ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Dong_bo_ghi_commit_duong_dan_va_pull_request()
    {
        using var f = new AnalyticsFixture();

        f.GitHub.Commits =
        [
            FakeGitHubActivityClient.Commit("a1", "leader", Week1, "backend/A.cs", "backend/B.cs"),
            FakeGitHubActivityClient.MergeCommit("m1", "leader", Week1),
        ];

        f.GitHub.PullRequests = [FakeGitHubActivityClient.PullRequest(1, reviewCount: 2, Week1)];

        var result = await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        result.NewCommitCount.Should().Be(2);
        result.NewCommitFileCount.Should().Be(2);
        result.PullRequestCount.Should().Be(1);
        result.UnavailableReason.Should().BeNull();

        f.Db.Context.RepoCommits.Count().Should().Be(2);
        f.Db.Context.RepoCommits.Single(c => c.Sha == "m1").IsMerge.Should().BeTrue();
        f.Db.Context.RepoCommitFiles.Count().Should().Be(2);
        f.Db.Context.RepoPullRequests.Single().ReviewCount.Should().Be(2);
    }

    [Fact]
    public async Task Moc_dong_bo_chi_duoc_doi_sau_khi_du_lieu_da_luu()
    {
        using var f = new AnalyticsFixture();

        f.GitHub.Commits = [FakeGitHubActivityClient.Commit("a1", "leader", Week1)];

        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        f.Db.Context.TeamRepositories.Single().LastSyncedAt.Should().Be(f.Clock.UtcNow);
    }

    // ── Tăng dần ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Lan_dong_bo_dau_khong_truyen_since_lan_sau_thi_truyen()
    {
        using var f = new AnalyticsFixture();

        f.GitHub.Commits = [FakeGitHubActivityClient.Commit("a1", "leader", Week1)];

        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);
        f.GitHub.CommitsSince.Should().BeNull("lần đầu phải đọc từ đầu lịch sử");

        var firstSyncedAt = f.Clock.UtcNow;
        f.Clock.Advance(TimeSpan.FromHours(7));

        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        // FR-ANL-01 "incremental": không truyền `since` thì mỗi 6 giờ hệ thống tải lại toàn bộ
        // lịch sử của 60 nhóm, và hạn mức API của GitHub hết trong vài phút.
        f.GitHub.CommitsSince.Should().Be(firstSyncedAt);
    }

    [Fact]
    public async Task Dong_bo_lai_cung_mot_commit_khong_sinh_dong_trung()
    {
        using var f = new AnalyticsFixture();

        f.GitHub.Commits = [FakeGitHubActivityClient.Commit("a1", "leader", Week1, "backend/A.cs")];

        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        f.Clock.Advance(TimeSpan.FromHours(7));
        var second = await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        // `since` của GitHub là đóng nên commit cuối của lần trước quay lại; khoá chính ghép
        // (RepositoryId, Sha) là thứ loại nó, chứ không phải một phép kiểm trong code.
        second.NewCommitCount.Should().Be(0);
        second.NewCommitFileCount.Should().Be(0);
        f.Db.Context.RepoCommits.Count().Should().Be(1);
        f.Db.Context.RepoCommitFiles.Count().Should().Be(1);
    }

    [Fact]
    public async Task Pull_request_duoc_CAP_NHAT_chu_khong_bo_qua_khi_dong_bo_lai()
    {
        using var f = new AnalyticsFixture();

        f.GitHub.PullRequests = [FakeGitHubActivityClient.PullRequest(1, reviewCount: 0, Week1)];
        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        // Khác commit: một pull request đã mở vẫn nhận thêm review hôm nay, và chính số review là
        // tử số của `pr_review_ratio`.
        f.GitHub.PullRequests = [FakeGitHubActivityClient.PullRequest(1, reviewCount: 3, Week1)];
        f.Clock.Advance(TimeSpan.FromHours(7));
        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        f.Db.Context.RepoPullRequests.Single().ReviewCount.Should().Be(3);
    }

    // ── Tiết kiệm hạn mức GitHub (FR-ANL-01 "aware of rate limits") ─────────────

    [Fact]
    public async Task Commit_da_luu_duoc_bao_cho_client_de_bo_loi_goi_chi_tiet()
    {
        using var f = new AnalyticsFixture();

        // Commit nằm TRONG cửa sổ của lần đồng bộ sau (CommittedAt >= mốc đồng bộ), tức đúng
        // những commit mà GitHub sẽ trả lại vì `since` là đóng.
        f.GitHub.Commits =
        [
            FakeGitHubActivityClient.Commit("a1", "leader", f.Clock.UtcNow.AddMinutes(1), "backend/A.cs"),
        ];

        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        f.Clock.Advance(TimeSpan.FromHours(7));
        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        // Chi tiết một commit là bất biến: gọi lại chỉ tốn một lượt hạn mức cho một dòng mà tầng
        // ghi sẽ bỏ qua. Danh sách này là thứ cho phép client bỏ lời gọi đó.
        f.GitHub.KnownShas.Should().Contain("a1");
    }

    [Fact]
    public async Task Pull_request_da_doc_duoc_bao_moc_doc_review_gan_nhat()
    {
        using var f = new AnalyticsFixture();

        f.GitHub.PullRequests = [FakeGitHubActivityClient.PullRequest(1, reviewCount: 2, Week1)];
        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        var readAt = f.Clock.UtcNow;
        f.Clock.Advance(TimeSpan.FromHours(7));
        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        f.GitHub.ReviewsReadAt.Should().ContainKey(1).WhoseValue.Should().Be(readAt);
    }

    [Fact]
    public async Task Pull_request_khong_doi_thi_giu_nguyen_so_review_da_luu()
    {
        using var f = new AnalyticsFixture();

        f.GitHub.PullRequests = [FakeGitHubActivityClient.PullRequest(1, reviewCount: 2, Week1)];
        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        // `null` là cách client nói "không đọc lại lần này" — khác hẳn 0, thứ sẽ xoá mất tử số
        // của `pr_review_ratio`.
        f.GitHub.PullRequests =
        [
            FakeGitHubActivityClient.PullRequest(1, reviewCount: 2, Week1) with { ReviewCount = null },
        ];

        f.Clock.Advance(TimeSpan.FromHours(7));
        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        f.Db.Context.RepoPullRequests.Single().ReviewCount.Should().Be(2);
    }

    [Fact]
    public async Task Con_phan_chua_doc_thi_moc_dong_bo_chi_doi_toi_commit_moi_nhat_da_xu_ly()
    {
        using var f = new AnalyticsFixture();

        f.GitHub.CommitsHaveMore = true;
        f.GitHub.Commits =
        [
            FakeGitHubActivityClient.Commit("a1", "leader", Week1),
            FakeGitHubActivityClient.Commit("a2", "leader", Week1.AddHours(3)),
        ];

        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        // Dời tới hiện tại là bỏ qua VĨNH VIỄN khúc chưa đọc: `since` chỉ cắt được đầu cũ của cửa
        // sổ, nên khoảng giữa mốc cũ và commit cũ nhất vừa xử lý sẽ không bao giờ được đọc lại.
        f.Db.Context.TeamRepositories.Single().LastSyncedAt.Should().Be(Week1.AddHours(3));
    }

    // ── Lỗi nhà cung cấp (NFR-10, BR-34) ────────────────────────────────────────

    [Fact]
    public async Task Job_nen_gap_loi_GitHub_thi_ghi_ly_do_va_KHONG_nem()
    {
        using var f = new AnalyticsFixture();
        f.GitHub.CommitsUnavailable = true;

        var result = await f.Sync().SyncOneAsync(f.Repository.Id, throwOnUnavailable: false, default);

        result.UnavailableReason.Should().NotBeNull();
        result.NewCommitCount.Should().Be(0);

        // Mốc đồng bộ KHÔNG được dời: lần chạy sau phải đọc lại đúng khoảng đó.
        f.Db.Context.TeamRepositories.Single().LastSyncedAt.Should().BeNull();
    }

    [Fact]
    public async Task Duong_theo_yeu_cau_gap_loi_GitHub_thi_NEM_de_nguoi_bam_nut_biet()
    {
        using var f = new AnalyticsFixture();
        f.GitHub.CommitsUnavailable = true;

        var act = () => f.Sync().SyncOneAsync(f.Repository.Id, throwOnUnavailable: true, default);

        var error = (await act.Should().ThrowAsync<ExternalServiceException>()).Which;
        error.Code.Should().Be(ErrorCodes.AnalyticsProviderUnavailable);
        error.StatusCode.Should().Be(503);
    }

    [Fact]
    public async Task Pull_request_loi_thi_commit_VAN_duoc_dong_bo()
    {
        using var f = new AnalyticsFixture();

        f.GitHub.Commits = [FakeGitHubActivityClient.Commit("a1", "leader", Week1)];
        f.GitHub.PullRequestsUnavailable = true;

        var result = await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        // `pr_review_ratio` chỉ là metric tham khảo của TC2; commit là nền của C4, A1 và TC2. Bỏ
        // cả hai vì một cái hỏng là mất nhiều hơn cần thiết (BR-34).
        result.NewCommitCount.Should().Be(1);
        result.PullRequestCount.Should().Be(0);
        result.UnavailableReason.Should().BeNull();
    }

    [Fact]
    public async Task Mot_repository_hong_khong_lam_ca_lan_chay_do()
    {
        using var f = new AnalyticsFixture();
        f.GitHub.CommitsUnavailable = true;

        var run = await f.Sync().RunAsync(default);

        run.RepositoriesExamined.Should().Be(1);
        run.RepositoriesUnavailable.Should().Be(1);
        run.RepositoriesSynced.Should().Be(0);
    }

    // ── Job nền chọn repository đến hạn ─────────────────────────────────────────

    [Fact]
    public async Task Job_nen_lay_repository_chua_dong_bo_lan_nao()
    {
        using var f = new AnalyticsFixture();

        var run = await f.Sync().RunAsync(default);

        run.RepositoriesExamined.Should().Be(1);
        run.RepositoriesSynced.Should().Be(1);
    }

    [Fact]
    public async Task Job_nen_bo_qua_repository_vua_dong_bo_trong_chu_ky()
    {
        using var f = new AnalyticsFixture();

        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);
        f.Clock.Advance(TimeSpan.FromHours(1));

        var run = await f.Sync().RunAsync(default);

        run.RepositoriesExamined.Should().Be(0);
    }

    [Fact]
    public async Task Job_nen_TU_BU_sau_khi_he_thong_tat_lau()
    {
        using var f = new AnalyticsFixture();

        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);

        // Điều kiện là "lần cuối đã quá chu kỳ", không phải "rơi vào 6 giờ vừa qua" — nhờ vậy hệ
        // thống tắt hai ngày thì lần chạy đầu sau khi bật vẫn xử lý hết (cùng tính chất NFR-09
        // của job niêm phong).
        f.Clock.Advance(TimeSpan.FromDays(2));

        var run = await f.Sync().RunAsync(default);

        run.RepositoriesExamined.Should().Be(1);
        run.RepositoriesSynced.Should().Be(1);
    }

    [Fact]
    public async Task Job_nen_bo_qua_repository_khong_con_hoat_dong()
    {
        using var f = new AnalyticsFixture();

        var repository = f.Db.Context.TeamRepositories.Single();
        repository.IsActive = false;
        await f.Db.Context.SaveChangesAsync();

        var run = await f.Sync().RunAsync(default);

        run.RepositoriesExamined.Should().Be(0);
    }

    // ── Hạn mức của đường theo yêu cầu ──────────────────────────────────────────

    [Fact]
    public async Task Bam_dong_bo_hai_lan_lien_tiep_bi_tu_choi_voi_ma_rieng()
    {
        using var f = new AnalyticsFixture().AsSupervisor();

        await f.SyncCommand().Handle(new SyncRepositoryCommand(f.Team.Id), default);

        var act = () => f.SyncCommand().Handle(new SyncRepositoryCommand(f.Team.Id), default);

        // Mã riêng chứ không dùng RATE_LIMITED của hạn mức HTTP: ở đây không ai lạm dụng API của
        // TriAssess, chỉ là hạn mức của GITHUB phải được tôn trọng (CLAUDE.md §3.2).
        var error = (await act.Should().ThrowAsync<RateLimitedException>()).Which;
        error.Code.Should().Be(ErrorCodes.RepositorySyncTooSoon);
    }

    [Fact]
    public async Task Het_thoi_gian_cho_thi_bam_dong_bo_lai_duoc()
    {
        using var f = new AnalyticsFixture().AsSupervisor();

        await f.SyncCommand().Handle(new SyncRepositoryCommand(f.Team.Id), default);
        f.Clock.Advance(TimeSpan.FromMinutes(f.Options.OnDemandSyncCooldownMinutes + 1));

        var result = await f.SyncCommand().Handle(new SyncRepositoryCommand(f.Team.Id), default);

        result.SyncedAt.Should().Be(f.Clock.UtcNow);
    }

    [Fact]
    public async Task Nhom_chua_khai_repository_nhan_ma_rieng_chu_khong_phai_404()
    {
        using var f = new AnalyticsFixture().AsSupervisor();

        var repository = f.Db.Context.TeamRepositories.Single();
        f.Db.Context.TeamRepositories.Remove(repository);
        await f.Db.Context.SaveChangesAsync();

        var act = () => f.SyncCommand().Handle(new SyncRepositoryCommand(f.Team.Id), default);

        // Nhóm TỒN TẠI và người gọi được phép biết điều đó; thứ còn thiếu là một bước mà chính
        // nhóm phải làm, và thông điệp phải nói đúng bước đó.
        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;
        error.Code.Should().Be(ErrorCodes.RepositoryNotRegistered);
    }

    // ── NFR-05 · phân quyền của đường đồng bộ ───────────────────────────────────

    [Fact]
    public async Task Program_manager_dong_bo_duoc_moi_nhom()
    {
        using var f = new AnalyticsFixture().AsProgramManager();

        var result = await f.SyncCommand().Handle(new SyncRepositoryCommand(f.Team.Id), default);

        result.RepositoryId.Should().Be(f.Repository.Id);
    }

    [Fact]
    public async Task GVHD_cua_nhom_khac_khong_dong_bo_duoc_nhom_nay()
    {
        using var f = new AnalyticsFixture();

        var other = f.Db.AddLecturer("gvhd2@fpt.edu.vn");
        f.CurrentUser.UserId = other.UserId;
        f.CurrentUser.Roles = [RoleNames.Lecturer];

        var act = () => f.SyncCommand().Handle(new SyncRepositoryCommand(f.Team.Id), default);

        var error = (await act.Should().ThrowAsync<ForbiddenException>()).Which;
        error.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Leader_dong_bo_duoc_nhom_minh()
    {
        using var f = new AnalyticsFixture().AsLeader();

        var result = await f.SyncCommand().Handle(new SyncRepositoryCommand(f.Team.Id), default);

        result.RepositoryId.Should().Be(f.Repository.Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Thanh_vien_thuong_va_sinh_vien_nhom_khac_khong_dong_bo_duoc(bool isMember)
    {
        using var f = isMember ? new AnalyticsFixture().AsMember() : new AnalyticsFixture().AsOutsider();

        var act = () => f.SyncCommand().Handle(new SyncRepositoryCommand(f.Team.Id), default);

        var error = (await act.Should().ThrowAsync<ForbiddenException>()).Which;
        error.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }
}
