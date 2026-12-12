using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Academic.Queries;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.Academic;

/// <summary>
/// FR-ACD-08 · Vòng đời của một mốc: thứ tự bắt buộc, điều kiện của từng bước, bước quay lui duy
/// nhất, và mốc <c>Closed</c> là chỉ đọc.
/// </summary>
/// <remarks>
/// Vòng đời áp dụng NGUYÊN VẸN cho cả 5 loại mốc (FR-ACD-08 [v1.1]), nên các test ở đây không rẽ
/// nhánh theo <c>MilestoneType</c> — trừ đúng một chỗ: điều kiện về khung của mốc
/// <c>SecondDefense</c> khác các mốc còn lại (SRS §5.5.1).
/// </remarks>
public sealed class RoundLifecycleTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 8);
    private readonly FakeCurrentUser _currentUser = new() { UserId = 1, IpAddress = "10.0.0.1" };

    private RoundTransitionPreflight Preflight() =>
        new(_db.Context, new SchedulePublishReadiness(_db.Context));

    private TransitionRoundCommandHandler Transition() =>
        new(_db.Context, Preflight(), _currentUser, _clock);

    private PreflightRoundTransitionQueryHandler PreflightQuery() => new(_db.Context, Preflight());

    /// <summary>Mốc đã thoả MỌI điều kiện của bước <c>Draft → SlotRegistration</c>.</summary>
    /// <remarks>
    /// Có cả <c>TimeSlots</c>: từ đợt SCH, <c>timeSlots.generated</c> đọc dữ liệu thật và CHẶN bước
    /// chuyển khi mốc chưa có slot nào — trước đó nó là một mục <c>Deferred</c> không chặn.
    /// </remarks>
    private AssessmentRound ReadyDraftRound(string milestoneType = MilestoneTypes.ScopeReview)
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework(milestoneType);

        var round = _db.AddRound(
            term.Id,
            milestoneType,
            frameworkId: framework.Id,
            slotRegistrationDeadline: new DateTime(2026, 11, 1, 17, 0, 0, DateTimeKind.Utc));

        _db.AddTimeSlots(round.Id);

        return round;
    }

    /// <summary>
    /// Mốc đang <c>SlotRegistration</c> với hai nhóm và hai GVHD, trong đó <c>SU26SE002</c> và
    /// <c>LEC002</c> chưa khai gì — tình huống mà FR-ACD-08 yêu cầu LIỆT KÊ chứ không chặn.
    /// </summary>
    /// <param name="everyoneDeclares"><c>true</c> = cả hai nhóm và cả hai GVHD đã khai đủ.</param>
    private AssessmentRound SlotRegistrationRoundWithOneLaggingTeam(bool everyoneDeclares = false)
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();

        var round = _db.AddRound(
            term.Id,
            frameworkId: framework.Id,
            status: RoundStatuses.SlotRegistration,
            slotRegistrationDeadline: new DateTime(2026, 11, 1, 17, 0, 0, DateTimeKind.Utc));

        // RequiredTeamSlots mặc định là 10, nên cần hai ngày slot mới khai đủ được.
        var slots = _db.AddTimeSlots(round.Id, dayCount: 2);
        var slotIds = slots.Select(s => s.Id).ToArray();

        var lecturer1 = _db.AddLecturer("gv1@fpt.edu.vn", "LEC001");
        var lecturer2 = _db.AddLecturer("gv2@fpt.edu.vn", "LEC002");

        var student1 = _db.AddStudent("sv1@fpt.edu.vn");
        var student2 = _db.AddStudent("sv2@fpt.edu.vn");

        var team1 = _db.AddTeam(term.Id, "SU26SE001", student1.UserId, lecturer1.UserId);
        var team2 = _db.AddTeam(term.Id, "SU26SE002", student2.UserId, lecturer2.UserId);

        _db.AddTeamAvailability(team1.Id, student1.UserId, slotIds);
        _db.AddLecturerAvailability(lecturer1.UserId, slotIds);

        if (everyoneDeclares)
        {
            _db.AddTeamAvailability(team2.Id, student2.UserId, slotIds);
            _db.AddLecturerAvailability(lecturer2.UserId, slotIds);
        }

        return round;
    }

    /// <summary>Mốc đang <c>Reviewing</c> với một lượt review còn <c>Scheduled</c>.</summary>
    private AssessmentRound ReviewingRoundWithOpenSession()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id, status: RoundStatuses.Reviewing);

        var slot = _db.AddTimeSlots(round.Id).First();
        var lecturer = _db.AddLecturer("gv1@fpt.edu.vn", "LEC001");
        var student = _db.AddStudent("sv1@fpt.edu.vn");
        var team = _db.AddTeam(term.Id, "SU26SE001", student.UserId, lecturer.UserId);

        var council = _db.AddCouncil(
            round.Id, "C1-01", null, (lecturer.UserId, CouncilRoles.Chair));

        var councilSlot = _db.AddCouncilSlot(council.Id, slot.Id);

        _db.AddReviewSession(round.Id, councilSlot.Id, team.Id);

        return round;
    }

    // ── Vòng đời thuần Domain ────────────────────────────────────────────────────

    [Fact]
    public void Thu_tu_vong_doi_dung_sau_trang_thai_theo_dung_thu_tu_cua_SRS()
    {
        RoundStatuses.All.Should().Equal(
        [
            RoundStatuses.Draft,
            RoundStatuses.SlotRegistration,
            RoundStatuses.Scheduling,
            RoundStatuses.Submission,
            RoundStatuses.Reviewing,
            RoundStatuses.Closed,
        ]);
    }

    [Theory]
    [InlineData(RoundStatuses.Draft, RoundStatuses.SlotRegistration)]
    [InlineData(RoundStatuses.SlotRegistration, RoundStatuses.Scheduling)]
    [InlineData(RoundStatuses.Scheduling, RoundStatuses.Submission)]
    [InlineData(RoundStatuses.Submission, RoundStatuses.Reviewing)]
    [InlineData(RoundStatuses.Reviewing, RoundStatuses.Closed)]
    public void Moi_trang_thai_co_dung_mot_buoc_tien(string from, string expectedNext)
    {
        MilestoneLifecycle.NextOf(from).Should().Be(expectedNext);
        MilestoneLifecycle.IsAllowed(from, expectedNext).Should().BeTrue();
    }

    [Fact]
    public void Closed_la_trang_thai_cuoi_khong_di_dau_duoc()
    {
        MilestoneLifecycle.NextOf(RoundStatuses.Closed).Should().BeNull();
        MilestoneLifecycle.IsTerminal(RoundStatuses.Closed).Should().BeTrue();
    }

    [Theory]
    [InlineData(RoundStatuses.Draft, RoundStatuses.Scheduling)]
    [InlineData(RoundStatuses.Draft, RoundStatuses.Closed)]
    [InlineData(RoundStatuses.SlotRegistration, RoundStatuses.Submission)]
    [InlineData(RoundStatuses.Submission, RoundStatuses.Closed)]
    public void Khong_nhay_coc(string from, string to)
    {
        MilestoneLifecycle.IsAllowed(from, to).Should().BeFalse();
    }

    [Fact]
    public void Chi_co_dung_MOT_buoc_quay_lui_trong_ca_vong_doi()
    {
        MilestoneLifecycle.IsAllowedRollback(RoundStatuses.SlotRegistration, RoundStatuses.Draft)
            .Should().BeTrue();

        // Mọi bước quay lui khác đều bị cấm: sau khi đã xếp lịch, người và nhóm đã được thông báo.
        MilestoneLifecycle.IsAllowedRollback(RoundStatuses.Scheduling, RoundStatuses.SlotRegistration)
            .Should().BeFalse();
        MilestoneLifecycle.IsAllowedRollback(RoundStatuses.Submission, RoundStatuses.Scheduling)
            .Should().BeFalse();
        MilestoneLifecycle.IsAllowedRollback(RoundStatuses.Reviewing, RoundStatuses.Submission)
            .Should().BeFalse();
        MilestoneLifecycle.IsAllowedRollback(RoundStatuses.Closed, RoundStatuses.Reviewing)
            .Should().BeFalse();
    }

    // ── Điều kiện của Draft → SlotRegistration ──────────────────────────────────

    [Fact]
    public async Task Moc_du_dieu_kien_thi_chuyen_sang_SlotRegistration()
    {
        var round = ReadyDraftRound();

        var result = await Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.SlotRegistration, null), default);

        result.From.Should().Be(RoundStatuses.Draft);
        result.To.Should().Be(RoundStatuses.SlotRegistration);
        result.Round.Status.Should().Be(RoundStatuses.SlotRegistration);
        result.TransitionedAt.Should().Be(_clock.UtcNow);
    }

    [Fact]
    public async Task Moc_sau_cho_moc_truoc_Closed_o_ca_preflight_va_transition()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var earlier = _db.AddRound(term.Id, sequence: 1, frameworkId: framework.Id);
        var later = _db.AddRound(
            term.Id, sequence: 2, frameworkId: framework.Id,
            slotRegistrationDeadline: new DateTime(2026, 11, 1, 17, 0, 0, DateTimeKind.Utc));
        _db.AddTimeSlots(later.Id);

        var preflight = await PreflightQuery().Handle(
            new PreflightRoundTransitionQuery(later.Id), default);
        var target = preflight.Targets.Single(t => t.To == RoundStatuses.SlotRegistration);
        target.CanTransition.Should().BeFalse();
        target.Checks.Should().Contain(c => c.Key == "roundChain.previousClosed"
                                            && c.Status == TransitionCheckStatus.Failed);

        var act = () => Transition().Handle(
            new TransitionRoundCommand(later.Id, RoundStatuses.SlotRegistration, null), default);
        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.TransitionPreconditionsNotMet);

        earlier.Status = RoundStatuses.Closed;
        await _db.Context.SaveChangesAsync();

        preflight = await PreflightQuery().Handle(
            new PreflightRoundTransitionQuery(later.Id), default);
        preflight.Targets.Single(t => t.To == RoundStatuses.SlotRegistration)
            .CanTransition.Should().BeTrue();
    }

    [Fact]
    public async Task Moc_da_mo_som_khong_duoc_tien_tiep_khi_moc_truoc_chua_dong()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        _db.AddRound(term.Id, sequence: 1, frameworkId: framework.Id, status: RoundStatuses.Submission);
        var later = _db.AddRound(
            term.Id, sequence: 2, frameworkId: framework.Id, status: RoundStatuses.Submission);

        var preflight = await PreflightQuery().Handle(
            new PreflightRoundTransitionQuery(later.Id), default);

        preflight.Targets.Single(t => t.To == RoundStatuses.Reviewing)
            .Checks.Should().Contain(c => c.Key == "roundChain.previousClosed"
                                          && c.Status == TransitionCheckStatus.Failed);
    }

    [Fact]
    public async Task Moc_cua_ky_khac_khong_chan_chuoi_moc_hien_tai()
    {
        var previousTerm = _db.AddTerm();
        var currentTerm = _db.AddTerm(code: "SP27");
        var framework = _db.AddFramework();
        _db.AddRound(previousTerm.Id, sequence: 1, frameworkId: framework.Id);
        var round = _db.AddRound(currentTerm.Id, sequence: 1, frameworkId: framework.Id);

        var check = await Preflight().CheckEarlierRoundsClosedAsync(round, default);

        check.Should().BeNull();
    }

    [Fact]
    public async Task Thieu_han_dang_ky_slot_thi_chan_va_LIET_KE_muc_con_thieu()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id);  // không có hạn

        var act = () => Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.SlotRegistration, null), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.TransitionPreconditionsNotMet);

        var blockers = (IReadOnlyList<object>)error.Which.Extensions!["blockers"]!;
        blockers.Cast<TransitionCheckDto>().Select(c => c.Key)
            .Should().Contain("slotRegistrationDeadline.set",
                "FR-ACD-08 yêu cầu liệt kê mục còn thiếu, không chỉ từ chối");
    }

    [Fact]
    public async Task Thieu_vai_hoi_dong_thi_chan()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(
            term.Id,
            frameworkId: framework.Id,
            slotRegistrationDeadline: new DateTime(2026, 11, 1, 17, 0, 0, DateTimeKind.Utc),
            withCouncilRoles: false);

        var act = () => Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.SlotRegistration, null), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        var blockers = (IReadOnlyList<object>)error.Which.Extensions!["blockers"]!;

        blockers.Cast<TransitionCheckDto>().Select(c => c.Key)
            .Should().Contain("councilRoles.configured");
    }

    [Fact]
    public async Task Khung_bi_doi_sang_Draft_sau_khi_cau_hinh_thi_chan_buoc_chuyen()
    {
        var round = ReadyDraftRound();

        // BR-21 nói khung Published là bất biến, nhưng FrameworkId của mốc thì sửa được khi còn
        // Draft — preflight phải kiểm lại trạng thái THẬT của khung, không tin cấu hình cũ.
        var framework = await _db.Context.AssessmentFrameworks.FirstAsync(f => f.Id == round.FrameworkId);
        framework.Status = FrameworkStatuses.Draft;
        await _db.Context.SaveChangesAsync();

        var act = () => Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.SlotRegistration, null), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        var blockers = (IReadOnlyList<object>)error.Which.Extensions!["blockers"]!;

        blockers.Cast<TransitionCheckDto>().Select(c => c.Key)
            .Should().Contain("framework.publishedAndMatching");
    }

    [Fact]
    public async Task Moc_SecondDefense_du_dieu_kien_bang_moc_nguon_chu_khong_bang_khung()
    {
        var term = _db.AddTerm();
        var defenseFramework = _db.AddFramework(MilestoneTypes.DefenseCommittee);
        var binding = _db.AddRound(
            term.Id, MilestoneTypes.DefenseCommittee, 1, defenseFramework.Id,
            status: RoundStatuses.Closed);

        var secondDefense = _db.AddRound(
            term.Id,
            MilestoneTypes.SecondDefense,
            sequence: 2,
            sourceRoundId: binding.Id,
            slotRegistrationDeadline: new DateTime(2026, 12, 1, 17, 0, 0, DateTimeKind.Utc));

        _db.AddTimeSlots(secondDefense.Id);

        var preflight = await PreflightQuery().Handle(
            new PreflightRoundTransitionQuery(secondDefense.Id), default);

        var target = preflight.Targets.Single(t => t.To == RoundStatuses.SlotRegistration);

        target.Checks.Should().Contain(c => c.Key == "sourceRound.bindingInSameTerm"
                                            && c.Status == TransitionCheckStatus.Passed);

        target.Checks.Should().NotContain(c => c.Key == "framework.publishedAndMatching",
            "mốc SecondDefense không khai khung riêng");

        target.CanTransition.Should().BeTrue();
    }

    // ── Điều kiện đọc dữ liệu của SCH và TRI ───────────────────────────────────
    // Sáu mục này từng là `Deferred` khi hai module đó chưa hiện thực. Nay chúng đọc dữ liệu thật,
    // nên không mục nào còn `Deferred` — và `deferredChecks` của mọi lần chuyển đều rỗng.

    [Fact]
    public async Task Khong_con_dieu_kien_nao_o_trang_thai_Deferred()
    {
        var round = ReadyDraftRound();

        var result = await Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.SlotRegistration, null), default);

        result.DeferredChecks.Should().BeEmpty(
            "SCH và TRI đã hiện thực nên mọi điều kiện của FR-ACD-08 đọc được dữ liệu thật");
    }

    [Fact]
    public async Task Moc_chua_sinh_slot_thi_KHONG_sang_duoc_SlotRegistration()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(
            term.Id,
            frameworkId: framework.Id,
            slotRegistrationDeadline: new DateTime(2026, 11, 1, 17, 0, 0, DateTimeKind.Utc));

        // Không gọi AddTimeSlots: mốc không có slot nào thì nhóm và giảng viên không có gì để chọn.
        var act = () => Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.SlotRegistration, null), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        var blockers = (IReadOnlyList<object>)error.Which.Extensions!["blockers"]!;

        blockers.Cast<TransitionCheckDto>().Should().ContainSingle()
            .Which.Should().BeEquivalentTo(
                new
                {
                    Key = "timeSlots.generated",
                    Status = TransitionCheckStatus.Failed,
                    PendingFunction = (string?)null,
                },
                options => options.ExcludingMissingMembers());
    }

    [Fact]
    public async Task Moc_co_slot_thi_muc_timeSlots_bao_dung_so_slot()
    {
        var round = ReadyDraftRound();

        var preflight = await PreflightQuery().Handle(
            new PreflightRoundTransitionQuery(round.Id), default);

        var check = preflight.Targets
            .Single(t => t.To == RoundStatuses.SlotRegistration)
            .Checks.Single(c => c.Key == "timeSlots.generated");

        check.Status.Should().Be(TransitionCheckStatus.Passed);
        check.Detail.Should().Be("5 slot.");
    }

    // ── SlotRegistration → Scheduling: liệt kê nhưng KHÔNG chặn ────────────────

    [Fact]
    public async Task Nhom_thieu_slot_va_giang_vien_chua_khai_duoc_LIET_KE_nhung_KHONG_chan()
    {
        var round = SlotRegistrationRoundWithOneLaggingTeam();

        var result = await Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.Scheduling, null), default);

        // FR-ACD-08: bước này đi khi PM đóng đợt đăng ký; hai danh sách chỉ được liệt kê.
        result.Round.Status.Should().Be(RoundStatuses.Scheduling);

        result.WarningChecks.Select(c => c.Key).Should().BeEquivalentTo(
            ["teams.slotQuotaMet", "lecturers.availabilityDeclared"]);

        result.WarningChecks.Should().OnlyContain(
            c => c.Status == TransitionCheckStatus.Warning && c.Detail != null);

        result.DeferredChecks.Should().BeEmpty();
    }

    [Fact]
    public async Task Muc_Warning_neu_dung_ma_nhom_va_ma_giang_vien_con_thieu()
    {
        var round = SlotRegistrationRoundWithOneLaggingTeam();

        var preflight = await PreflightQuery().Handle(
            new PreflightRoundTransitionQuery(round.Id), default);

        var target = preflight.Targets.Single(t => t.To == RoundStatuses.Scheduling);

        // Nút KHÔNG bị khoá: `Warning` không chặn.
        target.CanTransition.Should().BeTrue();

        target.Checks.Single(c => c.Key == "teams.slotQuotaMet")
            .Detail.Should().Contain("SU26SE002", "detail phải nêu ĐÚNG nhóm nào còn thiếu");

        target.Checks.Single(c => c.Key == "lecturers.availabilityDeclared")
            .Detail.Should().Contain("LEC002");
    }

    [Fact]
    public async Task Moi_nguoi_khai_du_thi_hai_muc_do_Passed()
    {
        var round = SlotRegistrationRoundWithOneLaggingTeam(everyoneDeclares: true);

        var preflight = await PreflightQuery().Handle(
            new PreflightRoundTransitionQuery(round.Id), default);

        preflight.Targets.Single(t => t.To == RoundStatuses.Scheduling)
            .Checks.Should().OnlyContain(c => c.Status == TransitionCheckStatus.Passed);
    }

    // ── SlotRegistration → Draft: quay lui bị CHẶN khi đã có đăng ký ───────────

    [Fact]
    public async Task Da_co_dang_ky_lich_ranh_thi_KHONG_quay_lui_duoc()
    {
        var round = SlotRegistrationRoundWithOneLaggingTeam();

        var act = () => Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.Draft, "Phòng đào tạo đổi lịch"),
            default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        var blockers = (IReadOnlyList<object>)error.Which.Extensions!["blockers"]!;

        blockers.Cast<TransitionCheckDto>().Select(c => c.Key)
            .Should().Contain("availabilities.none",
                "FR-ACD-08 chỉ cho quay lui khi chưa ai đăng ký");
    }

    // ── Reviewing → Closed: lượt chưa đóng và quyết định chưa công bố thì CHẶN ──

    [Fact]
    public async Task Reviewing_sang_Closed_di_duoc_khi_moc_khong_co_luot_nao()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id, status: RoundStatuses.Reviewing);

        var result = await Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.Closed, null), default);

        result.Round.Status.Should().Be(RoundStatuses.Closed);
        result.DeferredChecks.Should().BeEmpty();
        result.WarningChecks.Should().BeEmpty();
    }

    [Fact]
    public async Task Luot_review_chua_dong_thi_CHAN_buoc_sang_Closed()
    {
        var round = ReviewingRoundWithOpenSession();

        var act = () => Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.Closed, null), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        var blockers = (IReadOnlyList<object>)error.Which.Extensions!["blockers"]!;

        var keys = blockers.Cast<TransitionCheckDto>().Select(c => c.Key).ToList();

        keys.Should().Contain("reviewSessions.allCompletedOrCancelled");

        // Nhóm có lượt mà chưa có quyết định cũng chặn: "mọi quyết định đã công bố" đúng một cách
        // vô nghĩa khi chưa có quyết định nào để công bố.
        keys.Should().Contain("milestoneDecisions.allPublished");
    }

    // ── Từ chối: ba nguyên nhân, ba mã lỗi ─────────────────────────────────────

    [Fact]
    public async Task Nhay_coc_thi_bi_TRANSITION_NOT_ALLOWED_kem_buoc_hop_le()
    {
        var round = ReadyDraftRound();

        var act = () => Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.Submission, null), default);

        var error = await act.Should().ThrowAsync<ConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.TransitionNotAllowed);
        error.Which.Extensions!["allowedNext"].Should().Be(RoundStatuses.SlotRegistration);
    }

    [Fact]
    public async Task Moc_Closed_la_chi_doc_nen_moi_buoc_chuyen_deu_423()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id, status: RoundStatuses.Closed);

        var act = () => Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.Reviewing, "mở lại"), default);

        var error = await act.Should().ThrowAsync<LockedException>();
        error.Which.Code.Should().Be(ErrorCodes.RoundClosed);
        error.Which.StatusCode.Should().Be(423);
    }

    // ── Bước quay lui ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Quay_lui_ve_Draft_bat_buoc_co_ly_do()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(
            term.Id, frameworkId: framework.Id, status: RoundStatuses.SlotRegistration);

        var act = () => Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.Draft, null), default);

        var error = await act.Should().ThrowAsync<AppValidationException>();
        error.Which.Errors.Should().ContainKey("reason");
    }

    [Fact]
    public async Task Quay_lui_co_ly_do_thi_duoc_va_ly_do_vao_AuditLogs()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(
            term.Id, frameworkId: framework.Id, status: RoundStatuses.SlotRegistration);

        var result = await Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.Draft, "Phòng đào tạo đổi lịch"),
            default);

        result.To.Should().Be(RoundStatuses.Draft);

        var audit = await _db.Context.AuditLogs
            .Where(a => a.Action == AuditActions.RoundTransitioned)
            .OrderByDescending(a => a.Id)
            .FirstAsync();

        audit.EntityType.Should().Be(nameof(AssessmentRound));
        audit.EntityId.Should().Be(round.Id.ToString());
        audit.UserId.Should().Be(_currentUser.UserId);
        audit.IpAddress.Should().Be("10.0.0.1");

        var newValues = JsonDocument.Parse(audit.NewValues!).RootElement;
        newValues.GetProperty("status").GetString().Should().Be(RoundStatuses.Draft);
        newValues.GetProperty("reason").GetString().Should().Be("Phòng đào tạo đổi lịch");

        JsonDocument.Parse(audit.OldValues!).RootElement
            .GetProperty("status").GetString().Should().Be(RoundStatuses.SlotRegistration);
    }

    [Fact]
    public async Task Moi_lan_chuyen_ghi_ca_danh_sach_dieu_kien_chua_kiem_duoc_vao_AuditLogs()
    {
        var round = SlotRegistrationRoundWithOneLaggingTeam();

        await Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.Scheduling, null), default);

        var audit = await _db.Context.AuditLogs
            .Where(a => a.Action == AuditActions.RoundTransitioned)
            .OrderByDescending(a => a.Id)
            .FirstAsync();

        var newValues = JsonDocument.Parse(audit.NewValues!).RootElement;

        var warnings = newValues.GetProperty("warningChecks");

        warnings.GetArrayLength().Should().Be(2,
            "ba tháng sau phải trả lời được: mốc này đã chuyển khi điều kiện nào chưa đạt");

        warnings.EnumerateArray().Select(w => w.GetProperty("key").GetString())
            .Should().BeEquivalentTo(["teams.slotQuotaMet", "lecturers.availabilityDeclared"]);

        // `detail` phải đi theo, vì giá trị của dòng audit nằm ở DANH SÁCH nhóm còn thiếu — truy
        // vấn lại sau ba tháng thì dữ liệu đã đổi.
        warnings[0].GetProperty("detail").GetString().Should().Contain("SU26SE002");

        newValues.GetProperty("deferredChecks").GetArrayLength().Should().Be(0);
    }

    // ── Preflight: chỉ kiểm, không chuyển ──────────────────────────────────────

    [Fact]
    public async Task Preflight_khong_doi_trang_thai_cua_moc()
    {
        var round = ReadyDraftRound();

        var preflight = await PreflightQuery().Handle(
            new PreflightRoundTransitionQuery(round.Id), default);

        preflight.CurrentStatus.Should().Be(RoundStatuses.Draft);
        preflight.IsReadOnly.Should().BeFalse();

        var reloaded = await _db.Context.AssessmentRounds.AsNoTracking().FirstAsync(r => r.Id == round.Id);
        reloaded.Status.Should().Be(RoundStatuses.Draft);
    }

    [Fact]
    public async Task Preflight_o_SlotRegistration_tra_ca_buoc_tien_va_buoc_quay_lui()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(
            term.Id, frameworkId: framework.Id, status: RoundStatuses.SlotRegistration);

        var preflight = await PreflightQuery().Handle(
            new PreflightRoundTransitionQuery(round.Id), default);

        preflight.Targets.Should().HaveCount(2);
        preflight.Targets.Single(t => t.To == RoundStatuses.Scheduling).IsRollback.Should().BeFalse();
        preflight.Targets.Single(t => t.To == RoundStatuses.Draft).IsRollback.Should().BeTrue();
    }

    [Fact]
    public async Task Preflight_cua_moc_Closed_khong_co_buoc_nao()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id, status: RoundStatuses.Closed);

        var preflight = await PreflightQuery().Handle(
            new PreflightRoundTransitionQuery(round.Id), default);

        preflight.IsReadOnly.Should().BeTrue();
        preflight.Targets.Should().BeEmpty();
    }

    [Fact]
    public async Task Preflight_va_transition_cho_cung_mot_cau_tra_loi()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id);  // thiếu hạn đăng ký

        var preflight = await PreflightQuery().Handle(
            new PreflightRoundTransitionQuery(round.Id), default);

        preflight.Targets.Single().CanTransition.Should().BeFalse();

        var act = () => Transition().Handle(
            new TransitionRoundCommand(round.Id, RoundStatuses.SlotRegistration, null), default);

        await act.Should().ThrowAsync<ConflictException>(
            "preflight nói \"chưa được\" thì transition cũng phải từ chối");
    }

    [Fact]
    public async Task Vong_doi_ap_dung_nguyen_ven_cho_ca_nam_loai_moc()
    {
        // NFR-21: thêm một loại mốc là thêm dữ liệu. Test này đi hết chuỗi 5 loại mốc để chứng
        // minh handler không rẽ nhánh theo MilestoneType.
        foreach (var milestoneType in MilestoneTypes.All)
        {
            using var db = new TestDatabase();
            var term = db.AddTerm();
            var framework = milestoneType == MilestoneTypes.SecondDefense
                ? db.AddFramework(MilestoneTypes.DefenseCommittee)
                : db.AddFramework(milestoneType);

            int? sourceRoundId = null;

            if (milestoneType == MilestoneTypes.SecondDefense)
            {
                // Mốc nguồn phải ĐÃ ĐÓNG: `SecondDefense` đứng ở sequence 2, và mục
                // `roundChain.previousClosed` chặn mọi bước tiến khi còn một mốc trước chưa Closed.
                // Test này kiểm tính trung lập theo loại mốc, không kiểm thứ tự chuỗi, nên nó phải
                // dựng dữ liệu đã thoả luật thứ tự — hệt như một kỳ thật khi Council 2 mở ra.
                sourceRoundId = db.AddRound(
                    term.Id,
                    MilestoneTypes.DefenseCommittee,
                    1,
                    framework.Id,
                    status: RoundStatuses.Closed).Id;
            }

            var round = db.AddRound(
                term.Id,
                milestoneType,
                sequence: milestoneType == MilestoneTypes.SecondDefense ? 2 : 1,
                frameworkId: framework.Id,
                sourceRoundId: sourceRoundId,
                slotRegistrationDeadline: new DateTime(2026, 11, 1, 17, 0, 0, DateTimeKind.Utc));

            // Kỳ không có nhóm nào: mọi điều kiện đọc dữ liệu của SCH và TRI đều Passed một cách
            // tầm thường (không nhóm nào thiếu slot, không lượt nào chưa đóng, không quyết định
            // nào chưa công bố), nên chuỗi đi hết được. Chỉ `timeSlots.generated` đòi dữ liệu thật.
            db.AddTimeSlots(round.Id);

            var handler = new TransitionRoundCommandHandler(
                db.Context,
                new RoundTransitionPreflight(db.Context, new SchedulePublishReadiness(db.Context)),
                _currentUser,
                _clock);

            foreach (var target in RoundStatuses.All.Skip(1))
            {
                var result = await handler.Handle(
                    new TransitionRoundCommand(round.Id, target, null), default);

                result.To.Should().Be(target, $"mốc {milestoneType} phải đi được bước tới {target}");
            }
        }
    }

    public void Dispose() => _db.Dispose();
}
