using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Commands;
using TriAssess.Application.Observations.Common;
using TriAssess.Application.Observations.Queries;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Observations;

/// <summary>
/// FR-OBS-02, 03, 08, 09 · Bảng đóng góp, điểm OGA và khoá riêng của nó, ba điều kiện cá nhân, và
/// hồ sơ minh chứng.
/// </summary>
/// <remarks>
/// Chủ đề chung của nhóm này là <b>phân biệt "chưa có dữ liệu" với "không đạt"</b> (BR-34): OGA
/// chưa chấm là <c>null</c> chứ không phải 0, điều kiện cá nhân thiếu ngưỡng là <c>null</c> chứ
/// không phải trượt, và tỉ lệ use case của nhóm chưa đăng ký gì là <c>null</c> chứ không phải 0%.
/// </remarks>
public sealed class OgaAndDossierTests
{
    // ── FR-OBS-02 · bảng đóng góp ───────────────────────────────────────────────

    [Fact]
    public async Task Leader_khai_duoc_bang_dong_gop_du_ba_thanh_vien()
    {
        using var f = new ObservationFixture().AsLeader();

        var result = await f.ReplaceContributions().Handle(
            new ReplaceContributionsCommand(f.Round.Id, f.Team.Id,
            [
                new ContributionInput(f.Leader.UserId, "Leader", null, null, "backend/**", 100m, 40m, null),
                new ContributionInput(f.Member.UserId, "Dev", null, null, null, 100m, 35m, null),
                new ContributionInput(f.Quiet.UserId, "BA", null, null, null, 100m, 25m, null),
            ]),
            default);

        result.TotalSharePercent.Should().Be(100m);
        result.Rows.Should().HaveCount(3);
        result.IsConfirmed.Should().BeFalse("GVHD chưa xác nhận");

        result.Rows.Single(r => r.StudentId == f.Leader.UserId)
            .OwnedPaths.Should().ContainSingle("backend/**");
    }

