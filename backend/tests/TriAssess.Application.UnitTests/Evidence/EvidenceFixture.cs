using TriAssess.Application.Academic.Common;
using TriAssess.Application.Evidence.Commands;
using TriAssess.Application.Evidence.Common;
using TriAssess.Application.Evidence.Queries;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Evidence;

/// <summary>
/// Dữ liệu và service dựng sẵn cho mọi test của EVD: một mốc ở <c>Submission</c>, một nhóm có
/// leader + thành viên + GVHD, và một bộ minh chứng <c>Draft</c> có <c>LockAt</c>.
/// </summary>
/// <remarks>
/// Tách ra một lớp riêng vì năm test class dùng CHUNG đúng bộ tiền đề này, và nó không nhỏ: bộ
/// minh chứng chỉ tồn tại sau khi lịch được áp dụng (FR-SCH-06), nên mỗi test EVD phải dựng cả
/// chuỗi kỳ → mốc → nhóm → bộ minh chứng trước khi kiểm được thứ nó quan tâm.
/// </remarks>
public sealed class EvidenceFixture : IDisposable
{
    public EvidenceFixture(
        string milestoneType = MilestoneTypes.EligibilityCommittee,
        DateTime? lockAt = null,
        string submissionStatus = SubmissionStatuses.Draft)
    {
        Term = Db.AddTerm();
        var framework = Db.AddFramework(milestoneType);

        Round = Db.AddRound(
            Term.Id,
            milestoneType,
            sequence: 3,
            frameworkId: framework.Id,
            status: RoundStatuses.Submission);

        Leader = Db.AddStudent("leader@fpt.edu.vn");
        Member = Db.AddStudent("member@fpt.edu.vn");
        Supervisor = Db.AddLecturer("gvhd@fpt.edu.vn");
        Reviewer = Db.AddLecturer("phanbien@fpt.edu.vn");
        Outsider = Db.AddStudent("ngoai@fpt.edu.vn");
        ProgramManager = Db.AddUser("pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager);

        Team = Db.AddTeam(
            Term.Id, "FA26SE121", leaderStudentId: Leader.UserId, supervisorLecturerId: Supervisor.UserId);

        Db.Context.TeamMembers.Add(new TeamMember
        {
            TeamId = Team.Id,
            StudentId = Member.UserId,
            IsLeader = false,
            JoinedAt = TestDatabase.Now,
        });

        Db.Context.SaveChanges();

        Submission = Db.AddSubmission(
            Team.Id,
            Round.Id,
            submissionStatus,
            lockAt: lockAt ?? Clock.UtcNow.AddDays(3));
    }

    public TestDatabase Db { get; } = new();
    public FakeClock Clock { get; } = FakeClock.At(2026, 11, 2, 8);
    public FakeCurrentUser CurrentUser { get; } = new();
    public FakeArtifactStore ArtifactStore { get; } = new();
    public FakeGitHubRepositoryClient GitHub { get; } = new();

    public Term Term { get; }
    public AssessmentRound Round { get; }
    public Team Team { get; }
    public Student Leader { get; }
    public Student Member { get; }
    public Student Outsider { get; }
    public Lecturer Supervisor { get; }
    public Lecturer Reviewer { get; }
    public User ProgramManager { get; }
    public Submission Submission { get; }

    /// <summary>Đặt người gọi là leader — vai của mọi đường GHI trong EVD (BR-05).</summary>
    public EvidenceFixture AsLeader()
    {
        CurrentUser.UserId = Leader.UserId;
        CurrentUser.Roles = [RoleNames.Student];
        return this;
    }

    public EvidenceFixture AsMember()
    {
        CurrentUser.UserId = Member.UserId;
        CurrentUser.Roles = [RoleNames.Student];
        return this;
    }

    public EvidenceFixture AsSupervisor()
    {
        CurrentUser.UserId = Supervisor.UserId;
        CurrentUser.Roles = [RoleNames.Lecturer];
        return this;
    }

    public EvidenceFixture AsOutsider()
    {
        CurrentUser.UserId = Outsider.UserId;
        CurrentUser.Roles = [RoleNames.Student];
        return this;
    }

    public EvidenceFixture AsProgramManager()
    {
        CurrentUser.UserId = ProgramManager.Id;
        CurrentUser.Roles = [RoleNames.ProgramManager];
        return this;
    }

    /// <summary>
    /// Đưa <see cref="Reviewer"/> vào hội đồng chấm nhóm này — tiền đề của mọi test về BR-24.
    /// </summary>
    public EvidenceFixture WithCouncilForTeam()
    {
        var slots = Db.AddTimeSlots(Round.Id, dayCount: 1, slotsPerDay: 1);

        var council = Db.AddCouncil(Round.Id, "C3-01", null,
            (Reviewer.UserId, CouncilRoles.Reviewer));

        var councilSlot = Db.AddCouncilSlot(council.Id, slots[0].Id);
        Db.AddReviewSession(Round.Id, councilSlot.Id, Team.Id);

        return this;
    }

    public EvidenceFixture AsCouncilMember()
    {
        CurrentUser.UserId = Reviewer.UserId;
        CurrentUser.Roles = [RoleNames.Lecturer];
        return this;
    }

    // ── Service dựng sẵn ─────────────────────────────────────────────────────────

    public AssignmentGuard Guard() => new(Db.Context);

    public EvidenceAccess Access() => new(Db.Context, CurrentUser, Guard());

    public SubmissionWriteGuard WriteGuard() => new(Clock);

    public SubmissionReader Reader() => new(Db.Context, WriteGuard());

    public UploadArtifactCommandHandler Upload() =>
        new(Db.Context, Access(), WriteGuard(), Reader(), ArtifactStore, Clock);

    public FinalizeSubmissionCommandHandler Finalize() =>
        new(Db.Context, Access(), WriteGuard(), Reader(), Clock);

    public UnfinalizeSubmissionCommandHandler Unfinalize() =>
        new(Db.Context, Access(), WriteGuard(), Reader());

    public GetSubmissionQueryHandler GetSubmission() => new(Access(), Reader());

    public ListSubmissionArtifactsQueryHandler ListArtifacts() =>
        new(Db.Context, Access(), Reader());

    public DownloadArtifactQueryHandler Download() => new(Db.Context, Access(), new ArtifactFileReader(Db.Context, ArtifactStore));

    public RegisterTeamRepositoryCommandHandler RegisterRepository() =>
        new(Db.Context, Access(), GitHub);

    public GetTeamRepositoryQueryHandler GetRepository() => new(Db.Context, CurrentUser, Guard());

    public SubmissionSealer Sealer() =>
        new(Db.Context, GitHub, Clock, Microsoft.Extensions.Logging.Abstractions
            .NullLogger<SubmissionSealer>.Instance);

    /// <summary>Một stream PDF hợp lệ — chữ ký <c>%PDF</c> là thứ NFR-07 kiểm.</summary>
    public static MemoryStream PdfStream(int sizeBytes = 2048)
    {
        var bytes = new byte[sizeBytes];
        "%PDF-1.7\n"u8.CopyTo(bytes);

        return new MemoryStream(bytes);
    }

    /// <summary>Một stream ZIP hợp lệ — chữ ký <c>PK\x03\x04</c>.</summary>
    public static MemoryStream ZipStream(int sizeBytes = 2048)
    {
        var bytes = new byte[sizeBytes];
        bytes[0] = 0x50;
        bytes[1] = 0x4B;
        bytes[2] = 0x03;
        bytes[3] = 0x04;

        return new MemoryStream(bytes);
    }

    /// <summary>Một stream mang chữ ký SAI với phần mở rộng — file bị đổi tên.</summary>
    public static MemoryStream DisguisedExecutableStream()
    {
        var bytes = new byte[512];
        "MZ\u0090\0"u8.CopyTo(bytes);

        return new MemoryStream(bytes);
    }

    public void Dispose() => Db.Dispose();
}
