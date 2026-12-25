using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Observations.Commands;
using TriAssess.Application.Observations.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.Observations;

/// <summary>
/// FR-OBS-09 · Cảnh báo điều kiện cá nhân cho sinh viên và GVHD mỗi khi điểm OGA hoặc tỉ lệ dự họp
/// đổi (BR-39).
/// </summary>
public sealed class EligibilityWarningTests
{
    private static Task EnterOga(ObservationFixture f, int studentId, decimal score, byte reportNo = 1) =>
        f.AsSupervisor().ReplaceOga().Handle(
            new ReplaceOgaScoresCommand(f.Team.Id, [new OgaScoreInput(studentId, reportNo, score)]),
            default);

    private static Task<List<Notification>> Notifications(ObservationFixture f) =>
        f.Db.Context.Notifications.AsNoTracking().OrderBy(n => n.Id).ToListAsync();

    [Fact]
    public async Task Diem_OGA_duoi_san_thi_CHINH_sinh_vien_do_va_GVHD_duoc_canh_bao()
    {
        using var f = new ObservationFixture();

        await EnterOga(f, f.Member.UserId, 1m);

        var sent = await Notifications(f);

        sent.Select(n => n.UserId).Should().BeEquivalentTo(
            [f.Member.UserId, f.Supervisor.UserId],
            "bạn cùng nhóm không được biết ai chưa đạt");
        sent.Should().OnlyContain(n => n.Type == NotificationTypes.EarlyWarning);

        var toStudent = sent.Single(n => n.UserId == f.Member.UserId);
        toStudent.Body.Should().Contain("có phần OGA dưới mức sàn").And.Contain("vẫn dự buổi này");
        toStudent.Body.Should().NotContain(
            IndividualEligibilityReasons.InsufficientData, "S1, S2 chưa kết luận được thì không nêu ra");
        toStudent.LinkUrl.Should().Be("/");

        sent.Single(n => n.UserId == f.Supervisor.UserId)
            .LinkUrl.Should().Be($"/sup/teams/{f.Team.Id}/internal");
    }

    [Fact]
    public async Task Diem_dat_va_du_lieu_con_thieu_thi_KHONG_canh_bao()
    {
        using var f = new ObservationFixture();

        // BR-34 · hai sinh viên kia chưa có điểm, S1 và S2 chưa có ngưỡng: chưa kết luận được.
        await EnterOga(f, f.Member.UserId, 8m);

        (await Notifications(f)).Should().BeEmpty();
    }

    [Fact]
    public async Task Luu_lai_khi_van_chua_dat_thi_KHONG_bao_lap_nhung_truot_lai_thi_bao()
    {
        using var f = new ObservationFixture();

        await EnterOga(f, f.Member.UserId, 1m);
        await EnterOga(f, f.Member.UserId, 1.5m);
        (await Notifications(f)).Should().HaveCount(2, "lý do không đổi thì không báo lại");

        await EnterOga(f, f.Member.UserId, 8m);
        await EnterOga(f, f.Member.UserId, 1m);
        (await Notifications(f)).Should().HaveCount(4, "đã đạt rồi lại trượt là một tin mới");
    }

    [Fact]
    public async Task Ti_le_du_hop_duoi_nguong_cung_duoc_canh_bao()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim(
            "S2", ClaimSourcePillars.Internal, ClaimValueTypes.Number, ClaimScopes.Individual,
            threshold: 80m);

        await f.AsSupervisor().ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(f.Round.Id, f.Team.Id,
            [
                new ManualJudgmentInput(claim.Id, f.Leader.UserId, null, null, 60m, false, null, null),
                new ManualJudgmentInput(claim.Id, f.Member.UserId, null, null, 90m, false, null, null),
            ]),
            default);

        var sent = await Notifications(f);

        sent.Select(n => n.UserId).Should().BeEquivalentTo([f.Leader.UserId, f.Supervisor.UserId]);
        sent[0].Body.Should().Contain("dự họp với GVHD dưới ngưỡng");
    }

    [Fact]
    public async Task Buoi_Hoi_dong_1_1_da_bat_dau_thi_khong_canh_bao_nua()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();

        // Báo cáo 7 còn nhập được sau Hội đồng 1.1, nhưng BR-39 là cảnh báo TRƯỚC buổi.
        await EnterOga(f, f.Member.UserId, 1m, OgaReader.FinalReportNo);

        (await Notifications(f)).Should().BeEmpty();
    }

    [Fact]
    public async Task Ky_khong_co_Hoi_dong_1_1_thi_van_luu_diem_duoc()
    {
        using var f = new ObservationFixture(MilestoneTypes.ScopeReview);

        await EnterOga(f, f.Member.UserId, 1m);

        f.Db.Context.OgaScores.AsNoTracking().Should().ContainSingle();
        (await Notifications(f)).Should().BeEmpty();
    }
}