    [Fact]
    public async Task Bang_dong_gop_thieu_mot_thanh_vien_bi_tu_choi()
    {
        using var f = new ObservationFixture().AsLeader();

        // Thiếu một người nghĩa là nhận định C4 không có gì để so cho người đó.
        var act = () => f.ReplaceContributions().Handle(
            new ReplaceContributionsCommand(f.Round.Id, f.Team.Id,
            [
                new ContributionInput(f.Leader.UserId, "Leader", null, null, null, 100m, 50m, null),
                new ContributionInput(f.Member.UserId, "Dev", null, null, null, 100m, 50m, null),
            ]),
            default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;
        error.Code.Should().Be(ErrorCodes.ContributionMembersMismatch);
    }

    [Fact]
    public async Task Thanh_vien_thuong_KHONG_khai_duoc_bang_dong_gop()
    {
        using var f = new ObservationFixture().AsMember();

        // BR-05 · chỉ Student Leader thực hiện thao tác ghi thay cả nhóm.
        var act = () => f.ReplaceContributions().Handle(
            new ReplaceContributionsCommand(f.Round.Id, f.Team.Id, []), default);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task GVHD_khong_xac_nhan_duoc_bang_co_tong_khac_100()
    {
        using var f = new ObservationFixture();
        f.WithContribution(f.Leader.UserId, 60m);
        f.AsSupervisor();

        // Xác nhận được một bảng tổng 60 nghĩa là nhận định C4 so trên một mẫu số sai.
        var act = () => f.ConfirmContributions().Handle(
            new ConfirmContributionsCommand(f.Round.Id, f.Team.Id), default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;
        error.Code.Should().Be(ErrorCodes.ContributionShareSumInvalid);
    }

    [Fact]
    public async Task GVHD_xac_nhan_dong_dau_len_MOI_dong_cua_bang()
    {
        using var f = new ObservationFixture();
        f.WithContribution(f.Leader.UserId, 40m);
        f.WithContribution(f.Member.UserId, 35m);
        f.WithContribution(f.Quiet.UserId, 25m);
        f.AsSupervisor();

        var result = await f.ConfirmContributions().Handle(
            new ConfirmContributionsCommand(f.Round.Id, f.Team.Id), default);

        result.IsConfirmed.Should().BeTrue();
        result.SupervisorConfirmedAt.Should().Be(f.Clock.UtcNow);
    }

    // ── FR-OBS-03 · điểm OGA và khoá riêng của nó ──────────────────────────────

    [Fact]
    public async Task BR_36_OGA_hien_tai_la_trung_binh_CO_TRONG_SO_tren_phan_da_cham()
    {
        using var f = new ObservationFixture().AsSupervisor();

        // Trọng số seed của syllabus: Report 1 = 4, Report 2 = 8. Trung bình có trọng số của
        // (10, 7) là (4×10 + 8×7) / 12 = 8.
        var result = await f.ReplaceOga().Handle(
            new ReplaceOgaScoresCommand(f.Team.Id,
            [
                new OgaScoreInput(f.Leader.UserId, 1, 10m),
                new OgaScoreInput(f.Leader.UserId, 2, 7m),
            ]),
            default);

        var leader = result.Students.Single(s => s.StudentId == f.Leader.UserId);

        leader.CurrentOga.Should().Be(8m);
    }

    [Fact]
    public async Task Chua_cham_phan_nao_thi_OGA_la_null_chu_khong_phai_0()
    {
        using var f = new ObservationFixture().AsSupervisor();

        var result = await f.ReplaceOga().Handle(
            new ReplaceOgaScoresCommand(
                f.Team.Id, [new OgaScoreInput(f.Leader.UserId, 1, 8m)]),
            default);

        // "Chưa có điểm" và "điểm 0" dẫn tới hai phán định khác nhau của hội đồng.
        result.Students.Single(s => s.StudentId == f.Quiet.UserId).CurrentOga.Should().BeNull();
    }

    [Fact]
    public async Task Phan_duoi_diem_san_duoc_CANH_BAO()
    {
        using var f = new ObservationFixture().AsSupervisor();

        var result = await f.ReplaceOga().Handle(
            new ReplaceOgaScoresCommand(
                f.Team.Id, [new OgaScoreInput(f.Leader.UserId, 1, 1m)]),
            default);

        var leader = result.Students.Single(s => s.StudentId == f.Leader.UserId);

        // Điểm sàn đọc từ OgaComponents của KỲ (NFR-21), không từ hằng số trong code.
        leader.PartsBelowMinimum.Should().Contain((byte)1);
        leader.Parts.Single(p => p.ReportNo == 1).IsBelowMinimum.Should().BeTrue();
    }

    [Fact]
    public async Task Buoi_Hoi_dong_1_1_bat_dau_thi_bao_cao_1_den_6_bi_KHOA()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsSupervisor();

        var act = () => f.ReplaceOga().Handle(
            new ReplaceOgaScoresCommand(
                f.Team.Id, [new OgaScoreInput(f.Leader.UserId, 1, 8m)]),
            default);

        // SRS §5.4 #9 · khoá này KHÁC niêm phong, và nó đọc từ TRẠNG THÁI của lượt chứ không từ
        // giờ trên lịch: buổi hoãn mà chưa ai mở thì GVHD vẫn sửa được điểm nhập sai.
        var error = (await act.Should().ThrowAsync<LockedException>()).Which;
        error.Code.Should().Be(ErrorCodes.OgaScoresLocked);
    }

    [Fact]
    public async Task Bao_cao_7_KHONG_bi_khoa_boi_buoi_Hoi_dong_1_1()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsSupervisor();

        // Report 7 là điểm Implementation, còn được nhập giữa hai hội đồng.
        var result = await f.ReplaceOga().Handle(
            new ReplaceOgaScoresCommand(
                f.Team.Id, [new OgaScoreInput(f.Leader.UserId, OgaReader.FinalReportNo, 9m)]),
            default);

        result.Lock.LockedReportNumbers.Should().NotContain(OgaReader.FinalReportNo);
        result.Lock.EligibilityCommitteeStartedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Ky_chua_cau_hinh_phan_OGA_thi_khong_nhap_diem_duoc()
    {
        using var f = new ObservationFixture();

        f.Db.Context.OgaComponents.RemoveRange(f.Db.Context.OgaComponents);
        await f.Db.Context.SaveChangesAsync();

        f.AsSupervisor();

        var act = () => f.ReplaceOga().Handle(
            new ReplaceOgaScoresCommand(
                f.Team.Id, [new OgaScoreInput(f.Leader.UserId, 1, 8m)]),
            default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;
        error.Code.Should().Be(ErrorCodes.OgaComponentsNotConfigured);
    }

    // ── FR-OBS-09 · ba điều kiện cá nhân ───────────────────────────────────────

    [Fact]
    public async Task Thieu_du_lieu_thi_dieu_kien_la_null_va_sinh_vien_VAN_du_tu_cach()
    {
        using var f = new ObservationFixture().AsSupervisor();

        var result = await f.GetEligibility().Handle(
            new GetIndividualEligibilityQuery(f.Round.Id, f.Team.Id), default);

        var leader = result.Single(r => r.StudentId == f.Leader.UserId);

        // BR-39 · sinh viên không đạt VẪN dự Hội đồng 1.1; và thiếu dữ liệu không phải không đạt.
        leader.MeetsOgaPartFloor.Should().BeNull();
        leader.IsEligible.Should().BeTrue();
        leader.ReasonCodes.Should().Contain(IndividualEligibilityReasons.InsufficientData);
    }

    [Fact]
    public async Task Sinh_vien_chi_thay_dieu_kien_ca_nhan_cua_CHINH_MINH()
    {
        using var f = new ObservationFixture();
        var query = new GetIndividualEligibilityQuery(f.Round.Id, f.Team.Id);

        // Leader cũng chỉ thấy dòng của mình: quyền của leader là GHI hộ nhóm (BR-05), không phải
        // xem điểm của bạn cùng nhóm.
        var leaderRows = await f.AsLeader().GetEligibility().Handle(query, default);
        leaderRows.Select(r => r.StudentId).Should().Equal(f.Leader.UserId);

        var memberRows = await f.AsMember().GetEligibility().Handle(query, default);
        memberRows.Select(r => r.StudentId).Should().Equal(f.Member.UserId);

        var supervisorRows = await f.AsSupervisor().GetEligibility().Handle(query, default);
        supervisorRows.Should().HaveCount(3, "GVHD vẫn thấy cả nhóm");

        f.WithSession();
        var councilRows = await f.AsReviewer().GetEligibility().Handle(query, default);
        councilRows.Should().HaveCount(3, "hội đồng của lượt vẫn thấy cả nhóm");
    }

    [Fact]
    public async Task Phan_OGA_duoi_san_lam_dieu_kien_A3_khong_dat()
    {
        using var f = new ObservationFixture();
        f.Db.AddOgaScore(f.Team.Id, f.Leader.UserId, f.Supervisor.UserId, reportNo: 1, score: 1m);
        f.AsSupervisor();

        var result = await f.GetEligibility().Handle(
            new GetIndividualEligibilityQuery(f.Round.Id, f.Team.Id), default);

        var leader = result.Single(r => r.StudentId == f.Leader.UserId);

        leader.MeetsOgaPartFloor.Should().BeFalse();
        leader.IsEligible.Should().BeFalse();
        leader.ReasonCodes.Should().Contain(IndividualEligibilityReasons.OgaPartBelowFloor);
    }

    [Fact]
    public async Task Dieu_kien_S1_doc_nguong_tu_KHUNG_chu_khong_hard_code()
    {
        using var f = new ObservationFixture();

        // Ngưỡng OGA của S1 là dữ liệu ở ClaimDefinitions.Threshold, PM sửa được (NFR-21).
        var claim = f.Db.AddClaim(
            f.Framework.Id, "S1", ClaimValueTypes.Number, ClaimScopes.Individual, threshold: 5m);

        f.Db.AddDerivedSource(
            claim.Id, ClaimSourcePillars.Internal, FrameworkCheckKeys.OgaCurrentAverage);

        f.Db.AddOgaScore(f.Team.Id, f.Leader.UserId, f.Supervisor.UserId, reportNo: 1, score: 4m);
        f.AsSupervisor();

        var result = await f.GetEligibility().Handle(
            new GetIndividualEligibilityQuery(f.Round.Id, f.Team.Id), default);

        var leader = result.Single(r => r.StudentId == f.Leader.UserId);

        leader.CurrentOga.Should().Be(4m);
        leader.MeetsOgaAverage.Should().BeFalse();
        leader.ReasonCodes.Should().Contain(IndividualEligibilityReasons.OgaAverageBelowThreshold);
    }

    [Fact]
    public async Task Dieu_kien_S2_doc_ti_le_du_hop_tu_quan_sat_Internal_GVHD_nhap()
    {
        using var f = new ObservationFixture();

        // BR-37 · tỉ lệ dự họp là con số GVHD NHẬP TAY (FR-OBS-01), không suy ra từ điểm danh buổi
        // review — hai thứ khác nhau cả về nguồn lẫn ý nghĩa.
        var claim = f.WithManualClaim(
            "S2", ClaimSourcePillars.Internal, ClaimValueTypes.Number, ClaimScopes.Individual,
            threshold: 80m);

        f.AsSupervisor();

        await f.ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(f.Round.Id, f.Team.Id,
            [
                new ManualJudgmentInput(claim.Id, f.Leader.UserId, null, null, 60m, false, null, null),
            ]),
            default);

        var result = await f.GetEligibility().Handle(
            new GetIndividualEligibilityQuery(f.Round.Id, f.Team.Id), default);

        var leader = result.Single(r => r.StudentId == f.Leader.UserId);

        leader.SupervisorMeetingRate.Should().Be(60m);
        leader.MeetsMeetingAttendance.Should().BeFalse();
        leader.ReasonCodes.Should()
            .Contain(IndividualEligibilityReasons.MeetingAttendanceBelowThreshold);
    }

    // ── FR-OBS-08 · hồ sơ minh chứng ───────────────────────────────────────────

    [Fact]
    public async Task Bo_chua_niem_phong_thi_chua_co_ho_so_minh_chung()
    {
        using var f = new ObservationFixture();
        var submission = f.WithSubmission(SubmissionStatuses.Draft);
        f.AsSupervisor();

        var act = () => f.GetDossier().Handle(new GetEvidenceDossierQuery(submission.Id), default);

        // FR-OBS-08 · hồ sơ sinh SAU khi niêm phong, để mọi người đọc cùng một bản (BR-19).
        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;
        error.Code.Should().Be(ErrorCodes.DossierNotAvailable);
    }

    [Fact]
    public async Task GVHD_doc_duoc_ho_so_DAY_DU_ke_ca_phan_Industry()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        var submission = f.WithSubmission(SubmissionStatuses.Sealed);
        f.AsSupervisor();

        var dossier = await f.GetDossier().Handle(
            new GetEvidenceDossierQuery(submission.Id), default);

        dossier.IsIndustryMasked.Should().BeFalse();
        dossier.Industry.Should().NotBeNull();
        dossier.IndividualEligibility.Should().HaveCount(3);
    }

    [Fact]
    public async Task PM_khong_phan_cong_chi_doc_duoc_bang_dong_gop()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        var submission = f.WithSubmission(SubmissionStatuses.Sealed);

        // Hai role: controller cho qua vì là giảng viên, nên handler phải tự chặn.
        f.AsProgramManager().CurrentUser.Roles = [RoleNames.ProgramManager, RoleNames.Lecturer];

        var dossier = () => f.GetDossier().Handle(new GetEvidenceDossierQuery(submission.Id), default);
        var external = () => f.GetExternal().Handle(
            new GetExternalJudgmentsQuery(f.Session!.Id), default);
        var contributions = () => f.GetContributions().Handle(
            new GetContributionsQuery(f.Round.Id, f.Team.Id), default);

        await dossier.Should().ThrowAsync<NotFoundException>();
        await external.Should().ThrowAsync<NotFoundException>();
        await contributions.Should().NotThrowAsync("SCR-34 và SCR-51 cho PM đọc");
    }

