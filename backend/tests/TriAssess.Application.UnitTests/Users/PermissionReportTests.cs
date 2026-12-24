using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.PermissionReports.Common;
using TriAssess.Application.UnitTests.Scheduling;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.SystemConfig;
using TriAssess.Infrastructure.Reports;

namespace TriAssess.Application.UnitTests.Users;

/// <summary>
/// FR-USR-06 · Báo cáo phân quyền: bốn mục kiểm tra xung đột, phạm vi lọc, và job xuất file.
/// </summary>
/// <remarks>
/// Mỗi mục kiểm tra có test cả nhánh BẮT được lẫn nhánh KHÔNG báo nhầm — một báo cáo kêu sai thì PM
/// sẽ thôi đọc nó, và BR-02 bị vi phạm thật sẽ lọt qua.
/// </remarks>
public sealed class PermissionReportTests : IDisposable
{
    private readonly SchedulingFixture _fixture = new();

    private PermissionReportBuilder Builder() => new(_fixture.Db.Context);

    private PermissionReportFilter RoundScope => new(null, _fixture.Round.Id, null, null);

    /// <summary>Hội đồng đủ ba phản biện (giảng viên 0, 1, 2) chấm nhóm 0.</summary>
    private (Council Council, ReviewSession Session) ScheduleTeam(
        int teamIndex = 0,
        string code = "C5-01",
        params (int LecturerIndex, string Role)[] members)
    {
        if (members.Length == 0)
        {
            members = [(0, CouncilRoles.Reviewer), (1, CouncilRoles.Reviewer), (2, CouncilRoles.Reviewer)];
        }

        var council = _fixture.Db.AddCouncil(_fixture.Round.Id, code, null,
            members.Select(m => (_fixture.Lecturers[m.LecturerIndex].UserId, m.Role)).ToArray());

        var councilSlot = _fixture.Db.AddCouncilSlot(council.Id, _fixture.Slots[teamIndex].Id);
        var session = _fixture.Db.AddReviewSession(_fixture.Round.Id, councilSlot.Id, _fixture.Teams[teamIndex].Id);

        return (council, session);
    }

    private void Deactivate(int userId)
    {
        _fixture.Db.Context.Users.First(u => u.Id == userId).IsActive = false;
        _fixture.Db.Context.SaveChanges();
    }

    // ── Mục kiểm tra xung đột ────────────────────────────────────────────────────

    [Fact]
    public async Task Lich_dung_cau_hinh_khong_co_xung_dot_nao()
    {
        ScheduleTeam();

        (await Builder().BuildConflictsAsync(RoundScope, default)).Should().BeEmpty();
    }

    [Fact]
    public async Task GVHD_ngoi_hoi_dong_cham_nhom_minh_bi_bao_vi_pham_BR_02()
    {
        _fixture.WithSupervisor(teamIndex: 0, lecturerIndex: 1);
        ScheduleTeam();

        var conflict = (await Builder().BuildConflictsAsync(RoundScope, default)).Should().ContainSingle().Subject;

        conflict.Type.Should().Be(PermissionConflictTypes.SupervisorOnOwnCouncil);
        conflict.UserId.Should().Be(_fixture.Lecturers[1].UserId);
        conflict.TeamId.Should().Be(_fixture.Teams[0].Id);
        conflict.CouncilRole.Should().Be(CouncilRoles.Reviewer);
        conflict.Detail.Should().Contain("BR-02");
    }

    [Fact]
    public async Task GVHD_cua_nhom_KHAC_trong_cung_hoi_dong_khong_bi_bao()
    {
        // Giảng viên 1 hướng dẫn nhóm 1, nhưng hội đồng chỉ chấm nhóm 0 — hợp lệ.
        _fixture.WithSupervisor(teamIndex: 1, lecturerIndex: 1);
        ScheduleTeam();

        (await Builder().BuildConflictsAsync(RoundScope, default)).Should().BeEmpty();
    }

    [Fact]
    public async Task Luot_da_huy_khong_tinh_vao_BR_02()
    {
        _fixture.WithSupervisor(teamIndex: 0, lecturerIndex: 1);
        var (_, session) = ScheduleTeam();

        session.Status = ReviewSessionStatuses.Cancelled;
        session.CancellationReason = "Đổi lịch";
        _fixture.Db.Context.SaveChanges();

        (await Builder().BuildConflictsAsync(RoundScope, default)).Should().BeEmpty();
    }

