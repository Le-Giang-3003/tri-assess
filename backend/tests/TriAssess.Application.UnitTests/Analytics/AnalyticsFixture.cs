using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Analytics.Commands;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Analytics.Queries;
using TriAssess.Application.Common.Options;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Analytics;

/// <summary>
/// Dữ liệu và service dựng sẵn cho mọi test của ANL: một kỳ có mốc Hội đồng 1.1, một nhóm bốn
/// người có GitHub username, một GVHD, một phản biện, và một repository đã khai.
/// </summary>
/// <remarks>
/// Tách ra một lớp riêng vì năm test class dùng chung đúng bộ tiền đề này, và nó không nhỏ: số đo
/// của ANL chỉ có nghĩa khi đã có nhóm → thành viên có username → repository → commit, nên mỗi
/// test phải dựng cả chuỗi đó trước khi kiểm được thứ nó quan tâm. Cùng mẫu với
/// <c>EvidenceFixture</c> của EVD.
/// </remarks>
public sealed class AnalyticsFixture : IDisposable
{
    public AnalyticsFixture(string milestoneType = MilestoneTypes.EligibilityCommittee)
    {
        Term = Db.AddTerm();
        Framework = Db.AddFramework(milestoneType);

        Round = Db.AddRound(
            Term.Id,
            milestoneType,
            sequence: 3,
            frameworkId: Framework.Id,
            status: RoundStatuses.Submission);

        Leader = Db.AddStudent("leader@fpt.edu.vn", "SE170001");
        Member = Db.AddStudent("member@fpt.edu.vn", "SE170002");
        Quiet = Db.AddStudent("quiet@fpt.edu.vn", "SE170003");
        Outsider = Db.AddStudent("ngoai@fpt.edu.vn", "SE170099");

        Supervisor = Db.AddLecturer("gvhd@fpt.edu.vn");
        Reviewer = Db.AddLecturer("phanbien@fpt.edu.vn");
        ProgramManager = Db.AddUser("pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager);

        Team = Db.AddTeam(
            Term.Id, "FA26SE121", leaderStudentId: Leader.UserId, supervisorLecturerId: Supervisor.UserId);

        foreach (var student in new[] { Member, Quiet })
        {
            Db.Context.TeamMembers.Add(new TeamMember
            {
                TeamId = Team.Id,
                StudentId = student.UserId,
                IsLeader = false,
                JoinedAt = TestDatabase.Now,
            });
        }

        // GitHub username là điều kiện để ghép commit với sinh viên (FR-ANL-03). `Quiet` CÓ khai
        // nhưng sẽ không có commit nào — đó là tình huống mà nhận định C4 tồn tại để phát hiện.
        SetGitHubUsername(Leader.UserId, "leader");
        SetGitHubUsername(Member.UserId, "member");
        SetGitHubUsername(Quiet.UserId, "quiet");

        Repository = Db.AddTeamRepository(Team.Id, Leader.UserId);
    }

    public TestDatabase Db { get; } = new();
    public FakeClock Clock { get; } = FakeClock.At(2026, 11, 19, 8);
    public FakeCurrentUser CurrentUser { get; } = new();
    public FakeGitHubActivityClient GitHub { get; } = new();

    public Term Term { get; }
    public AssessmentFramework Framework { get; }
    public AssessmentRound Round { get; }
    public Team Team { get; }
    public Student Leader { get; }
    public Student Member { get; }
    public Student Quiet { get; }
    public Student Outsider { get; }
    public Lecturer Supervisor { get; }
    public Lecturer Reviewer { get; }
    public User ProgramManager { get; }
    public TeamRepository Repository { get; }

    /// <summary>Tham số vận hành mặc định của ANL; test sửa trực tiếp khi cần.</summary>
    public AnalyticsOptions Options { get; } = new();

    private void SetGitHubUsername(int studentId, string username)
    {
        var student = Db.Context.Students.Single(s => s.UserId == studentId);
        student.GitHubUsername = username;
        Db.Context.SaveChanges();
    }

    // ── Vai của người gọi ────────────────────────────────────────────────────────

    public AnalyticsFixture AsLeader()
    {
        CurrentUser.UserId = Leader.UserId;
        CurrentUser.Roles = [RoleNames.Student];
        return this;
    }

    public AnalyticsFixture AsMember()
    {
        CurrentUser.UserId = Member.UserId;
        CurrentUser.Roles = [RoleNames.Student];
        return this;
    }

    public AnalyticsFixture AsOutsider()
    {
        CurrentUser.UserId = Outsider.UserId;
        CurrentUser.Roles = [RoleNames.Student];
        return this;
    }

    public AnalyticsFixture AsSupervisor()
    {
        CurrentUser.UserId = Supervisor.UserId;
        CurrentUser.Roles = [RoleNames.Lecturer];
        return this;
    }

    public AnalyticsFixture AsCouncilMember()
    {
        CurrentUser.UserId = Reviewer.UserId;
        CurrentUser.Roles = [RoleNames.Lecturer];
        return this;
    }

    public AnalyticsFixture AsProgramManager()
    {
        CurrentUser.UserId = ProgramManager.Id;
        CurrentUser.Roles = [RoleNames.ProgramManager];
        return this;
    }

    // ── Tiền đề dựng thêm ────────────────────────────────────────────────────────

    /// <summary>
    /// Đưa <see cref="Reviewer"/> vào hội đồng chấm nhóm này — tiền đề của mọi test về BR-31.
    /// </summary>
    public ReviewSession WithCouncilForTeam()
    {
        var slots = Db.AddTimeSlots(Round.Id, dayCount: 1, slotsPerDay: 1);

        var council = Db.AddCouncil(
            Round.Id, "C3-01", null, (Reviewer.UserId, CouncilRoles.Reviewer));

        var councilSlot = Db.AddCouncilSlot(council.Id, slots[0].Id);

        return Db.AddReviewSession(Round.Id, councilSlot.Id, Team.Id);
    }

    /// <summary>Khoá đánh giá ban đầu của một lượt — cửa mở bằng chứng Industry (BR-31).</summary>
    public void LockJudgments(ReviewSession session)
    {
        var tracked = Db.Context.ReviewSessions.Single(s => s.Id == session.Id);
        tracked.Status = ReviewSessionStatuses.InProgress;
        tracked.JudgmentLockedAt = Clock.UtcNow;
        Db.Context.SaveChanges();
    }

    /// <summary>Bảng đóng góp đã khai của nhóm ở mốc này (FR-OBS-02).</summary>
    public void WithContribution(int studentId, decimal sharePercent, string? ownedPaths = null)
    {
        Db.Context.ContributionDeclarations.Add(new ContributionDeclaration
        {
            TeamId = Team.Id,
            RoundId = Round.Id,
            StudentId = studentId,
            RoleTitle = "Developer",
            OwnedPaths = ownedPaths,
            ManHours = 100m,
            SharePercent = sharePercent,
            CreatedAt = TestDatabase.Now,
            UpdatedAt = TestDatabase.Now,
        });

        Db.Context.SaveChanges();
    }

    // ── Service dựng sẵn ─────────────────────────────────────────────────────────

    public AssignmentGuard Guard() => new(Db.Context);

    public AnalyticsAccess Access() => new(Db.Context, CurrentUser, Guard());

    public CommitFactReader Commits() => new(Db.Context);

    public MetricCalculator Calculator() => new(Db.Context, Commits());

    public EarlyWarningThresholds Thresholds() => new(Db.Context);

    public RepositorySyncService Sync() => new(
        Db.Context,
        GitHub,
        Clock,
        Microsoft.Extensions.Options.Options.Create(Options),
        NullLogger<RepositorySyncService>.Instance);

    public AnalyticsSnapshotService Snapshots() => new(
        Db.Context, Calculator(), Clock, NullLogger<AnalyticsSnapshotService>.Instance);

    public SyncRepositoryCommandHandler SyncCommand() => new(Db.Context, Access(), Sync());

    public ListMetricDefinitionsQueryHandler MetricDefinitions() => new(Db.Context);

    public GetAnalyticsSnapshotQueryHandler GetSnapshot() => new(Db.Context, Access());

    public GetTeamAnalyticsQueryHandler GetDashboard() =>
        new(Db.Context, Access(), Calculator(), Commits(), Clock);

    public GetEarlyWarningsQueryHandler GetWarnings() =>
        new(Access(), WarningReader());

    public EarlyWarningReader WarningReader() =>
        new(Db.Context, Calculator(), Thresholds(), Clock);

    public void Dispose() => Db.Dispose();
}
