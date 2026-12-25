using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Commands;
using TriAssess.Application.Observations.Common;
using TriAssess.Application.Observations.Queries;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;

namespace TriAssess.Application.UnitTests.Observations;

/// <summary>
/// FR-OBS-01 và FR-OBS-04 · Ghi đánh giá hai trụ ghi tay, và <b>ba khoá</b> bảo vệ tính độc lập
/// của chúng: BR-40 (niêm phong đóng trụ Internal), BR-31 (hội đồng chờ khoá mới thấy Industry),
/// và ghi chú bắt buộc khi sửa sau khi khoá.
/// </summary>
/// <remarks>
/// Đây là nhóm test quan trọng nhất của module: ba khoá này là thứ làm mô hình ba trụ có nghĩa.
/// Mất một trong ba thì hai nguồn không còn độc lập, và mọi con số đồng thuận của TRI-2 chỉ là
/// hai người nhìn cùng một dữ liệu.
/// </remarks>
public sealed class JudgmentRecordingTests
{
    private static ManualJudgmentInput Level(int claimId, string level, int? studentId = null) =>
        new(claimId, studentId, level, null, null, false, null, null);

    private static ManualJudgmentInput Unavailable(int claimId) =>
        new(claimId, null, null, null, null, true, null, null);

    // ── FR-OBS-01 · trụ Internal ────────────────────────────────────────────────

