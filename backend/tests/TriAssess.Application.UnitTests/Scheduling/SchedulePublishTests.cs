using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Application.Scheduling.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

using TriAssess.Application.Reporting.Common;

namespace TriAssess.Application.UnitTests.Scheduling;

/// <summary>
/// FR-SCH-10 và FR-SCH-11 · Công bố lịch (thông báo mọi người, mở cửa sổ nộp) và lịch của chính
/// người gọi.
/// </summary>
public sealed class SchedulePublishTests : IDisposable
{
    private readonly SchedulingFixture _fixture = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 8);
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakeEmailSender _emails = new();

    public SchedulePublishTests() => _fixture.WithFullAvailability();

    private SubmissionLockAt LockAt() => new(_fixture.Db.Context, _clock);

    private ScheduleNotifier Notifier() => new(
        _fixture.Db.Context,
        _emails,
        new NotificationWriter(_fixture.Db.Context, _clock, NullLogger<NotificationWriter>.Instance));

    private PublishScheduleCommandHandler Publish()
    {
        var readiness = new SchedulePublishReadiness(_fixture.Db.Context);
        return new(_fixture.Db.Context,
            LockAt(),
            readiness,
            new RoundTransitionPreflight(_fixture.Db.Context, readiness),
            Notifier(),
            _clock);
    }

    private CreateCouncilCommandHandler CreateCouncil() => new(_fixture.Db.Context, LockAt());

    private GetMyScheduleQueryHandler MySchedule() => new(_fixture.Db.Context, _currentUser);

    private AssignCouncilSlotRoomCommandHandler AssignRoom() => new(_fixture.Db.Context);

    /// <summary>Xếp MỌI nhóm của mốc vào một hội đồng lập tay — tiền đề của việc công bố.</summary>
    private async Task<CouncilDto> ScheduleAllTeamsAsync()
    {
        var assignments = new List<SlotAssignmentInput>();

        for (var i = 0; i < _fixture.Teams.Count; i++)
        {
            assignments.Add(new SlotAssignmentInput(_fixture.Slots[i].Id, [_fixture.Teams[i].Id]));
        }

        return await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                [
                    new CouncilMemberInput(_fixture.Lecturers[0].UserId, CouncilRoles.Reviewer),
                    new CouncilMemberInput(_fixture.Lecturers[1].UserId, CouncilRoles.Reviewer),
                    new CouncilMemberInput(_fixture.Lecturers[2].UserId, CouncilRoles.Reviewer),
                ],
                assignments),
            default);
    }

    // ── FR-SCH-10 · công bố lịch ─────────────────────────────────────────────────

    [Fact]
    public async Task Cong_bo_lich_chuyen_moc_sang_Submission()
    {
        // FR-SCH-10 [v1.1] · công bố lịch VÀ mở cửa sổ nộp là một việc.
        await ScheduleAllTeamsAsync();

        var result = await Publish().Handle(new PublishScheduleCommand(_fixture.Round.Id), default);

        result.RoundStatus.Should().Be(RoundStatuses.Submission);

        _fixture.Db.Context.ChangeTracker.Clear();

        (await _fixture.Db.Context.AssessmentRounds.FirstAsync(r => r.Id == _fixture.Round.Id))
            .Status.Should().Be(RoundStatuses.Submission);
    }

    [Fact]
    public async Task Khong_cong_bo_lich_moc_sau_khi_moc_truoc_chua_dong()
    {
        var framework = _fixture.Db.AddFramework();
        _fixture.Db.AddRound(_fixture.Term.Id, sequence: 1, frameworkId: framework.Id);
        await ScheduleAllTeamsAsync();

        var act = () => Publish().Handle(new PublishScheduleCommand(_fixture.Round.Id), default);
        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;

        error.Code.Should().Be(ErrorCodes.ScheduleNotReadyToPublish);
        var blockers = error.Extensions!["blockers"] as List<Dictionary<string, object?>>;
        blockers.Should().Contain(b => (string?)b["constraint"] == "roundChain.previousClosed");
        _fixture.Round.Status.Should().Be(RoundStatuses.Scheduling);
    }

    [Fact]
    public async Task Cong_bo_lich_thong_bao_cho_MOI_thanh_vien_hoi_dong_va_MOI_thanh_vien_nhom()
    {
        await ScheduleAllTeamsAsync();

        var result = await Publish().Handle(new PublishScheduleCommand(_fixture.Round.Id), default);

        // 3 thành viên hội đồng × 3 lượt = 9 thư cho giảng viên; 2 sinh viên × 3 nhóm = 6 cho sinh viên.
        result.NotifiedLecturerCount.Should().Be(3 * _fixture.Teams.Count);
        result.NotifiedStudentCount.Should().Be(2 * _fixture.Teams.Count);
        result.SessionCount.Should().Be(_fixture.Teams.Count);

        _emails.ScheduleNotices.Should().HaveCount(
            result.NotifiedLecturerCount + result.NotifiedStudentCount);

        _emails.ScheduleNotices.Should().OnlyContain(n => n.ChangeNote == null);
    }

    [Fact]
    public async Task Cong_bo_lich_bao_dam_moi_nhom_co_LockAt()
    {
        await ScheduleAllTeamsAsync();

        var result = await Publish().Handle(new PublishScheduleCommand(_fixture.Round.Id), default);

        result.SubmissionsWithLockAt.Should().Be(_fixture.Teams.Count);
    }

    [Fact]
    public async Task Chua_co_lich_thi_khong_cong_bo_duoc_va_blockers_noi_ro_vi_sao()
    {
        var act = () => Publish().Handle(new PublishScheduleCommand(_fixture.Round.Id), default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;

        error.Code.Should().Be(ErrorCodes.ScheduleNotReadyToPublish);
        error.Extensions!.Should().ContainKey("blockers");
    }

    [Fact]
    public async Task Con_nhom_chua_co_luot_thi_khong_cong_bo_duoc()
    {
        // Chỉ xếp một nhóm trong ba.
        await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                [
                    new CouncilMemberInput(_fixture.Lecturers[0].UserId, CouncilRoles.Reviewer),
                    new CouncilMemberInput(_fixture.Lecturers[1].UserId, CouncilRoles.Reviewer),
                    new CouncilMemberInput(_fixture.Lecturers[2].UserId, CouncilRoles.Reviewer),
                ],
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        var act = () => Publish().Handle(new PublishScheduleCommand(_fixture.Round.Id), default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;

        error.Code.Should().Be(ErrorCodes.ScheduleNotReadyToPublish);
    }

    [Fact]
    public async Task Nhom_Suspended_khong_can_lich_de_cong_bo()
    {
        _fixture.Teams[0].Status = TeamStatuses.Suspended;
        await _fixture.Db.Context.SaveChangesAsync();

        await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                [
                    new CouncilMemberInput(_fixture.Lecturers[0].UserId, CouncilRoles.Reviewer),
                    new CouncilMemberInput(_fixture.Lecturers[1].UserId, CouncilRoles.Reviewer),
                    new CouncilMemberInput(_fixture.Lecturers[2].UserId, CouncilRoles.Reviewer),
                ],
                [
                    new SlotAssignmentInput(_fixture.Slots[1].Id, [_fixture.Teams[1].Id]),
                    new SlotAssignmentInput(_fixture.Slots[2].Id, [_fixture.Teams[2].Id]),
                ]),
            default);

        var result = await Publish().Handle(new PublishScheduleCommand(_fixture.Round.Id), default);

        result.RoundStatus.Should().Be(RoundStatuses.Submission);
    }

    [Fact]
    public async Task Chua_gan_phong_KHONG_chan_viec_cong_bo()
    {
        // BR-16 · phòng thêm được sau khi công bố; con số chỉ để frontend nhắc PM.
        await ScheduleAllTeamsAsync();

        var result = await Publish().Handle(new PublishScheduleCommand(_fixture.Round.Id), default);

        result.CouncilSlotsWithoutRoom.Should().Be(_fixture.Teams.Count);
        result.RoundStatus.Should().Be(RoundStatuses.Submission);
    }

    [Theory]
    [InlineData(RoundStatuses.SlotRegistration)]
    [InlineData(RoundStatuses.Submission)]
    [InlineData(RoundStatuses.Reviewing)]
    public async Task Moc_khong_o_Scheduling_thi_khong_cong_bo_duoc(string status)
    {
        await ScheduleAllTeamsAsync();

        _fixture.Round.Status = status;
        await _fixture.Db.Context.SaveChangesAsync();

        var act = () => Publish().Handle(new PublishScheduleCommand(_fixture.Round.Id), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.RoundNotScheduling);
    }

    // ── FR-SCH-09 · gán phòng bằng tay ───────────────────────────────────────────

    [Fact]
    public async Task Gan_phong_bang_tay_duoc_ca_sau_khi_cong_bo()
    {
        var council = await ScheduleAllTeamsAsync();
        await Publish().Handle(new PublishScheduleCommand(_fixture.Round.Id), default);

        var room = _fixture.Db.AddRoom("BE-301", "Beta");

        var slot = await AssignRoom().Handle(
            new AssignCouncilSlotRoomCommand(council.Slots[0].Id, room.Id, false, null, false),
            default);

        slot.RoomId.Should().Be(room.Id);
        slot.RoomCode.Should().Be("BE-301");
    }

    [Fact]
    public async Task Phong_da_bi_vo_hieu_hoa_khong_gan_duoc()
    {
        var council = await ScheduleAllTeamsAsync();
        var room = _fixture.Db.AddRoom("BE-999", "Beta", isActive: false);

        var act = () => AssignRoom().Handle(
            new AssignCouncilSlotRoomCommand(council.Slots[0].Id, room.Id, false, null, false),
            default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.RoomInactive);
    }

    [Fact]
    public async Task Mot_phong_phuc_vu_mot_hoi_dong_moi_slot()
    {
        var first = await ScheduleAllTeamsAsync();
        var room = _fixture.Db.AddRoom("BE-301", "Beta");

        await AssignRoom().Handle(
            new AssignCouncilSlotRoomCommand(first.Slots[0].Id, room.Id, false, null, false), default);

        // Hội đồng thứ hai ở CÙNG slot.
        var second = _fixture.Db.AddCouncil(_fixture.Round.Id, "C5-02", null,
            (_fixture.Lecturers[3].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[4].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[5].UserId, CouncilRoles.Reviewer));

        var sameSlot = _fixture.Db.AddCouncilSlot(second.Id, first.Slots[0].TimeSlotId);

        var act = () => AssignRoom().Handle(
            new AssignCouncilSlotRoomCommand(sameSlot.Id, room.Id, false, null, false), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.RoomOccupied);
    }

    [Fact]
    public async Task Bo_phong_dua_council_slot_ve_trang_thai_chua_co_phong()
    {
        var council = await ScheduleAllTeamsAsync();
        var room = _fixture.Db.AddRoom("BE-301", "Beta");

        await AssignRoom().Handle(
            new AssignCouncilSlotRoomCommand(council.Slots[0].Id, room.Id, false, null, false), default);

        var cleared = await AssignRoom().Handle(
            new AssignCouncilSlotRoomCommand(council.Slots[0].Id, null, true, null, false), default);

        cleared.RoomId.Should().BeNull();
    }

    // ── FR-SCH-11 · lịch của chính mình ──────────────────────────────────────────

    [Fact]
    public async Task Giang_vien_thay_lich_cua_minh_kem_vai_gio_va_hoi_dong()
    {
        await ScheduleAllTeamsAsync();

        _currentUser.UserId = _fixture.Lecturers[0].UserId;

        var items = await MySchedule().Handle(new GetMyScheduleQuery(), default);

        items.Should().HaveCount(_fixture.Teams.Count);
        items.Should().OnlyContain(i => i.Role == CouncilRoles.Reviewer);
        items.Should().OnlyContain(i => i.CouncilMembers.Count == 3);
        items.Should().BeInAscendingOrder(i => i.StartAt);
    }

    [Fact]
    public async Task Sinh_vien_thay_lich_cua_nhom_minh_voi_vai_TeamLeader_hoac_TeamMember()
    {
        await ScheduleAllTeamsAsync();

        _currentUser.UserId = _fixture.Leaders[0].UserId;

        var items = await MySchedule().Handle(new GetMyScheduleQuery(), default);

        items.Should().ContainSingle()
            .Which.Role.Should().Be(ScheduleRoles.TeamLeader);

        items[0].TeamId.Should().Be(_fixture.Teams[0].Id);
        items[0].ProjectCode.Should().Be(_fixture.Teams[0].ProjectCode);
    }

    [Fact]
    public async Task Lich_cua_minh_khong_bao_gio_chua_luot_cua_nguoi_khac()
    {
        await ScheduleAllTeamsAsync();

        // Giảng viên 5 không ở hội đồng nào.
        _currentUser.UserId = _fixture.Lecturers[5].UserId;

        (await MySchedule().Handle(new GetMyScheduleQuery(), default)).Should().BeEmpty();
    }

    [Fact]
    public async Task Luot_da_HUY_khong_hien_tru_khi_duoc_yeu_cau_ro()
    {
        var council = await ScheduleAllTeamsAsync();

        var session = await _fixture.Db.Context.ReviewSessions
            .FirstAsync(s => s.TeamId == _fixture.Teams[0].Id);

        session.Status = ReviewSessionStatuses.Cancelled;
        session.CancellationReason = "Hoãn";
        await _fixture.Db.Context.SaveChangesAsync();

        _currentUser.UserId = _fixture.Lecturers[0].UserId;

        (await MySchedule().Handle(new GetMyScheduleQuery(), default))
            .Should().HaveCount(_fixture.Teams.Count - 1);

        (await MySchedule().Handle(new GetMyScheduleQuery(IncludeCancelled: true), default))
            .Should().HaveCount(_fixture.Teams.Count);

        council.Should().NotBeNull();
    }

    [Fact]
    public async Task Loc_lich_theo_moc_duoc_ho_tro()
    {
        await ScheduleAllTeamsAsync();

        _currentUser.UserId = _fixture.Lecturers[0].UserId;

        (await MySchedule().Handle(new GetMyScheduleQuery(_fixture.Round.Id), default))
            .Should().HaveCount(_fixture.Teams.Count);

        (await MySchedule().Handle(new GetMyScheduleQuery(RoundId: 9999), default))
            .Should().BeEmpty();
    }

    [Fact]
    public async Task Gio_cua_mot_luot_trong_lich_duoc_tinh_theo_vi_tri_trong_slot()
    {
        // BR-11 · nhóm thứ hai bắt đầu muộn hơn nhóm thứ nhất đúng một lượt.
        var council = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                [
                    new CouncilMemberInput(_fixture.Lecturers[0].UserId, CouncilRoles.Reviewer),
                    new CouncilMemberInput(_fixture.Lecturers[1].UserId, CouncilRoles.Reviewer),
                    new CouncilMemberInput(_fixture.Lecturers[2].UserId, CouncilRoles.Reviewer),
                ],
                [new SlotAssignmentInput(
                    _fixture.Slots[0].Id, [_fixture.Teams[0].Id, _fixture.Teams[1].Id])]),
            default);

        _currentUser.UserId = _fixture.Lecturers[0].UserId;

        var items = await MySchedule().Handle(new GetMyScheduleQuery(), default);

        var perTeam = ReviewScheduleMath.SessionDuration(
            _fixture.Slots[0].Duration, _fixture.Round.TeamsPerCouncilSlot);

        items.Should().HaveCount(2);
        items[1].StartAt.Should().Be(items[0].StartAt + perTeam);
        items[0].EndAt.Should().Be(items[0].StartAt + perTeam);

        council.Slots[0].Sessions.Should().HaveCount(2);
    }

    public void Dispose() => _fixture.Dispose();
}
