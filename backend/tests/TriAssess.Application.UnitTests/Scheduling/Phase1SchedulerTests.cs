using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Scheduling;

/// <summary>
/// FR-SCH-05 · Thuật toán xếp lịch pha 1: có nghiệm, vô nghiệm kèm GIẢI THÍCH, và việc xếp lịch
/// KHÔNG phụ thuộc việc nộp tài liệu.
/// </summary>
public sealed class Phase1SchedulerTests : IDisposable
{
    private SchedulingFixture _fixture = new();

    private async Task<Phase1Result> RunAsync(SchedulingParameters? parameters = null)
    {
        var data = await SchedulingData.LoadAsync(
            _fixture.Db.Context, _fixture.TrackedRound(), default);

        return Phase1Scheduler.Run(
            data,
            data.LecturerAvailability.Keys.OrderBy(id => id).ToList(),
            parameters ?? TestOptions.Scheduling().Value.ToParameters());
    }

    [Fact]
    public async Task Moi_nhom_duoc_xep_khi_du_nguoi_va_du_slot_ranh()
    {
        _fixture.WithFullAvailability();

        var result = await RunAsync();

        result.IsFeasible.Should().BeTrue();
        result.Unscheduled.Should().BeEmpty();
        result.Plan.Sessions.Should().HaveCount(_fixture.Teams.Count);
        result.Plan.Sessions.Select(s => s.TeamId).Should().BeEquivalentTo(_fixture.Teams.Select(t => t.Id));
    }

    [Theory]
    [InlineData(MilestoneTypes.EligibilityCommittee, 3)]
    [InlineData(MilestoneTypes.DefenseCommittee, 5)]
    public async Task Moi_hoi_dong_duoc_lap_voi_dung_thanh_phan_ma_moc_khai(string milestoneType, int memberCount)
    {
        _fixture.Dispose();
        _fixture = new SchedulingFixture(milestoneType);
        _fixture.WithFullAvailability();

        var result = await RunAsync();

        var expected = AcademicDefaults.ByMilestoneType[milestoneType].CouncilRoleCounts;

        result.IsFeasible.Should().BeTrue();
        result.Plan.Councils.Should().NotBeEmpty();

        foreach (var council in result.Plan.Councils)
        {
            council.Members.Should().HaveCount(memberCount);

            foreach (var (role, count) in expected)
            {
                council.Members.Count(m => m.CouncilRole == role).Should().Be(count);
            }
        }
    }

    [Fact]
    public async Task Nhom_chua_nop_tai_lieu_gi_VAN_duoc_xep_lich()
    {
        // FR-SCH-05 [v1.1] · trả lời Review 1: "ko nộp doc thì có xếp lịch ko". Fixture không tạo
        // một dòng Submissions nào, nên bài test này đúng là kịch bản "chưa nộp gì".
        _fixture.WithFullAvailability();

        _fixture.Db.Context.Submissions.Should().BeEmpty();

        var result = await RunAsync();

        result.IsFeasible.Should().BeTrue();
    }

    [Fact]
    public async Task Nhom_Suspended_khong_duoc_xep_va_khong_lam_lan_chay_vo_nghiem()
    {
        _fixture.WithFullAvailability();

        _fixture.Teams[0].Status = TeamStatuses.Suspended;
        await _fixture.Db.Context.SaveChangesAsync();

        var result = await RunAsync();

        result.IsFeasible.Should().BeTrue();
        result.Plan.Sessions.Should().HaveCount(_fixture.Teams.Count - 1);
        result.Plan.Sessions.Should().NotContain(s => s.TeamId == _fixture.Teams[0].Id);
    }

    [Fact]
    public async Task Nhom_chua_khai_slot_ranh_nao_thi_vo_nghiem_va_log_noi_RO_vi_sao()
    {
        // FR-SCH-05 · "giải thích được khi vô nghiệm".
        foreach (var lecturer in _fixture.Lecturers)
        {
            _fixture.Db.AddLecturerAvailability(lecturer.UserId, _fixture.SlotIds);
        }

        // Chỉ hai nhóm khai; nhóm thứ ba không khai gì.
        for (var i = 0; i < _fixture.Teams.Count - 1; i++)
        {
            _fixture.Db.AddTeamAvailability(
                _fixture.Teams[i].Id, _fixture.Leaders[i].UserId, _fixture.SlotIds);
        }

        var result = await RunAsync();

        result.IsFeasible.Should().BeFalse();
        result.Unscheduled.Should().ContainSingle()
            .Which.TeamId.Should().Be(_fixture.Teams[^1].Id);

        result.Unscheduled[0].Blockers.Should()
            .Contain(b => b.Constraint == HardConstraints.TeamAvailable);

        result.Log.Should().Contain($"Nhóm #{_fixture.Teams[^1].Id}");
        result.Log.Should().Contain(HardConstraints.TeamAvailable);
    }

    [Fact]
    public async Task Khong_du_giang_vien_ranh_thi_vo_nghiem_va_log_noi_vai_nao_thieu()
    {
        _fixture.Dispose();
        _fixture = new SchedulingFixture(lecturerCount: 2);
        _fixture.WithFullAvailability();

        // Mốc EligibilityCommittee cần 3 phản biện, chỉ có 2 giảng viên.
        var result = await RunAsync();

        result.IsFeasible.Should().BeFalse();
        result.Log.Should().Contain(HardConstraints.AllCouncilMembersAvailable);
    }

