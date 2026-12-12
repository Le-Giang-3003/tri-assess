using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Scheduling;

/// <summary>
/// NFR-05 lớp 2 · Phần <c>CouncilMembers</c> của <c>IAssignmentGuard</c>, nay đã có dữ liệu thật
/// vì module SCH tạo ra bảng đó.
/// </summary>
/// <remarks>
/// Hai thứ được kiểm ở đây là nền của MỌI endpoint của OBS và TRI: <c>assignments</c> ở
/// <c>/auth/me</c> (thứ frontend dùng để vẽ giao diện) và
/// <c>EnsureCouncilMemberOfSessionAsync</c> (thứ backend dùng để chặn). Hai bên phải đọc cùng một
/// nguồn, nếu không thì giao diện và phân quyền sẽ lệch nhau.
/// </remarks>
public sealed class CouncilAssignmentGuardTests : IDisposable
{
    private readonly SchedulingFixture _fixture = new();

    private AssignmentGuard Guard() => new(_fixture.Db.Context);

    private (Council Council, ReviewSession Session) ScheduleOneTeam()
    {
        var council = _fixture.Db.AddCouncil(_fixture.Round.Id, "C5-01", null,
            (_fixture.Lecturers[0].UserId, CouncilRoles.Chair),
            (_fixture.Lecturers[1].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[2].UserId, CouncilRoles.Secretary));

        var councilSlot = _fixture.Db.AddCouncilSlot(council.Id, _fixture.Slots[0].Id);

        var session = _fixture.Db.AddReviewSession(
            _fixture.Round.Id, councilSlot.Id, _fixture.Teams[0].Id);

        return (council, session);
    }

    [Fact]
    public async Task Phan_cong_hoi_dong_nay_mang_du_lieu_THAT()
    {
        var (council, session) = ScheduleOneTeam();

        var assignments = await Guard().GetAssignmentsAsync(_fixture.Lecturers[0].UserId, default);

        var membership = assignments.CouncilMemberships.Should().ContainSingle().Subject;

        membership.CouncilId.Should().Be(council.Id);
        membership.RoundId.Should().Be(_fixture.Round.Id);
        membership.CouncilRole.Should().Be(CouncilRoles.Chair);
        membership.MilestoneType.Should().Be(MilestoneTypes.EligibilityCommittee);
        // Council 1.1 ra kết quả bằng MỨC TRẦN, không bằng ma trận điểm (SRS §5.5.1) — đây là field
        // mà frontend đọc để biết màn hình buổi hội đồng hiện tab nào.
        membership.OutcomeMode.Should().Be(OutcomeModes.ClaimCeiling);

        var sessionDto = membership.Sessions.Should().ContainSingle().Subject;

        sessionDto.SessionId.Should().Be(session.Id);
        sessionDto.TeamId.Should().Be(_fixture.Teams[0].Id);
        sessionDto.ProjectCode.Should().Be(_fixture.Teams[0].ProjectCode);

        // Chưa khoá đánh giá → frontend ẩn mọi tab Industry (BR-31).
        sessionDto.JudgmentLockedAt.Should().BeNull();
    }

    [Fact]
    public async Task Nguoi_khong_o_hoi_dong_nao_co_danh_sach_phan_cong_hoi_dong_rong()
    {
        ScheduleOneTeam();

        var assignments = await Guard().GetAssignmentsAsync(_fixture.Lecturers[5].UserId, default);

        assignments.CouncilMemberships.Should().BeEmpty();
    }

    [Fact]
    public async Task Vai_hoi_dong_cua_mot_luot_duoc_tra_dung()
    {
        var (_, session) = ScheduleOneTeam();

        (await Guard().GetCouncilRoleForSessionAsync(_fixture.Lecturers[0].UserId, session.Id, default))
            .Should().Be(CouncilRoles.Chair);

        (await Guard().GetCouncilRoleForSessionAsync(_fixture.Lecturers[2].UserId, session.Id, default))
            .Should().Be(CouncilRoles.Secretary);

        (await Guard().GetCouncilRoleForSessionAsync(_fixture.Lecturers[5].UserId, session.Id, default))
            .Should().BeNull();
    }

    [Fact]
    public async Task Thanh_vien_hoi_dong_cua_luot_duoc_cho_qua_va_nhan_lai_VAI_cua_minh()
    {
        var (_, session) = ScheduleOneTeam();

        var role = await Guard().EnsureCouncilMemberOfSessionAsync(
            _fixture.Lecturers[1].UserId, session.Id, default);

        role.Should().Be(CouncilRoles.Reviewer);
    }

    [Fact]
    public async Task Nguoi_ngoai_hoi_dong_bi_chan_voi_ma_FORBIDDEN_ASSIGNMENT()
    {
        // Lớp 2 của NFR-05 có mã lỗi RIÊNG, khác lớp 1 (FORBIDDEN_ROLE) — và NFR-05 đòi test cả
        // case allow lẫn case deny.
        var (_, session) = ScheduleOneTeam();

        var act = () => Guard().EnsureCouncilMemberOfSessionAsync(
            _fixture.Lecturers[5].UserId, session.Id, default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Vai_cua_mot_luot_KHAC_khong_bi_lan_sang()
    {
        ScheduleOneTeam();

        var otherCouncil = _fixture.Db.AddCouncil(_fixture.Round.Id, "C5-02", null,
            (_fixture.Lecturers[3].UserId, CouncilRoles.Chair),
            (_fixture.Lecturers[4].UserId, CouncilRoles.Reviewer),
            (_fixture.Lecturers[5].UserId, CouncilRoles.Secretary));

        var otherSlot = _fixture.Db.AddCouncilSlot(otherCouncil.Id, _fixture.Slots[1].Id);

        var otherSession = _fixture.Db.AddReviewSession(
            _fixture.Round.Id, otherSlot.Id, _fixture.Teams[1].Id);

        (await Guard().GetCouncilRoleForSessionAsync(
            _fixture.Lecturers[0].UserId, otherSession.Id, default)).Should().BeNull();

        (await Guard().GetCouncilRoleForSessionAsync(
            _fixture.Lecturers[3].UserId, otherSession.Id, default)).Should().Be(CouncilRoles.Chair);
    }

    public void Dispose() => _fixture.Dispose();
}