    [Fact]
    public async Task So_thanh_vien_moi_vai_lech_RoundCouncilRoles_bi_bao_tung_vai()
    {
        // Một Chair mà mốc không khai, và chỉ hai trong ba Reviewer mà mốc yêu cầu.
        ScheduleTeam(members: [(0, CouncilRoles.Chair), (1, CouncilRoles.Reviewer), (2, CouncilRoles.Reviewer)]);

        var conflicts = await Builder().BuildConflictsAsync(RoundScope, default);

        conflicts.Should().OnlyContain(c => c.Type == PermissionConflictTypes.CouncilRoleCountMismatch);
        conflicts.Select(c => (c.CouncilRole, c.ExpectedCount, c.ActualCount)).Should().BeEquivalentTo(new[]
        {
            (CouncilRoles.Reviewer, (int?)3, (int?)2),
            (CouncilRoles.Chair, (int?)0, (int?)1),
        });
    }

    [Fact]
    public async Task Nhom_khong_co_leader_bi_bao()
    {
        // Hai leader thì unique index có điều kiện của TeamMembers đã chặn ở database; mục kiểm tra
        // vẫn đếm "khác 1" để không phụ thuộc vào việc index đó còn tồn tại.
        var noLeader = _fixture.Db.AddTeam(_fixture.Term.Id, "FA26SE900");

        var conflict = (await Builder().BuildConflictsAsync(new(_fixture.Term.Id, null, null, null), default))
            .Should().ContainSingle().Subject;

        conflict.Type.Should().Be(PermissionConflictTypes.TeamLeaderCountInvalid);
        conflict.TeamId.Should().Be(noLeader.Id);
        conflict.ActualCount.Should().Be(0);
    }

    [Fact]
    public async Task Tai_khoan_bi_vo_hieu_hoa_con_ngoi_hoi_dong_cua_moc_dang_mo_bi_bao()
    {
        ScheduleTeam();
        Deactivate(_fixture.Lecturers[2].UserId);
        Deactivate(_fixture.Leaders[0].UserId);

        var conflicts = await Builder().BuildConflictsAsync(RoundScope, default);

        conflicts.Should().OnlyContain(c => c.Type == PermissionConflictTypes.InactiveUserWithAssignment);
        conflicts.Select(c => c.UserId).Should().BeEquivalentTo(
            [_fixture.Lecturers[2].UserId, _fixture.Leaders[0].UserId]);
    }

    [Fact]
    public async Task Phan_cong_cua_moc_va_ky_da_dong_la_lich_su_khong_phai_xung_dot()
    {
        ScheduleTeam();
        Deactivate(_fixture.Lecturers[2].UserId);
        Deactivate(_fixture.Leaders[0].UserId);

        _fixture.Round.Status = RoundStatuses.Closed;
        _fixture.Term.Status = TermStatuses.Closed;
        _fixture.Db.Context.SaveChanges();

        (await Builder().BuildConflictsAsync(RoundScope, default)).Should().BeEmpty();
    }

    // ── Dòng phân quyền và phạm vi lọc ──────────────────────────────────────────

    [Fact]
    public async Task Loc_theo_nhom_chi_giu_phan_cong_va_role_cua_nguoi_trong_nhom_do()
    {
        _fixture.WithSupervisor(teamIndex: 0, lecturerIndex: 4);
        ScheduleTeam(teamIndex: 0);
        ScheduleTeam(teamIndex: 1, code: "C5-02", members: [(3, CouncilRoles.Reviewer)]);

        var report = await Builder().BuildAsync(new(null, null, _fixture.Teams[0].Id, null), TestDatabase.Now, default);

        report.Rows.Where(r => r.Kind == PermissionAssignmentKinds.TeamMember)
            .Should().HaveCount(2).And.OnlyContain(r => r.TeamId == _fixture.Teams[0].Id);
        report.Rows.Should().ContainSingle(r => r.Kind == PermissionAssignmentKinds.TeamMember && r.Role == "Leader");
        report.Rows.Should().ContainSingle(r => r.Kind == PermissionAssignmentKinds.TeamSupervisor
            && r.UserId == _fixture.Lecturers[4].UserId && r.Role == "Primary");
        report.Rows.Where(r => r.Kind == PermissionAssignmentKinds.CouncilMember)
            .Should().HaveCount(3).And.OnlyContain(r => r.CouncilCode == "C5-01");

        // PM và giảng viên 3 không có phân công với nhóm 0 nên không có dòng role tài khoản nào.
        report.Rows.Should().NotContain(r => r.UserId == _fixture.ProgramManager.Id);
        report.Rows.Should().NotContain(r => r.UserId == _fixture.Lecturers[3].UserId);
        report.Rows.Should().Contain(r => r.Kind == PermissionAssignmentKinds.AccountRole
            && r.UserId == _fixture.Leaders[0].UserId && r.Role == RoleNames.Student);
    }

    [Fact]
    public async Task Bao_cao_toan_he_thong_co_role_cua_moi_tai_khoan()
    {
        var report = await Builder().BuildAsync(new(null, null, null, null), TestDatabase.Now, default);

        report.Rows.Should().Contain(r => r.Kind == PermissionAssignmentKinds.AccountRole
            && r.UserId == _fixture.ProgramManager.Id && r.Role == RoleNames.ProgramManager);
    }

