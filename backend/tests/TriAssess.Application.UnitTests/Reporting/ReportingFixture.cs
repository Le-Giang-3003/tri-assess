using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Reporting.Common;
using TriAssess.Application.Reporting.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Reporting;

/// <summary>
/// Dữ liệu dựng sẵn cho test của RPT: một mốc có khung, hai nhóm, GVHD, PM, và các hàm dựng thêm
/// quyết định ở trạng thái tuỳ ý.
/// </summary>
/// <remarks>
/// <para>
/// <b>Seed quyết định TRỰC TIẾP, không đi qua chuỗi lệnh của TRI</b> (soạn → trình → ký → công bố).
/// RPT chỉ ĐỌC quyết định, nên test của nó phải tự do đặt một quyết định vào đúng trạng thái cần —
/// kể cả <c>Draft</c>, thứ mà chuỗi lệnh của TRI không cho tồn tại cùng với một kết luận đã chốt.
/// Đi qua chuỗi lệnh sẽ làm test của RPT đỏ mỗi lần TRI đổi một tiền đề không liên quan.
/// </para>
/// <para>Cùng mẫu với <c>TriangulationFixture</c> của TRI và <c>AnalyticsFixture</c> của ANL.</para>
/// </remarks>
public sealed class ReportingFixture : IDisposable
{
    public ReportingFixture(string outcomeMode = OutcomeModes.ClaimCeiling)
    {
        Term = Db.AddTerm();
        Framework = Db.AddFramework(MilestoneTypes.EligibilityCommittee, code: "SE-RPT-TEST");

        Round = Db.AddRound(
            Term.Id,
            MilestoneTypes.EligibilityCommittee,
            sequence: 3,
            frameworkId: Framework.Id,
            status: RoundStatuses.Reviewing);

        var round = Db.Context.AssessmentRounds.Single(r => r.Id == Round.Id);
        round.OutcomeMode = outcomeMode;
        Db.Context.SaveChanges();

        Leader = Db.AddStudent("rpt-leader@fpt.edu.vn", "SE180001");
        Member = Db.AddStudent("rpt-member@fpt.edu.vn", "SE180002");
        OtherLeader = Db.AddStudent("rpt-khac@fpt.edu.vn", "SE180003");

        Supervisor = Db.AddLecturer("rpt-gvhd@fpt.edu.vn");
        ProgramManager = Db.AddUser("rpt-pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager);

        Team = Db.AddTeam(
            Term.Id, "FA26SE301", leaderStudentId: Leader.UserId, supervisorLecturerId: Supervisor.UserId);

        Db.Context.TeamMembers.Add(new TeamMember
        {
            TeamId = Team.Id,
            StudentId = Member.UserId,
            IsLeader = false,
            JoinedAt = TestDatabase.Now,
        });

        OtherTeam = Db.AddTeam(
            Term.Id, "FA26SE302", leaderStudentId: OtherLeader.UserId,
            supervisorLecturerId: Supervisor.UserId);

        Db.Context.SaveChanges();
    }

    public TestDatabase Db { get; } = new();

    public FakeClock Clock { get; } = FakeClock.At(2026, 11, 22, 10);

    public FakeCurrentUser CurrentUser { get; } = new();

    public Term Term { get; }
    public AssessmentFramework Framework { get; }
    public AssessmentRound Round { get; }
    public Team Team { get; }
    public Team OtherTeam { get; }
    public Student Leader { get; }
    public Student Member { get; }
    public Student OtherLeader { get; }
    public Lecturer Supervisor { get; }
    public User ProgramManager { get; }

    // ── Tiền đề dựng thêm ────────────────────────────────────────────────────────

    /// <summary>Một quyết định của một nhóm ở trạng thái tuỳ ý.</summary>
    public MilestoneDecision WithDecision(
        int? teamId = null,
        string status = DecisionStatuses.Published,
        string? finalOutcome = MilestoneOutcomes.Pass,
        string? effectiveOutcome = null,
        DateTime? revisionDueAt = null,
        bool publishedLate = false)
    {
        var decision = new MilestoneDecision
        {
            TeamId = teamId ?? Team.Id,
            RoundId = Round.Id,
            FrameworkId = Framework.Id,
            FrameworkVersion = Framework.Version,
            Status = status,
            FinalOutcome = finalOutcome,
            EffectiveOutcome = effectiveOutcome ?? finalOutcome,
            OutcomeNote = "Ghi chú kết luận.",
            RevisionDueAt = revisionDueAt,
            PreparedByLecturerId = Supervisor.UserId,
            PublishedAt = status == DecisionStatuses.Published ? Clock.UtcNow.AddHours(-2) : null,
            PublishedByLecturerId = status == DecisionStatuses.Published ? Supervisor.UserId : null,
            PublishedLate = publishedLate,
            CreatedAt = Clock.UtcNow,
            UpdatedAt = Clock.UtcNow,
        };

        Db.Context.MilestoneDecisions.Add(decision);
        Db.Context.SaveChanges();

        return decision;
    }

    /// <summary>Kết luận riêng của một sinh viên trong một quyết định.</summary>
    public DecisionStudentOutcome WithStudentOutcome(
        MilestoneDecision decision,
        int studentId,
        string? outcome = MilestoneOutcomes.Pass,
        decimal? totalScore = null)
    {
        var row = new DecisionStudentOutcome
        {
            DecisionId = decision.Id,
            StudentId = studentId,
            FinalOutcome = outcome,
            EffectiveOutcome = outcome,
            OutcomeNote = $"Kết luận của {studentId}.",
            // Cột lưu JSON (TriangulationMapper.SerialiseClaimCodes), không phải danh sách cách nhau bởi phẩy.
            ReasonClaimCodes = "[\"C1\",\"C2\"]",
            TotalScore = totalScore,
            ScoreFormulaVersion = totalScore is null ? null : DefenseScoreFormula.Version,
        };

        Db.Context.DecisionStudentOutcomes.Add(row);
        Db.Context.SaveChanges();

        return row;
    }

    /// <summary>Một mục cần xử lý của một quyết định.</summary>
    public ActionItem WithActionItem(
        MilestoneDecision decision,
        string code = "AI-01",
        string priority = ActionItemPriorities.Mandatory,
        string status = ActionItemStatuses.Open)
    {
        var item = new ActionItem
        {
            DecisionId = decision.Id,
            Code = code,
            Priority = priority,
            Title = $"Mục {code}",
            Description = "Việc cần làm.",
            DueAt = Clock.UtcNow.AddDays(7),
            Status = status,
            SortOrder = 1,
            CreatedAt = Clock.UtcNow,
            UpdatedAt = Clock.UtcNow,
        };

        // CK_ActionItems_Verification · một mục đã `Verified` BUỘC phải có người kiểm và thời điểm.
        // Đặt ở đây chứ không để từng test tự nhớ: mọi test dựng một mục đã kiểm đều cần cả hai.
        if (status is ActionItemStatuses.Verified or ActionItemStatuses.Rejected)
        {
            item.VerifiedByLecturerId = Supervisor.UserId;
            item.VerifiedAt = Clock.UtcNow.AddHours(-1);
            item.VerificationNote = "Đã kiểm.";
        }

        Db.Context.ActionItems.Add(item);
        Db.Context.SaveChanges();

        return item;
    }

    /// <summary>Một nhận định cùng kết quả của nó.</summary>
    public ClaimResult WithClaimResult(
        string code,
        int? teamId = null,
        int? studentId = null,
        string status = ClaimResultStatuses.Consistent,
        bool insufficientEvidence = false)
    {
        var claim = Db.AddClaim(
            Framework.Id,
            code,
            ClaimValueTypes.Level,
            studentId is null ? ClaimScopes.Team : ClaimScopes.Individual,
            sources: ClaimSourcePillars.External);

        // CK_ClaimResults_FinalValue · `Pending` và `Conflict` BUỘC `FinalValue` phải null, các
        // trạng thái còn lại buộc phải có. Cùng logic `IsSettled` mà TriangulationFixture dùng.
        var settled = ClaimResultStatuses.IsSettled(status);

        var result = new ClaimResult
        {
            TeamId = teamId ?? Team.Id,
            RoundId = Round.Id,
            ClaimDefinitionId = claim.Id,
            StudentId = studentId,
            Status = status,
            SourceCount = settled ? 1 : 0,
            FinalValue = settled ? ClaimValueCoding.LevelPass : null,
            FinalValueSource = settled ? ClaimSourcePillars.External : null,
            Verdict = settled ? ClaimVerdicts.Met : null,
            InsufficientEvidence = insufficientEvidence,
            ComputedAt = Clock.UtcNow,
        };

        Db.Context.ClaimResults.Add(result);
        Db.Context.SaveChanges();

        return result;
    }

    /// <summary>Một quan sát của một trụ cho một nhận định — nguồn của FR-RPT-05.</summary>
    public void WithObservation(
        ClaimResult claimResult,
        string pillar,
        decimal value,
        decimal? initialValue = null,
        int? recordedByUserId = null)
    {
        Db.Context.ClaimObservations.Add(new TriAssess.Domain.Observations.ClaimObservation
        {
            TeamId = claimResult.TeamId,
            RoundId = claimResult.RoundId,
            ClaimDefinitionId = claimResult.ClaimDefinitionId,
            StudentId = claimResult.StudentId,
            Source = pillar,
            Origin = ClaimSourceOrigins.Manual,
            Value = value,
            InitialValue = initialValue,
            RecordedByUserId = recordedByUserId ?? Supervisor.UserId,
            RecordedAt = Clock.UtcNow,
            CreatedAt = Clock.UtcNow,
            UpdatedAt = Clock.UtcNow,
        });

        Db.Context.SaveChanges();
    }

    /// <summary>Bản xác nhận thông báo xử lý dữ liệu, có hoặc không đồng ý nghiên cứu.</summary>
    public void WithResearchConsent(int userId, bool consent, int hoursAgo = 24)
    {
        var version = Db.Context.PrivacyNoticeVersions.OrderBy(v => v.Version).FirstOrDefault()
            ?? Db.AddPrivacyNoticeVersion(1, Clock.UtcNow.AddMonths(-2));

        // Khoá chính là (UserId, NoticeVersion): một người chỉ có MỘT dòng cho mỗi phiên bản thông
        // báo, nên đổi ý là SỬA dòng đó chứ không thêm dòng mới (DB doc §12.4 — vết ở AuditLogs).
        var existing = Db.Context.PrivacyNoticeAcknowledgements
            .SingleOrDefault(a => a.UserId == userId && a.NoticeVersion == version.Version);

        if (existing is null)
        {
            Db.Context.PrivacyNoticeAcknowledgements.Add(new PrivacyNoticeAcknowledgement
            {
                UserId = userId,
                NoticeVersion = version.Version,
                AcknowledgedAt = Clock.UtcNow.AddHours(-hoursAgo),
                ResearchConsent = consent,
            });
        }
        else
        {
            existing.AcknowledgedAt = Clock.UtcNow.AddHours(-hoursAgo);
            existing.ResearchConsent = consent;
        }

        Db.Context.SaveChanges();
    }

    /// <summary>Bộ minh chứng đã niêm phong — nguồn của <c>sealedCommitSha</c>.</summary>
    public Submission WithSealedSubmission(int? teamId = null, string commitSha = "abc1234")
    {
        var submission = Db.AddSubmission(
            teamId ?? Team.Id, Round.Id, SubmissionStatuses.Sealed,
            lockAt: Clock.UtcNow.AddDays(-1));

        var row = Db.Context.Submissions.Single(s => s.Id == submission.Id);
        row.CommitSha = commitSha;
        Db.Context.SaveChanges();

        return row;
    }

    // ── Vai của người gọi ────────────────────────────────────────────────────────

    public ReportingFixture AsLeader() => As(Leader.UserId, RoleNames.Student);

    public ReportingFixture AsMember() => As(Member.UserId, RoleNames.Student);

    public ReportingFixture AsOtherLeader() => As(OtherLeader.UserId, RoleNames.Student);

    public ReportingFixture AsProgramManager() =>
        As(ProgramManager.Id, RoleNames.ProgramManager);

    private ReportingFixture As(int userId, string role)
    {
        CurrentUser.UserId = userId;
        CurrentUser.Email = $"user-{userId}@fpt.edu.vn";
        CurrentUser.Roles = [role];

        return this;
    }

    // ── Handler dưới test ────────────────────────────────────────────────────────

    public GetMyResultsQueryHandler MyResults() => new(Db.Context, CurrentUser);

    public GetRoundProgressQueryHandler Progress() => new(Db.Context, Clock);

    public RoundSummaryBuilder SummaryBuilder() => new(Db.Context);

    public ResearchDatasetBuilder DatasetBuilder() => new(Db.Context);

    public NotificationWriter Notifications() =>
        new(Db.Context, Clock, NullLogger<NotificationWriter>.Instance);

    public void Dispose() => Db.Dispose();
}
