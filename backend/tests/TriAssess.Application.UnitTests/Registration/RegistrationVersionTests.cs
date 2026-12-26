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
/// FR-REG-01…05 · Chuỗi phiên bản phiếu đăng ký, và BR-25.
/// </summary>
/// <remarks>
/// BR-25 có ba phần và cả ba được kiểm ở đây, vì cả ba đều có hệ quả thật nếu sai: <b>v1.0 bất
/// biến</b> (nếu sửa được thì Record of Changes của mọi bản sau mất gốc để đối chiếu),
/// <b>không tạo phiên bản sau baseline</b> (nếu tạo được thì phạm vi trôi đi sau khi đã chốt), và
/// <b>baseline chỉ trước hạn của kỳ</b> (nếu chốt muộn được thì hạn tuần 6 là vô nghĩa).
/// </remarks>
public sealed class RegistrationVersionTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 9);
    private readonly FakeRegistrationFormStore _formStore = new();
    private readonly FakeEmailSender _emailSender = new();

    private AssignmentGuard Guard() => new(_db.Context);

    private RegistrationAccess Access(int callerUserId, params string[] roles) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId, Roles = roles }, Guard());

    private LoadInitialRegistrationVersionCommandHandler LoadInitial(
        int callerUserId, params string[] roles) =>
        new(_db.Context, Access(callerUserId, roles), _formStore, _clock);

    private CreateRegistrationVersionCommandHandler CreateVersion(int callerUserId) =>
        new(_db.Context,
            Access(callerUserId, RoleNames.Student),
            new FakeCurrentUser { UserId = callerUserId },
            Guard());

    private UpdateRegistrationVersionCommandHandler UpdateVersion(int callerUserId) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId }, Guard());

    private SubmitRegistrationVersionCommandHandler Submit(int callerUserId) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId }, Guard(), _formStore, _clock);

    private ApproveRegistrationVersionCommandHandler Approve(int callerUserId) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId }, Guard(), _clock);

    private ReturnRegistrationVersionCommandHandler Return(int callerUserId) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId }, Guard());

    private SetRegistrationBaselineCommandHandler SetBaseline(int callerUserId) =>
        new(_db.Context, new FakeCurrentUser { UserId = callerUserId }, Guard(), _emailSender, _clock);

    private ListRegistrationVersionsQueryHandler ListVersions(int callerUserId, params string[] roles) =>
        new(_db.Context, Access(callerUserId, roles));

    private DownloadRegistrationFormQueryHandler Download(int callerUserId, params string[] roles) =>
        new(_db.Context, Access(callerUserId, roles), _formStore);

    private static LoadInitialRegistrationVersionCommand InitialCommand(
        int teamId,
        params string[] featureCodes) =>
        new(teamId,
            "phieu-dang-ky.pdf",
            new MemoryStream("noi dung phieu"u8.ToArray()),
            featureCodes
                .Select(code => new RegisteredFeatureInput(code, $"Tính năng {code}", "Student", null, false))
                .ToList());

    /// <summary>
    /// Một nhóm đủ dùng cho mọi test dưới đây: kỳ có hạn chốt baseline, leader, và GVHD.
    /// </summary>
    private (int TeamId, int LeaderId, int SupervisorId, int TermId) Scenario(
        DateTime? baselineDeadline = null)
    {
        var term = _db.AddTerm(baselineDeadline: baselineDeadline ?? _clock.UtcNow.AddDays(7));
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var supervisor = _db.AddLecturer("gvhd@fpt.edu.vn", "LEC01");
        var team = _db.AddTeam(term.Id, "FA26SE121", leader.UserId, supervisor.UserId);

        return (team.Id, leader.UserId, supervisor.UserId, term.Id);
    }

    // ── FR-REG-04 · Tải file phiếu ──────────────────────────────────────────────

    [Fact]
    public async Task Tai_file_phieu_tra_dung_noi_dung_va_tu_choi_khi_ma_bam_da_lech()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        var loaded = await LoadInitial(supervisorId, RoleNames.Lecturer)
            .Handle(InitialCommand(teamId, "FR-01"), default);
        var query = new DownloadRegistrationFormQuery(loaded.Version.Id);

        var file = await Download(supervisorId, RoleNames.Lecturer).Handle(query, default);

        file.FileName.Should().Be("phieu-dang-ky.pdf");
        file.ContentType.Should().Be("application/pdf");
        using (var reader = new StreamReader(file.Content))
        {
            (await reader.ReadToEndAsync()).Should().Be(
                "noi dung phieu", "sau khi băm phải tua về đầu, không thì người dùng nhận file rỗng");
        }

        var version = await _db.Context.RegistrationFormVersions.SingleAsync();
        version.Sha256 = new string('a', 64);
        await _db.Context.SaveChangesAsync();

        var act = () => Download(supervisorId, RoleNames.Lecturer).Handle(query, default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.RegistrationFileChecksumMismatch);
    }

    // ── FR-REG-01 · Nạp phiếu v1.0 ──────────────────────────────────────────────

    [Fact]
    public async Task Nap_phieu_v1_tao_ban_Approved_kem_tinh_nang_va_SHA256()
    {
        var (teamId, _, supervisorId, _) = Scenario();

        var result = await LoadInitial(supervisorId, RoleNames.Lecturer)
            .Handle(InitialCommand(teamId, "fr-01", "FR-02"), default);

        result.Version.VersionLabel.Should().Be("1.0");
        result.Version.Sequence.Should().Be(1);
        result.Version.Status.Should().Be(
            RegistrationVersionStatuses.Approved,
            "v1.0 là tờ phiếu đã đăng ký ngoài hệ thống nên nó không đi qua Draft → Submitted");
        result.Version.ApprovedByLecturerId.Should().Be(supervisorId);
        result.Version.IsEditable.Should().BeFalse("v1.0 không bao giờ sửa được (BR-25)");

        result.Version.Sha256.Should().NotBeNull().And.HaveLength(64, "SHA-256 hex là 64 ký tự (NFR-12)");
        result.Version.Sha256.Should().MatchRegex("^[0-9a-f]{64}$", "băm được lưu dạng hex chữ thường");

        result.Features.Select(f => f.Code).Should().Equal(
            new[] { "FR-01", "FR-02" }, "mã tính năng được chuẩn hoá chữ hoa và sắp theo mã");
    }

    [Fact]
    public async Task Nap_phieu_v1_chi_co_file_van_tao_ban_Approved_va_leader_tao_duoc_ban_sau()
    {
        var (teamId, leaderId, supervisorId, _) = Scenario();

        var result = await LoadInitial(supervisorId, RoleNames.Lecturer)
            .Handle(InitialCommand(teamId), default);

        result.Version.Status.Should().Be(RegistrationVersionStatuses.Approved);
        result.Features.Should().BeEmpty();

        var draft = await CreateVersion(leaderId).Handle(
            new CreateRegistrationVersionCommand(teamId), default);

        draft.Version.IsEditable.Should().BeTrue("đây là nơi trưởng nhóm khai tính năng");
    }

    [Fact]
    public async Task Nap_phieu_v1_lan_hai_thi_bi_REGISTRATION_INITIAL_VERSION_EXISTS()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");

        var act = () => LoadInitial(supervisorId, RoleNames.Lecturer)
            .Handle(InitialCommand(teamId, "FR-02"), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.RegistrationInitialVersionExists);
    }

    [Fact]
    public async Task Nap_phieu_v1_bang_file_sai_duoi_thi_bi_UNSUPPORTED_MEDIA_TYPE()
    {
        var (teamId, _, supervisorId, _) = Scenario();

        var command = new LoadInitialRegistrationVersionCommand(
            teamId,
            "phieu.xlsx",
            new MemoryStream("x"u8.ToArray()),
            [new RegisteredFeatureInput("FR-01", "Tính năng", "Student", null, false)]);

        var act = () => LoadInitial(supervisorId, RoleNames.Lecturer)
            .Handle(command, default);

        (await act.Should().ThrowAsync<AppException>()).Which.StatusCode.Should().Be(415);

        _formStore.SavedKeys.Should().BeEmpty(
            "đuôi file bị từ chối TRƯỚC khi ghi, để không để lại file rác trong kho");
    }

    [Fact]
    public async Task GVHD_cua_nhom_khac_nap_phieu_v1_thi_bi_FORBIDDEN_ASSIGNMENT()
    {
        var (teamId, _, _, termId) = Scenario();
        var outsider = _db.AddLecturer("gv-khac@fpt.edu.vn", "LEC99");
        _db.AddTeam(termId, "FA26SE999", supervisorLecturerId: outsider.UserId);

        var act = () => LoadInitial(outsider.UserId, RoleNames.Lecturer)
            .Handle(InitialCommand(teamId, "FR-01"), default);

        var error = await act.Should().ThrowAsync<ForbiddenException>();
        error.Which.Code.Should().Be(
            ErrorCodes.ForbiddenAssignment,
            "role Lecturer là lớp 1, GVHD của chính nhóm này là lớp 2 (NFR-05)");
    }

    [Fact]
    public async Task ProgramManager_nap_duoc_phieu_v1_cho_nhom_minh_khong_huong_dan()
    {
        var (teamId, _, _, _) = Scenario();
        var pm = _db.AddLecturer("pm@fpt.edu.vn", "PM01");

        var result = await LoadInitial(pm.UserId, RoleNames.ProgramManager)
            .Handle(InitialCommand(teamId, "FR-01"), default);

        result.Version.ApprovedByLecturerId.Should().Be(
            pm.UserId, "PM nạp hàng loạt sau khi phòng đào tạo chốt danh sách đề tài");
    }

    // ── FR-REG-02 · Phiên bản mới và Record of Changes ──────────────────────────

    [Fact]
    public async Task Tao_phien_ban_moi_chep_tinh_nang_cua_ban_truoc()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: ["FR-01", "FR-02"]);

        var result = await CreateVersion(leaderId).Handle(new CreateRegistrationVersionCommand(teamId), default);

        result.Version.VersionLabel.Should().Be("1.1", "thứ tự 2 ứng với nhãn 1.1");
        result.Version.Sequence.Should().Be(2);
        result.Version.Status.Should().Be(RegistrationVersionStatuses.Draft);
        result.Version.IsEditable.Should().BeTrue();

        result.Features.Select(f => f.Code).Should().Equal(
            new[] { "FR-01", "FR-02" },
            "tiêu chí chấp nhận của FR-REG-02: tính năng được CHÉP từ bản trước");

        result.Changes.Should().BeEmpty(
            "Record of Changes mô tả thay đổi của CHÍNH bản mới nên nó bắt đầu rỗng");

        result.Version.Sha256.Should().BeNull("bản mới phải được gửi kèm file của chính nó (FR-REG-03)");
    }

    [Fact]
    public async Task Tao_phien_ban_khi_chua_co_v1_thi_bi_REGISTRATION_INITIAL_VERSION_MISSING()
    {
        var (teamId, leaderId, _, _) = Scenario();

        var act = () => CreateVersion(leaderId).Handle(new CreateRegistrationVersionCommand(teamId), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.RegistrationInitialVersionMissing);
    }

    [Fact]
    public async Task Tao_phien_ban_sau_baseline_thi_bi_REGISTRATION_BASELINE_EXISTS()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(teamId, status: RegistrationVersionStatuses.Baseline, featureCodes: "FR-01");

        var act = () => CreateVersion(leaderId).Handle(new CreateRegistrationVersionCommand(teamId), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(
            ErrorCodes.RegistrationBaselineExists,
            "BR-25: không tạo phiên bản sau baseline — phạm vi chính thức phải đứng yên");
        error.Which.Extensions!["baselineVersionLabel"].Should().Be("1.0");
    }

    [Fact]
    public async Task Tao_phien_ban_khi_dang_co_ban_cho_thi_bi_REGISTRATION_VERSION_PENDING()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");
        _db.AddRegistrationVersion(teamId, sequence: 2, status: RegistrationVersionStatuses.Submitted);

        var act = () => CreateVersion(leaderId).Handle(new CreateRegistrationVersionCommand(teamId), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.RegistrationVersionPending);

        // `currentStatus`, KHÔNG phải `status`: field phụ trùng tên field chuẩn của RFC 9457 sẽ
        // ghi đè `status` của envelope lỗi, và `ApiProblemFactory` chặn thẳng việc đó.
        error.Which.Extensions!["currentStatus"].Should().Be(RegistrationVersionStatuses.Submitted);
    }

    [Fact]
    public async Task Thanh_vien_khong_phai_leader_khong_tao_duoc_phien_ban()
    {
        var (teamId, _, _, _) = Scenario();
        var member = _db.AddStudent("member@fpt.edu.vn", "SE000002");
        _db.Context.TeamMembers.Add(new TeamMember
        {
            TeamId = teamId,
            StudentId = member.UserId,
            IsLeader = false,
            JoinedAt = TestDatabase.Now,
        });
        _db.Context.SaveChanges();
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");

        var act = () => CreateVersion(member.UserId)
            .Handle(new CreateRegistrationVersionCommand(teamId), default);

        var error = await act.Should().ThrowAsync<ForbiddenException>();
        error.Which.Code.Should().Be(ErrorCodes.ForbiddenAssignment, "BR-05: chỉ leader ghi");
    }

    [Fact]
    public async Task Sua_ban_v1_thi_bi_REGISTRATION_INITIAL_VERSION_IMMUTABLE()
    {
        var (teamId, leaderId, _, _) = Scenario();
        var v1 = _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");

        var act = () => UpdateVersion(leaderId).Handle(
            new UpdateRegistrationVersionCommand(v1.Id, null, null), default);

        var error = await act.Should().ThrowAsync<LockedException>();
        error.Which.Code.Should().Be(
            ErrorCodes.RegistrationInitialVersionImmutable,
            "423 chứ không 409: thử lại là vô ích, v1.0 không bao giờ sửa được (BR-25)");
    }

    [Fact]
    public async Task Sua_ban_da_gui_thi_bi_REGISTRATION_VERSION_NOT_DRAFT()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");
        var submitted = _db.AddRegistrationVersion(
            teamId, sequence: 2, status: RegistrationVersionStatuses.Submitted);

        var act = () => UpdateVersion(leaderId).Handle(
            new UpdateRegistrationVersionCommand(submitted.Id, null, null), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(
            ErrorCodes.RegistrationVersionNotDraft,
            "409 chứ không 423: GVHD trả lại là sửa được tiếp");
    }

    [Fact]
    public async Task Sua_phien_ban_thay_ca_tap_tinh_nang_va_Record_of_Changes()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: ["FR-01", "FR-02"]);
        var draft = await CreateVersion(leaderId).Handle(new CreateRegistrationVersionCommand(teamId), default);

        var result = await UpdateVersion(leaderId).Handle(
            new UpdateRegistrationVersionCommand(
                draft.Version.Id,
                Features:
                [
                    new RegisteredFeatureInput("FR-01", "Tính năng đã sửa", "Student", "Should", false),
                    new RegisteredFeatureInput("FR-03", "Tính năng mới", "Lecturer", null, true),
                ],
                Changes:
                [
                    new RegistrationChangeInput("Modified", "Thu hẹp FR-01", null, "Biên bản Review 1 mục 3"),
                    new RegistrationChangeInput("Added", "Thêm FR-03", null, "Góp ý của GVHD"),
                ]),
            default);

        result.Features.Select(f => f.Code).Should().Equal(
            new[] { "FR-01", "FR-03" }, "FR-02 bị bỏ khỏi tập");
        result.Features.Single(f => f.Code == "FR-01").Priority.Should().Be("Should");
        result.Features.Single(f => f.Code == "FR-03").IsOutOfScope.Should().BeTrue();

        result.Changes.Select(c => c.Sequence).Should().Equal(
            new[] { 1, 2 }, "số thứ tự dòng là 1..n");
        result.Changes[0].ChangeType.Should().Be("Modified");
    }

    [Fact]
    public async Task Dong_Record_of_Changes_khong_co_can_cu_thi_bi_REGISTRATION_CHANGE_REASON_REQUIRED()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");
        var draft = await CreateVersion(leaderId).Handle(new CreateRegistrationVersionCommand(teamId), default);

        var act = () => UpdateVersion(leaderId).Handle(
            new UpdateRegistrationVersionCommand(
                draft.Version.Id,
                null,
                Changes:
                [
                    new RegistrationChangeInput("Added", "Có căn cứ", null, "Biên bản Review 1"),
                    new RegistrationChangeInput("Added", "Không có căn cứ", null, null),
                ]),
            default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.RegistrationChangeReasonRequired);
        error.Which.Extensions!["sequence"].Should().Be(
            2, "thông điệp phải nói RÕ DÒNG NÀO sai, không chỉ nói có dòng sai");
    }

    [Fact]
    public async Task Sua_phien_ban_khong_lam_dut_lien_ket_use_case_voi_tinh_nang_khong_doi()
    {
        var (teamId, leaderId, _, _) = Scenario();
        var v1 = _db.AddRegistrationVersion(teamId, featureCodes: ["FR-01", "FR-02"]);
        var draft = await CreateVersion(leaderId).Handle(new CreateRegistrationVersionCommand(teamId), default);

        var keptFeatureId = await _db.Context.RegisteredFeatures
            .Where(f => f.FormVersionId == draft.Version.Id && f.Code == "FR-01")
            .Select(f => f.Id)
            .FirstAsync();

        var useCase = _db.AddUseCase(teamId, "UC-01", featureId: keptFeatureId);

        await UpdateVersion(leaderId).Handle(
            new UpdateRegistrationVersionCommand(
                draft.Version.Id,
                Features: [new RegisteredFeatureInput("FR-01", "Giữ nguyên", "Student", null, false)],
                Changes: null),
            default);

        _db.Context.ChangeTracker.Clear();
        var reloaded = await _db.Context.UseCases.FirstAsync(u => u.Id == useCase.Id);

        reloaded.FeatureId.Should().Be(
            keptFeatureId,
            "gộp theo mã chứ không xoá-rồi-thêm: xoá-rồi-thêm sẽ gỡ use case khỏi tính năng của "
            + "nó (khoá ngoại SetNull) và làm đứt chuỗi truy vết của FR-REG-10");

        _ = v1;
    }

    // ── FR-REG-03 · Gửi GVHD ───────────────────────────────────────────────────

    [Fact]
    public async Task Gui_phien_ban_luu_file_va_SHA256_roi_chuyen_sang_Submitted()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");
        var draft = await CreateVersion(leaderId).Handle(new CreateRegistrationVersionCommand(teamId), default);

        var result = await Submit(leaderId).Handle(
            new SubmitRegistrationVersionCommand(
                draft.Version.Id, "phieu-v11.docx", new MemoryStream("noi dung v1.1"u8.ToArray())),
            default);

        result.Status.Should().Be(RegistrationVersionStatuses.Submitted);
        result.FileName.Should().Be("phieu-v11.docx");
        result.SubmittedAt.Should().Be(_clock.UtcNow);

        var expected = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData("noi dung v1.1"u8.ToArray())).ToLowerInvariant();

        result.Sha256.Should().Be(
            expected, "mã băm phải là băm THẬT của file đã gửi, nếu không thì NFR-12 vô nghĩa");
    }

    [Fact]
    public async Task Gui_phien_ban_chua_co_tinh_nang_thi_bi_REGISTRATION_FEATURES_REQUIRED()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(teamId);
        var draft = await CreateVersion(leaderId).Handle(new CreateRegistrationVersionCommand(teamId), default);

        var act = () => Submit(leaderId).Handle(
            new SubmitRegistrationVersionCommand(
                draft.Version.Id, "phieu-v11.docx", new MemoryStream("noi dung v1.1"u8.ToArray())),
            default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.RegistrationFeaturesRequired);

        (await _db.Context.RegistrationFormVersions.AsNoTracking().SingleAsync(v => v.Id == draft.Version.Id))
            .Status.Should().Be(RegistrationVersionStatuses.Draft);
    }

    // ── FR-REG-04 · Duyệt và trả lại ───────────────────────────────────────────

    [Fact]
    public async Task GVHD_duyet_phien_ban_da_gui()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");
        var submitted = _db.AddRegistrationVersion(
            teamId, sequence: 2, status: RegistrationVersionStatuses.Submitted);

        var result = await Approve(supervisorId).Handle(
            new ApproveRegistrationVersionCommand(submitted.Id), default);

        result.Status.Should().Be(RegistrationVersionStatuses.Approved);
        result.ApprovedByLecturerId.Should().Be(
            supervisorId, "ai duyệt thì người đó chịu trách nhiệm, không phải GVHD chính (BR-13)");
        result.ApprovedAt.Should().Be(_clock.UtcNow);
    }

    [Fact]
    public async Task Tra_lai_khong_kem_nhan_xet_thi_bi_REGISTRATION_RETURN_COMMENT_REQUIRED()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");
        var submitted = _db.AddRegistrationVersion(
            teamId, sequence: 2, status: RegistrationVersionStatuses.Submitted);

        var act = () => Return(supervisorId).Handle(
            new ReturnRegistrationVersionCommand(submitted.Id, "   "), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(
            ErrorCodes.RegistrationReturnCommentRequired,
            "mã riêng chứ không gộp vào VALIDATION_FAILED: đây là quy tắc nghiệp vụ của FR-REG-04");
    }

    [Fact]
    public async Task Tra_lai_dua_ve_Draft_va_giu_SubmittedAt_cung_nhan_xet()
    {
        var (teamId, leaderId, supervisorId, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");
        var submitted = _db.AddRegistrationVersion(
            teamId, sequence: 2, status: RegistrationVersionStatuses.Submitted, featureCodes: "FR-01");

        var returned = await Return(supervisorId).Handle(
            new ReturnRegistrationVersionCommand(submitted.Id, "Thiếu Record of Changes cho FR-02"),
            default);

        returned.Status.Should().Be(RegistrationVersionStatuses.Draft);
        returned.ReturnComment.Should().Be("Thiếu Record of Changes cho FR-02");
        returned.SubmittedAt.Should().NotBeNull(
            "SubmittedAt là bằng chứng bản này đã từng được gửi; xoá nó đi thì bản bị trả lại "
            + "trông giống bản chưa gửi lần nào");
        returned.IsEditable.Should().BeTrue("bị trả lại thì leader sửa được tiếp");

        // Và leader gửi lại được, với file mới.
        var resubmitted = await Submit(leaderId).Handle(
            new SubmitRegistrationVersionCommand(
                submitted.Id, "phieu-v11-sua.pdf", new MemoryStream("ban sua"u8.ToArray())),
            default);

        resubmitted.Status.Should().Be(RegistrationVersionStatuses.Submitted);
        resubmitted.ReturnComment.Should().NotBeNull(
            "nhận xét cũ là lịch sử: xoá nó là làm mất câu trả lời cho \"lần trước GVHD yêu cầu gì\"");
    }

    [Fact]
    public async Task Duyet_ban_chua_gui_thi_bi_REGISTRATION_VERSION_NOT_SUBMITTED()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        var v1 = _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");

        var act = () => Approve(supervisorId).Handle(
            new ApproveRegistrationVersionCommand(v1.Id), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.RegistrationVersionNotSubmitted);
    }

    // ── FR-REG-05 · Chốt baseline ──────────────────────────────────────────────

    [Fact]
    public async Task Chot_baseline_truoc_han_va_thong_bao_cho_moi_thanh_vien_nhom()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        var member = _db.AddStudent("member@fpt.edu.vn", "SE000002");
        _db.Context.TeamMembers.Add(new TeamMember
        {
            TeamId = teamId,
            StudentId = member.UserId,
            IsLeader = false,
            JoinedAt = TestDatabase.Now,
        });
        _db.Context.SaveChanges();

        var approved = _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");

        var result = await SetBaseline(supervisorId).Handle(
            new SetRegistrationBaselineCommand(approved.Id), default);

        result.Status.Should().Be(RegistrationVersionStatuses.Baseline);
        result.BaselineAt.Should().Be(_clock.UtcNow);

        _emailSender.BaselineNotices.Select(n => n.Email).Should().BeEquivalentTo(
            ["leader@fpt.edu.vn", "member@fpt.edu.vn"],
            "thông báo cho CẢ NHÓM: từ lúc này nhóm không tạo được phiên bản phiếu nào nữa (BR-25)");

        _emailSender.BaselineNotices.Should().AllSatisfy(notice =>
        {
            notice.ProjectCode.Should().Be("FA26SE121");
            notice.VersionLabel.Should().Be("1.0");
        });
    }

    [Fact]
    public async Task Chot_baseline_ban_chua_co_tinh_nang_thi_bi_REGISTRATION_FEATURES_REQUIRED()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        var approved = _db.AddRegistrationVersion(teamId);

        var act = () => SetBaseline(supervisorId).Handle(
            new SetRegistrationBaselineCommand(approved.Id), default);

        (await act.Should().ThrowAsync<BusinessRuleException>()).Which.Code.Should().Be(
            ErrorCodes.RegistrationFeaturesRequired,
            "sau baseline không tạo được phiên bản nào nữa, nên chốt v1.0 rỗng là khoá nhóm vĩnh viễn");

        _emailSender.BaselineNotices.Should().BeEmpty("chốt thất bại thì không gửi thông báo");
    }

    [Fact]
    public async Task Chot_baseline_sau_han_cua_ky_thi_bi_BASELINE_DEADLINE_PASSED()
    {
        var (teamId, _, supervisorId, _) = Scenario(baselineDeadline: _clock.UtcNow.AddDays(-1));
        var approved = _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");

        var act = () => SetBaseline(supervisorId).Handle(
            new SetRegistrationBaselineCommand(approved.Id), default);

        var error = await act.Should().ThrowAsync<BusinessRuleException>();
        error.Which.Code.Should().Be(ErrorCodes.BaselineDeadlinePassed, "BR-25: chốt trước hạn của kỳ");

        _emailSender.BaselineNotices.Should().BeEmpty("chốt thất bại thì không gửi thông báo");
    }

    [Fact]
    public async Task Ky_chua_dat_han_thi_chot_baseline_bi_BASELINE_DEADLINE_NOT_SET()
    {
        var term = _db.AddTerm(baselineDeadline: null);
        var leader = _db.AddStudent("leader@fpt.edu.vn", "SE000001");
        var supervisor = _db.AddLecturer("gvhd@fpt.edu.vn", "LEC01");
        var team = _db.AddTeam(term.Id, "FA26SE121", leader.UserId, supervisor.UserId);
        var approved = _db.AddRegistrationVersion(team.Id, featureCodes: "FR-01");

        var act = () => SetBaseline(supervisor.UserId).Handle(
            new SetRegistrationBaselineCommand(approved.Id), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(
            ErrorCodes.BaselineDeadlineNotSet,
            "coi \"không có hạn\" là \"lúc nào cũng được\" sẽ bỏ hẳn một nửa của BR-25");
    }

    [Fact]
    public async Task Chot_baseline_lan_hai_thi_bi_REGISTRATION_BASELINE_EXISTS()
    {
        var (teamId, _, supervisorId, _) = Scenario();
        _db.AddRegistrationVersion(teamId, status: RegistrationVersionStatuses.Baseline, featureCodes: "FR-01");
        var second = _db.AddRegistrationVersion(
            teamId, sequence: 2, status: RegistrationVersionStatuses.Approved);

        var act = () => SetBaseline(supervisorId).Handle(
            new SetRegistrationBaselineCommand(second.Id), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.RegistrationBaselineExists, "mỗi nhóm MỘT baseline");
    }

    [Fact]
    public void Hai_baseline_cho_mot_nhom_bi_unique_index_cua_database_chan()
    {
        var (teamId, _, _, _) = Scenario();
        _db.AddRegistrationVersion(teamId, status: RegistrationVersionStatuses.Baseline, featureCodes: "FR-01");

        var act = () => _db.AddRegistrationVersion(
            teamId, sequence: 2, status: RegistrationVersionStatuses.Baseline);

        act.Should().Throw<DbUpdateException>(
            "BR-25 \"mỗi nhóm một baseline\" được ép bằng unique index CÓ ĐIỀU KIỆN, không chỉ "
            + "bằng một lần kiểm trong code — BR-13 cho mỗi nhóm hai GVHD nên hai người có thể "
            + "cùng bấm chốt");
    }

    // ── FR-REG-01…05 · Đọc ─────────────────────────────────────────────────────

    [Fact]
    public async Task Danh_sach_phien_ban_tra_ve_moi_nhat_truoc()
    {
        var (teamId, leaderId, _, _) = Scenario();
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");
        _db.AddRegistrationVersion(teamId, sequence: 2, status: RegistrationVersionStatuses.Draft);

        var versions = await ListVersions(leaderId).Handle(
            new ListRegistrationVersionsQuery(teamId), default);

        versions.Select(v => v.VersionLabel).Should().Equal("1.1", "1.0");
    }

    [Fact]
    public async Task Sinh_vien_nhom_khac_khong_doc_duoc_phien_ban_cua_nhom_nay()
    {
        var (teamId, _, _, termId) = Scenario();
        var outsider = _db.AddStudent("ngoai@fpt.edu.vn", "SE000099");
        _db.AddTeam(termId, "FA26SE999", outsider.UserId);
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");

        var act = () => ListVersions(outsider.UserId, RoleNames.Student)
            .Handle(new ListRegistrationVersionsQuery(teamId), default);

        var error = await act.Should().ThrowAsync<ForbiddenException>();
        error.Which.Code.Should().Be(
            ErrorCodes.ForbiddenAssignment,
            "nội dung phiếu đăng ký là dữ liệu riêng của nhóm");
    }

    [Fact]
    public async Task ProgramManager_doc_duoc_phien_ban_cua_moi_nhom()
    {
        var (teamId, _, _, _) = Scenario();
        var pm = _db.AddLecturer("pm@fpt.edu.vn", "PM01");
        _db.AddRegistrationVersion(teamId, featureCodes: "FR-01");

        var versions = await ListVersions(pm.UserId, RoleNames.ProgramManager)
            .Handle(new ListRegistrationVersionsQuery(teamId), default);

        versions.Should().ContainSingle("PM điều phối cả kỳ và phải thấy nhóm nào chưa chốt baseline");
    }

    public void Dispose() => _db.Dispose();
}
