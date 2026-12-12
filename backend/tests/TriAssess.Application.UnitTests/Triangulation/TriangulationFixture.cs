using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Options;
using TriAssess.Application.Reporting.Common;
using TriAssess.Application.Triangulation.Commands;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Application.Triangulation.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

// Alias tường minh: `Domain.` ở đây sẽ bắt vào namespace `…UnitTests.Domain` của chính bộ test
// (một folder đã có), chứ không phải `TriAssess.Domain`.
using TriDomain = TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Triangulation;

/// <summary>
/// Dữ liệu và service dựng sẵn cho test của TRI: một mốc Hội đồng 1.1 có khung, một nhóm hai
/// người, GVHD, hội đồng hai người, một lượt review và một bộ minh chứng đã niêm phong.
/// </summary>
/// <remarks>
/// Tách ra một lớp riêng vì một quyết định chỉ soạn được khi đã có kỳ → mốc → khung → nhận định →
/// nhóm → lượt review → hội đồng → kết quả nhận định. Cùng mẫu với <c>ObservationFixture</c> của
/// OBS và <c>AnalyticsFixture</c> của ANL.
/// </remarks>
public sealed class TriangulationFixture : IDisposable
{
    public TriangulationFixture(
        string milestoneType = MilestoneTypes.EligibilityCommittee,
        string outcomeMode = OutcomeModes.ClaimCeiling)
    {
        Term = Db.AddTerm();

        Framework = Db.AddFramework(milestoneType, code: $"SE-TRI-{milestoneType}");

        Round = Db.AddRound(
            Term.Id,
            milestoneType,
            sequence: 3,
            frameworkId: Framework.Id,
            status: RoundStatuses.Reviewing);

        // AddRound đặt OutcomeMode theo loại mốc; test của FR-TRI-13 cần ma trận điểm nên ghi đè.
        var round = Db.Context.AssessmentRounds.Single(r => r.Id == Round.Id);
        round.OutcomeMode = outcomeMode;
        Db.Context.SaveChanges();

        Leader = Db.AddStudent("tri-leader@fpt.edu.vn", "SE170001");
        Member = Db.AddStudent("tri-member@fpt.edu.vn", "SE170002");
        Outsider = Db.AddStudent("tri-ngoai@fpt.edu.vn", "SE170099");

        Supervisor = Db.AddLecturer("tri-gvhd@fpt.edu.vn");
        Chair = Db.AddLecturer("tri-chutich@fpt.edu.vn");
        Reviewer = Db.AddLecturer("tri-phanbien@fpt.edu.vn");
        ProgramManager = Db.AddUser("tri-pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager);

        Team = Db.AddTeam(
            Term.Id,
            "FA26SE199",
            leaderStudentId: Leader.UserId,
            supervisorLecturerId: Supervisor.UserId);

        Db.Context.TeamMembers.Add(new TeamMember
        {
            TeamId = Team.Id,
            StudentId = Member.UserId,
            IsLeader = false,
            JoinedAt = TestDatabase.Now,
        });

        Db.Context.SaveChanges();
    }

    public TestDatabase Db { get; } = new();

    public FakeClock Clock { get; } = FakeClock.At(2026, 11, 20, 8);

    public FakeCurrentUser CurrentUser { get; } = new();

    public FakeEmailSender Email { get; } = new();

    public Term Term { get; }
    public AssessmentFramework Framework { get; }
    public AssessmentRound Round { get; }
    public Team Team { get; }
    public Student Leader { get; }
    public Student Member { get; }
    public Student Outsider { get; }
    public Lecturer Supervisor { get; }
    public Lecturer Chair { get; }
    public Lecturer Reviewer { get; }
    public User ProgramManager { get; }

    public ReviewSession? Session { get; private set; }
    public Submission? Submission { get; private set; }

    // ── Tiền đề dựng thêm ────────────────────────────────────────────────────────

    /// <summary>Lượt review của nhóm, kèm hội đồng hai người (Chủ tịch và Phản biện).</summary>
    /// <param name="judgmentLocked">
    /// <c>true</c> = đã khoá đánh giá, tức đã mở cửa của BR-31: chốt xung đột và chấm điểm chỉ xảy
    /// ra sau mốc này.
    /// </param>
    public ReviewSession WithSession(bool judgmentLocked = true)
    {
        var slots = Db.AddTimeSlots(Round.Id, dayCount: 1, slotsPerDay: 1);

        var council = Db.AddCouncil(
            Round.Id,
            "C-TRI-01",
            null,
            (Chair.UserId, CouncilRoles.Chair),
            (Reviewer.UserId, CouncilRoles.Reviewer));

        var councilSlot = Db.AddCouncilSlot(council.Id, slots[0].Id);

        Session = Db.AddReviewSession(Round.Id, councilSlot.Id, Team.Id);

        var session = Db.Context.ReviewSessions.Single(s => s.Id == Session.Id);
        session.Status = ReviewSessionStatuses.InProgress;

        if (judgmentLocked) session.JudgmentLockedAt = Clock.UtcNow.AddHours(-1);

        Db.Context.SaveChanges();

        return session;
    }

    /// <summary>Bộ minh chứng đã niêm phong — tiền đề của mọi nguồn Industry.</summary>
    public Submission WithSealedSubmission()
    {
        Submission = Db.AddSubmission(
            Team.Id, Round.Id, SubmissionStatuses.Sealed, lockAt: Clock.UtcNow.AddDays(-1));

        return Submission;
    }

    /// <summary>
    /// Một nhận định cùng kết quả ĐÃ CHỐT của nó — tiền đề của gợi ý kết luận (FR-TRI-05).
    /// </summary>
    /// <param name="code">Mã nhận định.</param>
    /// <param name="ceiling">Mức trần mà kết quả này kéo theo; <c>null</c> = không hạ kết luận.</param>
    /// <param name="consequenceScope">Mức trần áp lên nhóm hay lên sinh viên (BR-35).</param>
    /// <param name="studentId">Sinh viên của kết quả; <c>null</c> = kết quả cấp nhóm.</param>
    /// <param name="status">Trạng thái kết quả; dùng <c>Conflict</c> để test BR-32.</param>
    /// <param name="category">
    /// <c>Condition</c> là nhận định BẮT BUỘC mà BR-32 kiểm; <c>Criterion</c> thì không.
    /// </param>
    public TriDomain.ClaimResult WithClaimResult(
        string code,
        string? ceiling,
        string consequenceScope = ClaimConsequenceScopes.Team,
        int? studentId = null,
        string status = TriDomain.ClaimResultStatuses.Consistent,
        string category = ClaimCategories.Condition)
    {
        var claim = Db.AddClaim(
            Framework.Id,
            code,
            ClaimValueTypes.Level,
            studentId is null ? ClaimScopes.Team : ClaimScopes.Individual,
            sources: ClaimSourcePillars.External);

        var definition = Db.Context.ClaimDefinitions.Single(c => c.Id == claim.Id);
        definition.ConsequenceScope = consequenceScope;
        definition.Category = category;
        definition.CeilingOnFail = ceiling;
        definition.CeilingOnNeedsRevision = ceiling;

        var settled = TriDomain.ClaimResultStatuses.IsSettled(status);

        var result = new TriDomain.ClaimResult
        {
            TeamId = Team.Id,
            RoundId = Round.Id,
            ClaimDefinitionId = claim.Id,
            StudentId = studentId,
            Status = status,
            SourceCount = settled ? 1 : 0,
            FinalValue = settled ? ClaimValueCoding.LevelFail : null,
            FinalValueSource = settled ? ClaimSourcePillars.External : null,
            Verdict = settled ? TriDomain.ClaimVerdicts.NotMet : null,
            Ceiling = settled ? ceiling : null,
            ComputedAt = Clock.UtcNow,
        };

        Db.Context.ClaimResults.Add(result);
        Db.Context.SaveChanges();

        return result;
    }

    /// <summary>Một thành phần của ma trận điểm — tiền đề của FR-TRI-13.</summary>
    public ScoreComponent WithScoreComponent(
        string code,
        decimal weightPercent = 100m,
        string scoreScope = ScoreComponentScopes.Individual,
        decimal? passFloor = null)
    {
        var component = Db.AddScoreComponent(
            Framework.Id, code, weightPercent: weightPercent, scoreScope: scoreScope);

        var row = Db.Context.ScoreComponents.Single(c => c.Id == component.Id);
        row.PassFloor = passFloor;

        var framework = Db.Context.AssessmentFrameworks.Single(f => f.Id == Framework.Id);
        framework.PassScoreThreshold ??= 5m;

        Db.Context.SaveChanges();

        return row;
    }

    // ── Vai của người gọi ────────────────────────────────────────────────────────

    public TriangulationFixture AsSupervisor() => As(Supervisor.UserId, RoleNames.Lecturer);

    public TriangulationFixture AsChair() => As(Chair.UserId, RoleNames.Lecturer);

    public TriangulationFixture AsReviewer() => As(Reviewer.UserId, RoleNames.Lecturer);

    public TriangulationFixture AsLeader() => As(Leader.UserId, RoleNames.Student);

    public TriangulationFixture AsMember() => As(Member.UserId, RoleNames.Student);

    public TriangulationFixture AsOutsider() => As(Outsider.UserId, RoleNames.Student);

    public TriangulationFixture AsProgramManager() =>
        As(ProgramManager.Id, RoleNames.ProgramManager);

    private TriangulationFixture As(int userId, string role)
    {
        CurrentUser.UserId = userId;
        CurrentUser.Roles = [role];

        return this;
    }

    // ── Service dựng sẵn ─────────────────────────────────────────────────────────

    public AssignmentGuard Guard() => new(Db.Context);

    public TriangulationAccess Access() => new(Db.Context, CurrentUser, Guard());

    public DecisionWriteGuard WriteGuard() => new(Db.Context);

    public SuggestedOutcomeReader Suggested() => new(Db.Context);

    public DefenseScoreAggregator Scores() => new(Db.Context);

    public DecisionReader Reader() => new(Db.Context, WriteGuard());

    public CarryOverReader CarryOvers() => new(Db.Context);

    public DecisionNotifier Notifier() =>
        new(Db.Context, Email, Notifications(), NullLogger<DecisionNotifier>.Instance);

    /// <summary>FR-RPT-04 · Đường ghi thông báo trong ứng dụng, dùng bởi <see cref="Notifier"/>.</summary>
    public NotificationWriter Notifications() =>
        new(Db.Context, Clock, NullLogger<NotificationWriter>.Instance);

    public DerivedObservationEngine Derived() => new(Db.Context, Clock);

    public ClaimResultEngine Engine() => new(Db.Context, Derived(), Clock);

    public RevisionFollowUpService FollowUp() =>
        new(Db.Context, Notifier(), Clock, NullLogger<RevisionFollowUpService>.Instance);

    public ClaimResultRecomputeService Recompute() =>
        new(Db.Context, Engine(), NullLogger<ClaimResultRecomputeService>.Instance);

    // ── Handler ──────────────────────────────────────────────────────────────────

    public CreateDecisionDraftCommandHandler CreateDraft() =>
        new(Db.Context, Access(), Suggested(), Reader());

    public UpdateDecisionDraftCommandHandler UpdateDraft() =>
        new(Db.Context, Access(), Suggested(), Reader());

    public SubmitDecisionForApprovalCommandHandler Submit() =>
        new(Db.Context, Access(), WriteGuard(), Suggested(), Scores(), Reader(), Clock);

    public SignDecisionCommandHandler Sign() =>
        new(Db.Context, Access(), WriteGuard(), Reader(), Clock);

    public PublishDecisionCommandHandler PublishDecision() =>
        new(Db.Context, Access(), Scores(), Notifier(), Reader(), Clock);

    public CreateActionItemCommandHandler CreateActionItem() => new(Db.Context, Access());

    public RespondToActionItemCommandHandler RespondToActionItem() =>
        new(Db.Context, Access(), Clock);

    public VerifyActionItemCommandHandler VerifyActionItem() => new(Db.Context, Access(), Clock);

    public ResolveClaimConflictCommandHandler ResolveConflict() =>
        new(Db.Context, Access(), Clock);

    public SaveDefenseScoresCommandHandler SaveScores() =>
        new(Db.Context, Access(), Scores(), Clock);

    public GetSuggestedOutcomeQueryHandler GetSuggested() =>
        new(Db.Context, Access(), Suggested());

    public GetTriangulationMatrixQueryHandler GetMatrix() => new(Db.Context, Access());

    public GetDecisionQueryHandler GetDecision() => new(Db.Context, Access(), Reader());

    public CreateCarryOversCommandHandler CreateCarryOvers() =>
        new(Db.Context, Access(), Notifier(), CarryOvers());

    public ListCarryOverCandidatesQueryHandler GetCandidates() => new(Db.Context, Access());

    /// <summary>Option của AI với giá trị mặc định — dùng ở test cần <c>IOptions</c>.</summary>
    public static IOptions<AiOptions> AiOptions() => Options.Create(new AiOptions());

    public void Dispose() => Db.Dispose();
}
