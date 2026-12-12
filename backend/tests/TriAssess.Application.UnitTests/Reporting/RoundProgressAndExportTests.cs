using TriAssess.Application.Common.Errors;
using TriAssess.Application.Reporting.Common;
using TriAssess.Application.Reporting.Queries;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Reporting;

/// <summary>FR-RPT-01 · Bảng tiến độ mốc — sáu nhóm số của <c>SCR-27</c>.</summary>
public sealed class RoundProgressTests : IDisposable
{
    private readonly ReportingFixture _f = new();

    [Fact]
    public async Task Moc_khong_ton_tai_tra_404()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _f.Progress().Handle(new GetRoundProgressQuery(999_999), default));
    }

    [Fact]
    public async Task Mau_so_la_so_nhom_khong_bi_treo_cua_ky()
    {
        var progress = await _f.Progress().Handle(new GetRoundProgressQuery(_f.Round.Id), default);

        // Fixture có hai nhóm Active.
        Assert.Equal(2, progress.TotalTeams);
    }

    [Fact]
    public async Task Nhom_bi_treo_khong_vao_mau_so()
    {
        var suspended = _f.Db.Context.Teams.Single(t => t.Id == _f.OtherTeam.Id);
        suspended.Status = TeamStatuses.Suspended;
        _f.Db.Context.SaveChanges();

        var progress = await _f.Progress().Handle(new GetRoundProgressQuery(_f.Round.Id), default);

        Assert.Equal(1, progress.TotalTeams);
    }

    [Fact]
    public async Task Dem_quyet_dinh_theo_trang_thai_va_so_nhom_con_thieu()
    {
        _f.WithDecision(status: DecisionStatuses.Published);

        var progress = await _f.Progress().Handle(new GetRoundProgressQuery(_f.Round.Id), default);

        Assert.Equal(1, progress.Decisions.Published);
        Assert.Equal(0, progress.Decisions.Draft);

        // Hai nhóm, một quyết định — nhóm còn lại là việc còn phải làm.
        Assert.Equal(1, progress.Decisions.Missing);
    }

    [Fact]
    public async Task Phan_bo_ket_luan_chi_tinh_quyet_dinh_da_cong_bo()
    {
        _f.WithDecision(status: DecisionStatuses.Published, finalOutcome: MilestoneOutcomes.Pass);
        _f.WithDecision(
            teamId: _f.OtherTeam.Id,
            status: DecisionStatuses.Draft,
            finalOutcome: MilestoneOutcomes.Redo);

        var progress = await _f.Progress().Handle(new GetRoundProgressQuery(_f.Round.Id), default);

        // Quyết định `Draft` còn đổi được; đưa nó vào phân bố sẽ cho PM một tỉ lệ tự thay đổi mỗi
        // lần một hội đồng sửa nháp của mình.
        Assert.Equal(1, progress.Outcomes.Single(o => o.Outcome == MilestoneOutcomes.Pass).Teams);
        Assert.Equal(0, progress.Outcomes.Single(o => o.Outcome == MilestoneOutcomes.Redo).Teams);
    }

    [Fact]
    public async Task Phan_bo_ket_luan_tra_du_bon_muc_theo_thu_tu_muc_tran()
    {
        var progress = await _f.Progress().Handle(new GetRoundProgressQuery(_f.Round.Id), default);

        // Trả đủ bốn mức kể cả mức 0 nhóm: SCR-27 vẽ nó thành một dải, và một dải thiếu cột sẽ
        // đọc ra sai tỉ lệ.
        Assert.Equal(MilestoneOutcomes.All, progress.Outcomes.Select(o => o.Outcome).ToList());
    }

    [Fact]
    public async Task Dem_nhan_dinh_theo_trang_thai_va_thieu_bang_chung()
    {
        _f.WithClaimResult("C-01", status: ClaimResultStatuses.Consistent);
        _f.WithClaimResult("C-02", status: ClaimResultStatuses.Conflict);
        _f.WithClaimResult("C-03", status: ClaimResultStatuses.SingleSource, insufficientEvidence: true);

        var progress = await _f.Progress().Handle(new GetRoundProgressQuery(_f.Round.Id), default);

        Assert.Equal(1, progress.Conflicts.Consistent);
        Assert.Equal(1, progress.Conflicts.Conflict);
        Assert.Equal(1, progress.Conflicts.SingleSource);

        // BR-34 · Thiếu bằng chứng là một chiều ĐỘC LẬP với trạng thái, không phải một trạng thái.
        Assert.Equal(1, progress.Conflicts.InsufficientEvidence);
    }

    [Fact]
    public async Task Dem_quan_sat_theo_tung_tru()
    {
        var claim = _f.WithClaimResult("C-01");
        _f.WithObservation(claim, ClaimSourcePillars.Internal, 2m);
        _f.WithObservation(claim, ClaimSourcePillars.External, 2m);
        _f.WithObservation(claim, ClaimSourcePillars.External, 1m);

        var progress = await _f.Progress().Handle(new GetRoundProgressQuery(_f.Round.Id), default);

        // Tách theo trụ: một tổng lớn có thể che việc một trụ hoàn toàn trống.
        Assert.Equal(1, progress.Observations.Internal);
        Assert.Equal(2, progress.Observations.External);
        Assert.Equal(0, progress.Observations.Industry);
        Assert.Equal(3, progress.Observations.Total);
    }

    [Fact]
    public async Task Dem_bo_minh_chung_va_so_nhom_chua_co()
    {
        _f.WithSealedSubmission();

        var progress = await _f.Progress().Handle(new GetRoundProgressQuery(_f.Round.Id), default);

        Assert.Equal(1, progress.Submissions.Sealed);
        Assert.Equal(1, progress.Submissions.Missing);
    }

    [Fact]
    public async Task Dem_muc_bat_buoc_chua_xong_tren_toan_moc()
    {
        var decision = _f.WithDecision();
        _f.WithActionItem(decision, "AI-01", ActionItemPriorities.Mandatory, ActionItemStatuses.Open);
        _f.WithActionItem(decision, "AI-02", ActionItemPriorities.Mandatory, ActionItemStatuses.Verified);
        _f.WithActionItem(decision, "AI-03", ActionItemPriorities.Recommended, ActionItemStatuses.Open);

        var progress = await _f.Progress().Handle(new GetRoundProgressQuery(_f.Round.Id), default);

        // Chỉ mục BẮT BUỘC chưa `Verified`: mục khuyến nghị không ảnh hưởng kết quả theo dõi.
        Assert.Equal(1, progress.Decisions.OpenMandatoryActionItems);
    }

    [Fact]
    public async Task Dem_cong_bo_muon()
    {
        _f.WithDecision(publishedLate: true);

        var progress = await _f.Progress().Handle(new GetRoundProgressQuery(_f.Round.Id), default);

        Assert.Equal(1, progress.Decisions.PublishedLate);
    }

    public void Dispose() => _f.Dispose();
}

