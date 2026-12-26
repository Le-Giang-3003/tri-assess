using ClosedXML.Excel;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Registration.Common;
using TriAssess.Application.Registration.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Registration;
using TriAssess.Infrastructure.Registration;

namespace TriAssess.Application.UnitTests.Registration;

/// <summary>
/// FR-REG-10 · Ma trận truy vết: tính năng baseline → use case → workflow → kết quả demo.
/// </summary>
/// <remarks>
/// Cột quan trọng nhất của ma trận là <i>tính năng baseline CHƯA CÓ use case hoàn thành</i>, và
/// "hoàn thành" ở đây phải đi qua BR-33 — nếu nó đếm theo lời khai của nhóm thì ma trận nói nhóm
/// đã làm xong những thứ chưa ai thấy chạy, tức đúng thứ hồ sơ minh chứng tồn tại để ngăn.
/// </remarks>
public sealed class TraceabilityMatrixTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 9);

    private AssignmentGuard Guard() => new(_db.Context);

    private RegistrationAccess Access(int callerUserId, params string[] roles) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId, Roles = roles }, Guard());

    private TraceabilityMatrixBuilder Builder() => new(_db.Context, _clock);

    private GetTraceabilityMatrixQueryHandler Get(int callerUserId, params string[] roles) =>
        new(Access(callerUserId, roles), Builder());

    private ExportTraceabilityMatrixQueryHandler Export(int callerUserId, params string[] roles) =>
        new(Access(callerUserId, roles), Builder(), new ClosedXmlTraceabilityMatrixExporter());

    private (int TeamId, int LeaderId, int SupervisorId, int TermId) Scenario()
    {
        var term = _db.AddTerm(baselineDeadline: _clock.UtcNow.AddDays(7));
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var supervisor = _db.AddLecturer("gvhd@fpt.edu.vn", "LEC01");
        var team = _db.AddTeam(term.Id, "FA26SE121", leader.UserId, supervisor.UserId);

        return (team.Id, leader.UserId, supervisor.UserId, term.Id);
    }

    [Fact]
    public async Task Ma_tran_noi_tinh_nang_qua_use_case_den_workflow_va_ket_qua_demo()
    {
        var (teamId, leaderId, _, _) = Scenario();

        var baseline = _db.AddRegistrationVersion(
            teamId,
            status: RegistrationVersionStatuses.Baseline,
            featureCodes: ["FR-01", "FR-02"]);

        var firstFeature = baseline.Features.Single(f => f.Code == "FR-01");

        var passed = _db.AddUseCase(
            teamId, "UC-01",
            featureId: firstFeature.Id,
            teamStatus: UseCaseTeamStatuses.Completed,
            demoResult: UseCaseDemoResults.Passed);

        _db.AddDemoWorkflow(
            teamId, "WF01",
            frozenAt: _clock.UtcNow,
            demoResult: UseCaseDemoResults.Passed,
            useCaseIds: passed.Id);

        var matrix = await Get(leaderId).Handle(new GetTraceabilityMatrixQuery(teamId), default);

        matrix.ProjectCode.Should().Be("FA26SE121");
        matrix.BaselineVersionLabel.Should().Be("1.0");
        matrix.SourceVersionLabel.Should().Be("1.0");
        matrix.GeneratedAt.Should().Be(_clock.UtcNow);

        var covered = matrix.Features.Single(f => f.Code == "FR-01");
        covered.HasCompletedUseCase.Should().BeTrue();
        covered.UseCases.Should().ContainSingle()
            .Which.Workflows.Should().ContainSingle()
            .Which.Code.Should().Be("WF01");

        matrix.Features.Single(f => f.Code == "FR-02").UseCases.Should().BeEmpty();
        matrix.Summary.FeaturesWithoutUseCase.Should().Be(1);
        matrix.Summary.FeaturesWithoutCompletedUseCase.Should().Be(1);
        matrix.Summary.CompletedUseCaseCount.Should().Be(1);
        matrix.Summary.FrozenWorkflowCount.Should().Be(1);
    }

    [Fact]
    public async Task Co_phien_ban_phieu_moi_thi_use_case_van_theo_ma_tinh_nang()
    {
        var (teamId, leaderId, _, _) = Scenario();

        var old = _db.AddRegistrationVersion(teamId, featureCodes: ["FR-01", "FR-02"]);
        _db.AddUseCase(teamId, "UC-01", featureId: old.Features.Single(f => f.Code == "FR-01").Id);
        _db.AddUseCase(teamId, "UC-02", featureId: old.Features.Single(f => f.Code == "FR-02").Id);

        // Bản mới chép tính năng thành dòng MỚI (id khác) và bỏ FR-02.
        _db.AddRegistrationVersion(teamId, sequence: 2, featureCodes: "FR-01");

        var matrix = await Get(leaderId).Handle(new GetTraceabilityMatrixQuery(teamId), default);

        matrix.Features.Should().ContainSingle()
            .Which.UseCases.Select(u => u.Code).Should().Equal("UC-01");
        matrix.UnlinkedUseCases.Select(u => u.Code).Should().Equal(
            ["UC-02"], "tính năng của nó không còn trong phiếu, không được biến mất khỏi ma trận");
    }

    [Fact]
    public async Task Tinh_nang_co_use_case_nhom_khai_xong_nhung_demo_chua_dat_van_la_chua_hoan_thanh()
    {
        var (teamId, leaderId, _, _) = Scenario();

        var baseline = _db.AddRegistrationVersion(
            teamId, status: RegistrationVersionStatuses.Baseline, featureCodes: "FR-01");

        _db.AddUseCase(
            teamId, "UC-01",
            featureId: baseline.Features.Single().Id,
            teamStatus: UseCaseTeamStatuses.Completed,
            demoResult: UseCaseDemoResults.NotDemoed);

        var matrix = await Get(leaderId).Handle(new GetTraceabilityMatrixQuery(teamId), default);

        matrix.Features.Single().HasCompletedUseCase.Should().BeFalse(
            "BR-33: hoàn thành CHỈ KHI demo đạt — đếm theo lời khai thì ma trận nói nhóm đã làm "
            + "xong những thứ chưa ai thấy chạy");

        matrix.Summary.FeaturesWithoutCompletedUseCase.Should().Be(1);
        matrix.Summary.CompletedUseCaseCount.Should().Be(0);
        matrix.Summary.ClaimedButNotVerifiedCount.Should().Be(
            1, "khoảng cách giữa lời hứa và thứ đã chứng minh được phải hiện ra thành một con số");
    }

    [Fact]
    public async Task Tinh_nang_chi_con_use_case_da_bo_thi_van_la_chua_hoan_thanh()
    {
        var (teamId, leaderId, _, _) = Scenario();

        var baseline = _db.AddRegistrationVersion(
            teamId, status: RegistrationVersionStatuses.Baseline, featureCodes: "FR-01");

        _db.AddUseCase(
            teamId, "UC-01",
            featureId: baseline.Features.Single().Id,
            teamStatus: UseCaseTeamStatuses.Dropped,
            demoResult: UseCaseDemoResults.Passed,
            changeNote: "Bỏ vì gộp vào UC-02");

        var matrix = await Get(leaderId).Handle(new GetTraceabilityMatrixQuery(teamId), default);

        matrix.Features.Single().HasCompletedUseCase.Should().BeFalse(
            "use case bị bỏ không còn là lời hứa, nên nó không chứng minh được tính năng nào");
    }

    [Fact]
    public async Task Tinh_nang_khai_ngoai_pham_vi_bi_loai_khoi_moi_mau_so()
    {
        var (teamId, leaderId, _, _) = Scenario();

        var baseline = _db.AddRegistrationVersion(
            teamId, status: RegistrationVersionStatuses.Baseline, featureCodes: ["FR-01", "FR-02"]);

        var outOfScope = baseline.Features.Single(f => f.Code == "FR-02");
        outOfScope.IsOutOfScope = true;
        _db.Context.SaveChanges();

        var matrix = await Get(leaderId).Handle(new GetTraceabilityMatrixQuery(teamId), default);

        matrix.Summary.FeatureCount.Should().Be(2);
        matrix.Summary.InScopeFeatureCount.Should().Be(1);
        matrix.Summary.FeaturesWithoutCompletedUseCase.Should().Be(
            1,
            "nhóm đã chủ động nói \"không làm cái này\", nên đòi use case cho nó là đếm sai");
    }

    [Fact]
    public async Task Use_case_chua_gan_tinh_nang_duoc_neu_rieng_la_lo_hong_truy_vet()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(
            teamId, status: RegistrationVersionStatuses.Baseline, featureCodes: "FR-01");
        _db.AddUseCase(teamId, "UC-09");

        var matrix = await Get(leaderId).Handle(new GetTraceabilityMatrixQuery(teamId), default);

        matrix.UnlinkedUseCases.Should().ContainSingle().Which.Code.Should().Be("UC-09");
        matrix.Features.Single().UseCases.Should().BeEmpty();
    }

    [Fact]
    public async Task Chua_chot_baseline_thi_ma_tran_dung_tren_ban_moi_nhat_va_noi_ro_dieu_do()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");
        _db.AddRegistrationVersion(teamId, sequence: 2, actorName: "Student", featureCodes: "FR-02");

        var matrix = await Get(leaderId).Handle(new GetTraceabilityMatrixQuery(teamId), default);

        matrix.BaselineVersionLabel.Should().BeNull(
            "nói rằng đây là baseline thì sai, nên hai field được tách ra");
        matrix.SourceVersionLabel.Should().Be("1.1", "dùng bản mới nhất để nhóm vẫn tự soi được");
        matrix.Features.Single().Code.Should().Be("FR-02");
    }

    [Fact]
    public async Task Nhom_chua_co_phieu_nao_thi_ma_tran_rong_chu_khong_loi()
    {
        var (teamId, leaderId, _, _) = Scenario();

        var matrix = await Get(leaderId).Handle(new GetTraceabilityMatrixQuery(teamId), default);

        matrix.Features.Should().BeEmpty();
        matrix.SourceVersionLabel.Should().BeNull();
        matrix.Summary.InScopeFeatureCount.Should().Be(0);
    }

    [Fact]
    public async Task Sinh_vien_nhom_khac_khong_doc_duoc_ma_tran()
    {
        var (teamId, _, _, termId) = Scenario();
        var outsider = _db.AddStudent("ngoai@fpt.edu.vn", "SE000099");
        _db.AddTeam(termId, "FA26SE999", outsider.UserId);

        var act = () => Get(outsider.UserId, RoleNames.Student)
            .Handle(new GetTraceabilityMatrixQuery(teamId), default);

        var error = await act.Should().ThrowAsync<ForbiddenException>();
        error.Which.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Thanh_vien_hoi_dong_cham_nhom_doc_duoc_ma_tran_cua_nhom_do()
    {
        // Nhánh `+council(session)` — mở được từ khi module SCH tạo ra CouncilMembers và
        // ReviewSessions. Hội đồng cần phạm vi đã duyệt để đối chiếu với thứ nhóm demo (BR-33),
        // nên quyền đọc này KHÔNG chờ tới JudgmentLockedAt: BR-31 chỉ che bằng chứng Industry.
        var (teamId, _, _, termId) = Scenario();

        var reviewer = _db.AddLecturer("phanbien@fpt.edu.vn", "LEC77");
        var framework = _db.AddFramework(code: "SE-REG-COUNCIL");
        var round = _db.AddRound(termId, frameworkId: framework.Id, sequence: 4);
        var slots = _db.AddTimeSlots(round.Id, dayCount: 1, slotsPerDay: 1);

        var council = _db.AddCouncil(round.Id, "C4-01", null,
            (reviewer.UserId, CouncilRoles.Reviewer));

        var councilSlot = _db.AddCouncilSlot(council.Id, slots[0].Id);
        _db.AddReviewSession(round.Id, councilSlot.Id, teamId);

        var matrix = await Get(reviewer.UserId, RoleNames.Lecturer)
            .Handle(new GetTraceabilityMatrixQuery(teamId), default);

        matrix.TeamId.Should().Be(teamId);
    }

    [Fact]
    public async Task Thanh_vien_hoi_dong_cua_nhom_KHAC_van_bi_chan()
    {
        var (teamId, _, _, termId) = Scenario();

        var otherStudent = _db.AddStudent("khac@fpt.edu.vn", "SE000077");
        var otherTeam = _db.AddTeam(termId, "FA26SE777", otherStudent.UserId);

        var reviewer = _db.AddLecturer("phanbien2@fpt.edu.vn", "LEC78");
        var framework = _db.AddFramework(code: "SE-REG-COUNCIL-2");
        var round = _db.AddRound(termId, frameworkId: framework.Id, sequence: 4);
        var slots = _db.AddTimeSlots(round.Id, dayCount: 1, slotsPerDay: 1);

        var council = _db.AddCouncil(round.Id, "C4-01", null,
            (reviewer.UserId, CouncilRoles.Reviewer));

        var councilSlot = _db.AddCouncilSlot(council.Id, slots[0].Id);

        // Hội đồng này chấm nhóm KHÁC.
        _db.AddReviewSession(round.Id, councilSlot.Id, otherTeam.Id);

        var act = () => Get(reviewer.UserId, RoleNames.Lecturer)
            .Handle(new GetTraceabilityMatrixQuery(teamId), default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Doc_ma_tran_cua_nhom_khong_ton_tai_thi_NOT_FOUND()
    {
        var (_, leaderId, _, _) = Scenario();

        var act = () => Get(leaderId).Handle(new GetTraceabilityMatrixQuery(9999), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ── FR-REG-10 · Xuất xlsx (NFR-14) ─────────────────────────────────────────

    [Fact]
    public async Task Xuat_xlsx_co_ba_sheet_va_dung_cung_du_lieu_voi_ban_tren_man_hinh()
    {
        var (teamId, leaderId, _, _) = Scenario();

        var baseline = _db.AddRegistrationVersion(
            teamId, status: RegistrationVersionStatuses.Baseline, featureCodes: ["FR-01", "FR-02"]);

        var passed = _db.AddUseCase(
            teamId, "UC-01",
            featureId: baseline.Features.Single(f => f.Code == "FR-01").Id,
            teamStatus: UseCaseTeamStatuses.Completed,
            demoResult: UseCaseDemoResults.Passed);

        _db.AddDemoWorkflow(
            teamId, "WF01", frozenAt: _clock.UtcNow, useCaseIds: passed.Id);

        var file = await Export(leaderId).Handle(new ExportTraceabilityMatrixQuery(teamId), default);

        file.FileName.Should().Be("traceability-FA26SE121-20261023-0900.xlsx");
        file.ContentType.Should().Be(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        using var stream = new MemoryStream(file.Content);
        using var workbook = new XLWorkbook(stream);

        workbook.Worksheets.Select(w => w.Name).Should().Equal(
            new[] { "Tổng hợp", "Ma trận", "Chưa hoàn thành" });

        var matrixSheet = workbook.Worksheet("Ma trận");
        matrixSheet.Cell(1, 1).GetString().Should().Be("Mã tính năng");

        // FR-01 có use case và workflow → một dòng đầy đủ; FR-02 chưa có gì → vẫn một dòng.
        matrixSheet.Cell(2, 1).GetString().Should().Be("FR-01");
        matrixSheet.Cell(2, 6).GetString().Should().Be("UC-01");
        matrixSheet.Cell(2, 13).GetString().Should().Be("WF01");

        matrixSheet.Cell(3, 1).GetString().Should().Be("FR-02");
        matrixSheet.Cell(3, 6).GetString().Should().BeEmpty(
            "tính năng chưa có use case vẫn phải có một dòng — bỏ nó đi thì đúng những lỗ hổng "
            + "của chuỗi truy vết lại là thứ không xuất hiện trong bản xuất");

        var incomplete = workbook.Worksheet("Chưa hoàn thành");
        incomplete.Cell(2, 1).GetString().Should().Be("FR-02");
        incomplete.Cell(3, 1).GetString().Should().BeEmpty("FR-01 đã có use case demo đạt");
    }

    public void Dispose() => _db.Dispose();
}
