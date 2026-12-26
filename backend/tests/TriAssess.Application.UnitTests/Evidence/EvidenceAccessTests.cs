using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Commands;
using TriAssess.Application.Evidence.Queries;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Evidence;

/// <summary>
/// <c>BR-24</c> và <c>FR-EVD-07</c> · Ai được đọc bộ minh chứng, và việc đăng ký repository GitHub.
/// </summary>
/// <remarks>
/// BR-24 có một nhánh rất dễ viết sai: <b>thành viên hội đồng bị chặn tới khi bộ được niêm
/// phong</b>. Lý do nghiệp vụ là BR-24 cộng BR-19 — hội đồng chấm trên một bộ cố định, nên cho họ
/// xem bản nháp sẽ khiến họ đánh giá một thứ khác với thứ được niêm phong.
/// </remarks>
public sealed class EvidenceAccessTests : IDisposable
{
    private EvidenceFixture _fixture = new();

    private Task<Application.Evidence.Common.SubmissionDto> ReadAsync() =>
        _fixture.GetSubmission().Handle(
            new GetSubmissionQuery(_fixture.Round.Id, _fixture.Team.Id), default);

    // ── BR-24 · đường đọc ───────────────────────────────────────────────────────

    [Fact]
    public async Task Leader_va_thanh_vien_nhom_doc_duoc_ban_NHAP()
    {
        _fixture.AsLeader();
        (await ReadAsync()).Status.Should().Be(SubmissionStatuses.Draft);

        _fixture.AsMember();
        (await ReadAsync()).Status.Should().Be(SubmissionStatuses.Draft);
    }

    [Fact]
    public async Task GVHD_doc_duoc_ban_NHAP()
    {
        // BR-24 · GVHD phải thấy bản nháp để hướng dẫn — đó là nửa đầu của quy tắc.
        _fixture.AsSupervisor();

        (await ReadAsync()).Status.Should().Be(SubmissionStatuses.Draft);
    }

