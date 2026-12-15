using TriAssess.Application.Common.Options;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Academic.Queries;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.UnitTests.Academic;

/// <summary>
/// FR-ACD-03 · Tạo và sửa nhóm thủ công, FR-ACD-05 · Leader sửa mô tả đề tài, và LỚP 2 của NFR-05.
/// </summary>
/// <remarks>
/// Ba luật về thành phần nhóm được kiểm ở đây, và cả ba đều có hệ quả thật nếu sai: <b>BR-05</b>
/// (đúng một leader — không có leader thì không ai ghi được gì cho nhóm), <b>BR-13</b> (tối đa 2
/// GVHD, một người là chính), và <i>một sinh viên một nhóm mỗi kỳ</i> — luật duy nhất trong ba
/// luật này KHÔNG có ràng buộc database nào ép được.
/// </remarks>
public sealed class TeamManagementTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 9);

    private AssignmentGuard Guard() => new(_db.Context);
    private CreateTeamCommandHandler Create() => new(_db.Context, _clock, TestOptions.Academic());
    private UpdateTeamCommandHandler Update() => new(_db.Context, _clock, TestOptions.Academic());
    private ListTeamsQueryHandler List() => new(_db.Context);

    private UpdateTeamDescriptionCommandHandler UpdateDescription(int callerUserId) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId }, Guard());

    private static CreateTeamCommand NewTeam(
        int termId,
        string projectCode,
        IReadOnlyList<TeamMemberInput> members,
        IReadOnlyList<TeamSupervisorInput>? supervisors = null) =>
        new(termId, projectCode, $"Project {projectCode}", null, null, members, supervisors ?? []);

    // ── Tạo nhóm ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Tao_nhom_voi_dung_mot_leader_va_mot_GVHD_chinh()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var member = _db.AddStudent("member@fpt.edu.vn", "SE000002");
        var supervisor = _db.AddLecturer("gv@fpt.edu.vn", "LEC01");

        var team = await Create().Handle(
            NewTeam(term.Id, "fa26se121",
                [new TeamMemberInput(leader.UserId, true), new TeamMemberInput(member.UserId, false)],
                [new TeamSupervisorInput(supervisor.UserId, true)]),
            default);

        team.ProjectCode.Should().Be("FA26SE121", "mã đề tài là khoá nghiệp vụ nên chuẩn hoá chữ hoa");
        team.Status.Should().Be(TeamStatuses.Active);
        team.Members.Should().HaveCount(2);
        team.Members[0].IsLeader.Should().BeTrue("leader được sắp lên đầu");
        team.Supervisors.Should().ContainSingle().Which.IsPrimary.Should().BeTrue();
        team.ImportBatchId.Should().BeNull("nhóm PM tạo tay không thuộc lần import nào");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task Nhom_khong_co_dung_mot_leader_thi_bi_TEAM_LEADER_REQUIRED(int leaderCount)
    {
        var term = _db.AddTerm();
        var first = _db.AddStudent("a@fpt.edu.vn", "SE000001");
        var second = _db.AddStudent("b@fpt.edu.vn", "SE000002");

        var act = () => Create().Handle(
            NewTeam(term.Id, "FA26SE001",
            [
                new TeamMemberInput(first.UserId, leaderCount >= 1),
                new TeamMemberInput(second.UserId, leaderCount >= 2),
            ]),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.TeamLeaderRequired);
        error.Which.Extensions!["leaderCount"].Should().Be(leaderCount);
    }

    [Fact]
    public async Task Vuot_tran_hai_GVHD_thi_bi_TEAM_TOO_MANY_SUPERVISORS()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");

        var supervisors = new List<TeamSupervisorInput>();
        for (var index = 0; index < 3; index++)
        {
            var lecturer = _db.AddLecturer($"gv{index}@fpt.edu.vn", $"LEC{index}");
            supervisors.Add(new TeamSupervisorInput(lecturer.UserId, index == 0));
        }

        var act = () => Create().Handle(
            NewTeam(term.Id, "FA26SE001", [new TeamMemberInput(leader.UserId, true)], supervisors),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.TeamTooManySupervisors);
        error.Which.Extensions!["maxSupervisors"].Should().Be(new AcademicOptions().MaxSupervisorsPerTeam);
    }

    [Fact]
    public async Task Co_GVHD_ma_khong_chi_dinh_GVHD_chinh_thi_bi_tu_choi()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var supervisor = _db.AddLecturer("gv@fpt.edu.vn", "LEC01");

        var act = () => Create().Handle(
            NewTeam(term.Id, "FA26SE001",
                [new TeamMemberInput(leader.UserId, true)],
                [new TeamSupervisorInput(supervisor.UserId, false)]),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.TeamPrimarySupervisorRequired);
    }

    [Fact]
    public async Task Nhom_chua_co_GVHD_nao_la_hop_le()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");

        var team = await Create().Handle(
            NewTeam(term.Id, "FA26SE001", [new TeamMemberInput(leader.UserId, true)]), default);

        team.Supervisors.Should().BeEmpty("import nhóm có thể chạy trước khi phân công GVHD");
    }

    [Fact]
    public async Task Ma_de_tai_trung_trong_cung_ky_thi_bi_TEAM_PROJECT_CODE_TAKEN()
    {
        var term = _db.AddTerm();
        var first = _db.AddStudent("a@fpt.edu.vn", "SE000001");
        var second = _db.AddStudent("b@fpt.edu.vn", "SE000002");

        await Create().Handle(
            NewTeam(term.Id, "FA26SE001", [new TeamMemberInput(first.UserId, true)]), default);

        var act = () => Create().Handle(
            NewTeam(term.Id, "FA26SE001", [new TeamMemberInput(second.UserId, true)]), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.TeamProjectCodeTaken);
    }

    [Fact]
    public async Task Cung_ma_de_tai_o_hai_ky_khac_nhau_thi_khong_sao()
    {
        var first = _db.AddTerm("FA26");
        var second = _db.AddTerm("SP27");
        var a = _db.AddStudent("a@fpt.edu.vn", "SE000001");
        var b = _db.AddStudent("b@fpt.edu.vn", "SE000002");

        await Create().Handle(NewTeam(first.Id, "SE121", [new TeamMemberInput(a.UserId, true)]), default);
        await Create().Handle(NewTeam(second.Id, "SE121", [new TeamMemberInput(b.UserId, true)]), default);

        (await _db.Context.Teams.CountAsync(t => t.ProjectCode == "SE121")).Should().Be(2,
            "khoá nghiệp vụ là (kỳ, mã đề tài)");
    }

    [Fact]
    public async Task Mot_sinh_vien_chi_thuoc_mot_nhom_moi_ky()
    {
        var term = _db.AddTerm();
        var student = _db.AddStudent("sv@fpt.edu.vn", "SE000001");
        var other = _db.AddStudent("sv2@fpt.edu.vn", "SE000002");

        await Create().Handle(
            NewTeam(term.Id, "FA26SE001", [new TeamMemberInput(student.UserId, true)]), default);

        var act = () => Create().Handle(
            NewTeam(term.Id, "FA26SE002",
            [
                new TeamMemberInput(other.UserId, true),
                new TeamMemberInput(student.UserId, false),
            ]),
            default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.StudentAlreadyInTeam);
        error.Which.Extensions!["studentCode"].Should().Be("SE000001");
    }

    [Fact]
    public async Task Cung_mot_sinh_vien_o_hai_KY_khac_nhau_thi_duoc()
    {
        var first = _db.AddTerm("FA26");
        var second = _db.AddTerm("SP27");
        var student = _db.AddStudent("sv@fpt.edu.vn", "SE000001");

        await Create().Handle(
            NewTeam(first.Id, "FA26SE001", [new TeamMemberInput(student.UserId, true)]), default);

        var team = await Create().Handle(
            NewTeam(second.Id, "SP27SE001", [new TeamMemberInput(student.UserId, true)]), default);

        team.Members.Should().ContainSingle(
            "luật là một nhóm mỗi KỲ, không phải một nhóm trong cả quãng học");
    }

    [Fact]
    public async Task Sinh_vien_chua_co_ho_so_thi_NOT_FOUND()
    {
        var term = _db.AddTerm();

        var act = () => Create().Handle(
            NewTeam(term.Id, "FA26SE001", [new TeamMemberInput(999, true)]), default);

        await act.Should().ThrowAsync<NotFoundException>(
            "BR-06: tài khoản chỉ sinh ra từ import");
    }

    // ── Sửa nhóm ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Thay_tap_thanh_vien_giu_JoinedAt_cua_nguoi_khong_doi()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var oldMember = _db.AddStudent("old@fpt.edu.vn", "SE000002");
        var newMember = _db.AddStudent("new@fpt.edu.vn", "SE000003");

        var created = await Create().Handle(
            NewTeam(term.Id, "FA26SE001",
            [
                new TeamMemberInput(leader.UserId, true),
                new TeamMemberInput(oldMember.UserId, false),
            ]),
            default);

        var leaderJoinedAt = await _db.Context.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == created.Id && m.StudentId == leader.UserId)
            .Select(m => m.JoinedAt)
            .FirstAsync();

        _clock.Advance(TimeSpan.FromDays(3));

        var updated = await Update().Handle(
            new UpdateTeamCommand(created.Id, null, null, null,
            [
                new TeamMemberInput(leader.UserId, true),
                new TeamMemberInput(newMember.UserId, false),
            ],
            null),
            default);

        updated.Members.Select(m => m.StudentCode).Should().BeEquivalentTo(["SE000001", "SE000003"]);

        var leaderJoinedAtAfter = await _db.Context.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == created.Id && m.StudentId == leader.UserId)
            .Select(m => m.JoinedAt)
            .FirstAsync();

        leaderJoinedAtAfter.Should().Be(leaderJoinedAt, "gộp theo StudentId chứ không xoá rồi thêm");
    }

    [Fact]
    public async Task Doi_leader_sang_nguoi_khac_trong_nhom()
    {
        var term = _db.AddTerm();
        var first = _db.AddStudent("a@fpt.edu.vn", "SE000001");
        var second = _db.AddStudent("b@fpt.edu.vn", "SE000002");

        var created = await Create().Handle(
            NewTeam(term.Id, "FA26SE001",
            [
                new TeamMemberInput(first.UserId, true),
                new TeamMemberInput(second.UserId, false),
            ]),
            default);

        var updated = await Update().Handle(
            new UpdateTeamCommand(created.Id, null, null, null,
            [
                new TeamMemberInput(first.UserId, false),
                new TeamMemberInput(second.UserId, true),
            ],
            null),
            default);

        updated.Members.Single(m => m.StudentCode == "SE000002").IsLeader.Should().BeTrue();
        updated.Members.Single(m => m.StudentCode == "SE000001").IsLeader.Should().BeFalse();
    }

    [Fact]
    public async Task Moc_dau_tien_da_mo_dang_ky_thi_thanh_phan_nhom_bi_khoa_423()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        _db.AddRound(term.Id, frameworkId: framework.Id, status: RoundStatuses.SlotRegistration);

        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var team = _db.AddTeam(term.Id, leaderStudentId: leader.UserId);

        var act = () => Update().Handle(
            new UpdateTeamCommand(team.Id, "Tên mới", null, null, null, null), default);

        var error = await act.Should().ThrowAsync<LockedException>();
        error.Which.Code.Should().Be(ErrorCodes.TeamCompositionLocked);
        error.Which.StatusCode.Should().Be(423);
    }

    [Fact]
    public async Task Moi_moc_con_Draft_thi_thanh_phan_nhom_con_sua_duoc()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        _db.AddRound(term.Id, frameworkId: framework.Id);  // Draft

        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var team = _db.AddTeam(term.Id, leaderStudentId: leader.UserId);

        var updated = await Update().Handle(
            new UpdateTeamCommand(team.Id, "Tên mới", null, TeamStatuses.Suspended, null, null),
            default);

        updated.NameEn.Should().Be("Tên mới");
        updated.Status.Should().Be(TeamStatuses.Suspended);
    }

    // ── FR-ACD-05 · Mô tả đề tài: LỚP 2 của NFR-05 ─────────────────────────────

    [Fact]
    public async Task Leader_sua_duoc_mo_ta_de_tai_cua_nhom_minh()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var team = _db.AddTeam(term.Id, leaderStudentId: leader.UserId);

        var updated = await UpdateDescription(leader.UserId).Handle(
            new UpdateTeamDescriptionCommand(team.Id, "  Hệ thống đánh giá đồ án  "), default);

        updated.Description.Should().Be("Hệ thống đánh giá đồ án");
    }

    [Fact]
    public async Task Thanh_vien_khong_phai_leader_thi_bi_FORBIDDEN_ASSIGNMENT()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var member = _db.AddStudent("member@fpt.edu.vn", "SE000002");
        var team = _db.AddTeam(term.Id, leaderStudentId: leader.UserId);

        _db.Context.TeamMembers.Add(new TeamMember
        {
            TeamId = team.Id,
            StudentId = member.UserId,
            IsLeader = false,
            JoinedAt = TestDatabase.Now,
        });

        await _db.Context.SaveChangesAsync();

        var act = () => UpdateDescription(member.UserId).Handle(
            new UpdateTeamDescriptionCommand(team.Id, "thử sửa"), default);

        var error = await act.Should().ThrowAsync<ForbiddenException>();
        error.Which.Code.Should().Be(ErrorCodes.ForbiddenAssignment,
            "đúng role Student nhưng sai phân công — đây là LỚP 2 của NFR-05");
        error.Which.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task Leader_cua_nhom_KHAC_thi_cung_bi_FORBIDDEN_ASSIGNMENT()
    {
        var term = _db.AddTerm();
        var ourLeader = _db.AddStudent("ours@fpt.edu.vn", "SE000001");
        var otherLeader = _db.AddStudent("theirs@fpt.edu.vn", "SE000002");

        var ourTeam = _db.AddTeam(term.Id, "FA26SE001", ourLeader.UserId);
        _db.AddTeam(term.Id, "FA26SE002", otherLeader.UserId);

        var act = () => UpdateDescription(otherLeader.UserId).Handle(
            new UpdateTeamDescriptionCommand(ourTeam.Id, "sửa nhóm người khác"), default);

        var error = await act.Should().ThrowAsync<ForbiddenException>();
        error.Which.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Nhom_khong_ton_tai_thi_404_chu_khong_403()
    {
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");

        var act = () => UpdateDescription(leader.UserId).Handle(
            new UpdateTeamDescriptionCommand(404, "thử"), default);

        await act.Should().ThrowAsync<NotFoundException>(
            "nhóm không tồn tại thì không có phân công nào để kiểm");
    }

    [Fact]
    public async Task Mo_ta_de_tai_KHONG_bi_khoa_theo_trang_thai_moc()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        _db.AddRound(term.Id, frameworkId: framework.Id, status: RoundStatuses.Reviewing);

        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var team = _db.AddTeam(term.Id, leaderStudentId: leader.UserId);

        var updated = await UpdateDescription(leader.UserId).Handle(
            new UpdateTeamDescriptionCommand(team.Id, "làm rõ dần suốt kỳ"), default);

        updated.Description.Should().Be("làm rõ dần suốt kỳ",
            "cái bị khoá sau khi mở đăng ký là THÀNH PHẦN nhóm, không phải mô tả");
    }

    // ── Danh sách nhóm ─────────────────────────────────────────────────────────

    [Fact]
    public async Task Loc_duoc_nhom_thieu_leader_va_nhom_thieu_GVHD()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var orphan = _db.AddStudent("orphan@fpt.edu.vn", "SE000002");
        var supervisor = _db.AddLecturer("gv@fpt.edu.vn", "LEC01");

        _db.AddTeam(term.Id, "FA26SE001", leader.UserId, supervisor.UserId);
        var noLeader = _db.AddTeam(term.Id, "FA26SE002");

        _db.Context.TeamMembers.Add(new TeamMember
        {
            TeamId = noLeader.Id,
            StudentId = orphan.UserId,
            IsLeader = false,
            JoinedAt = TestDatabase.Now,
        });

        await _db.Context.SaveChangesAsync();

        var missingLeader = await List().Handle(
            new ListTeamsQuery(term.Id, null, null, true, null), default);

        missingLeader.Items.Select(t => t.ProjectCode).Should().Equal(["FA26SE002"]);
        missingLeader.Items[0].LeaderStudentCode.Should().BeNull();

        var missingSupervisor = await List().Handle(
            new ListTeamsQuery(term.Id, null, null, null, true), default);

        missingSupervisor.Items.Select(t => t.ProjectCode).Should().Equal(["FA26SE002"]);
    }

    [Fact]
    public async Task Danh_sach_nhom_dem_thanh_vien_va_GVHD_va_bao_ma_leader()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var supervisor = _db.AddLecturer("gv@fpt.edu.vn", "LEC01");
        _db.AddTeam(term.Id, "FA26SE001", leader.UserId, supervisor.UserId);

        var page = await List().Handle(new ListTeamsQuery(term.Id, null, null, null, null), default);

        var item = page.Items.Should().ContainSingle().Subject;
        item.MemberCount.Should().Be(1);
        item.SupervisorCount.Should().Be(1);
        item.LeaderStudentCode.Should().Be("SE000001");
    }

    // ── Assignment guard ───────────────────────────────────────────────────────

    [Fact]
    public async Task Guard_tra_dung_nhom_cua_sinh_vien_va_nhom_GVHD_phu_trach()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var supervisor = _db.AddLecturer("gv@fpt.edu.vn", "LEC01");
        var team = _db.AddTeam(term.Id, "FA26SE001", leader.UserId, supervisor.UserId);

        var studentAssignments = await Guard().GetAssignmentsAsync(leader.UserId, default);

        studentAssignments.Teams.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new
            {
                TeamId = team.Id,
                ProjectCode = "FA26SE001",
                TermId = term.Id,
                IsLeader = true,
            });

        studentAssignments.SupervisedTeams.Should().BeEmpty();
        studentAssignments.CouncilMemberships.Should().BeEmpty("CouncilMembers thuộc module SCH");

        var lecturerAssignments = await Guard().GetAssignmentsAsync(supervisor.UserId, default);

        lecturerAssignments.SupervisedTeams.Should().ContainSingle()
            .Which.IsPrimary.Should().BeTrue();

        lecturerAssignments.Teams.Should().BeEmpty();
    }

    [Fact]
    public async Task Guard_tra_ba_mang_rong_cho_nguoi_chua_co_phan_cong_nao()
    {
        var user = _db.AddUser("nobody@fpt.edu.vn");

        var assignments = await Guard().GetAssignmentsAsync(user.Id, default);

        assignments.Teams.Should().BeEmpty();
        assignments.SupervisedTeams.Should().BeEmpty();
        assignments.CouncilMemberships.Should().BeEmpty();
    }

    [Fact]
    public async Task Guard_phan_biet_leader_thanh_vien_va_GVHD()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var supervisor = _db.AddLecturer("gv@fpt.edu.vn", "LEC01");
        var team = _db.AddTeam(term.Id, "FA26SE001", leader.UserId, supervisor.UserId);

        var guard = Guard();

        (await guard.IsTeamLeaderAsync(leader.UserId, team.Id, default)).Should().BeTrue();
        (await guard.IsTeamMemberAsync(leader.UserId, team.Id, default)).Should().BeTrue();
        (await guard.IsTeamSupervisorAsync(leader.UserId, team.Id, default)).Should().BeFalse();

        (await guard.IsTeamSupervisorAsync(supervisor.UserId, team.Id, default)).Should().BeTrue();
        (await guard.IsTeamLeaderAsync(supervisor.UserId, team.Id, default)).Should().BeFalse();
    }

    public void Dispose() => _db.Dispose();
}
