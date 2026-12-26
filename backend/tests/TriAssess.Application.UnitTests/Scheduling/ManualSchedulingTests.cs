using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Application.Scheduling.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Scheduling;

using TriAssess.Application.Reporting.Common;

namespace TriAssess.Application.UnitTests.Scheduling;

/// <summary>
/// FR-SCH-07, FR-SCH-12 và FR-SCH-13 · Lập hội đồng và xếp nhóm thủ công, xếp lại hoặc huỷ một
/// lượt, và thay một thành viên hội đồng.
/// </summary>
/// <remarks>
/// Ba function này dùng CHUNG bộ kiểm tra với FR-SCH-05, nên phần lớn test ở đây kiểm đúng điều
/// đó: đường thủ công KHÔNG phải đường tránh ràng buộc cứng.
/// </remarks>
public sealed class ManualSchedulingTests : IDisposable
{
    private readonly SchedulingFixture _fixture = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 8);
    private readonly FakeEmailSender _emails = new();

    public ManualSchedulingTests() => _fixture.WithFullAvailability();

    private SubmissionLockAt LockAt() => new(_fixture.Db.Context, _clock);

    private ScheduleNotifier Notifier() => new(
        _fixture.Db.Context,
        _emails,
        new NotificationWriter(_fixture.Db.Context, _clock, NullLogger<NotificationWriter>.Instance));

    private CreateCouncilCommandHandler CreateCouncil() => new(_fixture.Db.Context, LockAt());

    private UpdateCouncilCommandHandler UpdateCouncil() => new(_fixture.Db.Context);

    private DeleteCouncilCommandHandler DeleteCouncil() => new(_fixture.Db.Context);

    private MoveReviewSessionCommandHandler MoveSession() =>
        new(_fixture.Db.Context, LockAt(), Notifier());

    private CancelReviewSessionCommandHandler CancelSession() =>
        new(_fixture.Db.Context, Notifier());

    private ReplaceCouncilMemberCommandHandler ReplaceMember() =>
        new(_fixture.Db.Context, Notifier());

    private GetCouncilQueryHandler GetCouncil() => new(_fixture.Db.Context);

    /// <summary>Hội đồng đủ của Council 1.1: ba phản biện (BR-09).</summary>
    private IReadOnlyList<CouncilMemberInput> FullCouncil(int first = 0, int second = 1, int third = 2) =>
    [
        new(_fixture.Lecturers[first].UserId, CouncilRoles.Reviewer),
        new(_fixture.Lecturers[second].UserId, CouncilRoles.Reviewer),
        new(_fixture.Lecturers[third].UserId, CouncilRoles.Reviewer),
    ];

    // ── FR-SCH-07 · lập hội đồng thủ công ────────────────────────────────────────

    [Fact]
    public async Task Lap_hoi_dong_thu_cong_va_xep_nhom_vao_slot()
    {
        var council = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id, _fixture.Teams[1].Id])]),
            default);

        council.Code.Should().Be("C5-01");
        council.ScheduleRunId.Should().BeNull();
        council.Members.Should().HaveCount(3);
        council.Slots.Should().ContainSingle();
        council.Slots[0].Sessions.Should().HaveCount(2);
        council.Slots[0].Sessions.Select(s => s.Position).Should().Equal((byte)1, (byte)2);
    }

    [Fact]
    public async Task Ma_hoi_dong_duoc_sinh_tu_dong_khi_khong_gui_len()
    {
        var council = await CreateCouncil().Handle(
            new CreateCouncilCommand(_fixture.Round.Id, null, FullCouncil(), []), default);

        council.Code.Should().Be($"C{_fixture.Round.Sequence}-01");
    }

    [Fact]
    public async Task Ma_hoi_dong_trung_trong_cung_moc_bi_tu_choi()
    {
        await CreateCouncil().Handle(
            new CreateCouncilCommand(_fixture.Round.Id, "C5-01", FullCouncil(), []), default);

        var act = () => CreateCouncil().Handle(
            new CreateCouncilCommand(_fixture.Round.Id, "C5-01", FullCouncil(3, 4, 5), []), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.CouncilCodeTaken);
    }

    [Fact]
    public async Task Lap_tay_van_bi_rang_buoc_cung_chan___thieu_nguoi()
    {
        // Đường thủ công KHÔNG phải đường tránh H9.
        var act = () => CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                [new CouncilMemberInput(_fixture.Lecturers[0].UserId, CouncilRoles.Reviewer)],
                []),
            default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;

        error.Code.Should().Be(ErrorCodes.ScheduleConstraintViolated);
        error.Extensions!.Should().ContainKey("blockers");
    }

    [Fact]
    public async Task Lap_tay_van_bi_BR_02_chan()
    {
        _fixture.WithSupervisor(teamIndex: 0, lecturerIndex: 0);

        var act = () => CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;

        error.Code.Should().Be(ErrorCodes.ScheduleConstraintViolated);
    }

    [Fact]
    public async Task Lap_tay_tinh_LockAt_cho_cac_nhom_duoc_xep()
    {
        await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        var submission = await _fixture.Db.Context.Submissions
            .FirstOrDefaultAsync(s => s.TeamId == _fixture.Teams[0].Id);

        submission.Should().NotBeNull();
        submission!.LockAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Slot_cua_moc_khac_bi_tu_choi_khi_lap_tay()
    {
        var otherRound = _fixture.Db.AddRound(
            _fixture.Term.Id,
            MilestoneTypes.ScopeReview,
            sequence: 1,
            frameworkId: _fixture.Db.AddFramework(MilestoneTypes.ScopeReview, "SE-OTHER").Id);

        var otherSlots = _fixture.Db.AddTimeSlots(otherRound.Id, dayCount: 1, slotsPerDay: 1);

        var act = () => CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(otherSlots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.TimeSlotNotInRound);
    }

    [Fact]
    public async Task Sua_ma_hoi_dong_duoc_phep()
    {
        var created = await CreateCouncil().Handle(
            new CreateCouncilCommand(_fixture.Round.Id, "C5-01", FullCouncil(), []), default);

        var updated = await UpdateCouncil().Handle(
            new UpdateCouncilCommand(created.Id, "C5-09", null), default);

        updated.Code.Should().Be("C5-09");
    }

    [Fact]
    public async Task Thay_ca_tap_thanh_vien_chi_duoc_khi_hoi_dong_chua_co_luot()
    {
        var created = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        var act = () => UpdateCouncil().Handle(
            new UpdateCouncilCommand(created.Id, null, FullCouncil(3, 4, 5)), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.CouncilHasSessions);
    }

    [Fact]
    public async Task Xoa_hoi_dong_chi_duoc_khi_chua_co_luot_nao()
    {
        var empty = await CreateCouncil().Handle(
            new CreateCouncilCommand(_fixture.Round.Id, "C5-01", FullCouncil(), []), default);

        await DeleteCouncil().Handle(new DeleteCouncilCommand(empty.Id), default);

        (await _fixture.Db.Context.Councils.AnyAsync(c => c.Id == empty.Id)).Should().BeFalse();

        var withSessions = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-02",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        var act = () => DeleteCouncil().Handle(new DeleteCouncilCommand(withSessions.Id), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.CouncilHasSessions);
    }

    // ── FR-SCH-12 · xếp lại và huỷ ───────────────────────────────────────────────

    [Fact]
    public async Task Xep_lai_mot_luot_sang_slot_khac_va_TINH_LAI_LockAt()
    {
        var council = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        var sessionId = council.Slots[0].Sessions[0].Id;

        var lockBefore = await _fixture.Db.Context.Submissions
            .Where(s => s.TeamId == _fixture.Teams[0].Id)
            .Select(s => s.LockAt)
            .FirstAsync();

        // Slot của NGÀY HÔM SAU → LockAt phải muộn hơn đúng một ngày.
        var nextDaySlot = _fixture.Slots.First(s => s.StartAt.Date > _fixture.Slots[0].StartAt.Date);

        var result = await MoveSession().Handle(
            new MoveReviewSessionCommand(sessionId, council.Id, nextDaySlot.Id), default);

        result.Session.Status.Should().Be(ReviewSessionStatuses.Scheduled);
        result.LockAt.Should().Be(lockBefore!.Value.AddDays(1));
        result.SubmissionKeptSealed.Should().BeFalse();
    }

    [Fact]
    public async Task Xep_lai_dung_chung_bo_kiem_tra___nhom_khong_ranh_o_slot_dich()
    {
        var council = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        var sessionId = council.Slots[0].Sessions[0].Id;
        var targetSlot = _fixture.Slots[1];

        _fixture.Db.Context.TeamAvailabilities.RemoveRange(
            _fixture.Db.Context.TeamAvailabilities
                .Where(a => a.TeamId == _fixture.Teams[0].Id && a.TimeSlotId == targetSlot.Id));

        await _fixture.Db.Context.SaveChangesAsync();

        var act = () => MoveSession().Handle(
            new MoveReviewSessionCommand(sessionId, council.Id, targetSlot.Id), default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.ScheduleConstraintViolated);
    }

    [Fact]
    public async Task Xep_lai_KHONG_doi_LockAt_cua_bo_minh_chung_da_niem_phong_va_canh_bao_PM()
    {
        // BR-19 · tiêu chí chấp nhận của FR-SCH-12: cảnh báo PM rằng nhóm vẫn được chấm trên bản
        // đã niêm phong.
        var sealedLockAt = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

        var council = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        var submission = await _fixture.Db.Context.Submissions
            .FirstAsync(s => s.TeamId == _fixture.Teams[0].Id);

        submission.Status = SubmissionStatuses.Sealed;
        submission.SealedAt = _clock.UtcNow;
        submission.LockAt = sealedLockAt;
        await _fixture.Db.Context.SaveChangesAsync();

        var nextDaySlot = _fixture.Slots.First(s => s.StartAt.Date > _fixture.Slots[0].StartAt.Date);

        var result = await MoveSession().Handle(
            new MoveReviewSessionCommand(
                council.Slots[0].Sessions[0].Id, council.Id, nextDaySlot.Id), default);

        result.SubmissionKeptSealed.Should().BeTrue();
        result.LockAt.Should().Be(sealedLockAt);
    }

    /// <summary>FR-SCH-12 · hội đồng cũ phải biết, nếu không họ vẫn tới buổi không còn của mình.</summary>
    [Fact]
    public async Task Chuyen_sang_hoi_dong_khac_thi_bao_ca_nguoi_KHONG_con_giu_luot()
    {
        var before = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        // Lecturer 2 ngồi ở CẢ hai hội đồng; 0 và 1 mới là người bị nhả ra.
        var after = await CreateCouncil().Handle(
            new CreateCouncilCommand(_fixture.Round.Id, "C5-02", FullCouncil(2, 3, 4), []), default);

        var targetSlot = _fixture.Slots.First(s => s.StartAt.Date > _fixture.Slots[0].StartAt.Date);
        _emails.ScheduleNotices.Clear();

        await MoveSession().Handle(
            new MoveReviewSessionCommand(before.Slots[0].Sessions[0].Id, after.Id, targetSlot.Id), default);

        var released = await _fixture.Db.Context.Notifications
            .Where(n => n.Title.Contains("đã chuyển hội đồng"))
            .Select(n => n.UserId)
            .ToListAsync();

        released.Should().BeEquivalentTo(
            [_fixture.Lecturers[0].UserId, _fixture.Lecturers[1].UserId]);

        _emails.ScheduleNotices.Count(n => n.ChangeNote!.Contains("không còn tham gia")).Should().Be(2);
    }

    [Fact]
    public async Task Huy_mot_luot_BAT_BUOC_co_ly_do_va_ghi_lai_ly_do_do()
    {
        var council = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        var result = await CancelSession().Handle(
            new CancelReviewSessionCommand(
                council.Slots[0].Sessions[0].Id, "Nhóm xin hoãn vì sự cố"),
            default);

        result.Session.Status.Should().Be(ReviewSessionStatuses.Cancelled);
        result.Session.CancellationReason.Should().Be("Nhóm xin hoãn vì sự cố");
        result.NotifiedUserCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Luot_da_Completed_khong_huy_va_khong_xep_lai_duoc()
    {
        var council = _fixture.Db.AddCouncil(_fixture.Round.Id, "C5-01", null,
            (_fixture.Lecturers[0].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[1].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[2].UserId, CouncilRoles.Reviewer));

        var councilSlot = _fixture.Db.AddCouncilSlot(council.Id, _fixture.Slots[0].Id);

        var session = _fixture.Db.AddReviewSession(
            _fixture.Round.Id, councilSlot.Id, _fixture.Teams[0].Id,
            status: ReviewSessionStatuses.Completed);

        var cancel = () => CancelSession().Handle(
            new CancelReviewSessionCommand(session.Id, "Lý do"), default);

        (await cancel.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.SessionAlreadyCompleted);

        var move = () => MoveSession().Handle(
            new MoveReviewSessionCommand(session.Id, council.Id, _fixture.Slots[1].Id), default);

        (await move.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.SessionAlreadyCompleted);
    }

    [Fact]
    public async Task Luot_da_Cancelled_khong_huy_lan_hai()
    {
        var council = _fixture.Db.AddCouncil(_fixture.Round.Id, "C5-01", null,
            (_fixture.Lecturers[0].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[1].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[2].UserId, CouncilRoles.Reviewer));

        var councilSlot = _fixture.Db.AddCouncilSlot(council.Id, _fixture.Slots[0].Id);

        var session = _fixture.Db.AddReviewSession(
            _fixture.Round.Id, councilSlot.Id, _fixture.Teams[0].Id,
            status: ReviewSessionStatuses.Cancelled);

        var act = () => CancelSession().Handle(
            new CancelReviewSessionCommand(session.Id, "Lý do"), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.SessionAlreadyCancelled);
    }

    [Fact]
    public async Task Xep_lai_lap_vao_vi_tri_TRONG_chu_khong_cong_don()
    {
        // Một lượt bị huỷ để lại vị trí trống; unique index (CouncilSlotId, Position) sẽ từ chối
        // nếu ta cứ cộng dồn.
        var council = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(
                    _fixture.Slots[0].Id, [_fixture.Teams[0].Id, _fixture.Teams[1].Id])]),
            default);

        var first = council.Slots[0].Sessions.First(s => s.Position == 1);

        await CancelSession().Handle(
            new CancelReviewSessionCommand(first.Id, "Nhường chỗ"), default);

        var second = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-02",
                FullCouncil(3, 4, 5),
                [new SlotAssignmentInput(_fixture.Slots[1].Id, [_fixture.Teams[2].Id])]),
            default);

        var moved = await MoveSession().Handle(
            new MoveReviewSessionCommand(
                second.Slots[0].Sessions[0].Id, council.Id, _fixture.Slots[0].Id),
            default);

        moved.Session.Position.Should().Be(1);
    }

    // ── FR-SCH-13 · thay thành viên hội đồng ─────────────────────────────────────

    [Fact]
    public async Task Thay_thanh_vien_giu_NGUYEN_vai_va_thong_bao_ba_phia()
    {
        var created = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        var result = await ReplaceMember().Handle(
            new ReplaceCouncilMemberCommand(
                created.Id,
                _fixture.Lecturers[1].UserId,
                _fixture.Lecturers[4].UserId,
                "Giảng viên cũ nghỉ phép"),
            default);

        result.Members.Should().NotContain(m => m.LecturerId == _fixture.Lecturers[1].UserId);

        result.Members.Single(m => m.LecturerId == _fixture.Lecturers[4].UserId)
            .CouncilRole.Should().Be(CouncilRoles.Reviewer);

        // Người cũ, người mới, và các thành viên nhóm liên quan.
        _emails.MemberReplacementNotices.Should().HaveCountGreaterThanOrEqualTo(3);
        _emails.MemberReplacementNotices.Should().OnlyContain(n => n.Reason == "Giảng viên cũ nghỉ phép");
    }

    [Fact]
    public async Task Thay_thanh_vien_bi_chan_khi_hoi_dong_da_co_luot_khong_con_Scheduled()
    {
        var council = _fixture.Db.AddCouncil(_fixture.Round.Id, "C5-01", null,
            (_fixture.Lecturers[0].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[1].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[2].UserId, CouncilRoles.Reviewer));

        var councilSlot = _fixture.Db.AddCouncilSlot(council.Id, _fixture.Slots[0].Id);

        _fixture.Db.AddReviewSession(
            _fixture.Round.Id, councilSlot.Id, _fixture.Teams[0].Id,
            status: ReviewSessionStatuses.InProgress);

        var act = () => ReplaceMember().Handle(
            new ReplaceCouncilMemberCommand(
                council.Id, _fixture.Lecturers[1].UserId, _fixture.Lecturers[4].UserId, "Lý do"),
            default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;

        error.Code.Should().Be(ErrorCodes.CouncilNotReplaceable);
        error.Extensions!["blockingStatuses"].Should().BeEquivalentTo(
            new List<string> { ReviewSessionStatuses.InProgress });
    }

    [Fact]
    public async Task Nguoi_thay_vao_phai_RANH_o_moi_slot_cua_hoi_dong()
    {
        var created = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        _fixture.Db.Context.LecturerAvailabilities.RemoveRange(
            _fixture.Db.Context.LecturerAvailabilities
                .Where(a => a.LecturerId == _fixture.Lecturers[4].UserId));

        await _fixture.Db.Context.SaveChangesAsync();

        var act = () => ReplaceMember().Handle(
            new ReplaceCouncilMemberCommand(
                created.Id, _fixture.Lecturers[1].UserId, _fixture.Lecturers[4].UserId, "Lý do"),
            default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;

        error.Code.Should().Be(ErrorCodes.ScheduleConstraintViolated);
    }

    [Fact]
    public async Task Nguoi_thay_vao_khong_duoc_la_GVHD_cua_nhom_hoi_dong_dang_cham()
    {
        _fixture.WithSupervisor(teamIndex: 0, lecturerIndex: 4);

        var created = await CreateCouncil().Handle(
            new CreateCouncilCommand(
                _fixture.Round.Id,
                "C5-01",
                FullCouncil(),
                [new SlotAssignmentInput(_fixture.Slots[0].Id, [_fixture.Teams[0].Id])]),
            default);

        var act = () => ReplaceMember().Handle(
            new ReplaceCouncilMemberCommand(
                created.Id, _fixture.Lecturers[1].UserId, _fixture.Lecturers[4].UserId, "Lý do"),
            default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.ScheduleConstraintViolated);
    }

    [Fact]
    public async Task Thay_mot_nguoi_khong_thuoc_hoi_dong_tra_404()
    {
        var created = await CreateCouncil().Handle(
            new CreateCouncilCommand(_fixture.Round.Id, "C5-01", FullCouncil(), []), default);

        var act = () => ReplaceMember().Handle(
            new ReplaceCouncilMemberCommand(
                created.Id, _fixture.Lecturers[5].UserId, _fixture.Lecturers[4].UserId, "Lý do"),
            default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Doc_mot_hoi_dong_khong_ton_tai_tra_404()
    {
        var act = () => GetCouncil().Handle(new GetCouncilQuery(9999), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    public void Dispose() => _fixture.Dispose();
}
