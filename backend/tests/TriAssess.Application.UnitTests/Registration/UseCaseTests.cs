using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Commands;
using TriAssess.Application.Registration.Common;
using TriAssess.Application.Registration.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.UnitTests.Registration;

/// <summary>
/// FR-REG-06 · Sổ use case, FR-REG-07 · GVHD xác nhận, và BR-33.
/// </summary>
/// <remarks>
/// Hai luật dễ bị làm sai nhất nằm ở đây. <b>BR-33</b>: một use case chỉ hoàn thành khi DEMO ĐẠT,
/// và khi các trụ nói khác nhau thì External thắng — nếu lời khai của nhóm thắng thì cả chuỗi
/// truy vết chỉ còn là lời tự khai. <b>FR-REG-07</b>: đổi trạng thái thì xác nhận của GVHD bị
/// XOÁ — nếu giữ lại thì nó thành lời xác nhận cho một điều GVHD chưa từng xem.
/// </remarks>
public sealed class UseCaseTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 9);

    private AssignmentGuard Guard() => new(_db.Context);
    private UseCaseEditWindow EditWindow() => new(_db.Context);

    private RegistrationAccess Access(int callerUserId, params string[] roles) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId, Roles = roles }, Guard());

    private CreateUseCaseCommandHandler Create(int callerUserId) =>
        new(_db.Context,
            Access(callerUserId, RoleNames.Student),
            new FakeCurrentUser { UserId = callerUserId },
            Guard(),
            EditWindow());

    private UpdateUseCaseCommandHandler Update(int callerUserId) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId }, Guard(), EditWindow());

    private ConfirmUseCasesCommandHandler Confirm(int callerUserId) =>
        new(_db.Context,
            Access(callerUserId, RoleNames.Lecturer),
            new FakeCurrentUser { UserId = callerUserId },
            Guard(),
            EditWindow(),
            _clock);

    private ListUseCasesQueryHandler List(int callerUserId, params string[] roles) =>
        new(_db.Context, Access(callerUserId, roles));

    private static CreateUseCaseCommand NewUseCase(
        int teamId,
        string code = "UC-01",
        int? featureId = null,
        string? teamStatus = null,
        string? changeNote = null) =>
        new(teamId, code, $"Use case {code}", featureId, true, 3, teamStatus, changeNote);

    private (int TeamId, int LeaderId, int SupervisorId, int TermId) Scenario()
    {
        var term = _db.AddTerm(baselineDeadline: _clock.UtcNow.AddDays(7));
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var supervisor = _db.AddLecturer("gvhd@fpt.edu.vn", "LEC01");
        var team = _db.AddTeam(term.Id, "FA26SE121", leader.UserId, supervisor.UserId);

        return (team.Id, leader.UserId, supervisor.UserId, term.Id);
    }

    // ── BR-33 · Quy tắc Domain ──────────────────────────────────────────────────

    [Theory]
    [InlineData(UseCaseTeamStatuses.Completed, UseCaseDemoResults.Passed, true)]
    [InlineData(UseCaseTeamStatuses.InProgress, UseCaseDemoResults.Passed, true)]
    [InlineData(UseCaseTeamStatuses.Completed, UseCaseDemoResults.NotDemoed, false)]
    [InlineData(UseCaseTeamStatuses.Completed, UseCaseDemoResults.Failed, false)]
    [InlineData(UseCaseTeamStatuses.NotStarted, UseCaseDemoResults.NotDemoed, false)]
    public void BR33_hoan_thanh_chi_khi_demo_dat_khong_theo_loi_khai(
        string teamStatus,
        string demoResult,
        bool expected)
    {
        var useCase = new UseCase { TeamStatus = teamStatus, DemoResult = demoResult };

        UseCaseCompletion.IsCompleted(useCase).Should().Be(
            expected,
            "buổi demo là lần duy nhất có người ngoài nhóm nhìn thấy use case chạy, nên External "
            + "thắng lời khai của nhóm (BR-33)");
    }

    [Fact]
    public void BR33_tach_rieng_truong_hop_khai_xong_ma_demo_chua_xac_nhan()
    {
        var pending = new UseCase
        {
            TeamStatus = UseCaseTeamStatuses.Completed,
            DemoResult = UseCaseDemoResults.NotDemoed,
        };

        var contradicted = new UseCase
        {
            TeamStatus = UseCaseTeamStatuses.Completed,
            DemoResult = UseCaseDemoResults.Failed,
        };

        UseCaseCompletion.IsClaimedButNotVerified(pending).Should().BeTrue();
        UseCaseCompletion.IsContradictedByDemo(pending).Should().BeFalse("chưa demo thì chưa phủ định");

        UseCaseCompletion.IsClaimedButNotVerified(contradicted).Should().BeTrue();
        UseCaseCompletion.IsContradictedByDemo(contradicted).Should().BeTrue(
            "nhóm khai xong, hội đồng thấy không chạy — dòng mà GVHD cần nhìn thấy trước tiên");
    }

    // ── FR-REG-06 · Tạo và sửa use case ────────────────────────────────────────

    [Fact]
    public async Task Tao_use_case_chuan_hoa_ma_chu_hoa_va_mac_dinh_NotStarted()
    {
        var (teamId, leaderId, _, _) = Scenario();

        var useCase = await Create(leaderId).Handle(NewUseCase(teamId, "uc-07"), default);

        useCase.Code.Should().Be("UC-07");
        useCase.TeamStatus.Should().Be(UseCaseTeamStatuses.NotStarted);
        useCase.DemoResult.Should().Be(
            UseCaseDemoResults.NotDemoed, "trụ External do hội đồng ghi, không do nhóm khai");
        useCase.AiCodeEvidence.Should().Be(
            AiCodeEvidenceStates.Unknown, "trụ Industry do công cụ AI ghi");
        useCase.IsCompleted.Should().BeFalse();
        useCase.SupervisorConfirmedAt.Should().BeNull();
    }

    [Fact]
    public async Task Tao_use_case_trung_ma_thi_bi_USE_CASE_CODE_TAKEN()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddUseCase(teamId, "UC-01");

        var act = () => Create(leaderId).Handle(NewUseCase(teamId, "uc-01"), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.UseCaseCodeTaken);
    }

    [Fact]
    public async Task Bo_use_case_ma_khong_ghi_chu_thi_bi_USE_CASE_CHANGE_NOTE_REQUIRED()
    {
        var (teamId, leaderId, _, _) = Scenario();

        var act = () => Create(leaderId).Handle(
            NewUseCase(teamId, "UC-01", teamStatus: UseCaseTeamStatuses.Dropped), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.UseCaseChangeNoteRequired);
    }

    [Fact]
    public async Task Use_case_bi_bo_khong_bao_gio_bi_xoa_ma_chi_doi_trang_thai()
    {
        var (teamId, leaderId, _, _) = Scenario();
        var useCase = _db.AddUseCase(teamId, "UC-01", teamStatus: UseCaseTeamStatuses.InProgress);

        var dropped = await Update(leaderId).Handle(
            new UpdateUseCaseCommand(
                useCase.Id, null, null, false, null, null,
                UseCaseTeamStatuses.Dropped, "Trùng với UC-02 nên gộp lại"),
            default);

        dropped.TeamStatus.Should().Be(UseCaseTeamStatuses.Dropped);
        dropped.ChangeNote.Should().Be("Trùng với UC-02 nên gộp lại");

        _db.Context.UseCases.Should().ContainSingle(
            "use case đã nằm trong Report 3 mà hội đồng đọc, nên biến mất khỏi sổ là làm mất dấu "
            + "một lời hứa (FR-REG-06)");
    }

    [Fact]
    public async Task Gan_use_case_vao_tinh_nang_cua_baseline_thi_duoc()
    {
        var (teamId, leaderId, _, _) = Scenario();
        var baseline = _db.AddRegistrationVersion(
            teamId, status: RegistrationVersionStatuses.Baseline, featureCodes: "FR-01");
        var featureId = baseline.Features.Single().Id;

        var useCase = await Create(leaderId).Handle(
            NewUseCase(teamId, "UC-01", featureId: featureId), default);

        useCase.FeatureId.Should().Be(featureId);
        useCase.FeatureCode.Should().Be("FR-01");
    }

    [Fact]
    public async Task Gan_use_case_vao_tinh_nang_ngoai_baseline_thi_bi_USE_CASE_FEATURE_NOT_IN_BASELINE()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(
            teamId, status: RegistrationVersionStatuses.Baseline, featureCodes: "FR-01");

        // Một bản nháp SAU baseline không tồn tại được (BR-25), nên tính năng "ngoài baseline" ở
        // đây đến từ nhóm khác — đúng tình huống đáng lo: id là số tuần tự đoán được.
        var otherTeam = _db.AddTeam(_db.Context.Terms.First().Id, "FA26SE999");
        var otherVersion = _db.AddRegistrationVersion(
            otherTeam.Id, status: RegistrationVersionStatuses.Baseline, featureCodes: "FR-09");

        var act = () => Create(leaderId).Handle(
            NewUseCase(teamId, "UC-01", featureId: otherVersion.Features.Single().Id), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.UseCaseFeatureNotInBaseline);
    }

    [Fact]
    public async Task Chua_co_baseline_thi_gan_duoc_tinh_nang_cua_ban_nhap()
    {
        var (teamId, leaderId, _, _) = Scenario();
        var draft = _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");

        var useCase = await Create(leaderId).Handle(
            NewUseCase(teamId, "UC-01", featureId: draft.Features.Single().Id), default);

        useCase.FeatureId.Should().NotBeNull(
            "Report 3 phải xong trước mốc chốt baseline, nên chặn ở đây sẽ làm nhóm không khai "
            + "được use case nào (FR-REG-06)");
    }

    [Fact]
    public async Task GVHD_khong_sua_duoc_so_use_case_cua_nhom()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        var useCase = _db.AddUseCase(teamId, "UC-01");

        var act = () => Update(supervisorId).Handle(
            new UpdateUseCaseCommand(useCase.Id, "Tên mới", null, false, null, null, null, null),
            default);

        var error = await act.Should().ThrowAsync<ForbiddenException>();
        error.Which.Code.Should().Be(
            ErrorCodes.ForbiddenAssignment,
            "BR-05: sổ use case là lời khai của NHÓM; GVHD xác nhận chứ không viết thay");
    }

    // ── FR-REG-07 · GVHD xác nhận ──────────────────────────────────────────────

    [Fact]
    public async Task GVHD_xac_nhan_hang_loat_moi_use_case_chua_bi_bo()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        _db.AddUseCase(teamId, "UC-01", teamStatus: UseCaseTeamStatuses.Completed);
        _db.AddUseCase(teamId, "UC-02", teamStatus: UseCaseTeamStatuses.InProgress);
        _db.AddUseCase(
            teamId, "UC-03", teamStatus: UseCaseTeamStatuses.Dropped, changeNote: "Bỏ vì trùng");

        var confirmed = await Confirm(supervisorId).Handle(
            new ConfirmUseCasesCommand(teamId, null), default);

        confirmed.Select(u => u.Code).Should().Equal(
            new[] { "UC-01", "UC-02" },
            "use case đã bỏ bị BỎ QUA chứ không làm cả lệnh thất bại — GVHD bấm \"xác nhận tất "
            + "cả\" không nên bị chặn vì nhóm có một use case bị bỏ");

        confirmed.Should().AllSatisfy(u => u.SupervisorConfirmedAt.Should().Be(_clock.UtcNow));
    }

    [Fact]
    public async Task GVHD_xac_nhan_tung_cai_theo_danh_sach_id()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        var first = _db.AddUseCase(teamId, "UC-01");
        _db.AddUseCase(teamId, "UC-02");

        var confirmed = await Confirm(supervisorId).Handle(
            new ConfirmUseCasesCommand(teamId, [first.Id]), default);

        confirmed.Should().ContainSingle().Which.Code.Should().Be("UC-01");

        _db.Context.ChangeTracker.Clear();
        var untouched = await _db.Context.UseCases.FirstAsync(u => u.Code == "UC-02");
        untouched.SupervisorConfirmedAt.Should().BeNull();
    }

    [Fact]
    public async Task Xac_nhan_use_case_cua_nhom_khac_thi_bi_NOT_FOUND()
    {
        var (teamId, _, supervisorId, termId) = Scenario();
        var otherTeam = _db.AddTeam(termId, "FA26SE999");
        var foreignUseCase = _db.AddUseCase(otherTeam.Id, "UC-09");

        var act = () => Confirm(supervisorId).Handle(
            new ConfirmUseCasesCommand(teamId, [foreignUseCase.Id]), default);

        await act.Should().ThrowAsync<NotFoundException>(
            "id sai không được âm thầm bỏ qua: GVHD cần biết mình chưa xác nhận thứ mình tưởng "
            + "đã xác nhận");
    }

    [Fact]
    public async Task Doi_trang_thai_thi_xac_nhan_cua_GVHD_bi_xoa()
    {
        var (teamId, leaderId, supervisorId, _) = Scenario();
        var useCase = _db.AddUseCase(teamId, "UC-01", teamStatus: UseCaseTeamStatuses.InProgress);

        await Confirm(supervisorId).Handle(new ConfirmUseCasesCommand(teamId, [useCase.Id]), default);

        _db.Context.ChangeTracker.Clear();
        (await _db.Context.UseCases.FirstAsync(u => u.Id == useCase.Id))
            .SupervisorConfirmedAt.Should().NotBeNull();

        var updated = await Update(leaderId).Handle(
            new UpdateUseCaseCommand(
                useCase.Id, null, null, false, null, null, UseCaseTeamStatuses.Completed, null),
            default);

        updated.TeamStatus.Should().Be(UseCaseTeamStatuses.Completed);
        updated.SupervisorConfirmedAt.Should().BeNull(
            "tiêu chí chấp nhận của FR-REG-07: đổi trạng thái thì xác nhận bị xoá — một lần xác "
            + "nhận chỉ nói về đúng trạng thái lúc đó");
    }

    [Fact]
    public async Task Sua_field_khac_khong_lam_mat_xac_nhan_cua_GVHD()
    {
        var (teamId, leaderId, supervisorId, _) = Scenario();
        var useCase = _db.AddUseCase(teamId, "UC-01", teamStatus: UseCaseTeamStatuses.InProgress);

        await Confirm(supervisorId).Handle(new ConfirmUseCasesCommand(teamId, [useCase.Id]), default);
        _db.Context.ChangeTracker.Clear();

        var updated = await Update(leaderId).Handle(
            new UpdateUseCaseCommand(useCase.Id, "Tên đã sửa", null, false, null, 5, null, null),
            default);

        updated.Name.Should().Be("Tên đã sửa");
        updated.TransactionCount.Should().Be(5);
        updated.SupervisorConfirmedAt.Should().NotBeNull(
            "chỉ TRẠNG THÁI đổi mới xoá xác nhận; sửa tên không làm GVHD phải xem lại trạng thái");
    }

    // ── FR-REG-06 · Đọc sổ use case ────────────────────────────────────────────

    [Fact]
    public async Task Danh_sach_use_case_mac_dinh_che_use_case_da_bo()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddUseCase(teamId, "UC-01");
        _db.AddUseCase(teamId, "UC-02", teamStatus: UseCaseTeamStatuses.Dropped, changeNote: "Bỏ");

        var hidden = await List(leaderId).Handle(new ListUseCasesQuery(teamId, null), default);
        hidden.Select(u => u.Code).Should().Equal(new[] { "UC-01" });

        var all = await List(leaderId).Handle(
            new ListUseCasesQuery(teamId, null, IncludeDropped: true), default);
        all.Select(u => u.Code).Should().Equal(
            new[] { "UC-01", "UC-02" }, "hồ sơ minh chứng cần thấy cả use case đã bỏ");
    }

    [Fact]
    public async Task Danh_sach_use_case_tra_ba_co_cua_BR33()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddUseCase(
            teamId, "UC-01",
            teamStatus: UseCaseTeamStatuses.Completed,
            demoResult: UseCaseDemoResults.Failed);

        var useCase = (await List(leaderId).Handle(new ListUseCasesQuery(teamId, null), default))
            .Should().ContainSingle().Subject;

        useCase.IsCompleted.Should().BeFalse();
        useCase.IsClaimedButNotVerified.Should().BeTrue();
        useCase.IsContradictedByDemo.Should().BeTrue(
            "ba cờ được trả sẵn để frontend và báo cáo không tự suy ra BR-33 mỗi chỗ một kiểu");
    }

    [Fact]
    public async Task Cua_so_sua_so_use_case_chua_khoa_vi_module_EVD_chua_hien_thuc()
    {
        var (teamId, _, _, _) = Scenario();

        var sealedAt = await EditWindow().FindSealedAtAsync(teamId, default);

        sealedAt.Should().BeNull(
            "điều kiện niêm phong của FR-REG-06 đọc Submissions.SealedAt của module EVD, chưa "
            + "hiện thực. Nó được xử lý như một mục Deferred: KHÔNG chặn, nhưng gom về một chỗ "
            + "duy nhất để khi EVD lên chỉ phần đọc dữ liệu đổi");
    }

    public void Dispose() => _db.Dispose();
}