    [Fact]
    public async Task GVHD_ghi_duoc_danh_gia_tru_Internal()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.Internal);
        f.AsSupervisor();

        var result = await f.ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(f.Round.Id, f.Team.Id, [Level(claim.Id, ClaimLevels.Pass)]),
            default);

        var slot = result.Claims.Single(c => c.ClaimDefinitionId == claim.Id);

        slot.Level.Should().Be(ClaimLevels.Pass);
        slot.Status.Should().Be(ClaimObservationStatuses.Recorded);
        result.IsReadOnly.Should().BeFalse();
    }

    [Fact]
    public async Task Bieu_mau_tra_ve_moi_nhan_dinh_cua_khung_ke_ca_o_chua_ghi()
    {
        using var f = new ObservationFixture();
        f.WithManualClaim("R1-01", ClaimSourcePillars.Internal);
        f.WithManualClaim("R1-02", ClaimSourcePillars.Internal);
        f.AsSupervisor();

        var result = await f.ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(f.Round.Id, f.Team.Id, []), default);

        // Biểu mẫu do KHUNG quyết định, không do dữ liệu đã ghi: chỉ trả dòng đã có thì người ghi
        // không biết mình còn thiếu nhận định nào.
        result.Claims.Should().HaveCount(2);
        result.Claims.Should().OnlyContain(c => c.Status == null && c.RowVersion == 0);
    }

    [Fact]
    public async Task Nhan_dinh_Individual_no_thanh_mot_o_cho_moi_thanh_vien()
    {
        using var f = new ObservationFixture();
        f.WithManualClaim("S2", ClaimSourcePillars.Internal, ClaimValueTypes.Number, ClaimScopes.Individual);
        f.AsSupervisor();

        var result = await f.ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(f.Round.Id, f.Team.Id, []), default);

        result.Claims.Should().HaveCount(3, "nhóm có ba thành viên");
        result.Claims.Should().OnlyContain(c => c.StudentId != null);
    }

    [Fact]
    public async Task BR_40_bo_da_niem_phong_thi_tru_Internal_la_chi_doc()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.Internal);
        f.WithSubmission(SubmissionStatuses.Sealed);
        f.AsSupervisor();

        var act = () => f.ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(f.Round.Id, f.Team.Id, [Level(claim.Id, ClaimLevels.Pass)]),
            default);

        // 423 chứ không 403: GVHD vẫn đúng vai, chỉ là dữ liệu đã đóng. Khoá này tồn tại để không
        // ai sửa trụ của mình sau khi đã thấy trụ khác.
        var error = (await act.Should().ThrowAsync<LockedException>()).Which;
        error.Code.Should().Be(ErrorCodes.ObservationSealed);
        error.StatusCode.Should().Be(423);
    }

    [Fact]
    public async Task Nhan_dinh_khong_thuoc_khung_cua_moc_bi_tu_choi()
    {
        using var f = new ObservationFixture();
        f.AsSupervisor();

        var act = () => f.ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(f.Round.Id, f.Team.Id, [Level(9999, ClaimLevels.Pass)]),
            default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;
        error.Code.Should().Be(ErrorCodes.ClaimNotInRoundFramework);
    }

    [Fact]
    public async Task Nhan_dinh_co_nguon_DAN_XUAT_khong_ghi_tay_duoc()
    {
        using var f = new ObservationFixture();

        // Nguồn dẫn xuất do FR-TRI-01 tính; ghi tay vào đó sẽ bị lần tính lại kế tiếp ghi đè.
        var derived = f.WithDerivedClaim(
            "B1", ClaimSourcePillars.Internal, FrameworkCheckKeys.UseCaseCompletionRate);

        f.AsSupervisor();

        var act = () => f.ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(
                f.Round.Id, f.Team.Id, [Level(derived.Id, ClaimLevels.Pass)]),
            default);

        await act.Should().ThrowAsync<BusinessRuleException>();
    }

    [Fact]
    public async Task Gia_tri_sai_kieu_cua_nhan_dinh_bi_tu_choi()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim(
            "R1-02", ClaimSourcePillars.Internal, ClaimValueTypes.YesNo);

        f.AsSupervisor();

        // Nhận định YesNo nhưng gửi `level` — thông điệp nói đúng kiểu mà nhận định cần.
        var act = () => f.ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(f.Round.Id, f.Team.Id, [Level(claim.Id, ClaimLevels.Pass)]),
            default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;
        error.Code.Should().Be(ErrorCodes.ClaimValueInvalid);
    }

    [Fact]
    public async Task Gui_studentId_cho_nhan_dinh_cap_NHOM_bi_tu_choi()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.Internal);
        f.AsSupervisor();

        var act = () => f.ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(
                f.Round.Id, f.Team.Id, [Level(claim.Id, ClaimLevels.Pass, f.Leader.UserId)]),
            default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;
        error.Code.Should().Be(ErrorCodes.ClaimStudentScopeMismatch);
    }

    [Fact]
    public async Task BR_34_danh_dau_Unavailable_thi_khong_luu_gia_tri_nao()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.Internal);
        f.AsSupervisor();

        var result = await f.ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(f.Round.Id, f.Team.Id, [Unavailable(claim.Id)]),
            default);

        var slot = result.Claims.Single();

        // "Thiếu bằng chứng" không phải một giá trị: lưu 0 cho nó sẽ làm TRI-2 so sánh một con số
        // không ai đo được.
        slot.Status.Should().Be(ClaimObservationStatuses.Unavailable);
        slot.Value.Should().BeNull();
    }

    [Fact]
    public async Task Nguoi_khong_phai_GVHD_cua_nhom_khong_ghi_duoc()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.Internal);

        var other = f.Db.AddLecturer("gvhd2@fpt.edu.vn");
        f.CurrentUser.UserId = other.UserId;
        f.CurrentUser.Roles = [RoleNames.Lecturer];

        var act = () => f.ReplaceInternal().Handle(
            new ReplaceInternalJudgmentsCommand(f.Round.Id, f.Team.Id, [Level(claim.Id, ClaimLevels.Pass)]),
            default);

        var error = (await act.Should().ThrowAsync<ForbiddenException>()).Which;
        error.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    // ── FR-OBS-04 · trụ External và BR-31 ───────────────────────────────────────

    [Fact]
    public async Task Hoi_dong_ghi_duoc_danh_gia_tru_External_khi_buoi_dang_dien_ra()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        var result = await f.ReplaceExternal().Handle(
            new ReplaceExternalJudgmentsCommand(f.Session!.Id, [Level(claim.Id, ClaimLevels.Pass)]),
            default);

        result.Claims.Single().Level.Should().Be(ClaimLevels.Pass);
    }

    [Fact]
    public async Task Buoi_chua_mo_thi_khong_ghi_duoc_danh_gia_External()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.WithSession();
        f.AsReviewer();

        // Một đánh giá ghi vào lượt còn Scheduled là đánh giá không ai biết diễn ra lúc nào, và nó
        // phá mốc thời gian mà initialValue dựa vào.
        var act = () => f.ReplaceExternal().Handle(
            new ReplaceExternalJudgmentsCommand(f.Session!.Id, [Level(claim.Id, ClaimLevels.Pass)]),
            default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;
        error.Code.Should().Be(ErrorCodes.ReviewSessionNotInProgress);
    }

    [Fact]
    public async Task BR_31_hoi_dong_KHONG_thay_bang_chung_Industry_truoc_khi_khoa()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.WithSession();
        f.OpenSession();

        f.Db.Context.ClaimObservations.Add(new ClaimObservation
        {
            TeamId = f.Team.Id,
            RoundId = f.Round.Id,
            ClaimDefinitionId = claim.Id,
            Source = ClaimSourcePillars.Industry,
            Origin = ClaimSourceOrigins.Derived,
            Status = ClaimObservationStatuses.Recorded,
            Value = ClaimValueCoding.LevelFail,
            RecordedAt = f.Clock.UtcNow,
        });

        await f.Db.Context.SaveChangesAsync();

        f.AsReviewer();
        var before = await f.GetExternal().Handle(new GetExternalJudgmentsQuery(f.Session!.Id), default);

        before.IsIndustryVisible.Should().BeFalse();

        // null KHÁC mảng rỗng: rỗng là "công cụ chưa tìm thấy gì", null là "chưa tới lúc bạn xem".
        before.IndustryEvidence.Should().BeNull();
    }

    [Fact]
    public async Task BR_31_sau_khi_khoa_thi_hoi_dong_thay_bang_chung_Industry()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.WithSession();
        f.OpenSession();

        f.Db.Context.ClaimObservations.Add(new ClaimObservation
        {
            TeamId = f.Team.Id,
            RoundId = f.Round.Id,
            ClaimDefinitionId = claim.Id,
            Source = ClaimSourcePillars.Industry,
            Origin = ClaimSourceOrigins.Derived,
            Status = ClaimObservationStatuses.Recorded,
            Value = ClaimValueCoding.LevelFail,
            RecordedAt = f.Clock.UtcNow,
        });

        await f.Db.Context.SaveChangesAsync();

        f.AsChair();
        await f.LockJudgments().Handle(new LockJudgmentsCommand(f.Session!.Id), default);

        f.AsReviewer();
        var after = await f.GetExternal().Handle(new GetExternalJudgmentsQuery(f.Session.Id), default);

        after.IsIndustryVisible.Should().BeTrue();
        after.IndustryEvidence.Should().ContainSingle();
    }

    [Fact]
    public async Task GVHD_KHONG_chiu_BR_31_vi_tru_Internal_cua_ho_da_dong_o_niem_phong()
    {
        using var f = new ObservationFixture();
        f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.WithSession();
        f.OpenSession();
        f.AsSupervisor();

        var result = await f.GetExternal().Handle(new GetExternalJudgmentsQuery(f.Session!.Id), default);

        // BR-40 đã đóng trụ Internal của GVHD tại niêm phong, nên việc họ thấy Industry sau đó
        // không làm hỏng tính độc lập của ba trụ.
        result.IsIndustryVisible.Should().BeTrue();
        result.IndustryEvidence.Should().NotBeNull();
    }

    // ── NFR-03, FR-OBS-10 · kết quả nhận định có ngay, không chờ job 5 phút ─────

    [Fact]
    public async Task Ghi_danh_gia_va_khoa_deu_tinh_ket_qua_nhan_dinh_NGAY()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        await f.ReplaceExternal().Handle(
            new ReplaceExternalJudgmentsCommand(f.Session!.Id, [Level(claim.Id, ClaimLevels.Pass)]),
            default);

        (await f.Db.Context.ClaimResults.AsNoTracking().SingleAsync()).FinalValue
            .Should().Be(ClaimValueCoding.LevelPass);

        // Bỏ kết quả đi để biết chính việc KHOÁ cũng tính, không phải còn lại từ lần ghi trước.
        await f.Db.Context.ClaimResults.ExecuteDeleteAsync();
        f.Db.Context.ChangeTracker.Clear();

        f.AsChair();
        await f.LockJudgments().Handle(new LockJudgmentsCommand(f.Session.Id), default);

        (await f.Db.Context.ClaimResults.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Tinh_ket_qua_LOI_thi_danh_gia_vua_ghi_van_duoc_luu()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        // Mất bảng kết quả = phép tính chắc chắn hỏng, ở đúng chỗ sau khi đánh giá đã lưu.
        await f.Db.Context.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF; DROP TABLE ClaimResults;");

        var result = await f.ReplaceExternal().Handle(
            new ReplaceExternalJudgmentsCommand(f.Session!.Id, [Level(claim.Id, ClaimLevels.Pass)]),
            default);

        result.Claims.Single().Level.Should().Be(ClaimLevels.Pass);
        (await f.Db.Context.ClaimObservations.AsNoTracking().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Moc_da_dong_thi_khong_tinh_lai()
    {
        using var f = new ObservationFixture();
        f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.WithSession();
        f.Db.Context.AssessmentRounds.Single(r => r.Id == f.Round.Id).Status = RoundStatuses.Closed;
        f.Db.Context.SaveChanges();

        await f.Recompute().RecomputeTeamAsync(f.Team.Id, f.Round.Id, default);

        (await f.Db.Context.ClaimResults.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task Man_ghi_nhan_hien_tieu_chuan_ma_nhan_dinh_neo_vao()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.Db.Context.ClaimStandardRefs.Add(new ClaimStandardRef
        {
            ClaimDefinitionId = claim.Id, Standard = "ISO/IEC 25010:2023", Reference = "5.1",
        });
        f.Db.Context.SaveChanges();
        f.WithSession();
        f.OpenSession();
        f.AsSupervisor();

        var result = await f.GetExternal().Handle(new GetExternalJudgmentsQuery(f.Session!.Id), default);

        // FR-FWK-03 · "Shown on the recording screen".
        var reference = result.Claims.Should().ContainSingle().Which.StandardRefs.Should().ContainSingle().Which;
        reference.Standard.Should().Be("ISO/IEC 25010:2023");
        reference.Reference.Should().Be("5.1");
    }

    // ── FR-OBS-04 · ghi chú bắt buộc sau khi khoá (dữ liệu RQ2) ────────────────

    [Fact]
    public async Task Khoa_danh_gia_chup_initialValue_cua_moi_quan_sat_External()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.WithSession();
        f.OpenSession();

        f.AsReviewer();
        await f.ReplaceExternal().Handle(
            new ReplaceExternalJudgmentsCommand(f.Session!.Id, [Level(claim.Id, ClaimLevels.Pass)]),
            default);

        f.AsChair();
        var state = await f.LockJudgments().Handle(new LockJudgmentsCommand(f.Session.Id), default);

        state.SnapshotCount.Should().Be(1);

        var observation = f.Db.Context.ClaimObservations.Single(o =>
            o.Source == ClaimSourcePillars.External);

        observation.InitialValue.Should().Be(ClaimValueCoding.LevelPass);
    }

    [Fact]
    public async Task Sua_danh_gia_sau_khi_khoa_MA_KHONG_ghi_chu_bi_tu_choi()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.WithSession();
        f.OpenSession();

        f.AsReviewer();
        await f.ReplaceExternal().Handle(
            new ReplaceExternalJudgmentsCommand(f.Session!.Id, [Level(claim.Id, ClaimLevels.Pass)]),
            default);

        f.AsChair();
        await f.LockJudgments().Handle(new LockJudgmentsCommand(f.Session.Id), default);

        f.AsReviewer();
        var act = () => f.ReplaceExternal().Handle(
            new ReplaceExternalJudgmentsCommand(f.Session.Id, [Level(claim.Id, ClaimLevels.Fail)]),
            default);

        // Ghi chú bắt buộc là cơ chế của RQ2: một giá trị đổi sau khi lộ bằng chứng mà không có lý
        // do thì cặp initialValue/value không giải thích được gì.
        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;
        error.Code.Should().Be(ErrorCodes.JudgmentNoteRequired);
    }

    [Fact]
    public async Task Sua_danh_gia_sau_khi_khoa_KEM_ghi_chu_GIU_NGUYEN_initialValue()
    {
        using var f = new ObservationFixture();
        var claim = f.WithManualClaim("R1-01", ClaimSourcePillars.External);
        f.WithSession();
        f.OpenSession();

        f.AsReviewer();
        await f.ReplaceExternal().Handle(
            new ReplaceExternalJudgmentsCommand(f.Session!.Id, [Level(claim.Id, ClaimLevels.Pass)]),
            default);

        f.AsChair();
        await f.LockJudgments().Handle(new LockJudgmentsCommand(f.Session.Id), default);

        f.AsReviewer();
        await f.ReplaceExternal().Handle(
            new ReplaceExternalJudgmentsCommand(
                f.Session.Id,
                [new ManualJudgmentInput(
                    claim.Id, null, ClaimLevels.Fail, null, null, false, "Bằng chứng commit cho thấy khác", null)]),
            default);

        var observation = await f.Db.Context.ClaimObservations
            .SingleAsync(o => o.Source == ClaimSourcePillars.External);

        // ĐÂY là dữ liệu của RQ2: giá trị trước khi thấy Industry và giá trị sau, cộng lý do đổi ý.
        observation.InitialValue.Should().Be(ClaimValueCoding.LevelPass);
        observation.Value.Should().Be(ClaimValueCoding.LevelFail);
        observation.Note.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Khoa_danh_gia_chi_xay_ra_MOT_lan()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsChair();

        await f.LockJudgments().Handle(new LockJudgmentsCommand(f.Session!.Id), default);

        var act = () => f.LockJudgments().Handle(new LockJudgmentsCommand(f.Session.Id), default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;
        error.Code.Should().Be(ErrorCodes.JudgmentsAlreadyLocked);
    }
}
