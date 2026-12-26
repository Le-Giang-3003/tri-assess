using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Observations.Commands;
using TriAssess.Application.Observations.Common;
using TriAssess.Application.Observations.Queries;
using TriAssess.Application.Registration.Common;
using TriAssess.Application.Reporting.Common;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Observations;

/// <summary>
/// Dữ liệu và service dựng sẵn cho mọi test của OBS: một mốc Hội đồng 1.1 có khung, một nhóm ba
/// người, GVHD, hai thành viên hội đồng, và một lượt review đã xếp lịch.
/// </summary>
/// <remarks>
/// Tách ra một lớp riêng vì sáu test class dùng chung đúng bộ tiền đề này, và nó không nhỏ: một
/// quan sát chỉ ghi được khi đã có kỳ → mốc → khung → nhận định → nhóm → lượt review → hội đồng.
/// Cùng mẫu với <c>EvidenceFixture</c> của EVD và <c>AnalyticsFixture</c> của ANL.
/// </remarks>
public sealed class ObservationFixture : IDisposable
{
    public ObservationFixture(string milestoneType = MilestoneTypes.EligibilityCommittee)
    {
        Term = Db.AddTerm();
        Db.AddOgaComponents(Term.Id);

        Framework = Db.AddFramework(milestoneType, code: $"SE-OBS-{milestoneType}");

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
        Chair = Db.AddLecturer("chutich@fpt.edu.vn");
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

        Db.Context.SaveChanges();
    }

    public TestDatabase Db { get; } = new();
    public FakeClock Clock { get; } = FakeClock.At(2026, 11, 19, 8);
    public FakeCurrentUser CurrentUser { get; } = new();

    public Term Term { get; }
    public AssessmentFramework Framework { get; }
    public AssessmentRound Round { get; }
    public Team Team { get; }
    public Student Leader { get; }
    public Student Member { get; }
    public Student Quiet { get; }
    public Student Outsider { get; }
    public Lecturer Supervisor { get; }
    public Lecturer Chair { get; }
    public Lecturer Reviewer { get; }
    public User ProgramManager { get; }

    public ReviewSession? Session { get; private set; }
    public Submission? Submission { get; private set; }

    // ── Tiền đề dựng thêm ────────────────────────────────────────────────────────

    /// <summary>Một nhận định GHI TAY ở một trụ — đơn vị nhỏ nhất mà FR-OBS-01/04 ghi vào.</summary>
    public ClaimDefinition WithManualClaim(
        string code,
        string pillar,
        string valueType = ClaimValueTypes.Level,
        string scope = ClaimScopes.Team,
        decimal? threshold = null) =>
        Db.AddClaim(
            Framework.Id,
            code,
            valueType,
            scope,
            threshold: threshold,
            sources: pillar);

    /// <summary>Một nhận định có nguồn DẪN XUẤT — thứ FR-OBS-01/04 KHÔNG ghi tay được.</summary>
    public ClaimDefinition WithDerivedClaim(string code, string pillar, string checkKey)
    {
        var claim = Db.AddClaim(Framework.Id, code, ClaimValueTypes.Number);
        Db.AddDerivedSource(claim.Id, pillar, checkKey);

        return claim;
    }

    /// <summary>Lượt review của nhóm, kèm hội đồng có Chủ tịch và Phản biện.</summary>
    /// <param name="withChairRole">
    /// <c>true</c> = mốc khai có vai <c>Chair</c>, nên chỉ Chủ tịch điều khiển buổi (FR-OBS-10).
    /// <c>false</c> = mốc kiểu Review 1/2, mọi thành viên hội đồng đều điều khiển được.
    /// </param>
    public ReviewSession WithSession(bool withChairRole = true)
    {
        var chairRole = Db.Context.RoundCouncilRoles
            .FirstOrDefault(r => r.RoundId == Round.Id && r.CouncilRole == CouncilRoles.Chair);

        if (withChairRole && chairRole is null)
        {
            Db.Context.RoundCouncilRoles.Add(new RoundCouncilRole
            {
                RoundId = Round.Id,
                CouncilRole = CouncilRoles.Chair,
                MemberCount = 1,
            });

            Db.Context.SaveChanges();
        }
        else if (!withChairRole && chairRole is not null)
        {
            // Mốc kiểu Review 1/2 KHÔNG có vai Chủ tịch, nên mọi thành viên hội đồng điều khiển
            // được buổi (FR-OBS-10). AddRound seed sẵn bộ vai mặc định, nên phải gỡ ra.
            Db.Context.RoundCouncilRoles.Remove(chairRole);
            Db.Context.SaveChanges();
        }

        var slots = Db.AddTimeSlots(Round.Id, dayCount: 1, slotsPerDay: 1);

        var council = Db.AddCouncil(
            Round.Id,
            "C3-01",
            null,
            (Chair.UserId, CouncilRoles.Chair),
            (Reviewer.UserId, CouncilRoles.Reviewer));

        var councilSlot = Db.AddCouncilSlot(council.Id, slots[0].Id);

        Session = Db.AddReviewSession(Round.Id, councilSlot.Id, Team.Id);

        return Session;
    }

