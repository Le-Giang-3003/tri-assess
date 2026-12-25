using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Observations.Commands;
using TriAssess.Application.Observations.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Observations;

/// <summary>
/// FR-OBS-05, 06, 07, 10, 11 · Mọi thứ diễn ra TRONG một buổi review: kết quả demo, lỗi demo,
/// điểm danh, vòng đời buổi và biên bản.
/// </summary>
/// <remarks>
/// Hai nhóm test đáng chú ý nhất: <b>BR-33</b> (demo quyết định hoàn thành, không phải lời khai
/// của nhóm) và <b>vòng đời ba bước</b> của FR-OBS-10, nơi thứ tự mở → khoá → đóng không đảo được
/// mà không mất dữ liệu RQ2.
/// </remarks>
public sealed class SessionLifecycleTests
{
    private static readonly string Sha = new('a', 40);

    // ── FR-OBS-10 · vòng đời buổi ───────────────────────────────────────────────

    [Fact]
    public async Task Mo_buoi_can_bo_minh_chung_DA_NIEM_PHONG()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.WithSubmission(SubmissionStatuses.Draft);
        f.AsChair();

        // BR-19 · niêm phong là thứ bảo đảm hội đồng, công cụ và nhóm nhìn cùng một bộ tài liệu.
        var act = () => f.OpenSessionCommand().Handle(
            new OpenReviewSessionCommand(f.Session!.Id), default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;
        error.Code.Should().Be(ErrorCodes.SubmissionNotSealed);
    }

    [Fact]
    public async Task Mo_buoi_thanh_cong_khi_bo_da_niem_phong()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.WithSubmission(SubmissionStatuses.Sealed);
        f.AsChair();

        var state = await f.OpenSessionCommand().Handle(
            new OpenReviewSessionCommand(f.Session!.Id), default);

