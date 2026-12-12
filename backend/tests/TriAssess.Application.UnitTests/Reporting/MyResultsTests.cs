using TriAssess.Application.Reporting.Queries;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Reporting;

/// <summary>
/// FR-RPT-03 · Kết quả đã công bố: <c>BR-23</c>, "chỉ kết luận của chính mình", và điểm thành phần
/// không được lộ điểm của từng thành viên hội đồng.
/// </summary>
public sealed class MyResultsTests : IDisposable
{
    private readonly ReportingFixture _f = new();

    [Theory]
    [InlineData(DecisionStatuses.Draft)]
    [InlineData(DecisionStatuses.PendingApproval)]
    [InlineData(DecisionStatuses.Approved)]
    public async Task BR23_khong_thay_gi_truoc_khi_cong_bo(string status)
    {
        _f.WithDecision(status: status);

        _f.AsLeader();
        var results = await _f.MyResults().Handle(new GetMyResultsQuery(null), default);

        // `Approved` cũng KHÔNG được thấy: hội đồng đã ký nhưng chưa công bố, và BR-23 nói mốc là
        // công bố chứ không phải phê duyệt.
        Assert.Empty(results);
    }

    [Fact]
    public async Task Thay_quyet_dinh_da_cong_bo()
    {
        var decision = _f.WithDecision();
        _f.WithStudentOutcome(decision, _f.Leader.UserId);

        _f.AsLeader();
        var results = await _f.MyResults().Handle(new GetMyResultsQuery(null), default);

        var result = Assert.Single(results);
        Assert.Equal(MilestoneOutcomes.Pass, result.TeamOutcome);
        Assert.Equal("FA26SE301", result.ProjectCode);
        Assert.Equal(_f.Framework.Version, result.FrameworkVersion);
    }

    [Fact]
    public async Task Chi_thay_ket_luan_cua_chinh_minh()
    {
        var decision = _f.WithDecision();
        _f.WithStudentOutcome(decision, _f.Leader.UserId, MilestoneOutcomes.Pass);
        _f.WithStudentOutcome(decision, _f.Member.UserId, MilestoneOutcomes.Redo);

        _f.AsLeader();
        var asLeader = Assert.Single(await _f.MyResults().Handle(new GetMyResultsQuery(null), default));

        _f.AsMember();
        var asMember = Assert.Single(await _f.MyResults().Handle(new GetMyResultsQuery(null), default));

        // Mỗi người thấy ĐÚNG kết luận của mình — `myOutcome` là số ít, không phải một mảng.
        Assert.Equal(MilestoneOutcomes.Pass, asLeader.MyOutcome!.Outcome);
        Assert.Equal(MilestoneOutcomes.Redo, asMember.MyOutcome!.Outcome);

        // Cột lưu JSON: tách theo dấu phẩy từng làm API trả ["[\"C1\"", "\"C2\"]"].
        Assert.Equal(["C1", "C2"], asLeader.MyOutcome.ReasonClaimCodes);
    }

    [Fact]
    public async Task Khong_thay_ket_qua_cua_nhom_khac()
    {
        _f.WithDecision(teamId: _f.OtherTeam.Id);

        _f.AsLeader();
        var results = await _f.MyResults().Handle(new GetMyResultsQuery(null), default);

        Assert.Empty(results);
    }

    [Fact]
    public async Task Nhan_dinh_muc_ca_nhan_cua_nguoi_khac_khong_ra_ngoai()
    {
        _f.WithDecision();
        _f.WithClaimResult("C-TEAM");
        _f.WithClaimResult("C-LEADER", studentId: _f.Leader.UserId);
        _f.WithClaimResult("C-MEMBER", studentId: _f.Member.UserId);

        _f.AsLeader();
        var result = Assert.Single(await _f.MyResults().Handle(new GetMyResultsQuery(null), default));

        // Nhận định cấp nhóm + của chính mình, KHÔNG của thành viên kia.
        Assert.Equal(2, result.ClaimResults.Count);
        Assert.Contains(result.ClaimResults, c => c.ClaimCode == "C-TEAM" && !c.IsPersonal);
        Assert.Contains(result.ClaimResults, c => c.ClaimCode == "C-LEADER" && c.IsPersonal);
        Assert.DoesNotContain(result.ClaimResults, c => c.ClaimCode == "C-MEMBER");
    }

    [Fact]
    public async Task Muc_can_xu_ly_di_kem_quyet_dinh()
    {
        // `PassWithRevisions` BUỘC phải có hạn sửa — CK_MilestoneDecisions_RevisionDueAt ép
        // MilestoneOutcomes.RequiresRevisionPlan ở tầng database.
        var decision = _f.WithDecision(
            finalOutcome: MilestoneOutcomes.PassWithRevisions,
            revisionDueAt: _f.Clock.UtcNow.AddDays(7));
        _f.WithActionItem(decision, "AI-01");
        _f.WithActionItem(decision, "AI-02", status: ActionItemStatuses.Verified);

        _f.AsLeader();
        var result = Assert.Single(await _f.MyResults().Handle(new GetMyResultsQuery(null), default));

        Assert.Equal(2, result.ActionItems.Count);
        Assert.Contains(result.ActionItems, a => a.Code == "AI-02" && a.Status == ActionItemStatuses.Verified);
    }

    [Fact]
    public async Task Loc_theo_mot_moc()
    {
        _f.WithDecision();

        _f.AsLeader();

        Assert.Single(await _f.MyResults().Handle(new GetMyResultsQuery(_f.Round.Id), default));
        Assert.Empty(await _f.MyResults().Handle(new GetMyResultsQuery(_f.Round.Id + 999), default));
    }