    [Fact]
    public async Task Loc_theo_role_chi_giu_dong_cua_nguoi_giu_role_do()
    {
        ScheduleTeam();

        var report = await Builder().BuildAsync(
            new(_fixture.Term.Id, null, null, RoleNames.Lecturer), TestDatabase.Now, default);

        report.Rows.Should().NotBeEmpty();
        report.Rows.Should().NotContain(r => r.Kind == PermissionAssignmentKinds.TeamMember);
        report.Rows.Select(r => r.UserId).Should().BeSubsetOf(_fixture.Lecturers.Select(l => l.UserId));
    }

    [Fact]
    public async Task Sheet_theo_nguoi_gop_nhieu_vai_cua_mot_email_thanh_mot_dong()
    {
        ScheduleTeam();
        var report = await Builder().BuildAsync(new(_fixture.Term.Id, null, null, null), TestDatabase.Now, default);

        var people = PermissionReportExporter.PersonValues(report).ToList();

        people.Select(p => p[0]).Should().OnlyHaveUniqueItems();
        people.Count.Should().Be(report.Rows.Select(r => r.UserId).Distinct().Count());
    }

    // ── Job xuất file ────────────────────────────────────────────────────────────

    private PermissionReportExportProcessor Processor(IGeneratedReportStore store) => new(
        _fixture.Db.Context,
        Builder(),
        new PermissionReportExporter(),
        store,
        new FakeClock(TestDatabase.Now),
        NullLogger<PermissionReportExportProcessor>.Instance);

    private GeneratedReport Queue(string parameters)
    {
        var report = new GeneratedReport
        {
            ReportType = GeneratedReportTypes.PermissionReport,
            Status = GeneratedReportStatuses.Queued,
            Parameters = parameters,
            CreatedAt = TestDatabase.Now,
        };

        _fixture.Db.Context.GeneratedReports.Add(report);
        _fixture.Db.Context.SaveChanges();
        return report;
    }

    [Fact]
    public async Task Job_dung_file_va_chuyen_sang_Succeeded()
    {
        _fixture.WithSupervisor(teamIndex: 0, lecturerIndex: 1);
        ScheduleTeam();

        var store = new InMemoryReportStore();
        var report = Queue(new PermissionReportParameters(_fixture.Term.Id, null, null, null, PermissionReportFormats.Csv).ToJson());

        await Processor(store).ProcessAsync(report.Id, default);

        var saved = await _fixture.Db.Context.GeneratedReports.AsNoTracking().FirstAsync(r => r.Id == report.Id);
        saved.Status.Should().Be(GeneratedReportStatuses.Succeeded);
        saved.FileName.Should().EndWith(".csv");
        saved.CompletedAt.Should().Be(TestDatabase.Now);

        var csv = System.Text.Encoding.UTF8.GetString(store.Files[saved.StorageKey!]);
        csv.Should().Contain("# Xung đột").And.Contain(PermissionConflictTypes.SupervisorOnOwnCouncil);
    }

    [Fact]
    public async Task Job_loi_ghi_Failed_kem_ly_do_thay_vi_ket_o_Running()
    {
        var report = Queue("không phải JSON");

        await Processor(new InMemoryReportStore()).ProcessAsync(report.Id, default);

        var saved = await _fixture.Db.Context.GeneratedReports.AsNoTracking().FirstAsync(r => r.Id == report.Id);
        saved.Status.Should().Be(GeneratedReportStatuses.Failed);
        saved.ErrorMessage.Should().NotBeNullOrEmpty();
        saved.StorageKey.Should().BeNull();
    }

    [Theory]
    [InlineData("=HYPERLINK(\"x\")", "\"'=HYPERLINK(\"\"x\"\")\"")]
    [InlineData("+84 912", "'+84 912")]
    [InlineData("Nguyễn, Văn A", "\"Nguyễn, Văn A\"")]
    [InlineData("Bình thường", "Bình thường")]
    public void CSV_trich_dan_dung_va_chan_cong_thuc(string value, string expected) =>
        PermissionReportExporter.Escape(value).Should().Be(expected);

    public void Dispose() => _fixture.Dispose();

    private sealed class InMemoryReportStore : IGeneratedReportStore
    {
        public Dictionary<string, byte[]> Files { get; } = [];

        public Task<string> SaveAsync(byte[] content, string extension, CancellationToken cancellationToken)
        {
            var key = $"{Files.Count}{extension}";
            Files[key] = content;
            return Task.FromResult(key);
        }

        public Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken) =>
            Task.FromResult<Stream>(new MemoryStream(Files[storageKey]));
    }
}