        state.Status.Should().Be(ReviewSessionStatuses.InProgress);
        state.ActedByCouncilRole.Should().Be(CouncilRoles.Chair);
        state.IsIndustryVisible.Should().BeFalse("chưa khoá đánh giá");
    }

    [Fact]
    public async Task O_moc_co_vai_Chu_tich_thi_Phan_bien_KHONG_mo_duoc_buoi()
    {
        using var f = new ObservationFixture();
        f.WithSession(withChairRole: true);
        f.WithSubmission(SubmissionStatuses.Sealed);
        f.AsReviewer();

        var act = () => f.OpenSessionCommand().Handle(
            new OpenReviewSessionCommand(f.Session!.Id), default);

        var error = (await act.Should().ThrowAsync<ForbiddenException>()).Which;
        error.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task O_moc_KHONG_co_vai_Chu_tich_thi_Phan_bien_mo_duoc_buoi()
    {
        using var f = new ObservationFixture();

        // Review 1 và Review 2 không có Thư ký lẫn Chủ tịch; hai phản biện tự điều khiển buổi.
        // Quyết định dựa trên cấu hình vai của MỐC, không dựa trên loại mốc (NFR-21).
        f.WithSession(withChairRole: false);
        f.WithSubmission(SubmissionStatuses.Sealed);
        f.AsReviewer();

        var state = await f.OpenSessionCommand().Handle(
            new OpenReviewSessionCommand(f.Session!.Id), default);

        state.Status.Should().Be(ReviewSessionStatuses.InProgress);
        state.ActedByCouncilRole.Should().Be(CouncilRoles.Reviewer);
    }

    [Fact]
    public async Task Buoi_da_dong_KHONG_mo_lai_duoc()
    {
        using var f = new ObservationFixture();
        f.WithSession();

        var session = f.Db.Context.ReviewSessions.Single();

        // CHECK constraint CK_ReviewSessions_CompletedRequiresJudgmentLock ép điều kiện này ở
        // DATABASE: một lượt Completed luôn phải đã khoá đánh giá. Test dựng trạng thái cuối nên
        // phải tôn trọng nó, không chỉ đặt Status.
        session.JudgmentLockedAt = f.Clock.UtcNow;
        session.Status = ReviewSessionStatuses.Completed;
        await f.Db.Context.SaveChangesAsync();

        f.AsChair();

        var act = () => f.OpenSessionCommand().Handle(
            new OpenReviewSessionCommand(f.Session!.Id), default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;
        error.Code.Should().Be(ErrorCodes.ReviewSessionNotOpenable);
    }

    [Fact]
    public async Task Dong_buoi_can_DA_KHOA_danh_gia()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsChair();

        // Đóng buổi mà chưa khoá sẽ để lượt đó không bao giờ có initialValue, và dữ liệu
        // blind-then-reveal của buổi mất hẳn.
        var act = () => f.CloseSession().Handle(new CloseReviewSessionCommand(f.Session!.Id), default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;
        error.Code.Should().Be(ErrorCodes.JudgmentsNotLocked);
    }

    [Fact]
    public async Task Dong_buoi_can_DA_DIEM_DANH_du_nhom()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsChair();

        await f.LockJudgments().Handle(new LockJudgmentsCommand(f.Session!.Id), default);

        var act = () => f.CloseSession().Handle(new CloseReviewSessionCommand(f.Session.Id), default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;
        error.Code.Should().Be(ErrorCodes.AttendanceIncomplete);
    }

    [Fact]
    public async Task Dong_buoi_thanh_cong_khi_da_khoa_va_da_diem_danh_du()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();

        f.AsReviewer();
        await f.ReplaceAttendance().Handle(
            new ReplaceAttendanceCommand(f.Session!.Id,
            [
                new AttendanceInput(f.Leader.UserId, true, null),
                new AttendanceInput(f.Member.UserId, true, null),
                new AttendanceInput(f.Quiet.UserId, false, "Ốm"),
            ]),
            default);

        f.AsChair();
        await f.LockJudgments().Handle(new LockJudgmentsCommand(f.Session.Id), default);

        var state = await f.CloseSession().Handle(
            new CloseReviewSessionCommand(f.Session.Id), default);

        state.Status.Should().Be(ReviewSessionStatuses.Completed);
    }

    // ── FR-OBS-07 · điểm danh ───────────────────────────────────────────────────

    [Fact]
    public async Task Diem_danh_luon_tra_du_thanh_vien_ke_ca_nguoi_chua_diem_danh()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        var result = await f.ReplaceAttendance().Handle(
            new ReplaceAttendanceCommand(
                f.Session!.Id, [new AttendanceInput(f.Leader.UserId, true, null)]),
            default);

        result.Rows.Should().HaveCount(3);
        result.IsComplete.Should().BeFalse("còn hai người chưa điểm danh");
        result.Rows.Count(r => r.IsPresent is null).Should().Be(2);
    }

    [Fact]
    public async Task Co_mat_kem_ly_do_vang_thi_bo_ly_do_chu_khong_loi_database()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        // Client giữ lý do cũ khi đổi Vắng → Có mặt; CK_AttendanceRecords_AbsenceReason sẽ từ chối nếu ghi nguyên.
        var result = await f.ReplaceAttendance().Handle(
            new ReplaceAttendanceCommand(
                f.Session!.Id, [new AttendanceInput(f.Leader.UserId, true, "Ốm")]),
            default);

        var row = result.Rows.Single(r => r.StudentId == f.Leader.UserId);

        row.IsPresent.Should().BeTrue();
        row.AbsenceReason.Should().BeNull();
    }

    [Fact]
    public async Task Vang_KHONG_co_ly_do_van_ghi_nhan_duoc()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        // FR-OBS-07 · lý do vắng là TUỲ CHỌN — vắng không lý do chính là thông tin hội đồng cần.
        var result = await f.ReplaceAttendance().Handle(
            new ReplaceAttendanceCommand(
                f.Session!.Id, [new AttendanceInput(f.Quiet.UserId, false, null)]),
            default);

        var row = result.Rows.Single(r => r.StudentId == f.Quiet.UserId);

        row.IsPresent.Should().BeFalse();
        row.AbsenceReason.Should().BeNull();
    }

    [Fact]
    public async Task Diem_danh_nguoi_ngoai_nhom_bi_tu_choi()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        var act = () => f.ReplaceAttendance().Handle(
            new ReplaceAttendanceCommand(
                f.Session!.Id, [new AttendanceInput(f.Outsider.UserId, true, null)]),
            default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;
        error.Code.Should().Be(ErrorCodes.AttendanceStudentNotInTeam);
    }

    // ── FR-OBS-05 · kết quả demo và BR-33, BR-42 ───────────────────────────────

    [Fact]
    public async Task BR_33_use_case_chi_hoan_thanh_khi_DEMO_DAT()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();

        f.Db.AddUseCase(f.Team.Id, code: "UC-01", transactionCount: 5);
        var useCase = f.Db.Context.UseCases.Single();
        useCase.TeamStatus = UseCaseTeamStatuses.Completed;
        await f.Db.Context.SaveChangesAsync();

        f.AsReviewer();

        var result = await f.ReplaceDemoResults().Handle(
            new ReplaceDemoResultsCommand(
                f.Session!.Id,
                null,
                [],
                [new UseCaseDemoInput(useCase.Id, UseCaseDemoResults.Failed, true)]),
            default);

        var row = result.UseCases.Single();

        // Nhóm khai xong nhưng demo không đạt: đây là dòng hội đồng phải đọc trước tiên.
        row.IsCompleted.Should().BeFalse();
        row.IsContradictedByDemo.Should().BeTrue();
    }

    [Fact]
    public async Task BR_42_SHA_ban_demo_lech_commit_niem_phong_thi_CANH_BAO_chu_khong_chan()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();

        var submission = f.WithSubmission(SubmissionStatuses.Sealed);
        var tracked = f.Db.Context.Submissions.Single(s => s.Id == submission.Id);
        tracked.CommitSha = Sha;
        await f.Db.Context.SaveChangesAsync();

        f.AsReviewer();

        var result = await f.ReplaceDemoResults().Handle(
            new ReplaceDemoResultsCommand(f.Session!.Id, new string('b', 40), [], []),
            default);

        // Hội đồng vẫn phải ghi được thứ họ thấy; lệch SHA là câu hỏi dành cho nhóm, không phải
        // lỗi nhập liệu.
        result.IsCommitMismatch.Should().BeTrue();
    }

    [Fact]
    public async Task Thieu_mot_trong_hai_SHA_thi_chua_so_duoc_chu_khong_phai_khop()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        var result = await f.ReplaceDemoResults().Handle(
            new ReplaceDemoResultsCommand(f.Session!.Id, Sha, [], []), default);

        // null khác false: trả false cho trường hợp thiếu dữ liệu sẽ làm hội đồng tin là đã kiểm.
        result.IsCommitMismatch.Should().BeNull();
    }

    [Fact]
    public async Task Ba_use_case_kiem_transaction_CO_DINH_giua_hai_lan_doc()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();

        for (var i = 1; i <= 8; i++)
        {
            f.Db.AddUseCase(f.Team.Id, code: $"UC-0{i}", transactionCount: 4);
        }

        foreach (var useCase in f.Db.Context.UseCases)
        {
            useCase.TeamStatus = UseCaseTeamStatuses.Completed;
        }

        await f.Db.Context.SaveChangesAsync();

        f.AsReviewer();

        var first = await f.DemoResults().ReadAsync(f.Session!, default);
        var second = await f.DemoResults().ReadAsync(f.Session!, default);

        // Nhóm không đoán trước được bộ ba, nhưng hai phản biện của cùng buổi phải kiểm CÙNG một
        // bộ — nếu không thì không ai giải thích được về sau là đã kiểm cái gì.
        first.TransactionCheckUseCaseIds.Should().HaveCount(DemoTransactionCheck.SampleSize);
        second.TransactionCheckUseCaseIds.Should().Equal(first.TransactionCheckUseCaseIds);
    }

    [Fact]
    public async Task Ghi_ket_qua_demo_cho_use_case_cua_nhom_KHAC_bi_tu_choi()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();

        var otherTeam = f.Db.AddTeam(f.Term.Id, "FA26SE999");
        var foreign = f.Db.AddUseCase(otherTeam.Id, code: "UC-99");

        f.AsReviewer();

        var act = () => f.ReplaceDemoResults().Handle(
            new ReplaceDemoResultsCommand(
                f.Session!.Id, null, [],
                [new UseCaseDemoInput(foreign.Id, UseCaseDemoResults.Passed, true)]),
            default);

        var error = (await act.Should().ThrowAsync<BusinessRuleException>()).Which;
        error.Code.Should().Be(ErrorCodes.DemoTargetNotInTeam);
    }

    // ── FR-OBS-06 · lỗi demo ────────────────────────────────────────────────────

    [Fact]
    public async Task Loi_demo_duoc_dem_theo_muc_do_de_nuoi_B3_va_B4()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        foreach (var severity in new[]
        {
            DemoIssueSeverities.LogicError,
            DemoIssueSeverities.LogicError,
            DemoIssueSeverities.ShowStopper,
            DemoIssueSeverities.Minor,
        })
        {
            await f.CreateDemoIssue().Handle(
                new CreateDemoIssueCommand(f.Session!.Id, severity, $"Lỗi {severity}", null, null, null),
                default);
        }

        var set = await f.DemoIssues().ReadAsync(f.Session!.Id, default);

        set.LogicErrorCount.Should().Be(2);
        set.ShowStopperCount.Should().Be(1);
        set.MinorCount.Should().Be(1);

        // Số thứ tự gán max + 1 trong buổi, để quyết định của mốc giải thích được từng lỗi (NFR-14).
        set.Items.Select(i => i.Sequence).Should().Equal(1, 2, 3, 4);
    }

    // ── FR-OBS-11 · biên bản ────────────────────────────────────────────────────

    [Fact]
    public async Task Moi_dong_bien_ban_gan_voi_TAC_GIA_cua_no()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();

        f.AsReviewer();
        var fromReviewer = await f.AddMinute().Handle(
            new AddMinuteEntryCommand(f.Session!.Id, "Phản biện ghi"), default);

        f.AsChair();
        var fromChair = await f.AddMinute().Handle(
            new AddMinuteEntryCommand(f.Session.Id, "Chủ tịch ghi"), default);

        fromReviewer.AuthorUserId.Should().Be(f.Reviewer.UserId);
        fromChair.AuthorUserId.Should().Be(f.Chair.UserId);
        fromChair.Sequence.Should().Be(fromReviewer.Sequence + 1);
    }

    [Fact]
    public async Task Tac_gia_sua_duoc_dong_cua_minh()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        var entry = await f.AddMinute().Handle(
            new AddMinuteEntryCommand(f.Session!.Id, "Bản đầu"), default);

        var updated = await f.UpdateMinute().Handle(
            new UpdateMinuteEntryCommand(entry.Id, "Bản sửa", entry.RowVersion), default);

        updated.Content.Should().Be("Bản sửa");
    }

    [Fact]
    public async Task Phan_bien_KHONG_sua_duoc_dong_cua_nguoi_khac()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();

        f.AsChair();
        var entry = await f.AddMinute().Handle(
            new AddMinuteEntryCommand(f.Session!.Id, "Chủ tịch ghi"), default);

        f.AsReviewer();
        var act = () => f.UpdateMinute().Handle(
            new UpdateMinuteEntryCommand(entry.Id, "Phản biện sửa trộm", entry.RowVersion), default);

        var error = (await act.Should().ThrowAsync<ForbiddenException>()).Which;
        error.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Chu_tich_sua_duoc_MOI_dong_va_viec_do_duoc_GHI_LAI()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();

        f.AsReviewer();
        var entry = await f.AddMinute().Handle(
            new AddMinuteEntryCommand(f.Session!.Id, "Phản biện ghi"), default);

        f.AsChair();
        var updated = await f.UpdateMinute().Handle(
            new UpdateMinuteEntryCommand(entry.Id, "Chủ tịch sửa chính tả", entry.RowVersion), default);

        // Chủ tịch và Thư ký chịu trách nhiệm về biên bản cuối cùng nên phải sửa được — nhưng
        // quyền đó KHÔNG được là quyền vô hình.
        updated.LastEditedByUserId.Should().Be(f.Chair.UserId);
        updated.AuthorUserId.Should().Be(f.Reviewer.UserId);
    }

    [Fact]
    public async Task Thieu_If_Match_thi_tra_428_chu_khong_ghi_de()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        var entry = await f.AddMinute().Handle(
            new AddMinuteEntryCommand(f.Session!.Id, "Bản đầu"), default);

        var act = () => f.UpdateMinute().Handle(
            new UpdateMinuteEntryCommand(entry.Id, "Sửa mù", null), default);

        var error = (await act.Should().ThrowAsync<PreconditionRequiredException>()).Which;
        error.StatusCode.Should().Be(428);
    }

    [Fact]
    public async Task Hai_nguoi_sua_cung_mot_dong_thi_nguoi_sau_nhan_NOI_DUNG_HIEN_HANH()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        var entry = await f.AddMinute().Handle(
            new AddMinuteEntryCommand(f.Session!.Id, "Bản đầu"), default);

        await f.UpdateMinute().Handle(
            new UpdateMinuteEntryCommand(entry.Id, "Người thứ nhất sửa", entry.RowVersion), default);

        // Người thứ hai còn giữ rowVersion cũ.
        var act = () => f.UpdateMinute().Handle(
            new UpdateMinuteEntryCommand(entry.Id, "Người thứ hai sửa", entry.RowVersion), default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;

        error.Code.Should().Be(ErrorCodes.MinuteEntryConflict);

        // Trả kèm nội dung hiện hành để client hiện cho người dùng đối chiếu — chỉ 409 suông sẽ
        // buộc họ tải lại cả biên bản và tự tìm.
        error.Extensions!["currentContent"].Should().Be("Người thứ nhất sửa");
    }

    [Fact]
    public async Task Xoa_dong_bien_ban_la_xoa_MEM()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        var entry = await f.AddMinute().Handle(
            new AddMinuteEntryCommand(f.Session!.Id, "Ghi nhầm"), default);

        await f.DeleteMinute().Handle(
            new DeleteMinuteEntryCommand(entry.Id, entry.RowVersion), default);

        // Dòng đã bị người khác đọc trong buổi không được biến mất khỏi dấu vết (Report 4 §2).
        var stored = await f.Db.Context.SessionMinuteEntries.SingleAsync();
        stored.DeletedAt.Should().NotBeNull();
        stored.DeletedByUserId.Should().Be(f.Reviewer.UserId);

        var visible = await f.Minutes().ReadAsync(
            f.Session.Id, ReviewSessionStatuses.InProgress, f.Reviewer.UserId,
            CouncilRoles.Reviewer, default);

        visible.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Bien_ban_cua_buoi_DA_DONG_la_chi_doc()
    {
        using var f = new ObservationFixture();
        f.WithSession();

        var session = f.Db.Context.ReviewSessions.Single();

        // CHECK constraint CK_ReviewSessions_CompletedRequiresJudgmentLock ép điều kiện này ở
        // DATABASE: một lượt Completed luôn phải đã khoá đánh giá. Test dựng trạng thái cuối nên
        // phải tôn trọng nó, không chỉ đặt Status.
        session.JudgmentLockedAt = f.Clock.UtcNow;
        session.Status = ReviewSessionStatuses.Completed;
        await f.Db.Context.SaveChangesAsync();

        f.AsReviewer();

        var act = () => f.AddMinute().Handle(
            new AddMinuteEntryCommand(f.Session!.Id, "Ghi thêm sau khi đóng"), default);

        var error = (await act.Should().ThrowAsync<ConflictException>()).Which;
        error.Code.Should().Be(ErrorCodes.MinutesReadOnly);
    }

    /// <summary>Lượt đang mở, một dòng biên bản, và quyết định của mốc ở trạng thái cho trước.</summary>
    private static async Task<(ObservationFixture Fixture, MinuteEntryDto Entry)>
        MinutesWithDecisionAsync(string decisionStatus)
    {
        var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();
        f.AsReviewer();

        var entry = await f.AddMinute().Handle(
            new AddMinuteEntryCommand(f.Session!.Id, "Trước khi duyệt"), default);

        var published = decisionStatus == DecisionStatuses.Published;

        f.Db.Context.MilestoneDecisions.Add(new MilestoneDecision
        {
            TeamId = f.Team.Id,
            RoundId = f.Round.Id,
            FrameworkId = f.Framework.Id,
            FrameworkVersion = f.Framework.Version,
            Status = decisionStatus,
            PreparedByLecturerId = f.Chair.UserId,
            PublishedAt = published ? f.Clock.UtcNow : null,
            PublishedByLecturerId = published ? f.Chair.UserId : null,
        });
        await f.Db.Context.SaveChangesAsync();

        return (f, entry);
    }

    private static Task<MinuteSetDto> ReadMinutesAsync(ObservationFixture f) =>
        f.Minutes().ReadAsync(
            f.Session!.Id, ReviewSessionStatuses.InProgress, f.Reviewer.UserId,
            CouncilRoles.Reviewer, default);

    [Theory]
    [InlineData(DecisionStatuses.Approved)]
    [InlineData(DecisionStatuses.Published)]
    public async Task Quyet_dinh_da_duyet_thi_bien_ban_khoa_du_buoi_CHUA_dong(string decisionStatus)
    {
        var (f, entry) = await MinutesWithDecisionAsync(decisionStatus);
        using var _ = f;

        Func<Task>[] writes =
        [
            () => f.AddMinute().Handle(new AddMinuteEntryCommand(f.Session!.Id, "Thêm muộn"), default),
            () => f.UpdateMinute().Handle(
                new UpdateMinuteEntryCommand(entry.Id, "Sửa muộn", entry.RowVersion), default),
            () => f.DeleteMinute().Handle(
                new DeleteMinuteEntryCommand(entry.Id, entry.RowVersion), default),
        ];

        foreach (var write in writes)
        {
            var error = (await write.Should().ThrowAsync<LockedException>()).Which;
            error.Code.Should().Be(ErrorCodes.MinutesLockedByDecision);
        }

        var minutes = await ReadMinutesAsync(f);
        minutes.IsReadOnly.Should().BeTrue();
        minutes.Entries.Should().ContainSingle().Which.Content.Should().Be("Trước khi duyệt");
    }

    [Theory]
    [InlineData(DecisionStatuses.Draft)]
    [InlineData(DecisionStatuses.PendingApproval)]
    public async Task Quyet_dinh_chua_duyet_thi_van_ghi_bien_ban_duoc(string decisionStatus)
    {
        var (f, entry) = await MinutesWithDecisionAsync(decisionStatus);
        using var _ = f;

        var updated = await f.UpdateMinute().Handle(
            new UpdateMinuteEntryCommand(entry.Id, "Sửa kịp", entry.RowVersion), default);

        updated.Content.Should().Be("Sửa kịp");
        (await ReadMinutesAsync(f)).IsReadOnly.Should().BeFalse();
    }

    [Fact]
    public async Task Nguoi_khong_o_hoi_dong_cua_luot_khong_ghi_bien_ban_duoc()
    {
        using var f = new ObservationFixture();
        f.WithSession();
        f.OpenSession();

        // GVHD của nhóm KHÔNG ở hội đồng (BR-02), nên họ không ghi biên bản.
        f.AsSupervisor();

        var act = () => f.AddMinute().Handle(
            new AddMinuteEntryCommand(f.Session!.Id, "GVHD ghi"), default);

        var error = (await act.Should().ThrowAsync<ForbiddenException>()).Which;
        error.Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }
}
