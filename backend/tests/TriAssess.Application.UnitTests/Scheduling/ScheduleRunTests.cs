using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Application.Scheduling.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Scheduling;

/// <summary>
/// FR-SCH-05 và FR-SCH-06 · Chạy xếp lịch bất đồng bộ, so sánh các lần chạy, và áp dụng MỘT lần
/// chạy (tính <c>LockAt</c> theo BR-18, giữ bản đã niêm phong theo BR-19).
/// </summary>
public sealed class ScheduleRunTests : IDisposable
{
    private readonly SchedulingFixture _fixture = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 8);
    private readonly FakeCurrentUser _currentUser = new();
    private readonly RecordingJobQueue _jobQueue = new();

    public ScheduleRunTests()
    {
        _fixture.WithFullAvailability();
        _currentUser.UserId = _fixture.ProgramManager.Id;
    }

    private StartScheduleRunCommandHandler Start() =>
        new(_fixture.Db.Context, _jobQueue, _currentUser, _clock, TestOptions.Scheduling());

    private StartRoomAssignmentRunCommandHandler StartPhase2() =>
        new(_fixture.Db.Context, _jobQueue, _currentUser, _clock, TestOptions.Scheduling());

    private ScheduleRunProcessor Processor() =>
        new(_fixture.Db.Context, _clock, NullLogger<ScheduleRunProcessor>.Instance, TestOptions.Scheduling());

    private ApplyScheduleRunCommandHandler Apply() =>
        new(_fixture.Db.Context, LockAt(), _clock);

    private SubmissionLockAt LockAt() => new(_fixture.Db.Context, _clock);

    private GetScheduleRunQueryHandler GetRun() => new(_fixture.Db.Context);

    private ListScheduleRunsQueryHandler ListRuns() => new(_fixture.Db.Context);

    /// <summary>Chạy một lần pha 1 cho tới khi xong và trả về bản ghi.</summary>
    private async Task<ScheduleRunDto> RunPhase1Async()
    {
        var created = await Start().Handle(new StartScheduleRunCommand(_fixture.Round.Id, null), default);

        created.Status.Should().Be(ScheduleRunStatuses.Running);

        await Processor().ProcessAsync(created.Id, default);
        _fixture.Db.Context.ChangeTracker.Clear();

        return await GetRun().Handle(new GetScheduleRunQuery(created.Id), default);
    }

    // ── FR-SCH-05 · chạy bất đồng bộ ─────────────────────────────────────────────

    [Fact]
    public async Task Tao_lan_chay_tra_ve_trang_thai_Running_va_day_viec_vao_hang_doi()
    {
        var run = await Start().Handle(new StartScheduleRunCommand(_fixture.Round.Id, null), default);

        run.Status.Should().Be(ScheduleRunStatuses.Running);
        run.RunType.Should().Be(ScheduleRunTypes.TeamScheduling);
        run.FinishedAt.Should().BeNull();
        _jobQueue.Jobs.Should().ContainSingle().Which.Should().Contain($"schedule-run-{run.Id}");
    }

    [Fact]
    public async Task Lan_chay_thanh_cong_luu_phuong_an_va_so_dem_de_so_sanh()
    {
        var run = await RunPhase1Async();

        run.Status.Should().Be(ScheduleRunStatuses.Succeeded);
        run.UnscheduledTeams.Should().Be(0);
        run.ObjectiveValue.Should().NotBeNull();
        run.FinishedAt.Should().NotBeNull();

        // Chưa áp dụng nên chưa có bản ghi thật; số đếm lấy từ PHƯƠNG ÁN để PM so sánh được.
        run.SessionCount.Should().Be(_fixture.Teams.Count);
        run.CouncilCount.Should().BeGreaterThan(0);

        _fixture.Db.Context.Councils.Should().BeEmpty();
        _fixture.Db.Context.ReviewSessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Lan_chay_bi_chay_lai_khong_lam_doi_ket_qua_da_co()
    {
        // Hàng đợi có thể chạy lại một việc đã xong; việc đó phải idempotent.
        var run = await RunPhase1Async();

        await Processor().ProcessAsync(run.Id, default);
        _fixture.Db.Context.ChangeTracker.Clear();

        var again = await GetRun().Handle(new GetScheduleRunQuery(run.Id), default);

        again.Status.Should().Be(run.Status);
        again.ObjectiveValue.Should().Be(run.ObjectiveValue);
    }

    [Fact]
    public async Task Chay_duoc_NHIEU_lan_de_so_sanh_phuong_an()
    {
        await RunPhase1Async();
        await RunPhase1Async();

        var runs = await ListRuns().Handle(
            new ListScheduleRunsQuery(_fixture.Round.Id, ScheduleRunTypes.TeamScheduling), default);

        runs.Should().HaveCount(2);
        runs.Should().OnlyContain(r => r.Status == ScheduleRunStatuses.Succeeded);
        runs.Should().OnlyContain(r => !r.IsApplied);
    }

    [Theory]
    [InlineData(RoundStatuses.Draft)]
    [InlineData(RoundStatuses.SlotRegistration)]
    [InlineData(RoundStatuses.Submission)]
    [InlineData(RoundStatuses.Closed)]
    public async Task Moc_khong_o_Scheduling_thi_khong_chay_duoc_pha_1(string status)
    {
        _fixture.Round.Status = status;
        await _fixture.Db.Context.SaveChangesAsync();

        var act = () => Start().Handle(new StartScheduleRunCommand(_fixture.Round.Id, null), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.RoundNotScheduling);
    }

    [Fact]
    public async Task Lan_chay_vo_nghiem_van_duoc_luu_kem_log_giai_thich()
    {
        // Nhóm cuối không khai slot nào.
        var lastTeamId = _fixture.Teams[^1].Id;

        _fixture.Db.Context.TeamAvailabilities.RemoveRange(
            _fixture.Db.Context.TeamAvailabilities.Where(a => a.TeamId == lastTeamId));

        await _fixture.Db.Context.SaveChangesAsync();

        var run = await RunPhase1Async();

        run.Status.Should().Be(ScheduleRunStatuses.Infeasible);
        run.UnscheduledTeams.Should().Be(1);
        run.Log.Should().Contain($"Nhóm #{lastTeamId}");
    }

    // ── FR-SCH-06 · áp dụng ──────────────────────────────────────────────────────

    [Fact]
    public async Task Ap_dung_mot_lan_chay_tao_hoi_dong_va_luot_review_that()
    {
        var run = await RunPhase1Async();

        var applied = await Apply().Handle(new ApplyScheduleRunCommand(run.Id), default);

        applied.IsApplied.Should().BeTrue();
        applied.AppliedAt.Should().NotBeNull();

        var sessions = await _fixture.Db.Context.ReviewSessions
            .Where(s => s.RoundId == _fixture.Round.Id)
            .ToListAsync();

        sessions.Should().HaveCount(_fixture.Teams.Count);
        sessions.Should().OnlyContain(s => s.Status == ReviewSessionStatuses.Scheduled);

        var councils = await _fixture.Db.Context.Councils
            .Where(c => c.RoundId == _fixture.Round.Id)
            .ToListAsync();

        councils.Should().OnlyContain(c => c.ScheduleRunId == run.Id);
    }

    [Fact]
    public async Task Ap_dung_tinh_LockAt_cho_moi_nhom_theo_BR_18()
    {
        var run = await RunPhase1Async();
        await Apply().Handle(new ApplyScheduleRunCommand(run.Id), default);

        var submissions = await _fixture.Db.Context.Submissions
            .Where(s => s.RoundId == _fixture.Round.Id)
            .ToListAsync();

        submissions.Should().HaveCount(_fixture.Teams.Count);
        submissions.Should().OnlyContain(s => s.LockAt != null);
        submissions.Should().OnlyContain(s => s.Status == SubmissionStatuses.Draft);

        // LockAt = nửa đêm địa phương ngày review − FinalizeCutoffHours của mốc.
        var session = await _fixture.Db.Context.ReviewSessions
            .Include(s => s.CouncilSlot).ThenInclude(cs => cs.TimeSlot)
            .FirstAsync(s => s.RoundId == _fixture.Round.Id);

        var expected = ReviewScheduleMath.LockAtFor(
            ReviewScheduleMath.SessionStartAt(
                session.CouncilSlot.TimeSlot.StartAt,
                session.CouncilSlot.TimeSlot.Duration,
                session.Position,
                _fixture.Round.TeamsPerCouncilSlot),
            _fixture.Round.FinalizeCutoffHours);

        submissions.First(s => s.TeamId == session.TeamId).LockAt.Should().Be(expected);
    }

    [Fact]
    public async Task Ap_dung_KHONG_chuyen_trang_thai_moc()
    {
        // FR-SCH-06 [v1.1] · chuyển trạng thái là việc của FR-SCH-10 (công bố lịch).
        var run = await RunPhase1Async();
        await Apply().Handle(new ApplyScheduleRunCommand(run.Id), default);

        var round = await _fixture.Db.Context.AssessmentRounds.FirstAsync(r => r.Id == _fixture.Round.Id);

        round.Status.Should().Be(RoundStatuses.Scheduling);
    }

    [Fact]
    public async Task Ap_dung_lan_hai_cung_mot_lan_chay_bi_tu_choi()
    {
        var run = await RunPhase1Async();
        await Apply().Handle(new ApplyScheduleRunCommand(run.Id), default);

        var act = () => Apply().Handle(new ApplyScheduleRunCommand(run.Id), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.ScheduleRunAlreadyApplied);
    }

    [Fact]
    public async Task Moi_pha_chi_MOT_lan_chay_duoc_ap_dung()
    {
        var first = await RunPhase1Async();
        var second = await RunPhase1Async();

        await Apply().Handle(new ApplyScheduleRunCommand(first.Id), default);

        var act = () => Apply().Handle(new ApplyScheduleRunCommand(second.Id), default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;

        error.Code.Should().Be(ErrorCodes.SchedulePhaseAlreadyApplied);
        error.Extensions!["appliedRunId"].Should().Be(first.Id);
    }

    [Fact]
    public async Task Ap_dung_mot_lan_chay_chua_thanh_cong_bi_tu_choi()
    {
        var run = _fixture.Db.AddScheduleRun(
            _fixture.Round.Id, _fixture.ProgramManager.Id, status: ScheduleRunStatuses.Running);

        var act = () => Apply().Handle(new ApplyScheduleRunCommand(run.Id), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.ScheduleRunNotSucceeded);
    }

    [Fact]
    public async Task Ap_dung_khi_mot_nhom_da_co_luot_bi_chan_boi_H1()
    {
        var run = await RunPhase1Async();

        // Một lịch lập tay đã tồn tại cho nhóm đầu.
        var council = _fixture.Db.AddCouncil(_fixture.Round.Id, "C5-99", null,
            (_fixture.Lecturers[0].UserId, CouncilRoles.Chair),
            (_fixture.Lecturers[1].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[2].UserId, CouncilRoles.Secretary));

        var councilSlot = _fixture.Db.AddCouncilSlot(council.Id, _fixture.Slots[0].Id);
        _fixture.Db.AddReviewSession(_fixture.Round.Id, councilSlot.Id, _fixture.Teams[0].Id);

        var act = () => Apply().Handle(new ApplyScheduleRunCommand(run.Id), default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;

        error.Code.Should().Be(ErrorCodes.ScheduleConstraintViolated);
        error.Extensions!.Should().ContainKey("blockers");
    }

    [Fact]
    public async Task Ap_dung_duoc_kiem_LAI_voi_du_lieu_hien_tai_truoc_khi_ghi()
    {
        // Giữa lúc chạy và lúc áp dụng, một nhóm bỏ hết lịch rảnh → phương án hết hợp lệ.
        var run = await RunPhase1Async();

        _fixture.Db.Context.TeamAvailabilities.RemoveRange(
            _fixture.Db.Context.TeamAvailabilities.Where(a => a.TeamId == _fixture.Teams[0].Id));

        await _fixture.Db.Context.SaveChangesAsync();

        var act = () => Apply().Handle(new ApplyScheduleRunCommand(run.Id), default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.ScheduleConstraintViolated);

        _fixture.Db.Context.ChangeTracker.Clear();
        _fixture.Db.Context.ReviewSessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Bo_minh_chung_da_niem_phong_GIU_NGUYEN_LockAt_khi_ap_dung()
    {
        // BR-19 · bản đã Sealed không bao giờ đổi.
        var sealedAt = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

        _fixture.Db.AddSubmission(
            _fixture.Teams[0].Id,
            _fixture.Round.Id,
            SubmissionStatuses.Sealed,
            lockAt: sealedAt);

        var run = await RunPhase1Async();
        await Apply().Handle(new ApplyScheduleRunCommand(run.Id), default);

        _fixture.Db.Context.ChangeTracker.Clear();

        var submission = await _fixture.Db.Context.Submissions
            .FirstAsync(s => s.TeamId == _fixture.Teams[0].Id && s.RoundId == _fixture.Round.Id);

        submission.LockAt.Should().Be(sealedAt);
    }

    // ── FR-SCH-09 · pha 2 ───────────────────────────────────────────────────────

    [Fact]
    public async Task Pha_2_can_pha_1_da_duoc_ap_dung()
    {
        var act = () => StartPhase2().Handle(
            new StartRoomAssignmentRunCommand(_fixture.Round.Id, null), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.SchedulePhase1NotApplied);
    }

    [Fact]
    public async Task Pha_2_gan_phong_cho_cac_council_slot_va_bao_so_lan_doi_phong()
    {
        var phase1 = await RunPhase1Async();
        await Apply().Handle(new ApplyScheduleRunCommand(phase1.Id), default);

        _fixture.Db.AddRoom("BE-301", "Beta");
        _fixture.Db.AddRoom("BE-302", "Beta");

        var created = await StartPhase2().Handle(
            new StartRoomAssignmentRunCommand(_fixture.Round.Id, null), default);

        await Processor().ProcessAsync(created.Id, default);
        _fixture.Db.Context.ChangeTracker.Clear();

        var run = await GetRun().Handle(new GetScheduleRunQuery(created.Id), default);

        run.Status.Should().Be(ScheduleRunStatuses.Succeeded);
        run.RoomChanges.Should().NotBeNull();

        await Apply().Handle(new ApplyScheduleRunCommand(created.Id), default);

        _fixture.Db.Context.ChangeTracker.Clear();

        var councilSlots = await _fixture.Db.Context.CouncilSlots
            .Where(s => s.Council.RoundId == _fixture.Round.Id)
            .ToListAsync();

        councilSlots.Should().OnlyContain(s => s.RoomId != null);
    }

    [Fact]
    public async Task Khong_co_phong_nao_thi_pha_2_vo_nghiem_nhung_khong_phai_loi()
    {
        var phase1 = await RunPhase1Async();
        await Apply().Handle(new ApplyScheduleRunCommand(phase1.Id), default);

        var created = await StartPhase2().Handle(
            new StartRoomAssignmentRunCommand(_fixture.Round.Id, null), default);

        await Processor().ProcessAsync(created.Id, default);
        _fixture.Db.Context.ChangeTracker.Clear();

        var run = await GetRun().Handle(new GetScheduleRunQuery(created.Id), default);

        run.Status.Should().Be(ScheduleRunStatuses.Infeasible);
        run.Log.Should().Contain("BR-16");
    }

    public void Dispose() => _fixture.Dispose();
}

/// <summary>
/// Hàng đợi việc nền GIỮ LẠI việc thay vì chạy ngay, và ghi lại tên việc đã nhận.
/// </summary>
/// <remarks>
/// Không chạy ngay vì test muốn điều khiển THỜI ĐIỂM thuật toán chạy (để kiểm trạng thái
/// <c>Running</c> trước đó), và vì chạy lồng trong request sẽ mở hai <c>DbContext</c> trên cùng
/// một connection SQLite (CLAUDE.md bẫy #13).
/// </remarks>
public sealed class RecordingJobQueue : IBackgroundJobQueue
{
    public List<string> Jobs { get; } = [];

    public ValueTask EnqueueAsync(
        string jobName,
        Func<IServiceProvider, CancellationToken, Task> work)
    {
        Jobs.Add(jobName);
        return ValueTask.CompletedTask;
    }
}