    [Fact]
    public async Task BR_31_hoi_dong_nhan_ho_so_nhung_phan_Industry_bi_CHE_truoc_khi_khoa()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        var submission = f.WithSubmission(SubmissionStatuses.Sealed);
        f.AsReviewer();

        var dossier = await f.GetDossier().Handle(
            new GetEvidenceDossierQuery(submission.Id), default);

        // Họ VẪN nhận hồ sơ — chặn cả hồ sơ sẽ làm hội đồng không chuẩn bị được buổi. Chỉ phần
        // Industry bị che, và che bằng null chứ không bằng mảng rỗng.
        dossier.IsIndustryMasked.Should().BeTrue();
        dossier.Industry.Should().BeNull();
        dossier.Observations.Should().NotBeNull();
    }

    [Fact]
    public async Task BR_31_sau_khi_khoa_thi_hoi_dong_doc_duoc_phan_Industry_cua_ho_so()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        var submission = f.WithSubmission(SubmissionStatuses.Sealed);
        f.OpenSession();

        f.AsChair();
        await f.LockJudgments().Handle(new LockJudgmentsCommand(f.Session!.Id), default);

        f.AsReviewer();
        var dossier = await f.GetDossier().Handle(
            new GetEvidenceDossierQuery(submission.Id), default);

        dossier.IsIndustryMasked.Should().BeFalse();
        dossier.Industry.Should().NotBeNull();
    }

    // ── FR-OBS-08 · phần aiFindings của hồ sơ (đọc kết quả FR-AI-03) ────────────

    [Fact]
    public async Task Ho_so_mang_phat_hien_cua_lan_chay_AI_gan_nhat()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        var submission = f.WithSubmission(SubmissionStatuses.Sealed);

        f.WithAiRun(
            submission.Id,
            findings:
            [
                (AiFindingTypes.DocCodeInconsistency, AiFindingSeverities.High,
                    "UC-07 có trong tài liệu nhưng không có trong mã nguồn", AiFindingStatuses.Open),
                (AiFindingTypes.Risk, AiFindingSeverities.Medium,
                    "Không có test cho luồng thanh toán", AiFindingStatuses.Confirmed),
            ]);

        f.AsSupervisor();

        var dossier = await f.GetDossier().Handle(
            new GetEvidenceDossierQuery(submission.Id), default);

        var ai = dossier.Industry!.AiFindings;

        ai.Should().HaveCount(2);
        ai![0].CheckKey.Should().Be(AiFindingTypes.DocCodeInconsistency);
        ai[0].Severity.Should().Be(AiFindingSeverities.High);
        ai[0].Summary.Should().Be("UC-07 có trong tài liệu nhưng không có trong mã nguồn");

        // Nhóm của fixture chưa khai repository, nên lý do CHỈ còn nói về số liệu commit — phát
        // hiện của AI không phụ thuộc repository, và hai phần có lý do riêng.
        dossier.Industry.UnavailableReason.Should().NotContain("AI");
        dossier.Industry.UnavailableReason.Should().Contain("FR-EVD-07");
    }

    [Fact]
    public async Task Phat_hien_da_bi_bac_KHONG_vao_ho_so()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        var submission = f.WithSubmission(SubmissionStatuses.Sealed);

        f.WithAiRun(
            submission.Id,
            findings:
            [
                (AiFindingTypes.Risk, AiFindingSeverities.Low, "Giữ lại", AiFindingStatuses.Open),
                (AiFindingTypes.Risk, AiFindingSeverities.High, "Đã bác", AiFindingStatuses.Dismissed),
            ]);

        f.AsSupervisor();

        var dossier = await f.GetDossier().Handle(
            new GetEvidenceDossierQuery(submission.Id), default);

        // FR-AI-04 là bước người sàng lọc; đưa phát hiện đã bác vào hồ sơ in cho hội đồng là dựng
        // lại đúng cái nhiễu mà bước đó tồn tại để loại.
        dossier.Industry!.AiFindings.Should().ContainSingle()
            .Which.Summary.Should().Be("Giữ lại");
    }

    [Fact]
    public async Task Lan_chay_AI_khong_neu_phat_hien_nao_cho_mang_RONG_chu_khong_null()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        var submission = f.WithSubmission(SubmissionStatuses.Sealed);

        f.WithAiRun(submission.Id);
        f.AsSupervisor();

        var dossier = await f.GetDossier().Handle(
            new GetEvidenceDossierQuery(submission.Id), default);

        // BR-34: rỗng = "AI chạy xong, không thấy gì"; null = "chưa chạy". Gộp hai thứ đó lại là
        // nói với hội đồng rằng AI không tìm thấy vấn đề trong khi AI chưa từng chạy.
        dossier.Industry!.AiFindings.Should().NotBeNull().And.BeEmpty();
        dossier.Industry.UnavailableReason.Should().NotContain("AI");
    }

    [Fact]
    public async Task Chua_chay_AI_lan_nao_thi_null_kem_LY_DO()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        var submission = f.WithSubmission(SubmissionStatuses.Sealed);
        f.AsSupervisor();

        var dossier = await f.GetDossier().Handle(
            new GetEvidenceDossierQuery(submission.Id), default);

        dossier.Industry!.AiFindings.Should().BeNull();
        dossier.Industry.UnavailableReason.Should().Contain("Chưa có lần chạy AI nào");
    }

    [Fact]
    public async Task Lan_chay_gan_nhat_that_bai_thi_KHONG_lui_ve_lan_chay_cu()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        var submission = f.WithSubmission(SubmissionStatuses.Sealed);

        f.WithAiRun(
            submission.Id,
            startedAt: f.Clock.UtcNow.AddHours(-2),
            findings: (AiFindingTypes.Risk, AiFindingSeverities.Low, "Của lần chạy cũ",
                AiFindingStatuses.Open));

        f.WithAiRun(submission.Id, AiRunStatuses.Failed, f.Clock.UtcNow);

        f.AsSupervisor();

        var dossier = await f.GetDossier().Handle(
            new GetEvidenceDossierQuery(submission.Id), default);

        // Kết quả của lần chạy trước ứng với một commit khác, nên dùng lại nó là thông tin SAI,
        // không phải thông tin cũ.
        dossier.Industry!.AiFindings.Should().BeNull();
        dossier.Industry.UnavailableReason.Should().Contain("một commit khác");
    }

    [Fact]
    public async Task BR_31_phat_hien_cua_AI_van_bi_che_voi_hoi_dong_truoc_khi_khoa()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        var submission = f.WithSubmission(SubmissionStatuses.Sealed);

        f.WithAiRun(
            submission.Id,
            findings: (AiFindingTypes.Risk, AiFindingSeverities.High, "Rủi ro",
                AiFindingStatuses.Open));

        f.AsReviewer();

        var dossier = await f.GetDossier().Handle(
            new GetEvidenceDossierQuery(submission.Id), default);

        // Cổng BR-31 nằm ở người gọi: cả phần Industry bị che, nên phát hiện của AI cũng vậy.
        dossier.IsIndustryMasked.Should().BeTrue();
        dossier.Industry.Should().BeNull();
    }

    [Fact]
    public void BR_33_ti_le_use_case_cua_ho_so_dem_theo_DEMO_chu_khong_theo_loi_khai()
    {
        var summary = EvidenceDossierBuilder.SummariseUseCases(
        [
            (true, UseCaseTeamStatuses.Completed, UseCaseDemoResults.Passed, 5),
            (true, UseCaseTeamStatuses.Completed, UseCaseDemoResults.Failed, 4),
            (true, UseCaseTeamStatuses.InProgress, UseCaseDemoResults.NotDemoed, 2),
            (false, UseCaseTeamStatuses.Completed, UseCaseDemoResults.Passed, 6),
        ]);

        // Mẫu số là use case ĐĂNG KÝ Ở REPORT 3 (nhận định B1), nên cái thứ tư không vào mẫu số —
        // nếu không thì nhóm hạ được tỉ lệ của chính mình bằng cách khai thêm.
        summary.RegisteredCount.Should().Be(3);
        summary.CompletedCount.Should().Be(1);
        summary.CompletionRate.Should().BeApproximately(33.33m, 0.01m);

        // Cỡ trung (3–7 transaction) đếm trên MỌI use case đã demo đạt, kể cả cái không đăng ký.
        summary.MediumCompletedCount.Should().Be(2);

        // Khoảng cách giữa lời hứa và thứ đã chứng minh được — dòng FR-REG-10 phải nêu riêng.
        // Chỉ dòng thứ hai: nhóm khai Completed nhưng demo KHÔNG đạt. Dòng một và dòng bốn khai
        // Completed và demo đạt, nên chúng không phải khoảng cách nào.
        summary.ClaimedButNotVerifiedCount.Should().Be(1);
    }

    [Fact]
    public void Nhom_chua_dang_ky_use_case_nao_thi_ti_le_la_null_chu_khong_phai_0()
    {
        var summary = EvidenceDossierBuilder.SummariseUseCases([]);

        summary.CompletionRate.Should().BeNull("0/0 không phải 0%");
    }

    [Fact]
    public async Task Sinh_vien_ngoai_nhom_khong_doc_duoc_ho_so()
    {
        using var f = new ObservationFixture();
        var submission = f.WithSubmission(SubmissionStatuses.Sealed);
        f.AsOutsider();

        var act = () => f.GetDossier().Handle(new GetEvidenceDossierQuery(submission.Id), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
