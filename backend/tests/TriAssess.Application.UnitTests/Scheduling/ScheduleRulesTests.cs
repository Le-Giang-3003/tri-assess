using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Scheduling;

/// <summary>
/// SRS §5.4 · Chín ràng buộc CỨNG H1–H9, từng cái một.
/// </summary>
/// <remarks>
/// Test trực tiếp <see cref="ScheduleRules"/> chứ không qua handler, vì đây là <i>bộ kiểm tra dùng
/// chung</i> của bốn function (FR-SCH-05, 07, 12, 13): một lỗi ở đây là một lỗi ở cả bốn, và test
/// qua handler sẽ che mất việc ràng buộc nào đã chặn.
/// </remarks>
public sealed class ScheduleRulesTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private readonly Term _term;
    private readonly AssessmentRound _round;
    private readonly List<TimeSlot> _slots;
    private readonly List<Lecturer> _lecturers = [];
    private readonly List<Team> _teams = [];

    public ScheduleRulesTests()
    {
        _term = _db.AddTerm();
        var framework = _db.AddFramework(MilestoneTypes.EligibilityCommittee);

        // EligibilityCommittee vì ReviewerPolicy mặc định của nó là AllNew (H7). Các luật ngoài H9
        // không đọc thành phần hội đồng của mốc, nên test của chúng dùng cả ba vai.
        _round = _db.AddRound(
            _term.Id,
            MilestoneTypes.EligibilityCommittee,
            sequence: 5,
            frameworkId: framework.Id,
            status: RoundStatuses.Scheduling);

        _slots = _db.AddTimeSlots(_round.Id, dayCount: 2);

        for (var i = 0; i < 6; i++)
        {
            _lecturers.Add(_db.AddLecturer($"lec{i}@fpt.edu.vn"));
        }

        for (var i = 0; i < 4; i++)
        {
            var leader = _db.AddStudent($"s{i}@fpt.edu.vn");
            _teams.Add(_db.AddTeam(_term.Id, $"FA26SE00{i}", leaderStudentId: leader.UserId));
        }
    }

    private Task<SchedulingData> LoadDataAsync() =>
        SchedulingData.LoadAsync(
            _db.Context,
            _db.Context.AssessmentRounds.Include(r => r.CouncilRoles).First(r => r.Id == _round.Id),
            default);

    private static PlannedCouncil CouncilWith(
        SchedulePlan plan,
        string key,
        params (int LecturerId, string Role)[] members)
    {
        var council = plan.AddCouncil(key, key);
        council.Members.AddRange(members.Select(m => new PlannedMember(m.LecturerId, m.Role)));
        return council;
    }

    private (int Chair, int Reviewer, int Secretary) FullCouncilMembers() =>
        (_lecturers[0].UserId, _lecturers[1].UserId, _lecturers[2].UserId);

    private void MakeEveryoneAvailable()
    {
        foreach (var lecturer in _lecturers)
        {
            _db.AddLecturerAvailability(lecturer.UserId, _slots.Select(s => s.Id).ToArray());
        }

        foreach (var team in _teams)
        {
            var leaderId = _db.Context.TeamMembers.First(m => m.TeamId == team.Id).StudentId;
            _db.AddTeamAvailability(team.Id, leaderId, _slots.Select(s => s.Id).ToArray());
        }
    }

    // ── H9 · thành phần hội đồng khớp RoundCouncilRoles ──────────────────────────

    [Fact]
    public async Task H9_ba_phan_bien_o_Council_1_1_la_hop_le()
    {
        var data = await LoadDataAsync();

        ScheduleRules.CheckComposition(data,
        [
            new PlannedMember(_lecturers[0].UserId, CouncilRoles.Reviewer),
            new PlannedMember(_lecturers[1].UserId, CouncilRoles.Reviewer),
            new PlannedMember(_lecturers[2].UserId, CouncilRoles.Reviewer),
        ]).Should().BeEmpty();
    }

    [Fact]
    public async Task H9_thieu_mot_vai_bi_chan_va_thong_diep_noi_dung_vai_nao()
    {
        // Council 1.2 cần 1 Chair, 1 Secretary, 3 Reviewer.
        var defenseRound = _db.AddRound(
            _term.Id,
            MilestoneTypes.DefenseCommittee,
            sequence: 6,
            frameworkId: _db.AddFramework(MilestoneTypes.DefenseCommittee).Id,
            status: RoundStatuses.Scheduling);

        var data = await SchedulingData.LoadAsync(
            _db.Context,
            _db.Context.AssessmentRounds.Include(r => r.CouncilRoles).First(r => r.Id == defenseRound.Id),
            default);

        var blockers = ScheduleRules.CheckComposition(data,
        [
            new PlannedMember(_lecturers[0].UserId, CouncilRoles.Chair),
            new PlannedMember(_lecturers[1].UserId, CouncilRoles.Reviewer),
            new PlannedMember(_lecturers[2].UserId, CouncilRoles.Reviewer),
            new PlannedMember(_lecturers[3].UserId, CouncilRoles.Reviewer),
        ]);

        blockers.Should().ContainSingle()
            .Which.Constraint.Should().Be(HardConstraints.CouncilCompositionMatchesRound);

        blockers[0].Message.Should().Contain(CouncilRoles.Secretary);
    }

    [Fact]
    public async Task H9_them_vai_ma_moc_KHONG_khai_cung_bi_chan()
    {
        // Chiều thứ hai quan trọng không kém: một Secretary ở hội đồng Review 1 (mốc chỉ khai 2
        // Reviewer) là một người ghi biên bản không có cơ sở phân công nào.
        var reviewRound = _db.AddRound(
            _term.Id,
            MilestoneTypes.ScopeReview,
            sequence: 3,
            frameworkId: _db.AddFramework(MilestoneTypes.ScopeReview, "SE-R1").Id,
            status: RoundStatuses.Scheduling);

        var data = await SchedulingData.LoadAsync(
            _db.Context,
            _db.Context.AssessmentRounds.Include(r => r.CouncilRoles).First(r => r.Id == reviewRound.Id),
            default);

        var blockers = ScheduleRules.CheckComposition(data,
        [
            new PlannedMember(_lecturers[0].UserId, CouncilRoles.Reviewer),
            new PlannedMember(_lecturers[1].UserId, CouncilRoles.Reviewer),
            new PlannedMember(_lecturers[2].UserId, CouncilRoles.Secretary),
        ]);

        blockers.Should().ContainSingle()
            .Which.Message.Should().Contain("không khai vai Secretary");
    }

    [Fact]
    public async Task H9_mot_nguoi_giu_hai_vai_trong_cung_hoi_dong_bi_chan()
    {
        var data = await LoadDataAsync();

        var blockers = ScheduleRules.CheckComposition(data,
        [
            new PlannedMember(_lecturers[0].UserId, CouncilRoles.Chair),
            new PlannedMember(_lecturers[0].UserId, CouncilRoles.Reviewer),
            new PlannedMember(_lecturers[1].UserId, CouncilRoles.Reviewer),
        ]);

        blockers.Should().Contain(b => b.Message.Contains("hai lần"));
    }

    // ── H6 · BR-02, GVHD không ngồi hội đồng của nhóm mình ───────────────────────

    [Fact]
    public async Task H6_GVHD_cua_nhom_khong_ngoi_hoi_dong_cham_nhom_do_o_BAT_KY_vai_nao()
    {
        _db.Context.TeamSupervisors.Add(new TeamSupervisor
        {
            TeamId = _teams[0].Id,
            LecturerId = _lecturers[2].UserId,
            IsPrimary = true,
        });

        await _db.Context.SaveChangesAsync();

        var data = await LoadDataAsync();
        var (chair, reviewer, secretary) = FullCouncilMembers();

        var members = new List<PlannedMember>
        {
            new(chair, CouncilRoles.Chair),
            new(reviewer, CouncilRoles.Reviewer),

            // Vai Secretary, không phải Reviewer — BR-02 áp cho MỌI vai.
            new(secretary, CouncilRoles.Secretary),
        };

        var blockers = ScheduleRules.CheckSupervisorConflict(data, members, [_teams[0].Id]);

        blockers.Should().ContainSingle()
            .Which.Constraint.Should().Be(HardConstraints.SupervisorNotOnOwnCouncil);
    }

    [Fact]
    public async Task H6_GVHD_cua_nhom_KHAC_thi_ngoi_duoc()
    {
        _db.Context.TeamSupervisors.Add(new TeamSupervisor
        {
            TeamId = _teams[1].Id,
            LecturerId = _lecturers[2].UserId,
            IsPrimary = true,
        });

        await _db.Context.SaveChangesAsync();

        var data = await LoadDataAsync();
        var (chair, reviewer, secretary) = FullCouncilMembers();

        ScheduleRules.CheckSupervisorConflict(data,
        [
            new PlannedMember(chair, CouncilRoles.Chair),
            new PlannedMember(reviewer, CouncilRoles.Reviewer),
            new PlannedMember(secretary, CouncilRoles.Secretary),
        ], [_teams[0].Id]).Should().BeEmpty();
    }

    // ── H7 · BR-12, tính liên tục của phản biện ──────────────────────────────────

    [Fact]
    public async Task H7_chinh_sach_Free_khong_rang_buoc_gi()
    {
        _round.ReviewerPolicy = ReviewerPolicies.Free;
        await _db.Context.SaveChangesAsync();

        await GivePreviousReviewerAsync(_teams[0].Id, _lecturers[1].UserId);

        var data = await LoadDataAsync();

        ScheduleRules.CheckReviewerContinuity(data,
            [new PlannedMember(_lecturers[1].UserId, CouncilRoles.Reviewer)],
            [_teams[0].Id]).Should().BeEmpty();
    }

    [Fact]
    public async Task H7_chinh_sach_AllNew_chan_phan_bien_cu()
    {
        _round.ReviewerPolicy = ReviewerPolicies.AllNew;
        await _db.Context.SaveChangesAsync();

        await GivePreviousReviewerAsync(_teams[0].Id, _lecturers[1].UserId);

        var data = await LoadDataAsync();

        var blockers = ScheduleRules.CheckReviewerContinuity(data,
            [new PlannedMember(_lecturers[1].UserId, CouncilRoles.Reviewer)],
            [_teams[0].Id]);

        blockers.Should().ContainSingle()
            .Which.Constraint.Should().Be(HardConstraints.ReviewerContinuity);
    }

    [Fact]
    public async Task H7_chinh_sach_KeepAtLeastOne_doi_giu_mot_phan_bien_cu()
    {
        _round.ReviewerPolicy = ReviewerPolicies.KeepAtLeastOne;
        await _db.Context.SaveChangesAsync();

        await GivePreviousReviewerAsync(_teams[0].Id, _lecturers[1].UserId);

        var data = await LoadDataAsync();

        // Không có ai của mốc trước → bị chặn.
        ScheduleRules.CheckReviewerContinuity(data,
            [new PlannedMember(_lecturers[4].UserId, CouncilRoles.Reviewer)],
            [_teams[0].Id]).Should().NotBeEmpty();

        // Có người của mốc trước → hợp lệ.
        ScheduleRules.CheckReviewerContinuity(data,
            [new PlannedMember(_lecturers[1].UserId, CouncilRoles.Reviewer)],
            [_teams[0].Id]).Should().BeEmpty();
    }

    [Fact]
    public async Task H7_moc_dau_tien_cua_ky_thi_moi_chinh_sach_deu_thoa()
    {
        // Không có ai để giữ lại cũng không có ai để loại ra.
        _round.ReviewerPolicy = ReviewerPolicies.KeepAtLeastOne;
        await _db.Context.SaveChangesAsync();

        var data = await LoadDataAsync();

        data.PreviousReviewersOfTeam.Should().BeEmpty();

        ScheduleRules.CheckReviewerContinuity(data,
            [new PlannedMember(_lecturers[1].UserId, CouncilRoles.Reviewer)],
            [_teams[0].Id]).Should().BeEmpty();
    }

    [Fact]
    public async Task H7_chi_ap_cho_vai_Reviewer_chu_khong_cho_Chair_hay_Secretary()
    {
        _round.ReviewerPolicy = ReviewerPolicies.AllNew;
        await _db.Context.SaveChangesAsync();

        await GivePreviousReviewerAsync(_teams[0].Id, _lecturers[1].UserId);

        var data = await LoadDataAsync();

        // Cùng một người, nhưng ở vai Chair thì BR-12 không áp.
        ScheduleRules.CheckReviewerContinuity(data,
            [new PlannedMember(_lecturers[1].UserId, CouncilRoles.Chair)],
            [_teams[0].Id]).Should().BeEmpty();
    }

    // ── H1–H5, H8 · kiểm một bước đặt nhóm ──────────────────────────────────────

    [Fact]
    public async Task H1_mot_nhom_chi_mot_luot_moi_moc()
    {
        MakeEveryoneAvailable();

        var data = await LoadDataAsync();
        var plan = SchedulePlan.Empty();
        var (chair, reviewer, secretary) = FullCouncilMembers();

        var council = CouncilWith(plan, "c1",
            (chair, CouncilRoles.Chair),
            (reviewer, CouncilRoles.Reviewer),
            (secretary, CouncilRoles.Secretary));

        plan.Place(council.Key, _slots[0].Id, _teams[0].Id);

        var blockers = ScheduleRules.CheckPlacement(data, plan, council, _slots[1].Id, _teams[0].Id);

        blockers.Should().Contain(b => b.Constraint == HardConstraints.OneSessionPerTeam);
    }

    [Fact]
    public async Task H1_luot_da_HUY_khong_chan_viec_xep_lai_nhom_do()
    {
        MakeEveryoneAvailable();

        var data = await LoadDataAsync();
        var (chair, reviewer, secretary) = FullCouncilMembers();

        var council = _db.AddCouncil(_round.Id, "C1-01", null,
            (chair, CouncilRoles.Chair),
            (reviewer, CouncilRoles.Reviewer),
            (secretary, CouncilRoles.Secretary));

        var councilSlot = _db.AddCouncilSlot(council.Id, _slots[0].Id);

        _db.AddReviewSession(
            _round.Id, councilSlot.Id, _teams[0].Id, status: ReviewSessionStatuses.Cancelled);

        var plan = await SchedulePlan.LoadAsync(_db.Context, _round.Id, default);
        var planned = plan.CouncilById(council.Id)!;

        ScheduleRules.CheckPlacement(data, plan, planned, _slots[1].Id, _teams[0].Id)
            .Should().NotContain(b => b.Constraint == HardConstraints.OneSessionPerTeam);
    }

    [Fact]
    public async Task H2_nhom_khong_khai_ranh_o_slot_do_thi_khong_xep_duoc()
    {
        foreach (var lecturer in _lecturers)
        {
            _db.AddLecturerAvailability(lecturer.UserId, _slots.Select(s => s.Id).ToArray());
        }

        var data = await LoadDataAsync();
        var plan = SchedulePlan.Empty();
        var (chair, reviewer, secretary) = FullCouncilMembers();

        var council = CouncilWith(plan, "c1",
            (chair, CouncilRoles.Chair),
            (reviewer, CouncilRoles.Reviewer),
            (secretary, CouncilRoles.Secretary));

        ScheduleRules.CheckPlacement(data, plan, council, _slots[0].Id, _teams[0].Id)
            .Should().Contain(b => b.Constraint == HardConstraints.TeamAvailable);
    }

    [Fact]
    public async Task H3_moi_thanh_vien_hoi_dong_phai_ranh()
    {
        var leaderId = _db.Context.TeamMembers.First(m => m.TeamId == _teams[0].Id).StudentId;
        _db.AddTeamAvailability(_teams[0].Id, leaderId, _slots[0].Id);

        // Chỉ hai trong ba thành viên khai rảnh.
        _db.AddLecturerAvailability(_lecturers[0].UserId, _slots[0].Id);
        _db.AddLecturerAvailability(_lecturers[1].UserId, _slots[0].Id);

        var data = await LoadDataAsync();
        var plan = SchedulePlan.Empty();
        var (chair, reviewer, secretary) = FullCouncilMembers();

        var council = CouncilWith(plan, "c1",
            (chair, CouncilRoles.Chair),
            (reviewer, CouncilRoles.Reviewer),
            (secretary, CouncilRoles.Secretary));

        var blockers = ScheduleRules.CheckPlacement(data, plan, council, _slots[0].Id, _teams[0].Id);

        blockers.Should().Contain(b => b.Constraint == HardConstraints.AllCouncilMembersAvailable);
        blockers.Should().Contain(b => b.Message.Contains($"#{secretary}"));
    }

    [Fact]
    public async Task H4_mot_giang_vien_khong_ngoi_hai_hoi_dong_cung_mot_slot()
    {
        MakeEveryoneAvailable();

        var data = await LoadDataAsync();
        var plan = SchedulePlan.Empty();

        var first = CouncilWith(plan, "c1",
            (_lecturers[0].UserId, CouncilRoles.Chair),
            (_lecturers[1].UserId, CouncilRoles.Reviewer),
            (_lecturers[2].UserId, CouncilRoles.Secretary));

        plan.Place(first.Key, _slots[0].Id, _teams[0].Id);

        // Hội đồng thứ hai dùng LẠI người của hội đồng thứ nhất, ở cùng slot.
        var second = CouncilWith(plan, "c2",
            (_lecturers[0].UserId, CouncilRoles.Chair),
            (_lecturers[3].UserId, CouncilRoles.Reviewer),
            (_lecturers[4].UserId, CouncilRoles.Secretary));

        ScheduleRules.CheckPlacement(data, plan, second, _slots[0].Id, _teams[1].Id)
            .Should().Contain(b => b.Constraint == HardConstraints.LecturerNoOverlap);
    }

    [Fact]
    public async Task H4_cung_mot_hoi_dong_cung_mot_slot_la_chuyen_binh_thuong()
    {
        // BR-11 cho một hội đồng chấm nhiều nhóm trong một slot, nên H4 không được chặn chính nó.
        MakeEveryoneAvailable();

        var data = await LoadDataAsync();
        var plan = SchedulePlan.Empty();
        var (chair, reviewer, secretary) = FullCouncilMembers();

        var council = CouncilWith(plan, "c1",
            (chair, CouncilRoles.Chair),
            (reviewer, CouncilRoles.Reviewer),
            (secretary, CouncilRoles.Secretary));

        plan.Place(council.Key, _slots[0].Id, _teams[0].Id);

        ScheduleRules.CheckPlacement(data, plan, council, _slots[0].Id, _teams[1].Id)
            .Should().BeEmpty();
    }

    [Fact]
    public async Task H5_mot_council_slot_nhan_toi_da_so_nhom_ma_moc_cho_phep()
    {
        MakeEveryoneAvailable();

        _round.TeamsPerCouncilSlot = 2;
        await _db.Context.SaveChangesAsync();

        var data = await LoadDataAsync();
        var plan = SchedulePlan.Empty();
        var (chair, reviewer, secretary) = FullCouncilMembers();

        var council = CouncilWith(plan, "c1",
            (chair, CouncilRoles.Chair),
            (reviewer, CouncilRoles.Reviewer),
            (secretary, CouncilRoles.Secretary));

        plan.Place(council.Key, _slots[0].Id, _teams[0].Id);
        plan.Place(council.Key, _slots[0].Id, _teams[1].Id);

        ScheduleRules.CheckPlacement(data, plan, council, _slots[0].Id, _teams[2].Id)
            .Should().Contain(b => b.Constraint == HardConstraints.CouncilSlotCapacity);
    }

    [Fact]
    public async Task H8_tran_khoi_luong_cua_giang_vien_duoc_ton_trong()
    {
        MakeEveryoneAvailable();

        _round.MaxSessionsPerLecturer = 1;
        await _db.Context.SaveChangesAsync();

        var data = await LoadDataAsync();
        var plan = SchedulePlan.Empty();
        var (chair, reviewer, secretary) = FullCouncilMembers();

        var council = CouncilWith(plan, "c1",
            (chair, CouncilRoles.Chair),
            (reviewer, CouncilRoles.Reviewer),
            (secretary, CouncilRoles.Secretary));

        plan.Place(council.Key, _slots[0].Id, _teams[0].Id);

        ScheduleRules.CheckPlacement(data, plan, council, _slots[0].Id, _teams[1].Id)
            .Should().Contain(b => b.Constraint == HardConstraints.LecturerWorkloadCap);
    }

    [Fact]
    public async Task H8_tran_null_nghia_la_khong_gioi_han()
    {
        MakeEveryoneAvailable();

        _round.MaxSessionsPerLecturer = null;
        await _db.Context.SaveChangesAsync();

        var data = await LoadDataAsync();
        var plan = SchedulePlan.Empty();
        var (chair, reviewer, secretary) = FullCouncilMembers();

        var council = CouncilWith(plan, "c1",
            (chair, CouncilRoles.Chair),
            (reviewer, CouncilRoles.Reviewer),
            (secretary, CouncilRoles.Secretary));

        plan.Place(council.Key, _slots[0].Id, _teams[0].Id);

        ScheduleRules.CheckPlacement(data, plan, council, _slots[0].Id, _teams[1].Id)
            .Should().NotContain(b => b.Constraint == HardConstraints.LecturerWorkloadCap);
    }

    [Fact]
    public async Task Nhom_Suspended_khong_nam_trong_danh_sach_phai_xep_lich()
    {
        _teams[0].Status = TeamStatuses.Suspended;
        await _db.Context.SaveChangesAsync();

        var data = await LoadDataAsync();

        data.ActiveTeamIds.Should().NotContain(_teams[0].Id);
        data.ActiveTeamIds.Should().HaveCount(_teams.Count - 1);
    }

    /// <summary>
    /// Dựng một mốc TRƯỚC trong cùng kỳ và cho <paramref name="lecturerId"/> phản biện nhóm
    /// <paramref name="teamId"/> ở đó — đầu vào của BR-12.
    /// </summary>
    private async Task GivePreviousReviewerAsync(int teamId, int lecturerId)
    {
        var previous = _db.AddRound(
            _term.Id,
            MilestoneTypes.ScopeReview,
            sequence: 1,
            frameworkId: _db.AddFramework(MilestoneTypes.ScopeReview, "SE-PREV").Id,
            status: RoundStatuses.Closed);

        var previousSlots = _db.AddTimeSlots(previous.Id, dayCount: 1, slotsPerDay: 1);

        var council = _db.AddCouncil(previous.Id, "P1-01", null,
            (lecturerId, CouncilRoles.Reviewer),
            (_lecturers[5].UserId, CouncilRoles.Reviewer));

        var councilSlot = _db.AddCouncilSlot(council.Id, previousSlots[0].Id);
        _db.AddReviewSession(previous.Id, councilSlot.Id, teamId);

        await Task.CompletedTask;
    }

    public void Dispose() => _db.Dispose();
}
