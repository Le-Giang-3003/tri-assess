using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Scheduling.Commands;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Application.Scheduling.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Scheduling;

/// <summary>
/// FR-SCH-03 và FR-SCH-04 · Đăng ký lịch rảnh của giảng viên (BR-03) và của nhóm (BR-04).
/// </summary>
/// <remarks>
/// Hai function cố tình KHÁC nhau ở một điểm, và phần lớn test ở đây tồn tại để giữ sự khác nhau
/// đó: giảng viên khai bao nhiêu slot cũng được, nhóm phải khai ĐÚNG <c>RequiredTeamSlots</c>.
/// </remarks>
public sealed class AvailabilityTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 8);
    private readonly FakeCurrentUser _currentUser = new();

    private readonly AssessmentRound _round;
    private readonly List<TimeSlot> _slots;
    private readonly Lecturer _lecturer;
    private readonly Student _leader;
    private readonly Student _member;
    private readonly Team _team;

    public AvailabilityTests()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();

        _round = _db.AddRound(
            term.Id,
            frameworkId: framework.Id,
            status: RoundStatuses.SlotRegistration,
            slotRegistrationDeadline: new DateTime(2026, 11, 1, 17, 0, 0, DateTimeKind.Utc));

        // RequiredTeamSlots mặc định là 10 (BR-04) — hai ngày × 5 slot là vừa đủ để test cả
        // "đúng số" và "thiếu một".
        _slots = _db.AddTimeSlots(_round.Id, dayCount: 3);

        _lecturer = _db.AddLecturer("lec@fpt.edu.vn");
        _leader = _db.AddStudent("leader@fpt.edu.vn");
        _member = _db.AddStudent("member@fpt.edu.vn");

        _team = _db.AddTeam(term.Id, leaderStudentId: _leader.UserId);

        _db.Context.TeamMembers.Add(new TeamMember
        {
            TeamId = _team.Id,
            StudentId = _member.UserId,
            IsLeader = false,
            JoinedAt = TestDatabase.Now,
        });

        _db.Context.SaveChanges();
    }

    private AvailabilityReader Reader() => new(_db.Context, _clock);

    private ReplaceMyAvailabilityCommandHandler ReplaceMine() =>
        new(_db.Context, _currentUser, _clock, Reader());

    private ReplaceTeamAvailabilityCommandHandler ReplaceTeam() =>
        new(_db.Context, new AssignmentGuard(_db.Context), _currentUser, _clock, Reader());

    private GetMyAvailabilityQueryHandler GetMine() => new(_db.Context, _currentUser, Reader());

    private GetTeamAvailabilityQueryHandler GetTeam() =>
        new(_db.Context, _currentUser, new AssignmentGuard(_db.Context), Reader());

    private int[] FirstSlots(int count) => _slots.Take(count).Select(s => s.Id).ToArray();

    // ── FR-SCH-03 · giảng viên ───────────────────────────────────────────────────

    [Fact]
    public async Task Giang_vien_khai_bao_nhieu_slot_cung_duoc()
    {
        // BR-03 · KHÔNG có trần: khai càng nhiều thì pha 1 càng dễ có nghiệm.
        _currentUser.UserId = _lecturer.UserId;

        var result = await ReplaceMine().Handle(
            new ReplaceMyAvailabilityCommand(_round.Id, FirstSlots(_slots.Count)), default);

        result.SelectedCount.Should().Be(_slots.Count);
        result.Slots.Should().OnlyContain(s => s.IsAvailable);
    }

    [Fact]
    public async Task Giang_vien_khai_tap_RONG_cung_hop_le()
    {
        // "Bận cả kỳ review" là một câu trả lời có thật, và PM phải thấy được nó thay vì thấy
        // "chưa khai".
        _currentUser.UserId = _lecturer.UserId;

        var result = await ReplaceMine().Handle(
            new ReplaceMyAvailabilityCommand(_round.Id, []), default);

        result.SelectedCount.Should().Be(0);
        result.Slots.Should().OnlyContain(s => !s.IsAvailable);
    }

    [Fact]
    public async Task Khai_lai_thi_slot_bo_chon_bi_xoa()
    {
        _currentUser.UserId = _lecturer.UserId;

        await ReplaceMine().Handle(
            new ReplaceMyAvailabilityCommand(_round.Id, FirstSlots(5)), default);

        var result = await ReplaceMine().Handle(
            new ReplaceMyAvailabilityCommand(_round.Id, FirstSlots(2)), default);

        result.SelectedCount.Should().Be(2);

        (await _db.Context.LecturerAvailabilities.CountAsync(a => a.LecturerId == _lecturer.UserId))
            .Should().Be(2);
    }

    [Fact]
    public async Task Slot_cua_moc_KHAC_bi_tu_choi_voi_ma_rieng()
    {
        var otherTerm = _db.AddTerm("SP27");
        var otherRound = _db.AddRound(otherTerm.Id, frameworkId: _db.AddFramework(code: "SE-OTHER").Id);
        var otherSlots = _db.AddTimeSlots(otherRound.Id, dayCount: 1, slotsPerDay: 1);

        _currentUser.UserId = _lecturer.UserId;

        var act = () => ReplaceMine().Handle(
            new ReplaceMyAvailabilityCommand(_round.Id, [otherSlots[0].Id]), default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.TimeSlotNotInRound);
    }

    [Theory]
    [InlineData(RoundStatuses.Draft)]
    [InlineData(RoundStatuses.Scheduling)]
    [InlineData(RoundStatuses.Submission)]
    public async Task Moc_khong_o_SlotRegistration_thi_cua_so_dang_ky_dong(string status)
    {
        _round.Status = status;
        await _db.Context.SaveChangesAsync();

        _currentUser.UserId = _lecturer.UserId;

        var act = () => ReplaceMine().Handle(
            new ReplaceMyAvailabilityCommand(_round.Id, FirstSlots(1)), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.SlotRegistrationClosed);
    }

    [Fact]
    public async Task Qua_han_chung_cua_moc_thi_khong_khai_duoc_nua()
    {
        // Hai nguyên nhân, hai mã lỗi riêng: người dùng cần biết mình nên CHỜ hay nên XIN GIA HẠN.
        _clock.UtcNow = new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc);
        _currentUser.UserId = _lecturer.UserId;

        var act = () => ReplaceMine().Handle(
            new ReplaceMyAvailabilityCommand(_round.Id, FirstSlots(1)), default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.SlotRegistrationDeadlinePassed);
    }

    [Fact]
    public async Task Bang_chon_cua_giang_vien_bao_cua_so_con_mo_hay_khong()
    {
        _currentUser.UserId = _lecturer.UserId;

        (await GetMine().Handle(new GetMyAvailabilityQuery(_round.Id), default))
            .IsOpen.Should().BeTrue();

        _clock.UtcNow = new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc);

        (await GetMine().Handle(new GetMyAvailabilityQuery(_round.Id), default))
            .IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task Giang_vien_chi_doc_duoc_lich_ranh_cua_CHINH_minh()
    {
        // Query không nhận lecturerId, nên không có đường nào đọc của người khác (NFR-05).
        var other = _db.AddLecturer("other@fpt.edu.vn");
        _db.AddLecturerAvailability(other.UserId, FirstSlots(3));

        _currentUser.UserId = _lecturer.UserId;

        var mine = await GetMine().Handle(new GetMyAvailabilityQuery(_round.Id), default);

        mine.SelectedCount.Should().Be(0);
    }

    // ── FR-SCH-04 · nhóm ─────────────────────────────────────────────────────────

    [Fact]
    public async Task Nhom_khai_DUNG_so_slot_ma_moc_yeu_cau()
    {
        _currentUser.UserId = _leader.UserId;

        var result = await ReplaceTeam().Handle(
            new ReplaceTeamAvailabilityCommand(
                _round.Id, _team.Id, FirstSlots(_round.RequiredTeamSlots)),
            default);

        result.SelectedCount.Should().Be(_round.RequiredTeamSlots);
        result.RequiredSlotCount.Should().Be(_round.RequiredTeamSlots);
        result.RegisteredByStudentId.Should().Be(_leader.UserId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    [InlineData(11)]
    public async Task Nhom_khai_thieu_hoac_thua_slot_bi_tu_choi(int count)
    {
        // BR-04 · ĐÚNG BẰNG, không phải "ít nhất".
        _currentUser.UserId = _leader.UserId;

        var act = () => ReplaceTeam().Handle(
            new ReplaceTeamAvailabilityCommand(_round.Id, _team.Id, FirstSlots(count)), default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;

        error.Code.Should().Be(ErrorCodes.TeamSlotCountInvalid);
        error.Extensions!["requiredCount"].Should().Be(_round.RequiredTeamSlots);
    }

    [Fact]
    public async Task So_slot_yeu_cau_doc_tu_cau_hinh_cua_moc_chu_khong_phai_hang_so()
    {
        // NFR-21 · PM đổi RequiredTeamSlots thì luật đổi theo, không ai phải sửa code.
        _round.RequiredTeamSlots = 3;
        await _db.Context.SaveChangesAsync();

        _currentUser.UserId = _leader.UserId;

        var result = await ReplaceTeam().Handle(
            new ReplaceTeamAvailabilityCommand(_round.Id, _team.Id, FirstSlots(3)), default);

        result.SelectedCount.Should().Be(3);
    }

    [Fact]
    public async Task Thanh_vien_khong_phai_leader_KHONG_khai_duoc_cho_nhom()
    {
        // BR-05 · lớp 2 của NFR-05: đúng role Student, sai phân công.
        _currentUser.UserId = _member.UserId;

        var act = () => ReplaceTeam().Handle(
            new ReplaceTeamAvailabilityCommand(
                _round.Id, _team.Id, FirstSlots(_round.RequiredTeamSlots)),
            default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Nguoi_ngoai_nhom_nhan_404_chu_khong_403()
    {
        // Id là số tuần tự đoán được, nên 403 ở đây là rò rỉ sự tồn tại của nhóm.
        var outsider = _db.AddStudent("outsider@fpt.edu.vn");
        _currentUser.UserId = outsider.UserId;

        var act = () => ReplaceTeam().Handle(
            new ReplaceTeamAvailabilityCommand(
                _round.Id, _team.Id, FirstSlots(_round.RequiredTeamSlots)),
            default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Thanh_vien_thuong_DOC_duoc_lich_ranh_cua_nhom()
    {
        // Chỉ leader GHI, nhưng cả nhóm cần biết nhóm đã khai gì để nhắc leader.
        _currentUser.UserId = _leader.UserId;

        await ReplaceTeam().Handle(
            new ReplaceTeamAvailabilityCommand(
                _round.Id, _team.Id, FirstSlots(_round.RequiredTeamSlots)),
            default);

        _currentUser.UserId = _member.UserId;

        var result = await GetTeam().Handle(
            new GetTeamAvailabilityQuery(_round.Id, _team.Id), default);

        result.SelectedCount.Should().Be(_round.RequiredTeamSlots);
    }

    [Fact]
    public async Task Nguoi_ngoai_nhom_khong_DOC_duoc_lich_ranh_cua_nhom()
    {
        var outsider = _db.AddStudent("outsider2@fpt.edu.vn");
        _currentUser.UserId = outsider.UserId;

        var act = () => GetTeam().Handle(new GetTeamAvailabilityQuery(_round.Id, _team.Id), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Program_Manager_doc_duoc_lich_ranh_cua_moi_nhom()
    {
        var pm = _db.AddUser("pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager);
        _currentUser.UserId = pm.Id;
        _currentUser.Roles = [RoleNames.ProgramManager];

        var result = await GetTeam().Handle(
            new GetTeamAvailabilityQuery(_round.Id, _team.Id), default);

        result.TeamId.Should().Be(_team.Id);
    }

    [Fact]
    public async Task Khai_lai_cho_nhom_thay_CA_tap_chu_khong_cong_them()
    {
        _currentUser.UserId = _leader.UserId;

        await ReplaceTeam().Handle(
            new ReplaceTeamAvailabilityCommand(
                _round.Id, _team.Id, FirstSlots(_round.RequiredTeamSlots)),
            default);

        var secondSet = _slots.Skip(2).Take(_round.RequiredTeamSlots).Select(s => s.Id).ToArray();

        await ReplaceTeam().Handle(
            new ReplaceTeamAvailabilityCommand(_round.Id, _team.Id, secondSet), default);

        var stored = await _db.Context.TeamAvailabilities
            .Where(a => a.TeamId == _team.Id)
            .Select(a => a.TimeSlotId)
            .ToListAsync();

        stored.Should().BeEquivalentTo(secondSet);
    }

    public void Dispose() => _db.Dispose();
}