    /// <summary>Bộ minh chứng của nhóm ở mốc này.</summary>
    public Submission WithSubmission(string status = SubmissionStatuses.Draft)
    {
        Submission = Db.AddSubmission(Team.Id, Round.Id, status, lockAt: Clock.UtcNow.AddDays(-1));

        return Submission;
    }

    /// <summary>
    /// Một lần chạy AI của bộ minh chứng, kèm các phát hiện của nó — tiền đề của phần
    /// <c>aiFindings</c> trong hồ sơ minh chứng (FR-OBS-08 đọc kết quả của FR-AI-03).
    /// </summary>
    /// <param name="submissionId">Bộ minh chứng đã niêm phong.</param>
    /// <param name="status"><see cref="AiRunStatuses"/>.</param>
    /// <param name="startedAt">Để xếp thứ tự khi một test dựng nhiều lần chạy.</param>
    /// <param name="findings">Mỗi phần tử là một dòng <c>AiFindings</c>.</param>
    public AiAssessmentRun WithAiRun(
        int submissionId,
        string status = AiRunStatuses.Succeeded,
        DateTime? startedAt = null,
        params (string FindingType, string Severity, string Title, string Status)[] findings)
    {
        var run = new AiAssessmentRun
        {
            SubmissionId = submissionId,
            Model = "test-model",
            PromptVersion = AiRunDefaults.CurrentPromptVersion,
            Status = status,
            TriggeredByUserId = ProgramManager.Id,
            StartedAt = startedAt ?? Clock.UtcNow,
            CompletedAt = status == AiRunStatuses.Succeeded ? Clock.UtcNow : null,

            // CHECK constraint đòi run Failed phải có lý do (BR-34).
            Error = status == AiRunStatuses.Failed ? "Nhà cung cấp trả 503" : null,
            CreatedAt = Clock.UtcNow,
            UpdatedAt = Clock.UtcNow,
        };

        Db.Context.AiAssessmentRuns.Add(run);
        Db.Context.SaveChanges();

        var sequence = 1;

        foreach (var (findingType, severity, title, findingStatus) in findings)
        {
            var reviewed = findingStatus != AiFindingStatuses.Open;

            Db.Context.AiFindings.Add(new AiFinding
            {
                RunId = run.Id,
                Sequence = sequence++,
                FindingType = findingType,
                Severity = severity,
                Title = title,
                Detail = $"Chi tiết của {title}.",
                Evidence = "[]",
                Status = findingStatus,

                // CHECK constraint: đã xét thì phải biết ai và lúc nào; chưa xét thì không được
                // có người xét.
                ReviewedByUserId = reviewed ? ProgramManager.Id : null,
                ReviewedAt = reviewed ? Clock.UtcNow : null,
            });
        }

        Db.Context.SaveChanges();

        return run;
    }

    /// <summary>Đưa lượt vào trạng thái <c>InProgress</c> mà không qua command mở buổi.</summary>
    /// <remarks>
    /// Dùng cho test của FR-OBS-04…07 và 11, nơi việc mở buổi chỉ là tiền đề. Vòng đời buổi được
    /// nghiệm thu riêng ở <c>ReviewSessionLifecycleTests</c>.
    /// </remarks>
    public ReviewSession OpenSession()
    {
        var session = Db.Context.ReviewSessions.Single(s => s.Id == Session!.Id);
        session.Status = ReviewSessionStatuses.InProgress;
        Db.Context.SaveChanges();

        return session;
    }

    /// <summary>Bảng đóng góp đã khai của nhóm.</summary>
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

    // ── Vai của người gọi ────────────────────────────────────────────────────────

    public ObservationFixture AsSupervisor() => As(Supervisor.UserId, RoleNames.Lecturer);

    public ObservationFixture AsChair() => As(Chair.UserId, RoleNames.Lecturer);