/// <summary>FR-RPT-02 · Nội dung bản tổng hợp mốc.</summary>
public sealed class RoundSummaryBuilderTests : IDisposable
{
    private readonly ReportingFixture _f = new();

    [Fact]
    public async Task Moc_khong_ton_tai_tra_404()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _f.SummaryBuilder().EnsureRoundExistsAsync(999_999, default));
    }

    [Fact]
    public async Task Chi_tong_hop_quyet_dinh_da_cong_bo()
    {
        _f.WithDecision(status: DecisionStatuses.Published);
        _f.WithDecision(teamId: _f.OtherTeam.Id, status: DecisionStatuses.Draft);

        var summary = await _f.SummaryBuilder()
            .BuildAsync(_f.Round.Id, _f.Clock.UtcNow, default);

        // Bản tổng hợp rời khỏi hệ thống, nên nó chỉ chứa thứ đã chốt.
        var team = Assert.Single(summary.Teams);
        Assert.Equal("FA26SE301", team.ProjectCode);
    }

    [Fact]
    public async Task Dem_muc_bat_buoc_va_muc_bat_buoc_chua_xong()
    {
        var decision = _f.WithDecision();
        _f.WithActionItem(decision, "AI-01", ActionItemPriorities.Mandatory, ActionItemStatuses.Open);
        _f.WithActionItem(decision, "AI-02", ActionItemPriorities.Mandatory, ActionItemStatuses.Verified);
        _f.WithActionItem(decision, "AI-03", ActionItemPriorities.Recommended);

        var summary = await _f.SummaryBuilder()
            .BuildAsync(_f.Round.Id, _f.Clock.UtcNow, default);

        var team = Assert.Single(summary.Teams);
        Assert.Equal(2, team.MandatoryActionItems);
        Assert.Equal(1, team.OpenMandatoryActionItems);

        // Bảng mục cần xử lý có CẢ mục khuyến nghị — nó là bảng đầy đủ, hai cột đếm ở trên mới lọc.
        Assert.Equal(3, summary.ActionItems.Count);
    }

    [Fact]
    public async Task Dem_nhan_dinh_xung_dot_cua_tung_nhom()
    {
        _f.WithDecision();
        _f.WithClaimResult("C-01", status: ClaimResultStatuses.Conflict);
        _f.WithClaimResult("C-02", status: ClaimResultStatuses.Consistent);

        var summary = await _f.SummaryBuilder()
            .BuildAsync(_f.Round.Id, _f.Clock.UtcNow, default);

        Assert.Equal(1, Assert.Single(summary.Teams).ConflictClaims);
    }

    [Fact]
    public async Task Diem_tong_trung_binh_lay_tu_ban_da_chup()
    {
        var decision = _f.WithDecision();
        _f.WithStudentOutcome(decision, _f.Leader.UserId, totalScore: 8m);
        _f.WithStudentOutcome(decision, _f.Member.UserId, totalScore: 6m);

        var summary = await _f.SummaryBuilder()
            .BuildAsync(_f.Round.Id, _f.Clock.UtcNow, default);

        // Đọc `DecisionStudentOutcomes.TotalScore` (bản đã chụp lúc công bố), KHÔNG tính lại từ
        // DefenseScores — tính lại sẽ cho số khác nếu một thành viên sửa điểm của mình sau đó.
        Assert.Equal(7m, Assert.Single(summary.Teams).AverageTotalScore);
    }

    [Fact]
    public async Task Moc_chua_cong_bo_gi_thi_hai_bang_deu_rong()
    {
        var summary = await _f.SummaryBuilder()
            .BuildAsync(_f.Round.Id, _f.Clock.UtcNow, default);

        Assert.Empty(summary.Teams);
        Assert.Empty(summary.ActionItems);
        Assert.Equal(_f.Round.Name, summary.RoundName);
    }

    public void Dispose() => _f.Dispose();
}