    [Fact]
    public async Task Moc_chua_khai_thanh_phan_hoi_dong_thi_log_chi_ro_phai_cau_hinh_truoc()
    {
        _fixture.WithFullAvailability();

        _fixture.Db.Context.RoundCouncilRoles.RemoveRange(
            _fixture.Db.Context.RoundCouncilRoles.Where(r => r.RoundId == _fixture.Round.Id));

        await _fixture.Db.Context.SaveChangesAsync();

        var result = await RunAsync();

        result.IsFeasible.Should().BeFalse();
        result.Log.Should().Contain("RoundCouncilRoles");
    }

    [Fact]
    public async Task Moc_chua_co_slot_nao_thi_log_chi_ro_phai_sinh_slot_truoc()
    {
        _fixture.Db.Context.TimeSlots.RemoveRange(
            _fixture.Db.Context.TimeSlots.Where(s => s.RoundId == _fixture.Round.Id));

        await _fixture.Db.Context.SaveChangesAsync();

        var result = await RunAsync();

        result.IsFeasible.Should().BeFalse();
        result.Log.Should().Contain("FR-SCH-02");
    }

    [Fact]
    public async Task GVHD_cua_mot_nhom_khong_bao_gio_bi_xep_vao_hoi_dong_cham_nhom_do()
    {
        // BR-02 qua ràng buộc H6, kiểm trên KẾT QUẢ của thuật toán chứ không chỉ trên hàm kiểm.
        _fixture.WithFullAvailability().WithSupervisor(teamIndex: 0, lecturerIndex: 0);

        var result = await RunAsync();

        result.IsFeasible.Should().BeTrue();

        var councilOfTeam0 = result.Plan.Sessions
            .First(s => s.TeamId == _fixture.Teams[0].Id).CouncilKey;

        result.Plan.Council(councilOfTeam0)!.Members
            .Should().NotContain(m => m.LecturerId == _fixture.Lecturers[0].UserId);
    }

    [Fact]
    public async Task Hai_lan_chay_cung_dau_vao_cho_cung_ket_qua()
    {
        // Lần chạy không tái lập được thì PM không so sánh được gì (FR-SCH-06).
        _fixture.WithFullAvailability();

        var first = await RunAsync();
        var second = await RunAsync();

        first.ObjectiveValue.Should().Be(second.ObjectiveValue);

        first.Plan.Sessions.Select(s => (s.CouncilKey, s.TimeSlotId, s.TeamId, s.Position))
            .Should().Equal(second.Plan.Sessions.Select(s => (s.CouncilKey, s.TimeSlotId, s.TeamId, s.Position)));
    }

    [Fact]
    public async Task Gia_tri_ham_muc_tieu_la_tong_PHAT_nen_cang_nho_cang_tot()
    {
        _fixture.WithFullAvailability();

        var withWeights = await RunAsync();
        var withoutWeights = await RunAsync(new SchedulingParameters(0, 0, 0, 0, 0, 0));

        withoutWeights.ObjectiveValue.Should().Be(0m);
        withWeights.ObjectiveValue.Should().BeGreaterThanOrEqualTo(0m);
    }

    [Fact]
    public async Task Tran_khoi_luong_cua_moc_duoc_ton_trong_trong_ket_qua()
    {
        _fixture.WithFullAvailability();

        _fixture.Round.MaxSessionsPerLecturer = 1;
        await _fixture.Db.Context.SaveChangesAsync();

        var result = await RunAsync();

        foreach (var lecturerId in result.Plan.Councils.SelectMany(c => c.Members).Select(m => m.LecturerId))
        {
            result.Plan.WorkloadOf(lecturerId).Should().BeLessThanOrEqualTo(1);
        }
    }

    [Fact]
    public async Task Mot_hoi_dong_nhan_toi_da_so_nhom_ma_moc_cho_phep()
    {
        _fixture.WithFullAvailability();

        _fixture.Round.TeamsPerCouncilSlot = 2;
        await _fixture.Db.Context.SaveChangesAsync();

        var result = await RunAsync();

        foreach (var group in result.Plan.Sessions.GroupBy(s => (s.CouncilKey, s.TimeSlotId)))
        {
            group.Should().HaveCountLessThanOrEqualTo(2);
        }
    }

    [Fact]
    public async Task Chinh_sach_AllNew_lam_thuat_toan_tranh_phan_bien_cu()
    {
        _fixture.Dispose();
        _fixture = new SchedulingFixture(reviewerPolicy: ReviewerPolicies.AllNew, lecturerCount: 8);
        _fixture.WithFullAvailability();

        // Mốc trước: giảng viên 0 phản biện nhóm 0.
        var previous = _fixture.Db.AddRound(
            _fixture.Term.Id,
            MilestoneTypes.ScopeReview,
            sequence: 1,
            frameworkId: _fixture.Db.AddFramework(MilestoneTypes.ScopeReview, "SE-PREV").Id,
            status: RoundStatuses.Closed);

        var previousSlots = _fixture.Db.AddTimeSlots(previous.Id, dayCount: 1, slotsPerDay: 1);

        var previousCouncil = _fixture.Db.AddCouncil(previous.Id, "P1-01", null,
            (_fixture.Lecturers[0].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[1].UserId, CouncilRoles.Reviewer));

        var previousCouncilSlot = _fixture.Db.AddCouncilSlot(previousCouncil.Id, previousSlots[0].Id);
        _fixture.Db.AddReviewSession(previous.Id, previousCouncilSlot.Id, _fixture.Teams[0].Id);

        var result = await RunAsync();

        result.IsFeasible.Should().BeTrue();

        var councilOfTeam0 = result.Plan.Sessions
            .First(s => s.TeamId == _fixture.Teams[0].Id).CouncilKey;

        result.Plan.Council(councilOfTeam0)!.ReviewerIds
            .Should().NotContain(_fixture.Lecturers[0].UserId);
    }

    public void Dispose() => _fixture.Dispose();
}
