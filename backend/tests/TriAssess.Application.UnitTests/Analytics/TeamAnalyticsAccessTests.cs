using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Analytics.Queries;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Analytics;

namespace TriAssess.Application.UnitTests.Analytics;

/// <summary>
/// FR-ANL-03 và FR-ANL-04 · Dashboard, cảnh báo sớm, và <b>ba lớp phân quyền</b> của
/// <c>NFR-05</c> cộng <c>BR-31</c>.
/// </summary>
/// <remarks>
/// <para>
/// NFR-05 yêu cầu test phủ <i>sai role</i>, <i>đúng role sai phân công</i>, và <i>đúng cả hai
/// nhưng chưa khoá đánh giá</i>. Module ANL là chỗ duy nhất có lớp thứ ba, nên nhóm test
/// <c>BR-31</c> dưới đây là nghiệm thu của chính nó.
/// </para>
/// <para>
/// Chỗ dễ hiểu sai nhất và vì vậy được test riêng: <b>GVHD KHÔNG chịu BR-31</b>. FR-ANL-03 nói rõ
/// GVHD xem dashboard suốt kỳ vì đánh giá Internal của họ đã bị đóng tại lúc niêm phong (BR-40).
/// Áp BR-31 cho GVHD sẽ phá mục đích hình thành của dashboard.
/// </para>
/// </remarks>
public sealed class TeamAnalyticsAccessTests
{
    private static readonly DateTime Week1 = new(2026, 9, 7, 9, 0, 0, DateTimeKind.Utc);

    private static async Task SyncAsync(AnalyticsFixture f, params Application.Common.Abstractions.GitHubCommitRecord[] commits)
    {
        f.GitHub.Commits = [.. commits];
        await f.Sync().SyncOneAsync(f.Repository.Id, false, default);
    }

    private static GetTeamAnalyticsQuery Dashboard(AnalyticsFixture f) => new(f.Team.Id, f.Round.Id);

    // ── NFR-05 lớp 1 và 2 ───────────────────────────────────────────────────────

    [Fact]
    public async Task Thanh_vien_nhom_xem_duoc_dashboard_cua_nhom_minh()
    {
        using var f = new AnalyticsFixture().AsMember();

        var dto = await f.GetDashboard().Handle(Dashboard(f), default);

        dto.TeamId.Should().Be(f.Team.Id);
    }