    [Fact]
    public async Task Ket_luan_hieu_luc_thang_ket_luan_cuoi()
    {
        // Sau khi theo dõi hạn sửa thất bại (FR-TRI-12), thứ sinh viên nhận là kết luận HIỆU LỰC.
        _f.WithDecision(
            finalOutcome: MilestoneOutcomes.PassWithRevisions,
            effectiveOutcome: MilestoneOutcomes.Redo,
            revisionDueAt: _f.Clock.UtcNow.AddDays(7));

        _f.AsLeader();
        var result = Assert.Single(await _f.MyResults().Handle(new GetMyResultsQuery(null), default));

        Assert.Equal(MilestoneOutcomes.Redo, result.TeamOutcome);
    }

    [Fact]
    public async Task Khong_thuoc_nhom_nao_thi_tra_mang_rong()
    {
        _f.WithDecision();

        _f.AsOtherLeader();
        var results = await _f.MyResults().Handle(new GetMyResultsQuery(null), default);

        // `OtherLeader` là leader của OtherTeam, nhóm chưa có quyết định — mảng rỗng, không phải 404.
        Assert.Empty(results);
    }

    public void Dispose() => _f.Dispose();
}

/// <summary>
/// FR-RPT-03 · Điểm thành phần ở mốc có ma trận điểm.
/// </summary>
public sealed class MyResultsScoreTests : IDisposable
{
    private readonly ReportingFixture _f = new(OutcomeModes.ScoreMatrix);

    [Fact]
    public async Task Chi_tra_diem_trung_binh_khong_tra_min_max_hay_so_nguoi_cham()
    {
        var decision = _f.WithDecision();
        _f.WithStudentOutcome(decision, _f.Leader.UserId, totalScore: 7.5m);

        var component = _f.Db.AddScoreComponent(_f.Framework.Id, "SC-01", weightPercent: 100m);

        _f.Db.Context.DefenseScoreAggregates.Add(new DefenseScoreAggregate
        {
            DecisionId = decision.Id,
            StudentId = _f.Leader.UserId,
            ScoreComponentId = component.Id,
            AverageScore = 7.5m,
            MinScore = 6m,
            MaxScore = 9m,
            ScorerCount = 2,
        });
        _f.Db.Context.SaveChanges();

        _f.AsLeader();
        var result = Assert.Single(await _f.MyResults().Handle(new GetMyResultsQuery(null), default));

        var scored = Assert.Single(result.ScoreComponents);

        // Với HAI người chấm, min và max CHÍNH LÀ hai điểm của họ — nên DTO cố tình không có hai
        // cột đó. Đặc tả: sinh viên không thấy "the score given by each council member".
        Assert.Equal(7.5m, scored.AverageScore);
        Assert.Equal(7.5m, result.MyTotalScore);
        Assert.DoesNotContain(
            "MinScore",
            scored.GetType().GetProperties().Select(p => p.Name));
        Assert.DoesNotContain(
            "ScorerCount",
            scored.GetType().GetProperties().Select(p => p.Name));
    }

    [Fact]
    public async Task Khong_thay_diem_cua_sinh_vien_khac()
    {
        var decision = _f.WithDecision();
        _f.WithStudentOutcome(decision, _f.Leader.UserId, totalScore: 7.5m);
        _f.WithStudentOutcome(decision, _f.Member.UserId, totalScore: 4m);

        var component = _f.Db.AddScoreComponent(_f.Framework.Id, "SC-01", weightPercent: 100m);

        foreach (var (studentId, score) in new[] { (_f.Leader.UserId, 7.5m), (_f.Member.UserId, 4m) })
        {
            _f.Db.Context.DefenseScoreAggregates.Add(new DefenseScoreAggregate
            {
                DecisionId = decision.Id,
                StudentId = studentId,
                ScoreComponentId = component.Id,
                AverageScore = score,
                MinScore = score,
                MaxScore = score,
                ScorerCount = 1,
            });
        }

        _f.Db.Context.SaveChanges();

        _f.AsLeader();
        var result = Assert.Single(await _f.MyResults().Handle(new GetMyResultsQuery(null), default));

        Assert.Equal(7.5m, Assert.Single(result.ScoreComponents).AverageScore);
        Assert.Equal(7.5m, result.MyTotalScore);
    }

    [Fact]
    public async Task Duoi_san_thi_bao_BelowFloor()
    {
        var decision = _f.WithDecision();
        _f.WithStudentOutcome(decision, _f.Leader.UserId, totalScore: 3m);

        var component = _f.Db.AddScoreComponent(_f.Framework.Id, "SC-01", weightPercent: 100m);
        var row = _f.Db.Context.ScoreComponents.Single(c => c.Id == component.Id);
        row.PassFloor = 5m;
        _f.Db.Context.SaveChanges();

        _f.Db.Context.DefenseScoreAggregates.Add(new DefenseScoreAggregate
        {
            DecisionId = decision.Id,
            StudentId = _f.Leader.UserId,
            ScoreComponentId = component.Id,
            AverageScore = 3m,
            MinScore = 3m,
            MaxScore = 3m,
            ScorerCount = 1,
        });
        _f.Db.Context.SaveChanges();

        _f.AsLeader();
        var result = Assert.Single(await _f.MyResults().Handle(new GetMyResultsQuery(null), default));

        Assert.True(Assert.Single(result.ScoreComponents).BelowFloor);
    }

    public void Dispose() => _f.Dispose();
}
