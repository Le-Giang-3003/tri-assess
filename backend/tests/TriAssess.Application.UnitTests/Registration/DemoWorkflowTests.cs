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
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.Registration;

/// <summary>
/// FR-REG-08 · Đăng ký demo workflow, FR-REG-09 · Chốt danh sách, và BR-26.
/// </summary>
/// <remarks>
/// BR-26 là luật về CẢ TẬP — 4–7 workflow, ít nhất một nhánh ngoại lệ, phủ main actor — nên nó
/// chỉ được áp LÚC CHỐT. Áp sớm hơn thì nhóm không tạo được workflow thứ nhất; không áp thì
/// danh sách demo có thể gồm một workflow đường thuận lợi duy nhất, và buổi demo không kiểm được
/// gì. Sau khi chốt, danh sách là hợp đồng demo: tính năng bắt buộc của Hội đồng 1.1 được suy ra
/// từ chính tập đó (SRS §5.5.4).
/// </remarks>
public sealed class DemoWorkflowTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 9);

    private AssignmentGuard Guard() => new(_db.Context);
    private DemoWorkflowFreezeCheck FreezeCheck() => new(_db.Context);

    private RegistrationAccess Access(int callerUserId, params string[] roles) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId, Roles = roles }, Guard());

    private CreateDemoWorkflowCommandHandler Create(int callerUserId) =>
        new(_db.Context,
            Access(callerUserId, RoleNames.Student),
            new FakeCurrentUser { UserId = callerUserId },
            Guard());

    private UpdateDemoWorkflowCommandHandler Update(int callerUserId, params string[] roles) =>
        new(_db.Context,
            new FakeCurrentUser { UserId = callerUserId, Roles = roles },
            Guard(),
            _clock);

    private DeleteDemoWorkflowCommandHandler Delete(int callerUserId) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId }, Guard());

    private FreezeDemoWorkflowsCommandHandler Freeze(int callerUserId) =>
        new(_db.Context,
            Access(callerUserId, RoleNames.Lecturer),
            new FakeCurrentUser { UserId = callerUserId },
            Guard(),
            FreezeCheck(),
            _clock);

    private ListDemoWorkflowsQueryHandler List(int callerUserId, params string[] roles) =>
        new(Access(callerUserId, roles), FreezeCheck());

    private static CreateDemoWorkflowCommand NewWorkflow(
        int teamId,
        string code,
        IReadOnlyList<int> useCaseIds,
        bool hasExceptionBranch = false,
        string actors = "Student") =>
        new(teamId, code, $"Workflow {code}", actors, "Đã có dữ liệu mẫu",
            "Quan sát được kết quả", hasExceptionBranch, 10, null, null, useCaseIds);

    private (int TeamId, int LeaderId, int SupervisorId, int TermId) Scenario()
    {
        var term = _db.AddTerm(baselineDeadline: _clock.UtcNow.AddDays(7));
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var supervisor = _db.AddLecturer("gvhd@fpt.edu.vn", "LEC01");
        var team = _db.AddTeam(term.Id, "FA26SE121", leader.UserId, supervisor.UserId);

        return (team.Id, leader.UserId, supervisor.UserId, term.Id);
    }

    /// <summary>
    /// Đặt một giảng viên vào hội đồng của một lượt review của nhóm, ở vai cho trước — tiền đề
    /// của nhánh phản biện trong FR-REG-09.
    /// </summary>
    /// <returns><c>UserId</c> của giảng viên vừa dựng.</returns>
    private int LecturerOnCouncilOfTeam(
        int termId,
        int teamId,
        string email,
        string lecturerCode,
        string councilRole = CouncilRoles.Reviewer)
    {
        var lecturer = _db.AddLecturer(email, lecturerCode);

        var framework = _db.AddFramework(
            MilestoneTypes.EligibilityCommittee, code: $"SE-REG-{lecturerCode}");

        var round = _db.AddRound(
            termId, MilestoneTypes.EligibilityCommittee, sequence: 3, frameworkId: framework.Id);

        var slot = _db.AddTimeSlots(round.Id).First();

        var council = _db.AddCouncil(
            round.Id, $"C-{lecturerCode}", null, (lecturer.UserId, councilRole));

        var councilSlot = _db.AddCouncilSlot(council.Id, slot.Id);

        _db.AddReviewSession(round.Id, councilSlot.Id, teamId);

        return lecturer.UserId;
    }

    /// <summary>Bốn workflow hợp lệ, trong đó một có nhánh ngoại lệ — tập chốt được theo BR-26.</summary>
    private List<DemoWorkflow> SeedFreezableSet(int teamId)
    {
        var useCase = _db.AddUseCase(teamId, "UC-01");

        return Enumerable.Range(1, DemoWorkflowRules.MinWorkflows)
            .Select(index => _db.AddDemoWorkflow(
                teamId,
                $"WF{index:D2}",
                hasExceptionBranch: index == 1,
                useCaseIds: useCase.Id))
            .ToList();
    }

    // ── BR-26 · Quy tắc Domain ──────────────────────────────────────────────────

    [Theory]
    [InlineData(3, false)]
    [InlineData(4, true)]
    [InlineData(7, true)]
    [InlineData(8, false)]
    public void BR26_so_workflow_phai_trong_khoang_bon_den_bay(int count, bool expected) =>
        DemoWorkflowRules.IsCountInRange(count).Should().Be(expected);

    [Fact]
    public void Tach_actor_bo_khoang_trang_va_loai_trung_khong_phan_biet_chu_hoa()
    {
        DemoWorkflowRules.ParseActors("Student, Lecturer , student").Should().Equal(
            new[] { "Student", "Lecturer" },
            "tên actor là chữ người gõ, nên so khớp phải bỏ qua khoảng trắng và chữ hoa/thường");

        DemoWorkflowRules.ParseActors("  ").Should().BeEmpty();
    }

    // ── FR-REG-08 · Đăng ký workflow ───────────────────────────────────────────

    [Fact]
    public async Task Dang_ky_workflow_kem_use_case_bao_phu()
    {
        var (teamId, leaderId, _, _) = Scenario();
        var first = _db.AddUseCase(teamId, "UC-01");
        var second = _db.AddUseCase(teamId, "UC-02");

        var workflow = await Create(leaderId).Handle(
            NewWorkflow(teamId, "wf01", [first.Id, second.Id], hasExceptionBranch: true), default);

        workflow.Code.Should().Be("WF01", "mã workflow được chuẩn hoá chữ hoa");
        workflow.SortOrder.Should().Be(1, "mặc định là cuối danh sách, tức thứ tự nhóm tạo");
        workflow.HasExceptionBranch.Should().BeTrue();
        workflow.FrozenAt.Should().BeNull();
        workflow.UseCases.Select(u => u.Code).Should().Equal(new[] { "UC-01", "UC-02" });
    }

    [Fact]
    public async Task Workflow_bao_phu_use_case_cua_nhom_khac_thi_bi_DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM()
    {
        var (teamId, leaderId, _, termId) = Scenario();
        var otherTeam = _db.AddTeam(termId, "FA26SE999");
        var foreign = _db.AddUseCase(otherTeam.Id, "UC-09");

        var act = () => Create(leaderId).Handle(NewWorkflow(teamId, "WF01", [foreign.Id]), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.DemoWorkflowUseCaseNotInTeam);
    }

    [Fact]
    public async Task Tao_workflow_thu_tam_thi_bi_DEMO_WORKFLOW_LIMIT_REACHED()
    {
        var (teamId, leaderId, _, _) = Scenario();
        var useCase = _db.AddUseCase(teamId, "UC-01");

        for (var index = 1; index <= DemoWorkflowRules.MaxWorkflows; index++)
        {
            _db.AddDemoWorkflow(teamId, $"WF{index:D2}", useCaseIds: useCase.Id);
        }

        var act = () => Create(leaderId).Handle(NewWorkflow(teamId, "WF08", [useCase.Id]), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.DemoWorkflowLimitReached);
        error.Which.Extensions!["maxWorkflows"].Should().Be(DemoWorkflowRules.MaxWorkflows);
    }

    [Fact]
    public async Task Tao_workflow_thu_nhat_khong_bi_chan_boi_san_bon_workflow()
    {
        var (teamId, leaderId, _, _) = Scenario();
        var useCase = _db.AddUseCase(teamId, "UC-01");

        var workflow = await Create(leaderId).Handle(NewWorkflow(teamId, "WF01", [useCase.Id]), default);

        workflow.Should().NotBeNull(
            "sàn 4 workflow của BR-26 chỉ áp LÚC CHỐT: nhóm phải tạo được cái thứ nhất trước khi "
            + "có cái thứ tư");
    }

    [Fact]
    public async Task Leader_xoa_duoc_workflow_chua_chot()
    {
        var (teamId, leaderId, _, _) = Scenario();
        var useCase = _db.AddUseCase(teamId, "UC-01");
        var workflow = _db.AddDemoWorkflow(teamId, "WF01", useCaseIds: useCase.Id);

        await Delete(leaderId).Handle(new DeleteDemoWorkflowCommand(workflow.Id), default);

        _db.Context.DemoWorkflows.Should().BeEmpty();
        _db.Context.DemoWorkflowUseCases.Should().BeEmpty();
        _db.Context.UseCases.Should().ContainSingle("xoá workflow không kéo theo use case");
    }

    // ── FR-REG-09 · Chốt danh sách ─────────────────────────────────────────────

    [Fact]
    public async Task Chot_danh_sach_dat_FrozenAt_giong_nhau_cho_moi_workflow_va_ghi_audit()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        SeedFreezableSet(teamId);

        var result = await Freeze(supervisorId).Handle(
            new FreezeDemoWorkflowsCommand(teamId), default);

        result.FrozenAt.Should().Be(_clock.UtcNow);
        result.FreezeBlockers.Should().BeEmpty();
        result.Workflows.Should().AllSatisfy(w => w.FrozenAt.Should().Be(_clock.UtcNow),
            "một giá trị FrozenAt duy nhất cho cả tập: nó là dấu của MỘT lần chốt");

        var audit = await _db.Context.AuditLogs
            .FirstOrDefaultAsync(a => a.Action == AuditActions.DemoWorkflowsFrozen);

        audit.Should().NotBeNull(
            "interceptor chỉ ghi n dòng Update rời rạc; không dòng nào nói rằng đó là MỘT lần "
            + "chốt và danh sách gồm những workflow nào (NFR-13)");
        audit!.NewValues.Should().Contain("\"workflowCount\":4");
    }

    [Fact]
    public async Task Chot_khi_chua_du_bon_workflow_thi_bi_DEMO_WORKFLOWS_NOT_READY_TO_FREEZE()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        var useCase = _db.AddUseCase(teamId, "UC-01");
        _db.AddDemoWorkflow(teamId, "WF01", hasExceptionBranch: true, useCaseIds: useCase.Id);

        var act = () => Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.DemoWorkflowsNotReadyToFreeze);

        var blockers = error.Which.Extensions!["blockers"].Should().BeAssignableTo<IReadOnlyList<string>>()
            .Subject;

        blockers.Should().ContainSingle()
            .Which.Should().Contain("ít nhất 4", "FR-ACD-08 và FR-REG-09 đều LIỆT KÊ thứ còn thiếu");
    }

    [Fact]
    public async Task Chot_khi_khong_co_nhanh_ngoai_le_thi_bi_chan_va_noi_ro_ly_do()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        var useCase = _db.AddUseCase(teamId, "UC-01");

        for (var index = 1; index <= DemoWorkflowRules.MinWorkflows; index++)
        {
            _db.AddDemoWorkflow(teamId, $"WF{index:D2}", useCaseIds: useCase.Id);
        }

        var act = () => Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Detail.Should().Contain(
            "NHÁNH NGOẠI LỆ",
            "hội đồng phải thấy hệ thống xử lý trường hợp sai, không chỉ đường đi thuận lợi (BR-26)");
    }

    [Fact]
    public async Task Chot_khi_co_workflow_rong_thi_bi_chan_vi_dut_chuoi_truy_vet()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        var useCase = _db.AddUseCase(teamId, "UC-01");

        for (var index = 1; index <= DemoWorkflowRules.MinWorkflows - 1; index++)
        {
            _db.AddDemoWorkflow(
                teamId, $"WF{index:D2}", hasExceptionBranch: index == 1, useCaseIds: useCase.Id);
        }

        _db.AddDemoWorkflow(teamId, "WF04");

        var act = () => Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Detail.Should().Contain("WF04");
    }

    [Fact]
    public async Task Chot_lan_hai_thi_bi_DEMO_WORKFLOWS_ALREADY_FROZEN()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        SeedFreezableSet(teamId);

        await Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);
        _db.Context.ChangeTracker.Clear();

        var act = () => Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.DemoWorkflowsAlreadyFrozen);
    }

    [Fact]
    public async Task Leader_khong_chot_duoc_danh_sach()
    {
        var (teamId, leaderId, _, _) = Scenario();
        SeedFreezableSet(teamId);

        var act = () => Freeze(leaderId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);

        var error = await act.Should().ThrowAsync<ForbiddenException>();
        error.Which.Code.Should().Be(
            ErrorCodes.ForbiddenAssignment,
            "chốt là việc của GVHD hoặc phản biện, không phải của nhóm (FR-REG-09)");
    }

    // ── FR-REG-09 · Sau khi chốt ───────────────────────────────────────────────

    [Fact]
    public async Task Sau_khi_chot_leader_khong_tao_sua_hay_xoa_duoc()
    {
        var (teamId, leaderId, supervisorId, _) = Scenario();
        var workflows = SeedFreezableSet(teamId);
        var useCaseId = _db.Context.UseCases.Select(u => u.Id).First();

        await Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);
        _db.Context.ChangeTracker.Clear();

        var create = () => Create(leaderId).Handle(NewWorkflow(teamId, "WF05", [useCaseId]), default);
        (await create.Should().ThrowAsync<LockedException>()).Which.Code
            .Should().Be(ErrorCodes.DemoWorkflowsFrozen);

        var update = () => Update(leaderId, RoleNames.Student).Handle(
            new UpdateDemoWorkflowCommand(
                workflows[0].Id, "Tên mới", null, null, null, null, null, null, false, null, null, null),
            default);
        (await update.Should().ThrowAsync<LockedException>()).Which.Code
            .Should().Be(
                ErrorCodes.DemoWorkflowsFrozen,
                "423 chứ không 403: leader vẫn là leader, chỉ danh sách đã đóng");

        var delete = () => Delete(leaderId).Handle(new DeleteDemoWorkflowCommand(workflows[0].Id), default);
        (await delete.Should().ThrowAsync<LockedException>()).Which.Code
            .Should().Be(
                ErrorCodes.DemoWorkflowsFrozen,
                "bỏ một workflow khỏi tập đã chốt là làm hẹp phạm vi sau khi nó đã được công bố");
    }

    [Fact]
    public async Task Sau_khi_chot_GVHD_sua_duoc_nhung_bat_buoc_kem_ghi_chu()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        var workflows = SeedFreezableSet(teamId);

        await Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);
        _db.Context.ChangeTracker.Clear();

        var withoutNote = () => Update(supervisorId, RoleNames.Lecturer).Handle(
            new UpdateDemoWorkflowCommand(
                workflows[0].Id, "Tên mới", null, null, null, null, null, null, false, null, null, null),
            default);

        (await withoutNote.Should().ThrowAsync<BusinessRuleException>()).Which.Code
            .Should().Be(ErrorCodes.DemoWorkflowChangeNoteRequired);

        _db.Context.ChangeTracker.Clear();

        var updated = await Update(supervisorId, RoleNames.Lecturer).Handle(
            new UpdateDemoWorkflowCommand(
                workflows[0].Id, "Tiêu đề đã sửa", null, null, null, null, null, null, false, null,
                null, "Phản biện yêu cầu nói rõ bước xác thực"),
            default);

        updated.Title.Should().Be("Tiêu đề đã sửa");
        updated.FrozenAt.Should().NotBeNull("sửa không mở lại khoá chốt");

        var audit = await _db.Context.AuditLogs
            .FirstOrDefaultAsync(a => a.Action == AuditActions.DemoWorkflowChangedAfterFreeze);

        audit.Should().NotBeNull(
            "tiêu chí chấp nhận của FR-REG-09: thay đổi sau khi chốt được ghi vào audit log");

        // Đọc qua JsonDocument chứ không so chuỗi: System.Text.Json escape ký tự ngoài ASCII, nên
        // tiếng Việt trong audit log không bao giờ xuất hiện nguyên dạng trong cột NewValues.
        using var payload = System.Text.Json.JsonDocument.Parse(audit!.NewValues!);

        payload.RootElement.GetProperty("changeNote").GetString()
            .Should().Be("Phản biện yêu cầu nói rõ bước xác thực");
    }

    [Fact]
    public async Task Sau_khi_chot_PHAN_BIEN_cua_nhom_cung_sua_duoc_kem_ghi_chu()
    {
        var (teamId, _, supervisorId, termId) = Scenario();
        var workflows = SeedFreezableSet(teamId);

        var reviewerId = LecturerOnCouncilOfTeam(termId, teamId, "pb@fpt.edu.vn", "LEC02");

        await Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);
        _db.Context.ChangeTracker.Clear();

        // FR-REG-09: "changes need a note from the supervisor OR A REVIEWER" — actor của function
        // là SYS, SUP, REV.
        var updated = await Update(reviewerId, RoleNames.Lecturer).Handle(
            new UpdateDemoWorkflowCommand(
                workflows[0].Id, "Phản biện sửa", null, null, null, null, null, null, false, null,
                null, "Phản biện yêu cầu tách bước xác thực"),
            default);

        updated.Title.Should().Be("Phản biện sửa");
        updated.FrozenAt.Should().NotBeNull("sửa không mở lại khoá chốt");
    }

    [Fact]
    public async Task Phan_bien_cung_BAT_BUOC_kem_ghi_chu()
    {
        var (teamId, _, supervisorId, termId) = Scenario();
        var workflows = SeedFreezableSet(teamId);

        var reviewerId = LecturerOnCouncilOfTeam(termId, teamId, "pb@fpt.edu.vn", "LEC02");

        await Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);
        _db.Context.ChangeTracker.Clear();

        var act = () => Update(reviewerId, RoleNames.Lecturer).Handle(
            new UpdateDemoWorkflowCommand(
                workflows[0].Id, "Không ghi chú", null, null, null, null, null, null, false, null,
                null, null),
            default);

        (await act.Should().ThrowAsync<BusinessRuleException>()).Which.Code
            .Should().Be(ErrorCodes.DemoWorkflowChangeNoteRequired);
    }

    [Fact]
    public async Task Chu_tich_hoi_dong_KHONG_sua_duoc_danh_sach_da_chot()
    {
        var (teamId, _, supervisorId, termId) = Scenario();
        var workflows = SeedFreezableSet(teamId);

        var chairId = LecturerOnCouncilOfTeam(
            termId, teamId, "ct@fpt.edu.vn", "LEC03", CouncilRoles.Chair);

        await Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);
        _db.Context.ChangeTracker.Clear();

        // FR-REG-09 chỉ nhắc GVHD và phản biện. Mở cho Chair là tự ý nới quyền ghi lên dữ liệu
        // đã chốt.
        var act = () => Update(chairId, RoleNames.Lecturer).Handle(
            new UpdateDemoWorkflowCommand(
                workflows[0].Id, "Chủ tịch sửa", null, null, null, null, null, null, false, null,
                null, "Có ghi chú đàng hoàng"),
            default);

        (await act.Should().ThrowAsync<ForbiddenException>()).Which.Code
            .Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Giang_vien_khong_lien_quan_toi_nhom_KHONG_sua_duoc_danh_sach_da_chot()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        var workflows = SeedFreezableSet(teamId);

        var outsider = _db.AddLecturer("ngoai@fpt.edu.vn", "LEC09");

        await Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);
        _db.Context.ChangeTracker.Clear();

        var act = () => Update(outsider.UserId, RoleNames.Lecturer).Handle(
            new UpdateDemoWorkflowCommand(
                workflows[0].Id, "Người ngoài sửa", null, null, null, null, null, null, false, null,
                null, "Có ghi chú"),
            default);

        (await act.Should().ThrowAsync<ForbiddenException>()).Which.Code
            .Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Phan_bien_cua_NHOM_KHAC_KHONG_sua_duoc()
    {
        var (teamId, _, supervisorId, termId) = Scenario();
        var workflows = SeedFreezableSet(teamId);

        // Phản biện thật, nhưng của một nhóm khác — lớp 2 của NFR-05 phải chặn theo NHÓM.
        var otherLeader = _db.AddStudent("leader2@fpt.edu.vn", "SE000002");
        var otherTeam = _db.AddTeam(termId, "FA26SE122", otherLeader.UserId);

        var otherReviewerId = LecturerOnCouncilOfTeam(
            termId, otherTeam.Id, "pb2@fpt.edu.vn", "LEC04");

        await Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);
        _db.Context.ChangeTracker.Clear();

        var act = () => Update(otherReviewerId, RoleNames.Lecturer).Handle(
            new UpdateDemoWorkflowCommand(
                workflows[0].Id, "Phản biện nhóm khác sửa", null, null, null, null, null, null,
                false, null, null, "Có ghi chú"),
            default);

        (await act.Should().ThrowAsync<ForbiddenException>()).Which.Code
            .Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    // ── FR-REG-08 · Đọc danh sách ──────────────────────────────────────────────

    [Fact]
    public async Task Danh_sach_workflow_tra_kem_blocker_de_leader_biet_con_thieu_gi()
    {
        var (teamId, leaderId, _, _) = Scenario();
        var useCase = _db.AddUseCase(teamId, "UC-01");
        _db.AddDemoWorkflow(teamId, "WF01", useCaseIds: useCase.Id);

        var result = await List(leaderId, RoleNames.Student).Handle(
            new ListDemoWorkflowsQuery(teamId), default);

        result.FrozenAt.Should().BeNull();
        result.MinWorkflows.Should().Be(DemoWorkflowRules.MinWorkflows);
        result.MaxWorkflows.Should().Be(DemoWorkflowRules.MaxWorkflows);

        result.FreezeBlockers.Should().HaveCount(
            2,
            "còn thiếu cả số lượng và nhánh ngoại lệ — màn hình của leader phải thấy ngay cả hai "
            + "thay vì chờ GVHD bấm chốt mới biết");
    }

    [Fact]
    public async Task Main_actor_chua_duoc_phu_la_CANH_BAO_chu_khong_chan_chot()
    {
        var (teamId, _, supervisorId, _) = Scenario();

        // Baseline khai hai actor; mọi workflow chỉ có "Student".
        _db.AddRegistrationVersion(
            teamId,
            status: RegistrationVersionStatuses.Baseline,
            actorName: "Lecturer",
            featureCodes: "FR-01");

        SeedFreezableSet(teamId);

        var before = await List(supervisorId, RoleNames.Lecturer).Handle(
            new ListDemoWorkflowsQuery(teamId), default);

        before.UncoveredActors.Should().Equal(
            new[] { "Lecturer" },
            "BR-26 ghi rõ \"cảnh báo nếu thiếu\" — tên actor là chữ người gõ nên so khớp chúng "
            + "không đủ chắc để từ chối một lệnh chốt");
        before.FreezeBlockers.Should().BeEmpty("cảnh báo KHÔNG nằm trong blocker");

        var frozen = await Freeze(supervisorId).Handle(new FreezeDemoWorkflowsCommand(teamId), default);
        frozen.FrozenAt.Should().NotBeNull("thiếu actor vẫn chốt được");
    }

    public void Dispose() => _db.Dispose();
}