    [Fact]
    public async Task Sinh_vien_ngoai_nhom_nhan_404_chu_khong_phai_403()
    {
        using var f = new AnalyticsFixture().AsOutsider();

        // Id là số tuần tự, đoán được, nên người không liên quan KHÔNG được phép biết nhóm tồn
        // tại (CLAUDE.md §3.5). 403 ở đây là rò rỉ sự tồn tại của tài nguyên.
        var act = () => f.GetDashboard().Handle(Dashboard(f), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Program_manager_xem_duoc_moi_nhom()
    {
        using var f = new AnalyticsFixture().AsProgramManager();

        var dto = await f.GetDashboard().Handle(Dashboard(f), default);

        dto.TeamId.Should().Be(f.Team.Id);
    }

    [Fact]
    public async Task GVHD_cua_nhom_khac_khong_xem_duoc_nhom_nay()
    {
        using var f = new AnalyticsFixture();

        var other = f.Db.AddLecturer("gvhd2@fpt.edu.vn");
        f.CurrentUser.UserId = other.UserId;
        f.CurrentUser.Roles = [RoleNames.Lecturer];

        var act = () => f.GetDashboard().Handle(Dashboard(f), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ── NFR-05 lớp 3 · BR-31 ────────────────────────────────────────────────────

    [Fact]
    public async Task Hoi_dong_KHONG_xem_duoc_dashboard_truoc_khi_khoa_danh_gia()
    {
        using var f = new AnalyticsFixture();
        f.WithCouncilForTeam();
        f.AsCouncilMember();

        var act = () => f.GetDashboard().Handle(Dashboard(f), default);

        // Mã 403 THỨ BA: người gọi đúng role VÀ đúng phân công, chỉ là chưa tới lúc được xem.
        // Gộp nó vào FORBIDDEN_ASSIGNMENT sẽ làm frontend không phân biệt được hai tình huống.
        var error = (await act.Should().ThrowAsync<ForbiddenException>()).Which;
        error.Code.Should().Be(ErrorCodes.ForbiddenBeforeJudgmentLock);
        error.StatusCode.Should().Be(403);
    }

    [Theory]
    [InlineData(RoleNames.ProgramManager)]
    [InlineData(RoleNames.Admin)]
    public async Task PM_va_Admin_ngoi_hoi_dong_cung_phai_cho_khoa_danh_gia(string role)
    {
        using var f = new AnalyticsFixture();
        var session = f.WithCouncilForTeam();
        f.AsCouncilMember();
        f.CurrentUser.Roles = [role, RoleNames.Lecturer];

        var act = () => f.GetDashboard().Handle(Dashboard(f), default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.ForbiddenBeforeJudgmentLock);

        f.LockJudgments(session);

        (await act()).TeamId.Should().Be(f.Team.Id);
    }

    [Fact]
    public async Task Hoi_dong_xem_duoc_dashboard_SAU_khi_khoa_danh_gia()
    {
        using var f = new AnalyticsFixture();
        var session = f.WithCouncilForTeam();
        f.LockJudgments(session);
        f.AsCouncilMember();

        var dto = await f.GetDashboard().Handle(Dashboard(f), default);

        dto.TeamId.Should().Be(f.Team.Id);
    }

    [Fact]
    public async Task GVHD_xem_duoc_dashboard_suot_ky_du_chua_khoa_danh_gia()
    {
        using var f = new AnalyticsFixture();
        f.WithCouncilForTeam();
        f.AsSupervisor();

        // FR-ANL-03: "supervisors see it throughout the term on purpose (formative), because the
        // Internal pillar is locked at sealing (BR-40)." BR-31 KHÔNG áp cho GVHD.
        var dto = await f.GetDashboard().Handle(Dashboard(f), default);

        dto.TeamId.Should().Be(f.Team.Id);
    }

    [Fact]
    public async Task Hoi_dong_cung_bi_chan_o_endpoint_canh_bao_som()
    {
        using var f = new AnalyticsFixture();
        f.WithCouncilForTeam();
        f.AsCouncilMember();

        // Cảnh báo sớm dựng trên đúng những số đo của dashboard, nên cho đọc cái này mà chặn cái
        // kia sẽ là một lỗ của BR-31.
        var act = () => f.GetWarnings().Handle(new GetEarlyWarningsQuery(f.Team.Id, f.Round.Id), default);

        var error = (await act.Should().ThrowAsync<ForbiddenException>()).Which;
        error.Code.Should().Be(ErrorCodes.ForbiddenBeforeJudgmentLock);
    }

    // ── Nội dung dashboard ──────────────────────────────────────────────────────

    [Fact]
    public async Task Dashboard_tach_rieng_commit_merge_khoi_commit_dong_gop()
    {
        using var f = new AnalyticsFixture();
        await SyncAsync(
            f,
            FakeGitHubActivityClient.Commit("a1", "leader", Week1),
            FakeGitHubActivityClient.MergeCommit("m1", "leader", Week1));

        f.AsSupervisor();
        var dto = await f.GetDashboard().Handle(Dashboard(f), default);

        // Hiện riêng số merge để nhóm hiểu vì sao tổng không khớp con số trên GitHub.
        dto.ContributingCommitCount.Should().Be(1);
        dto.MergeCommitCount.Should().Be(1);
    }

    [Fact]
    public async Task Dashboard_so_ti_le_KHAI_voi_ti_le_THAT_va_tinh_san_chenh_lech()
    {
        using var f = new AnalyticsFixture();

        f.WithContribution(f.Leader.UserId, 60m, "backend/**");
        f.WithContribution(f.Member.UserId, 40m);

        await SyncAsync(
            f,
            FakeGitHubActivityClient.Commit("a1", "leader", Week1, "backend/A.cs"),
            FakeGitHubActivityClient.Commit("b1", "member", Week1, "frontend/B.tsx"));

        f.AsSupervisor();
        var dto = await f.GetDashboard().Handle(Dashboard(f), default);

        var leader = dto.Students.Single(s => s.StudentId == f.Leader.UserId);

        leader.DeclaredSharePercent.Should().Be(60m);
        leader.CommitSharePercent.Should().Be(50m);

        // Chênh lệch được tính SẴN ở server để dashboard, hồ sơ minh chứng và quan sát Industry
        // của nhận định C4 không bao giờ cho ba con số khác nhau.
        leader.DeltaPercent.Should().Be(10m);
        leader.OwnedPathCommitSharePercent.Should().Be(100m);
    }

    [Fact]
    public async Task Thanh_vien_chua_khai_thi_chenh_lech_la_null_chu_khong_phai_ti_le_khai()
    {
        using var f = new AnalyticsFixture();
        await SyncAsync(f, FakeGitHubActivityClient.Commit("a1", "leader", Week1));

        f.AsSupervisor();
        var dto = await f.GetDashboard().Handle(Dashboard(f), default);

        var leader = dto.Students.Single(s => s.StudentId == f.Leader.UserId);

        leader.DeclaredSharePercent.Should().BeNull();
        leader.DeltaPercent.Should().BeNull("chưa khai không phải lệch 100%");
    }

    [Fact]
    public async Task Nhom_chua_khai_repository_van_nhan_dashboard_chu_khong_phai_loi()
    {
        using var f = new AnalyticsFixture();

        var repository = f.Db.Context.TeamRepositories.Single();
        f.Db.Context.TeamRepositories.Remove(repository);
        await f.Db.Context.SaveChangesAsync();

        f.AsSupervisor();
        var dto = await f.GetDashboard().Handle(Dashboard(f), default);

        // Đó là trạng thái nhóm phải NHÌN THẤY để biết mình còn thiếu bước gì (FR-EVD-07); một mã
        // lỗi ở đây sẽ làm màn hình trống trơn thay vì nói ra điều đó.
        dto.RepositoryFullName.Should().BeNull();
        dto.ContributingCommitCount.Should().Be(0);

        // Vẫn trả danh sách thành viên, để nhóm thấy ai đã khai GitHub username.
        dto.Students.Should().HaveCount(3);
        dto.Students.Should().OnlyContain(s => s.CommitSharePercent == null);
    }

    [Fact]
    public async Task Khong_truyen_moc_thi_cot_khai_trong_nhung_so_do_GitHub_van_du()
    {
        using var f = new AnalyticsFixture();
        f.WithContribution(f.Leader.UserId, 100m);
        await SyncAsync(f, FakeGitHubActivityClient.Commit("a1", "leader", Week1));

        f.AsSupervisor();
        var dto = await f.GetDashboard().Handle(new GetTeamAnalyticsQuery(f.Team.Id, null), default);

        dto.ContributingCommitCount.Should().Be(1);
        dto.Students.Single(s => s.StudentId == f.Leader.UserId)
            .DeclaredSharePercent.Should().BeNull("bảng đóng góp khai theo MỐC");
    }

    // ── FR-ANL-04 · cảnh báo sớm ────────────────────────────────────────────────

    [Fact]
    public async Task Khong_co_nguong_trong_khung_thi_KHONG_canh_bao_gi()
    {
        using var f = new AnalyticsFixture();
        await SyncAsync(f, FakeGitHubActivityClient.Commit("a1", "leader", Week1));

        f.AsSupervisor();
        var dto = await f.GetWarnings().Handle(new GetEarlyWarningsQuery(f.Team.Id, f.Round.Id), default);

        // NFR-21 · một cảnh báo dựa trên ngưỡng bịa ra tệ hơn không có cảnh báo: nhóm sẽ sửa theo
        // một mức mà hội đồng không dùng.
        dto.Warnings.Should().BeEmpty();
        dto.EvaluatedAgainstFrameworkCode.Should().Be(f.Framework.Code);
    }

    [Fact]
    public async Task Commit_don_vao_mot_nguoi_canh_bao_theo_nguong_cua_SystemSettings()
    {
        using var f = new AnalyticsFixture();

        f.Db.AddSystemSetting(EarlyWarningThresholds.MaxCommitSharePercentKey, "70");

        await SyncAsync(
            f,
            FakeGitHubActivityClient.Commit("a1", "leader", Week1),
            FakeGitHubActivityClient.Commit("a2", "leader", Week1),
            FakeGitHubActivityClient.Commit("a3", "leader", Week1),
            FakeGitHubActivityClient.Commit("b1", "member", Week1));

        f.AsSupervisor();
        var dto = await f.GetWarnings().Handle(new GetEarlyWarningsQuery(f.Team.Id, f.Round.Id), default);

        var warning = dto.Warnings.Single(w =>
            w.Key == EarlyWarningRules.Keys.CommitsConcentratedOnOnePerson);

        warning.Value.Should().Be(75m);
        warning.Threshold.Should().Be(70m);

        // BR-08 · cảnh báo mang CẢ số đo và ngưỡng để người nhận kiểm chứng được, chứ không chỉ
        // một câu "bạn có nguy cơ trượt".
        warning.StudentId.Should().Be(f.Leader.UserId);
        warning.StudentName.Should().NotBeNull();
    }

    [Fact]
    public async Task Chua_du_use_case_co_trung_canh_bao_theo_nguong_cua_nhan_dinh_B2()
    {
        using var f = new AnalyticsFixture();

        // Ngưỡng 20 nằm ở `ClaimDefinitions.Threshold` của B2, nơi PM sửa được (NFR-21).
        var claim = f.Db.AddClaim(
            f.Framework.Id, "B2", ClaimValueTypes.Number, threshold: 20m);

        f.Db.AddDerivedSource(claim.Id, checkKey: FrameworkCheckKeys.UseCaseMediumCompletedCount);

        // Một use case cỡ trung ĐÃ demo đạt (BR-33) — còn thiếu 19 cái.
        f.Db.AddUseCase(f.Team.Id, code: "UC-01", transactionCount: 5);
        var useCase = f.Db.Context.UseCases.Single();
        useCase.DemoResult = UseCaseDemoResults.Passed;
        await f.Db.Context.SaveChangesAsync();

        f.AsSupervisor();
        var dto = await f.GetWarnings().Handle(new GetEarlyWarningsQuery(f.Team.Id, f.Round.Id), default);

        var warning = dto.Warnings.Single(w => w.Key == EarlyWarningRules.Keys.NotEnoughMediumUseCases);

        warning.Value.Should().Be(1m);
        warning.Threshold.Should().Be(20m);
    }

    [Fact]
    public async Task Use_case_nhom_khai_xong_ma_demo_chua_dat_KHONG_duoc_tinh()
    {
        using var f = new AnalyticsFixture();

        var claim = f.Db.AddClaim(f.Framework.Id, "B2", ClaimValueTypes.Number, threshold: 1m);
        f.Db.AddDerivedSource(claim.Id, checkKey: FrameworkCheckKeys.UseCaseMediumCompletedCount);

        f.Db.AddUseCase(f.Team.Id, code: "UC-01", transactionCount: 5);
        var useCase = f.Db.Context.UseCases.Single();
        useCase.TeamStatus = UseCaseTeamStatuses.Completed;
        useCase.DemoResult = UseCaseDemoResults.NotDemoed;
        await f.Db.Context.SaveChangesAsync();

        f.AsSupervisor();
        var dto = await f.GetWarnings().Handle(new GetEarlyWarningsQuery(f.Team.Id, f.Round.Id), default);

        // BR-33 · lời khai của nhóm là một lời hứa; chỉ buổi demo mới xác nhận. Đếm theo lời khai
        // sẽ làm cả chuỗi truy vết chỉ còn là lời tự khai.
        dto.Warnings.Single(w => w.Key == EarlyWarningRules.Keys.NotEnoughMediumUseCases)
            .Value.Should().Be(0m);
    }

    [Fact]
    public async Task Chenh_lech_khai_va_that_canh_bao_theo_dung_sai_cua_nhan_dinh()
    {
        using var f = new AnalyticsFixture();

        var claim = f.Db.AddClaim(
            f.Framework.Id, "C4", ClaimValueTypes.Number, tolerance: 10m);

        f.Db.AddDerivedSource(claim.Id, checkKey: FrameworkCheckKeys.MetricCommitShare);

        f.WithContribution(f.Leader.UserId, 90m);
        f.WithContribution(f.Member.UserId, 10m);

        await SyncAsync(
            f,
            FakeGitHubActivityClient.Commit("a1", "leader", Week1),
            FakeGitHubActivityClient.Commit("b1", "member", Week1));

        f.AsSupervisor();
        var dto = await f.GetWarnings().Handle(new GetEarlyWarningsQuery(f.Team.Id, f.Round.Id), default);

        var warning = dto.Warnings.Single(w => w.Key == EarlyWarningRules.Keys.DeclaredShareGap);

        warning.Value.Should().Be(40m, "khai 90% nhưng commit 50%");
        warning.Threshold.Should().Be(10m);
    }

    [Fact]
    public async Task Nhom_mot_nguoi_khong_bi_canh_bao_commit_don_vao_mot_nguoi()
    {
        using var f = new AnalyticsFixture();

        f.Db.AddSystemSetting(EarlyWarningThresholds.MaxCommitSharePercentKey, "70");

        // Bỏ hai thành viên còn lại: nhóm một người thì 100% là đúng, không phải dấu hiệu gì.
        var others = f.Db.Context.TeamMembers.Where(m => !m.IsLeader).ToList();
        f.Db.Context.TeamMembers.RemoveRange(others);
        await f.Db.Context.SaveChangesAsync();

        await SyncAsync(f, FakeGitHubActivityClient.Commit("a1", "leader", Week1));

        f.AsSupervisor();
        var dto = await f.GetWarnings().Handle(new GetEarlyWarningsQuery(f.Team.Id, f.Round.Id), default);

        dto.Warnings.Should().NotContain(w =>
            w.Key == EarlyWarningRules.Keys.CommitsConcentratedOnOnePerson);
    }
}