    [Fact]
    public async Task Program_Manager_khong_co_phan_cong_thi_khong_doc_duoc_bo_nao()
    {
        // SCR-53, FR-EVD-02 · PM không gắn với nhóm nào nên không xem tài liệu của nhóm.
        _fixture.AsProgramManager();

        var act = ReadAsync;

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Program_Manager_kiem_GVHD_van_doc_duoc_bo_cua_nhom_minh()
    {
        _fixture.AsSupervisor();
        _fixture.CurrentUser.Roles = [RoleNames.ProgramManager, RoleNames.Lecturer];

        (await ReadAsync()).TeamId.Should().Be(_fixture.Team.Id);
    }

    [Fact]
    public async Task Thanh_vien_hoi_dong_bi_CHAN_khi_bo_chua_niem_phong()
    {
        // Nửa sau của BR-24, và là nhánh dễ làm sai nhất.
        _fixture.WithCouncilForTeam().AsCouncilMember();

        var act = ReadAsync;

        var error = (await act.Should().ThrowAsync<ForbiddenException>()).Which;

        error.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
        error.Detail.Should().Contain("BR-24");
    }

    [Fact]
    public async Task Thanh_vien_hoi_dong_doc_duoc_SAU_khi_niem_phong()
    {
        _fixture.Dispose();
        _fixture = new EvidenceFixture(submissionStatus: SubmissionStatuses.Sealed);
        _fixture.WithCouncilForTeam().AsCouncilMember();

        (await ReadAsync()).Status.Should().Be(SubmissionStatuses.Sealed);
    }

    [Fact]
    public async Task Nguoi_khong_lien_quan_nhan_404_chu_khong_403()
    {
        // 403 cho người CÓ liên quan nhưng chưa đến lượt xem; 404 cho người không liên quan gì —
        // id là số tuần tự đoán được nên 403 ở đó là rò rỉ sự tồn tại (CLAUDE.md §3.5).
        _fixture.AsOutsider();

        await ((Func<Task>)(() => ReadAsync())).Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Giang_vien_khong_phai_GVHD_cung_khong_o_hoi_dong_nhan_404()
    {
        _fixture.CurrentUser.UserId = _fixture.Reviewer.UserId;
        _fixture.CurrentUser.Roles = [RoleNames.Lecturer];

        await ((Func<Task>)(() => ReadAsync())).Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Hoi_dong_cua_nhom_KHAC_khong_doc_duoc_bo_nay()
    {
        _fixture.Dispose();
        _fixture = new EvidenceFixture(submissionStatus: SubmissionStatuses.Sealed);

        var otherLeader = _fixture.Db.AddStudent("leaderkhac@fpt.edu.vn");
        var otherTeam = _fixture.Db.AddTeam(
            _fixture.Term.Id, "FA26SE888", leaderStudentId: otherLeader.UserId);

        var slots = _fixture.Db.AddTimeSlots(_fixture.Round.Id, dayCount: 1, slotsPerDay: 1);

        var council = _fixture.Db.AddCouncil(_fixture.Round.Id, "C3-09", null,
            (_fixture.Reviewer.UserId, CouncilRoles.Reviewer));

        var councilSlot = _fixture.Db.AddCouncilSlot(council.Id, slots[0].Id);
        _fixture.Db.AddReviewSession(_fixture.Round.Id, councilSlot.Id, otherTeam.Id);

        _fixture.AsCouncilMember();

        await ((Func<Task>)(() => ReadAsync())).Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Tai_xuong_cung_chiu_BR_24()
    {
        // Đường tải xuống không được là lối tránh phân quyền của đường đọc.
        _fixture.Db.AddArtifact(_fixture.Submission.Id, _fixture.Leader.UserId);
        _fixture.WithCouncilForTeam().AsCouncilMember();

        var artifactId = await _fixture.Db.Context.SubmissionArtifacts
            .Select(a => a.Id)
            .FirstAsync();

        var act = () => _fixture.Download().Handle(new DownloadArtifactQuery(artifactId), default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    // ── FR-EVD-07 · repository GitHub ───────────────────────────────────────────

    [Fact]
    public async Task Leader_dang_ky_duoc_repository_va_he_thong_KIEM_quyen_truy_cap()
    {
        _fixture.AsLeader();
        _fixture.GitHub.AccessResult = GitHubAccessResult.Accessible("develop", false);

        var result = await _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "fa26se121/triassess", null),
            default);

        result.Owner.Should().Be("fa26se121");
        result.Name.Should().Be("triassess");
        result.FullName.Should().Be("fa26se121/triassess");
        result.DefaultBranch.Should().Be("develop");
        result.IsActive.Should().BeTrue();
        _fixture.GitHub.CheckAccessCallCount.Should().Be(1);
    }

    [Theory]
    [InlineData("fa26se121/triassess")]
    [InlineData("https://github.com/fa26se121/triassess")]
    [InlineData("https://github.com/fa26se121/triassess.git")]
    [InlineData("https://github.com/fa26se121/triassess/tree/main")]
    public async Task Nhan_moi_dang_duong_dan_ma_nguoi_ta_thuc_su_dan(string input)
    {
        _fixture.AsLeader();

        var result = await _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, input, null), default);

        result.FullName.Should().Be("fa26se121/triassess");
    }

    [Theory]
    [InlineData("khong-co-dau-gach-cheo")]
    [InlineData("https://gitlab.com/owner/name")]
    [InlineData("")]
    public async Task Duong_dan_khong_doc_duoc_bi_tu_choi_voi_ma_rieng(string input)
    {
        _fixture.AsLeader();

        var act = () => _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, input, null), default);

        (await act.Should().ThrowAsync<BadRequestException>())
            .Which.Code.Should().Be(ErrorCodes.RepositoryUrlInvalid);
    }

