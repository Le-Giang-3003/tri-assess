using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Common.Options;
using TriAssess.Application.Reporting.Common;
using TriAssess.Application.UnitTests.Analytics;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.SystemConfig;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Reporting;

/// <summary>
/// FR-RPT-04, FR-ANL-04, BR-29 · Thông báo sinh ra vì thời gian trôi: đúng người, đúng cửa sổ, và
/// chạy lại không sinh trùng.
/// </summary>
public sealed class ReminderServiceTests : IDisposable
{
    private readonly AnalyticsFixture _f = new();
    private readonly FakeEmailSender _emails = new();

    public void Dispose() => _f.Dispose();

    private ReminderService Service() => new(
        _f.Db.Context,
        new NotificationWriter(_f.Db.Context, _f.Clock, NullLogger<NotificationWriter>.Instance),
        _f.WarningReader(),
        _emails,
        Microsoft.Extensions.Options.Options.Create(new ReminderOptions()),
        _f.Clock,
        NullLogger<ReminderService>.Instance);

    private Task RunAsync() => Service().RunAsync(includeEarlyWarnings: true, default);

    private List<Notification> Of(string type) =>
        _f.Db.Context.Notifications.AsNoTracking().Where(n => n.Type == type).ToList();

    private int[] TeamIds => [_f.Leader.UserId, _f.Member.UserId, _f.Quiet.UserId];

    private void SetRoundStatus(string status)
    {
        _f.Db.Context.AssessmentRounds.Single(r => r.Id == _f.Round.Id).Status = status;
        _f.Db.Context.SaveChanges();
    }

    private MilestoneDecision AddDecision(string status, DateTime? submittedAt = null, DateTime? revisionDueAt = null)
    {
        var decision = new MilestoneDecision
        {
            TeamId = _f.Team.Id,
            RoundId = _f.Round.Id,
            FrameworkId = _f.Framework.Id,
            FrameworkVersion = _f.Framework.Version,
            Status = status,
            FinalOutcome = revisionDueAt is null ? MilestoneOutcomes.Pass : MilestoneOutcomes.PassWithRevisions,
            EffectiveOutcome = revisionDueAt is null ? MilestoneOutcomes.Pass : MilestoneOutcomes.PassWithRevisions,
            OutcomeNote = "Ghi chú.",
            RevisionDueAt = revisionDueAt,
            PreparedByLecturerId = _f.Reviewer.UserId,
            SubmittedForApprovalAt = submittedAt,
            PublishedAt = status == DecisionStatuses.Published ? _f.Clock.UtcNow.AddDays(-1) : null,
            PublishedByLecturerId = status == DecisionStatuses.Published ? _f.Reviewer.UserId : null,
            CreatedAt = _f.Clock.UtcNow,
            UpdatedAt = _f.Clock.UtcNow,
        };

        _f.Db.Context.MilestoneDecisions.Add(decision);
        _f.Db.Context.SaveChanges();

        return decision;
    }

    private void AddItem(MilestoneDecision decision, string code, DateTime? dueAt)
    {
        _f.Db.Context.ActionItems.Add(new ActionItem
        {
            DecisionId = decision.Id,
            Code = code,
            Priority = ActionItemPriorities.Mandatory,
            Title = $"Mục {code}",
            Status = ActionItemStatuses.Open,
            DueAt = dueAt,
            SortOrder = 1,
            CreatedAt = _f.Clock.UtcNow,
            UpdatedAt = _f.Clock.UtcNow,
        });

        _f.Db.Context.SaveChanges();
    }

    [Fact]
    public async Task Moc_mo_dang_ky_bao_nhom_va_giang_vien_dung_MOT_lan()
    {
        SetRoundStatus(RoundStatuses.SlotRegistration);

        await RunAsync();
        await RunAsync();

        var sent = Of(NotificationTypes.RegistrationOpened);

        sent.Select(n => n.UserId).Should().BeEquivalentTo(
            [.. TeamIds, _f.Supervisor.UserId, _f.Reviewer.UserId]);

        sent.Single(n => n.UserId == _f.Leader.UserId).LinkUrl
            .Should().Be($"/team/availability/{_f.Round.Id}");
        sent.Single(n => n.UserId == _f.Reviewer.UserId).LinkUrl
            .Should().Be($"/me/availability/{_f.Round.Id}");
    }

    [Theory]
    [InlineData(23, true)]
    [InlineData(25, false)]
    [InlineData(-1, false)]
    public async Task Chi_nhac_LockAt_trong_24_gio_cuoi(int hoursUntilLock, bool expected)
    {
        _f.Db.AddSubmission(_f.Team.Id, _f.Round.Id, lockAt: _f.Clock.UtcNow.AddHours(hoursUntilLock));

        await RunAsync();

        Of(NotificationTypes.LockAtApproaching).Select(n => n.UserId)
            .Should().BeEquivalentTo(expected ? [.. TeamIds, _f.Supervisor.UserId] : Array.Empty<int>());
    }