    public ObservationFixture AsReviewer() => As(Reviewer.UserId, RoleNames.Lecturer);

    public ObservationFixture AsLeader() => As(Leader.UserId, RoleNames.Student);

    public ObservationFixture AsMember() => As(Member.UserId, RoleNames.Student);

    public ObservationFixture AsOutsider() => As(Outsider.UserId, RoleNames.Student);

    public ObservationFixture AsProgramManager() => As(ProgramManager.Id, RoleNames.ProgramManager);

    private ObservationFixture As(int userId, string role)
    {
        CurrentUser.UserId = userId;
        CurrentUser.Roles = [role];

        return this;
    }

    // ── Service dựng sẵn ─────────────────────────────────────────────────────────

    public AssignmentGuard Guard() => new(Db.Context);

    public ObservationAccess Access() => new(Db.Context, CurrentUser, Guard());

    public ClaimSlotReader Slots() => new(Db.Context);

    public ManualJudgmentWriter Writer() => new(Db.Context, Clock);

    public OgaReader Oga() => new(Db.Context);

    public IndividualEligibilityCalculator Eligibility() => new(Db.Context, Oga());

    public EligibilityWarningNotifier Warnings() => new(
        Db.Context,
        Oga(),
        Eligibility(),
        new NotificationWriter(Db.Context, Clock, NullLogger<NotificationWriter>.Instance));

    public DemoResultReader DemoResults() => new(Db.Context);

    public DemoIssueReader DemoIssues() => new(Db.Context);

    public MinuteReader Minutes() => new(Db.Context);

    public EvidenceDossierBuilder Dossier() => new(
        Db.Context,
        new TraceabilityMatrixBuilder(Db.Context, Clock),
        Eligibility(),
        new Application.Analytics.Common.CommitFactReader(Db.Context),
        Clock);

    public ClaimResultRecomputeService Recompute() => new(
        Db.Context,
        new ClaimResultEngine(Db.Context, new DerivedObservationEngine(Db.Context, Clock), Clock),
        NullLogger<ClaimResultRecomputeService>.Instance);

    // ── Handler ──────────────────────────────────────────────────────────────────

    public ReplaceInternalJudgmentsCommandHandler ReplaceInternal() =>
        new(Db.Context, Access(), Slots(), Writer(), Oga(), Warnings(), Recompute());

    public ConfirmContributionsCommandHandler ConfirmContributions() =>
        new(Db.Context, Access(), Clock);

    public ReplaceContributionsCommandHandler ReplaceContributions() =>
        new(Db.Context, Access(), Oga());

    public ReplaceOgaScoresCommandHandler ReplaceOga() =>
        new(Db.Context, Access(), Oga(), Warnings(), Recompute());

    public ReplaceExternalJudgmentsCommandHandler ReplaceExternal() =>
        new(Db.Context, Access(), Slots(), Writer(), Oga(), Recompute());

    public ReplaceDemoResultsCommandHandler ReplaceDemoResults() =>
        new(Db.Context, Access(), DemoResults(), Recompute());

    public CreateDemoIssueCommandHandler CreateDemoIssue() =>
        new(Db.Context, Access(), DemoIssues(), Recompute());

    public ReplaceAttendanceCommandHandler ReplaceAttendance() =>
        new(Db.Context, Access(), Oga(), Clock, Recompute());

    public OpenReviewSessionCommandHandler OpenSessionCommand() => new(Db.Context, Access());

    public LockJudgmentsCommandHandler LockJudgments() =>
        new(Db.Context, Access(), Writer(), Clock, Recompute());

    public CloseReviewSessionCommandHandler CloseSession() => new(Db.Context, Access(), Oga());

    public AddMinuteEntryCommandHandler AddMinute() => new(Db.Context, Access(), Minutes());

    public UpdateMinuteEntryCommandHandler UpdateMinute() => new(Db.Context, Access(), Minutes());

    public DeleteMinuteEntryCommandHandler DeleteMinute() => new(Db.Context, Access(), Clock);

    public GetExternalJudgmentsQueryHandler GetExternal() =>
        new(Db.Context, Access(), Slots(), Oga());

    public GetContributionsQueryHandler GetContributions() => new(Db.Context, Access());

    public GetEvidenceDossierQueryHandler GetDossier() => new(Db.Context, Access(), Dossier());

    public GetIndividualEligibilityQueryHandler GetEligibility() =>
        new(Access(), Eligibility(), CurrentUser);

    public void Dispose() => Db.Dispose();
}