    [Fact]
    public async Task Repository_khong_truy_cap_duoc_bi_tu_choi()
    {
        _fixture.AsLeader();
        _fixture.GitHub.AccessResult = GitHubAccessResult.NotAccessible;

        var act = () => _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "ai/do", null), default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.RepositoryNotAccessible);
    }

    [Fact]
    public async Task GitHub_loi_cho_ra_503_chu_khong_phai_tu_choi_repository()
    {
        // Hai kết quả khác nhau dẫn tới hai việc khác nhau cho nhóm: một bên phải sửa đường dẫn
        // hoặc cấp quyền, bên kia chỉ cần thử lại sau.
        _fixture.AsLeader();
        _fixture.GitHub.AccessResult = GitHubAccessResult.Unavailable;

        var act = () => _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "fa26se121/triassess", null),
            default);

        var error = (await act.Should().ThrowAsync<ExternalServiceException>()).Which;

        error.StatusCode.Should().Be(503);
        error.Code.Should().Be(ErrorCodes.DependencyUnavailable);
    }

    [Fact]
    public async Task Dang_ky_lan_nua_thi_ban_cu_bi_VO_HIEU_HOA_chu_khong_bi_xoa()
    {
        // Những commit đã dùng để chấm ở mốc trước phải còn truy được.
        _fixture.AsLeader();

        await _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "fa26se121/cu", null), default);

        var result = await _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "fa26se121/moi", null), default);

        result.Name.Should().Be("moi");

        var all = await _fixture.Db.Context.TeamRepositories
            .Where(r => r.TeamId == _fixture.Team.Id)
            .ToListAsync();

        all.Should().HaveCount(2);
        all.Count(r => r.IsActive).Should().Be(1);
        all.Single(r => r.Name == "cu").IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Dang_ky_lai_CHINH_repository_cu_thi_bat_lai_no_chu_khong_them_dong_moi()
    {
        // Khoá nghiệp vụ là (provider, owner, name) nên thêm dòng mới sẽ vi phạm unique index.
        _fixture.AsLeader();

        await _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "fa26se121/triassess", null), default);

        await _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "fa26se121/khac", null), default);

        var result = await _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "fa26se121/triassess", "main"), default);

        result.IsActive.Should().BeTrue();

        (await _fixture.Db.Context.TeamRepositories.CountAsync(r => r.TeamId == _fixture.Team.Id))
            .Should().Be(2);
    }

    [Theory]
    [InlineData("main", true)]
    [InlineData("develop", false)]
    public async Task Doi_nhanh_thi_dong_bo_lai_tu_dau_con_giu_nhanh_thi_khong(string branch, bool keepsCursor)
    {
        _fixture.AsLeader();

        await _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "fa26se121/triassess", "main"), default);

        var stored = await _fixture.Db.Context.TeamRepositories.SingleAsync(r => r.TeamId == _fixture.Team.Id);
        stored.LastSyncedAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        await _fixture.Db.Context.SaveChangesAsync();

        var result = await _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "fa26se121/triassess", branch), default);

        result.LastSyncedAt.HasValue.Should().Be(keepsCursor);
    }

    [Fact]
    public async Task Repository_cua_nhom_KHAC_bi_tu_choi_va_KHONG_noi_la_nhom_nao()
    {
        // Cùng lý do với GITHUB_USERNAME_TAKEN của FR-USR-04: nói ra tên nhóm kia là tiết lộ dữ
        // liệu của họ cho một người không liên quan.
        var otherLeader = _fixture.Db.AddStudent("leaderkhac@fpt.edu.vn");
        var otherTeam = _fixture.Db.AddTeam(
            _fixture.Term.Id, "FA26SE777", leaderStudentId: otherLeader.UserId);

        _fixture.Db.AddTeamRepository(otherTeam.Id, otherLeader.UserId, "nhomkhac", "duan");

        _fixture.AsLeader();

        var act = () => _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "nhomkhac/duan", null), default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;

        error.Code.Should().Be(ErrorCodes.RepositoryTakenByAnotherTeam);
        error.Detail.Should().NotContain("FA26SE777");
    }

    [Fact]
    public async Task Thanh_vien_thuong_KHONG_dang_ky_duoc_repository()
    {
        _fixture.AsMember();

        var act = () => _fixture.RegisterRepository().Handle(
            new RegisterTeamRepositoryCommand(_fixture.Team.Id, "fa26se121/triassess", null), default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Nhom_chua_khai_repository_thi_tra_null_chu_khong_404()
    {
        // "Chưa khai" là một trạng thái bình thường mà frontend phải vẽ được.
        _fixture.AsLeader();

        (await _fixture.GetRepository().Handle(
            new GetTeamRepositoryQuery(_fixture.Team.Id), default)).Should().BeNull();
    }

    [Fact]
    public async Task Doc_repository_cua_mot_nhom_khong_ton_tai_tra_404()
    {
        _fixture.AsProgramManager();

        var act = () => _fixture.GetRepository().Handle(new GetTeamRepositoryQuery(9999), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Nguoi_ngoai_nhom_khong_doc_duoc_repository_cua_nhom()
    {
        _fixture.Db.AddTeamRepository(_fixture.Team.Id, _fixture.Leader.UserId);
        _fixture.AsOutsider();

        var act = () => _fixture.GetRepository().Handle(
            new GetTeamRepositoryQuery(_fixture.Team.Id), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    public void Dispose() => _fixture.Dispose();
}
