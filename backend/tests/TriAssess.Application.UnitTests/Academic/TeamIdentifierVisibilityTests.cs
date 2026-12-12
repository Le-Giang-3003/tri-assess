using TriAssess.Application.Academic.Common;
using TriAssess.Application.Academic.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Academic;

/// <summary>
/// FR-ACD-03 · LỚP 2 của NFR-05 cho <c>GET /teams/{id}</c>: ai được thấy mã sinh viên, mã giảng
/// viên và email của một nhóm.
/// </summary>
/// <remarks>
/// <para>
/// Endpoint mở cho mọi người đăng nhập và <b>vẫn trả 200</b> cho người ngoài — nên phép kiểm ở đây
/// không phải "có ném 403 không" mà là "ba field định danh có về <c>null</c> không". Một bug ở
/// đây không làm test nào khác đỏ: nó chỉ làm endpoint xuất được danh bạ của cả trường, vì id nhóm
/// là số tuần tự.
/// </para>
/// <para>
/// Bốn nhánh cho phép được kiểm riêng vì chúng không suy ra được từ nhau (role toàn hệ thống ·
/// thành viên nhóm · GVHD của nhóm · hội đồng của nhóm), và mỗi nhánh có một case deny đi kèm.
/// </para>
/// </remarks>
public sealed class TeamIdentifierVisibilityTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private GetTeamQueryHandler Handler(int? callerUserId, params string[] roles) =>
        new(_db.Context, new TeamIdentifierVisibility(
            _db.Context,
            new FakeCurrentUser { UserId = callerUserId, Roles = roles },
            new AssignmentGuard(_db.Context)));

    private (Team Team, Student Leader, Student Member, Lecturer Supervisor) Fixture()
    {
        var term = _db.AddTerm();
        var leader = _db.AddStudent("vis-leader@fpt.edu.vn", "SE000001");
        var member = _db.AddStudent("vis-member@fpt.edu.vn", "SE000002");
        var supervisor = _db.AddLecturer("vis-gv@fpt.edu.vn", "LEC01");

        var team = _db.AddTeam(term.Id, "VIS26SE001", leader.UserId, supervisor.UserId);

        team.Members.Add(new TeamMember { StudentId = member.UserId, IsLeader = false, JoinedAt = TestDatabase.Now });
        _db.Context.SaveChanges();

        return (team, leader, member, supervisor);
    }

    // ── Được thấy ───────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(RoleNames.ProgramManager)]
    [InlineData(RoleNames.Admin)]
    public async Task PM_va_Admin_thay_ma_va_email(string role)
    {
        var f = Fixture();
        var outsider = _db.AddUser("vis-pm@fpt.edu.vn");

        var team = await Handler(outsider.Id, role).Handle(new GetTeamQuery(f.Team.Id), default);

        team.Members.Should().AllSatisfy(m =>
        {
            m.StudentCode.Should().NotBeNull();
            m.Email.Should().NotBeNull();
        });

        team.Supervisors.Should().ContainSingle().Which.LecturerCode.Should().NotBeNull();
    }

    [Fact]
    public async Task Thanh_vien_thuong_cua_nhom_thay_ma_va_email()
    {
        var f = Fixture();

        var team = await Handler(f.Member.UserId, RoleNames.Student)
            .Handle(new GetTeamQuery(f.Team.Id), default);

        team.Members.Should().AllSatisfy(m => m.Email.Should().NotBeNull(
            "FR-ACD-03 là đường ĐỌC — mọi thành viên, không chỉ leader"));
    }

    [Fact]
    public async Task GVHD_cua_nhom_thay_ma_va_email()
    {
        var f = Fixture();

        var team = await Handler(f.Supervisor.UserId, RoleNames.Lecturer)
            .Handle(new GetTeamQuery(f.Team.Id), default);

        team.Members.Should().AllSatisfy(m => m.StudentCode.Should().NotBeNull());
    }

    [Fact]
    public async Task Thanh_vien_hoi_dong_cua_nhom_thay_ma_va_email_KHONG_doi_khoa_danh_gia()
    {
        var f = Fixture();
        var reviewer = _db.AddLecturer("vis-rev@fpt.edu.vn", "LEC02");

        var round = _db.AddRound(f.Team.TermId, frameworkId: _db.AddFramework().Id);
        var slots = _db.AddTimeSlots(round.Id);
        var council = _db.AddCouncil(round.Id, "C1-01", null, (reviewer.UserId, CouncilRoles.Reviewer));
        var councilSlot = _db.AddCouncilSlot(council.Id, slots[0].Id);

        _db.AddReviewSession(round.Id, councilSlot.Id, f.Team.Id);

        var team = await Handler(reviewer.UserId, RoleNames.Lecturer)
            .Handle(new GetTeamQuery(f.Team.Id), default);

        team.Members.Should().AllSatisfy(m => m.Email.Should().NotBeNull(
            "mã và email không phải chứng cứ tool nên BR-31 không áp — hội đồng cần liên hệ được "
            + "với nhóm mình chấm trước buổi"));
    }

    // ── Bị che ──────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Sinh_vien_nhom_khac_khong_thay_ma_va_email_nhung_van_thay_de_tai()
    {
        var f = Fixture();
        var outsider = _db.AddStudent("vis-outsider@fpt.edu.vn", "SE000009");

        var team = await Handler(outsider.UserId, RoleNames.Student)
            .Handle(new GetTeamQuery(f.Team.Id), default);

        team.ProjectCode.Should().Be("VIS26SE001", "hợp đồng `any` của docs/api/acd.md không đổi");
        team.Members.Should().HaveCount(2);

        team.Members.Should().AllSatisfy(m =>
        {
            m.StudentCode.Should().BeNull();
            m.Email.Should().BeNull();
            m.FullName.Should().NotBeNullOrWhiteSpace("tên KHÔNG bị che — xem ghi chú của service");
        });

        team.Supervisors.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { LecturerCode = (string?)null, Email = (string?)null });
    }

    [Fact]
    public async Task Giang_vien_khong_huong_dan_nhom_khong_thay_ma_va_email()
    {
        var f = Fixture();
        var other = _db.AddLecturer("vis-gv-khac@fpt.edu.vn", "LEC03");

        var team = await Handler(other.UserId, RoleNames.Lecturer)
            .Handle(new GetTeamQuery(f.Team.Id), default);

        team.Members.Should().AllSatisfy(m => m.Email.Should().BeNull(
            "role Lecturer là LỚP 1; 'GVHD của chính nhóm này' mới là LỚP 2"));
    }

    [Fact]
    public async Task Hoi_dong_cua_luot_da_huy_khong_thay_ma_va_email()
    {
        var f = Fixture();
        var reviewer = _db.AddLecturer("vis-rev-huy@fpt.edu.vn", "LEC04");

        var round = _db.AddRound(f.Team.TermId, frameworkId: _db.AddFramework().Id);
        var slots = _db.AddTimeSlots(round.Id);
        var council = _db.AddCouncil(round.Id, "C1-02", null, (reviewer.UserId, CouncilRoles.Reviewer));
        var councilSlot = _db.AddCouncilSlot(council.Id, slots[0].Id);

        _db.AddReviewSession(
            round.Id, councilSlot.Id, f.Team.Id, status: ReviewSessionStatuses.Cancelled);

        var team = await Handler(reviewer.UserId, RoleNames.Lecturer)
            .Handle(new GetTeamQuery(f.Team.Id), default);

        team.Members.Should().AllSatisfy(m => m.Email.Should().BeNull(
            "lượt đã Cancelled thì hội đồng đó chưa từng họp"));
    }

    public void Dispose() => _db.Dispose();
}