    [Fact]
    public async Task LockAt_bi_doi_thi_nhac_lai_voi_han_moi()
    {
        var submission = _f.Db.AddSubmission(
            _f.Team.Id, _f.Round.Id, lockAt: _f.Clock.UtcNow.AddHours(5));

        await RunAsync();
        await RunAsync();

        _f.Db.Context.Submissions.Single(s => s.Id == submission.Id).LockAt = _f.Clock.UtcNow.AddHours(20);
        _f.Db.Context.SaveChanges();

        await RunAsync();

        Of(NotificationTypes.LockAtApproaching).Count(n => n.UserId == _f.Leader.UserId).Should().Be(2);
    }

    [Fact]
    public async Task Bo_vua_niem_phong_bao_nhom_va_GVHD_con_bo_cu_thi_khong()
    {
        var submission = _f.Db.AddSubmission(_f.Team.Id, _f.Round.Id, SubmissionStatuses.Sealed);

        void SealedAt(DateTime at)
        {
            _f.Db.Context.Submissions.Single(s => s.Id == submission.Id).SealedAt = at;
            _f.Db.Context.SaveChanges();
        }

        SealedAt(_f.Clock.UtcNow.AddDays(-3));
        await RunAsync();
        Of(NotificationTypes.SubmissionSealed).Should().BeEmpty();

        SealedAt(_f.Clock.UtcNow.AddMinutes(-10));
        await RunAsync();
        await RunAsync();
        Of(NotificationTypes.SubmissionSealed).Select(n => n.UserId)
            .Should().BeEquivalentTo([.. TeamIds, _f.Supervisor.UserId]);
    }

    [Fact]
    public async Task Muc_can_xu_ly_sap_han_gop_mot_thong_bao_va_lay_han_chung_khi_muc_khong_co_han_rieng()
    {
        var decision = AddDecision(DecisionStatuses.Published, revisionDueAt: _f.Clock.UtcNow.AddHours(10));
        AddItem(decision, "AI-01", dueAt: null);
        AddItem(decision, "AI-02", dueAt: _f.Clock.UtcNow.AddHours(10));
        AddItem(decision, "AI-03", dueAt: _f.Clock.UtcNow.AddDays(5));

        await RunAsync();

        var sent = Of(NotificationTypes.ActionItemDue);
        sent.Select(n => n.UserId).Should().BeEquivalentTo(TeamIds);
        sent[0].Body.Should().Be("Chưa xong: AI-01, AI-02.");
    }

    [Fact]
    public async Task Muc_cua_quyet_dinh_chua_cong_bo_KHONG_lo_ra_cho_nhom()
    {
        // BR-23 · nhóm chưa được biết quyết định tồn tại.
        var decision = AddDecision(DecisionStatuses.Draft, revisionDueAt: _f.Clock.UtcNow.AddHours(10));
        AddItem(decision, "AI-01", dueAt: null);

        await RunAsync();

        Of(NotificationTypes.ActionItemDue).Should().BeEmpty();
    }

    [Theory]
    [InlineData(49, 1)]
    [InlineData(47, 0)]
    public async Task Qua_han_cong_bo_bao_PM_mot_lan_ca_trong_ung_dung_lan_email(int hoursWaiting, int expected)
    {
        AddDecision(DecisionStatuses.PendingApproval, submittedAt: _f.Clock.UtcNow.AddHours(-hoursWaiting));

        await RunAsync();
        await RunAsync();

        Of(NotificationTypes.EarlyWarning).Count(n => n.UserId == _f.ProgramManager.Id).Should().Be(expected);
        _emails.OverdueNotices.Should().HaveCount(expected);
    }

    [Fact]
    public async Task Canh_bao_som_gui_nhom_va_GVHD_kem_so_do_va_nguong_KHONG_gui_hoi_dong()
    {
        _f.Db.AddSystemSetting(EarlyWarningThresholds.MaxCommitSharePercentKey, "70");
        _f.GitHub.Commits =
        [
            FakeGitHubActivityClient.Commit("a1", "leader", _f.Clock.UtcNow.AddDays(-30)),
            FakeGitHubActivityClient.Commit("a2", "leader", _f.Clock.UtcNow.AddDays(-29)),
        ];
        await _f.Sync().SyncOneAsync(_f.Repository.Id, false, default);
        _f.WithCouncilForTeam();
        _f.Db.AddSubmission(_f.Team.Id, _f.Round.Id, lockAt: _f.Clock.UtcNow.AddDays(3));

        await RunAsync();
        await RunAsync();

        var sent = Of(NotificationTypes.EarlyWarning);

        // BR-31 · phản biện (Reviewer) không có trong danh sách: đây là số liệu Industry.
        sent.Select(n => n.UserId).Should().BeEquivalentTo([.. TeamIds, _f.Supervisor.UserId]);
        sent[0].Body.Should().Contain("100%, ngưỡng 70%");
    }

    [Fact]
    public async Task Nhom_khong_co_canh_bao_nao_thi_khong_gui_gi()
    {
        _f.Db.AddSubmission(_f.Team.Id, _f.Round.Id, lockAt: _f.Clock.UtcNow.AddDays(3));

        await RunAsync();

        Of(NotificationTypes.EarlyWarning).Should().BeEmpty();
    }
}
