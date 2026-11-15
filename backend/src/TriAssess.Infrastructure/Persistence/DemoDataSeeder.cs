using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.SystemConfig;
using TriAssess.Infrastructure.Persistence.DemoData;

namespace TriAssess.Infrastructure.Persistence;

/// <summary>
/// Seed bộ DỮ LIỆU UAT cho môi trường dev: ba kỳ (Summer 2026 đã đóng, Fall 2026 đang chạy, Spring 2027
/// sắp tới), 8 đề tài Fall 2026 đi đủ AUTH/USR, ACD, REG, FWK, SCH, EVD, kèm file thật để tải về.
/// Bật bằng <c>Seed:DemoData = true</c>; KHÔNG bao giờ bật ở Production.
/// </summary>
/// <remarks>
/// <para>Idempotent theo mã kỳ <see cref="TermCode"/>: đã có thì bỏ qua hẳn. Muốn seed lại thì drop DB dev.</para>
/// <para>Mọi mốc thời gian tính theo NGÀY CHẠY seed (giờ Việt Nam), nên Review 2 luôn đang diễn ra "hôm nay"
/// và Council 1.1 luôn đang mở đăng ký lịch rảnh. <c>CreatedAt</c> của entity vẫn là lúc chạy seed vì
/// <c>AuditableEntityInterceptor</c> đóng dấu nó; các mốc nghiệp vụ (gửi, duyệt, niêm phong, giờ slot) thì đúng quá khứ.</para>
/// <para>Các tình huống cố ý để UAT: GVHD bị vô hiệu hoá vẫn hướng dẫn nhóm, nhóm không có leader, một lượt
/// review bị huỷ, bộ minh chứng thiếu tài liệu bị niêm phong tự động, phiếu bị trả lại, một giảng viên và một
/// sinh viên chưa xác nhận thông báo xử lý dữ liệu.</para>
/// </remarks>
public sealed class DemoDataSeeder(
    ApplicationDbContext db,
    IPasswordHasher passwordHasher,
    IDateTimeProvider clock,
    IRegistrationFormStore formStore,
    IArtifactStore artifactStore,
    DatabaseSeeder databaseSeeder,
    ILogger<DemoDataSeeder> logger)
{
    public const string TermCode = "FA26";
    public const string PreviousTermCode = "SU26";
    public const string NextTermCode = "SP27";

    /// <summary>Mật khẩu chung của mọi tài khoản UAT — chỉ cho DB dev, không phải credential thật.</summary>
#pragma warning disable S2068
    public const string Password = "TriAssess@2026";
#pragma warning restore S2068

    private const int FinalizeCutoffHours = 12;
    private const int UatRequiredTeamSlots = 6;
    private const string Department = "Software Engineering";
    private const string RepositoryOwner = "fpt-capstone-fa26";
    private const decimal UatContributionGapThreshold = 0.20m;

    private DateTime _now;
    private DateTime _today; // 00:00 giờ Việt Nam của ngày chạy seed, biểu diễn bằng UTC

    /// <summary>Thời điểm UTC của <paramref name="day"/> ngày so với hôm nay, lúc <paramref name="hour"/>:<paramref name="minute"/> giờ Việt Nam.</summary>
    private DateTime At(int day, int hour = 9, int minute = 0) => _today.AddDays(day).AddHours(hour).AddMinutes(minute);

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await db.Terms.AnyAsync(t => t.Code == TermCode, ct)) return;

        _now = clock.UtcNow;
        _today = (_now + ReviewScheduleMath.CampusUtcOffset).Date - ReviewScheduleMath.CampusUtcOffset;
        var lastAuditId = await db.AuditLogs.MaxAsync(a => (long?)a.Id, ct) ?? 0;

        var people = await SeedPeopleAsync(ct);
        // FR-FWK-06 bỏ qua khung khi DB chưa có tài khoản nào (chưa khai Seed:FirstAdminEmail) — giờ đã có.
        await databaseSeeder.SeedAsync(ct);
        var frameworks = await PublishFrameworksAsync(people.Pm.User, ct);
        if (frameworks is null) return;

        var rooms = SeedRooms();
        var (su26, fa26, sp27) = SeedTerms();
        SeedSummerTerm(su26, frameworks, people);

        var r1 = Round(fa26, MilestoneTypes.ScopeReview, "Review 1 – Scope Review", 1, RoundStatuses.Closed, frameworks[0], At(-35));
        var r2 = Round(fa26, MilestoneTypes.DesignReview, "Review 2 – Design Review", 2, RoundStatuses.Reviewing, frameworks[1], At(-10));
        var c11 = Round(fa26, MilestoneTypes.EligibilityCommittee, "Council 1.1 – Eligibility Committee", 3, RoundStatuses.SlotRegistration, frameworks[2], At(7, 23, 59));
        c11.MaxSessionsPerLecturer = 4;
        Require(r1, ArtifactTypeCodes.Report1, ArtifactTypeCodes.Report2, ArtifactTypeCodes.Report3, ArtifactTypeCodes.Slide);
        Require(r2, ArtifactTypeCodes.Report4, ArtifactTypeCodes.Diagrams, ArtifactTypeCodes.DemoScript, ArtifactTypeCodes.Slide, ArtifactTypeCodes.ProjectTracking);
        Require(c11, ArtifactTypeCodes.Report5, ArtifactTypeCodes.Report6, ArtifactTypeCodes.TestReport, ArtifactTypeCodes.SourcePackage, ArtifactTypeCodes.DemoVideo, ArtifactTypeCodes.Slide);

        var teams = SeedFallTeams(fa26, people);
        var repos = SeedRepositories(teams);

        // ── SCH + EVD: Review 1 đã xong, Review 2 đang diễn ra, Council 1.1 đang mở đăng ký lịch rảnh ──
        var L = people.Lecturers;
        var r1Slots = Slots(r1, -28, -27);
        var r1Run = Runs(r1, people.Pm.User, At(-33, 14), applied: true);
        var r1Plan = new[]
        {
            Council(r1, "R1-C01", r1Run, r1Slots, (-28, 1), rooms[0], [L[7], L[8]], [teams[0], teams[1], teams[2]], ReviewSessionStatuses.Completed),
            Council(r1, "R1-C02", r1Run, r1Slots, (-28, 2), rooms[1], [L[4], L[6]], [teams[3], teams[5], teams[7]], ReviewSessionStatuses.Completed),
            Council(r1, "R1-C03", r1Run, r1Slots, (-27, 1), rooms[0], [L[5], L[2]], [teams[4], teams[6]], ReviewSessionStatuses.Completed),
        };

        var r2Slots = Slots(r2, -1, 0, 2);
        var r2Run = Runs(r2, people.Pm.User, At(-8, 15), applied: true, withAlternatives: true);
        var r2Plan = new[]
        {
            Council(r2, "R2-C01", r2Run, r2Slots, (-1, 2), rooms[2], [L[7], L[4]], [teams[0], teams[1], teams[2]], ReviewSessionStatuses.Completed),
            Council(r2, "R2-C02", r2Run, r2Slots, (0, 1), rooms[3], [L[6], L[8]], [teams[3], teams[5], teams[7]],
                ReviewSessionStatuses.Completed, ReviewSessionStatuses.InProgress, ReviewSessionStatuses.Cancelled),
            Council(r2, "R2-C03", r2Run, r2Slots, (2, 1), rooms[2], [L[2], people.Pm], [teams[4], teams[6]], ReviewSessionStatuses.Scheduled),
        };

        var c11Slots = Slots(c11, 21, 22, 23);
        SeedAvailability(r1, r1Slots, teams, people, r1Plan, everyone: true);
        SeedAvailability(r2, r2Slots, teams, people, r2Plan, everyone: true);
        SeedAvailability(c11, c11Slots, teams, people, [], everyone: false);

        await SeedReviewOneEvidenceAsync(r1, r1Plan, teams, repos, ct);
        await SeedReviewTwoEvidenceAsync(r2, r2Plan, teams, repos, ct);
        await SeedRegistrationAsync(teams, ct);
        SeedPrivacyAcknowledgements(people);

        await db.SaveChangesAsync(ct);
        await RewriteAuditTrailAsync(lastAuditId, people, fa26, r1, r2, c11, teams, ct);

        logger.LogWarning(
            "Đã seed DỮ LIỆU UAT: kỳ {Previous}, {Current}, {Next}; {Teams} nhóm Fall 2026; mật khẩu chung \"{Password}\". Không dùng ở Production.",
            PreviousTermCode, TermCode, NextTermCode, teams.Count, Password);
    }

    // ═══ Người dùng ═══════════════════════════════════════════════════════════════════════════

    private sealed record DemoTeam(Team Team, DemoProject Project, Student[] Members, Student? Leader, Lecturer[] Supervisors)
    {
        /// <summary>Người thao tác thay nhóm: leader, hoặc thành viên đầu khi nhóm chưa có leader.</summary>
        public Student Actor => Leader ?? Members[0];
    }

    private sealed record People(User Admin, Lecturer Pm, Lecturer[] Lecturers, Student[] Summer, Student[] Fall, Student[] Unassigned);

    private async Task<People> SeedPeopleAsync(CancellationToken ct)
    {
        var hash = passwordHasher.Hash(Password);
        string Email(string login) => $"{login}@{DemoDataCatalog.EmailDomain}";

        var admin = await UserAsync(Email(DemoDataCatalog.Admin.Login), DemoDataCatalog.Admin.FullName, hash, ct, RoleNames.Ids.Admin);
        admin.LastLoginAt = At(0, 8, 5);

        var pmUser = await UserAsync(Email(DemoDataCatalog.ProgramManager.Login), DemoDataCatalog.ProgramManager.FullName, hash, ct,
            RoleNames.Ids.ProgramManager, RoleNames.Ids.Lecturer);
        pmUser.LastLoginAt = At(0, 7, 40);
        var pm = LecturerOf(pmUser, DemoDataCatalog.ProgramManager.Login);

        var lecturers = new Lecturer[DemoDataCatalog.Lecturers.Length];
        for (var i = 0; i < lecturers.Length; i++)
        {
            var seed = DemoDataCatalog.Lecturers[i];
            var user = await UserAsync(Email(seed.Login), seed.FullName, hash, ct, RoleNames.Ids.Lecturer);
            user.LastLoginAt = i == 10 ? null : At(-(i % 4), 8 + i % 9, 10 * (i % 6));
            lecturers[i] = LecturerOf(user, seed.Login);
        }
        lecturers[9].User.IsActive = false; // nghỉ việc giữa kỳ — vẫn còn là GVHD của FA26SE108 (FR-USR-06)

        var index = 0;
        async Task<Student[]> StudentsAsync(int count, string prefix, string cohort, int firstNumber, bool withGitHub)
        {
            var list = new Student[count];
            for (var i = 0; i < count; i++, index++)
            {
                var code = $"{prefix}{firstNumber + i:D4}";
                var name = DemoDataCatalog.StudentName(index);
                var user = await UserAsync(DemoDataCatalog.StudentEmail(name, code), name, hash, ct, RoleNames.Ids.Student);
                user.LastLoginAt = withGitHub ? At(-(i % 5), 19 + i % 4, 5 * (i % 12)) : At(-120 + i);
                list[i] = user.Student ??= new Student
                {
                    User = user, StudentCode = code, Major = "Software Engineering", Cohort = cohort,
                    // Vài sinh viên chưa khai GitHub username để UAT màn tài khoản (FR-USR-04).
                    GitHubUsername = withGitHub && i % 9 != 4 ? DemoDataCatalog.GitHubUsername(name, code) : null,
                };
            }
            return list;
        }

        var summer = await StudentsAsync(12, "SE17", "K17", 1001, withGitHub: false);
        var fall = await StudentsAsync(39, "SE18", "K18", 2101, withGitHub: true);
        var unassigned = await StudentsAsync(3, "SE18", "K18", 2201, withGitHub: true);

        await db.SaveChangesAsync(ct); // cần Id của PM cho PublishedByUserId và của mọi người cho audit
        return new People(admin, pm, lecturers, summer, fall, unassigned);
    }

    private static Lecturer LecturerOf(User user, string login) =>
        user.Lecturer ??= new Lecturer { User = user, LecturerCode = login.ToUpperInvariant(), Department = Department };

    private async Task<User> UserAsync(string email, string name, string hash, CancellationToken ct, params int[] roleIds)
    {
        var lower = email.ToLowerInvariant();
        var user = await db.Users.Include(u => u.Student).Include(u => u.Lecturer).Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == lower, ct);
        if (user is null)
        {
            user = new User { Email = email, FullName = name, IsActive = true };
            user.SetPassword(hash, At(-75));
            db.Users.Add(user);
        }
        foreach (var roleId in roleIds.Where(r => user.UserRoles.All(ur => ur.RoleId != r)))
            user.UserRoles.Add(new UserRole { RoleId = roleId, AssignedAt = At(-75) });
        return user;
    }

    private void SeedPrivacyAcknowledgements(People people)
    {
        // Thiếu xác nhận: Châu Mỹ Linh (giảng viên) và sinh viên cuối của FA26SE108 — để UAT màn chặn FR-USR-05.
        var users = new List<User> { people.Admin, people.Pm.User };
        users.AddRange(people.Lecturers.Take(10).Select(l => l.User));
        users.AddRange(people.Summer.Concat(people.Fall.SkipLast(1)).Concat(people.Unassigned).Select(s => s.User));
        for (var i = 0; i < users.Count; i++)
            db.PrivacyNoticeAcknowledgements.Add(new PrivacyNoticeAcknowledgement
            {
                User = users[i], NoticeVersion = 1, AcknowledgedAt = At(-60 + i % 20, 8 + i % 10),
                IpAddress = $"10.20.{i % 8}.{20 + i}", ResearchConsent = i % 4 != 0,
            });
    }

    // ═══ Khung đánh giá ══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Publish ba khung do FR-FWK-06 seed — mốc đã qua <c>Draft</c> đòi khung <c>Published</c> (BR-21), và đi
    /// qua đúng bộ kiểm của <c>FrameworkPublishPreflight</c> để không tạo ra trạng thái API không cho phép.
    /// </summary>
    private async Task<AssessmentFramework[]?> PublishFrameworksAsync(User pm, CancellationToken ct)
    {
        string[] codes = ["SE-REVIEW-1", "SE-REVIEW-2", "SE-COMMITTEE-1.1"];
        var found = await db.AssessmentFrameworks
            .Include(f => f.Claims).ThenInclude(c => c.Sources)
            .Where(f => f.Version == 1 && codes.Contains(f.Code))
            .ToListAsync(ct);
        if (found.Count != codes.Length)
        {
            logger.LogWarning("Chưa có đủ 3 khung seed của FWK nên bỏ qua dữ liệu UAT.");
            return null;
        }

        var ordered = codes.Select(code => found.Single(f => f.Code == code)).ToArray();
        var drafts = ordered.Where(f => f.Status == FrameworkStatuses.Draft).ToList();
        foreach (var claim in drafts.SelectMany(f => f.Claims).Where(c => c.NeedsComparatorAndThreshold && c.Threshold is null))
        {
            // R2-05 và C4 để trống ngưỡng có chủ ý (SRS §5.4 #4); DB UAT cần khung Published nên điền giá trị tạm.
            claim.Threshold = UatContributionGapThreshold;
            claim.Description = $"Ngưỡng {UatContributionGapThreshold} là giá trị TẠM của dữ liệu UAT — SRS §5.4 #4 chưa chốt.";
        }

        var blocked = drafts.Select(f => (f.Code, Blockers: FrameworkPublishPreflight.Evaluate(f))).Where(x => x.Blockers.Count > 0).ToList();
        if (blocked.Count > 0)
        {
            logger.LogError("Khung chưa publish được ({Blockers}) nên bỏ qua dữ liệu UAT.",
                string.Join("; ", blocked.Select(x => $"{x.Code}: {string.Join(", ", x.Blockers.Select(b => b.Key))}")));
            return null;
        }

        foreach (var framework in drafts)
        {
            framework.Status = FrameworkStatuses.Published;
            framework.PublishedAt = At(-70, 10);
            framework.PublishedByUserId = pm.Id;
        }
        return ordered;
    }

    // ═══ Kỳ, mốc, nhóm ═══════════════════════════════════════════════════════════════════════

    private Room[] SeedRooms()
    {
        Room R(string code, string building, bool active = true) => new() { Code = code, Building = building, IsActive = active };
        var rooms = new[] { R("BE-301", "Beta"), R("BE-302", "Beta"), R("BE-401", "Beta"), R("BE-402", "Beta"), R("AL-201", "Alpha"), R("AL-202", "Alpha"), R("AL-105", "Alpha", active: false) };
        db.Rooms.AddRange(rooms.Where(r => !db.Rooms.Any(x => x.Code == r.Code)));
        return rooms;
    }

    private (Term Summer, Term Fall, Term Spring) SeedTerms()
    {
        Term T(string code, string name, int start, int end, string status, int? baseline)
        {
            var term = new Term
            {
                Code = code, Name = name, Status = status, AiEnabled = true,
                StartDate = DateOnly.FromDateTime(At(start)), EndDate = DateOnly.FromDateTime(At(end)),
                BaselineDeadline = baseline is { } b ? At(b, 23, 59) : null,
            };
            foreach (var oga in OgaSyllabus.Seed)
                term.OgaComponents.Add(new OgaComponent { ReportNo = oga.ReportNo, Name = oga.Name, WeightPercent = oga.WeightPercent });
            db.Terms.Add(term);
            return term;
        }

        return (
            T(PreviousTermCode, "Summer 2026", -180, -80, TermStatuses.Closed, -150),
            T(TermCode, "Fall 2026", -56, 49, TermStatuses.Active, -35),
            T(NextTermCode, "Spring 2027", 70, 180, TermStatuses.Upcoming, null));
    }

    private AssessmentRound Round(Term term, string type, string name, int sequence, string status, AssessmentFramework framework, DateTime slotDeadline)
    {
        var defaults = AcademicDefaults.ByMilestoneType[type];
        var round = new AssessmentRound
        {
            Term = term, MilestoneType = type, OutcomeMode = defaults.OutcomeMode, ReviewerPolicy = defaults.ReviewerPolicy,
            Name = name, Sequence = sequence, Framework = framework, Status = status,
            FinalizeCutoffHours = FinalizeCutoffHours, SlotRegistrationDeadline = slotDeadline,
            RequiredTeamSlots = UatRequiredTeamSlots,
        };
        // Cùng nguồn mặc định với CreateRoundCommand để ràng buộc H9 của SCH đúng trên dữ liệu seed.
        foreach (var (role, count) in defaults.CouncilRoleCounts)
            round.CouncilRoles.Add(new RoundCouncilRole { CouncilRole = role, MemberCount = count });
        db.AssessmentRounds.Add(round);
        return round;
    }

    private static void Require(AssessmentRound round, params string[] artifactTypes)
    {
        foreach (var code in artifactTypes)
            round.RequiredArtifactTypes.Add(new RoundRequiredArtifactType { ArtifactTypeCode = code });
    }

    /// <summary>Summer 2026: ba mốc đã đóng, ba nhóm đã hoàn thành — đủ để UAT lọc theo kỳ cũ.</summary>
    private void SeedSummerTerm(Term term, AssessmentFramework[] frameworks, People people)
    {
        Round(term, MilestoneTypes.ScopeReview, "Review 1 – Scope Review", 1, RoundStatuses.Closed, frameworks[0], At(-160));
        Round(term, MilestoneTypes.DesignReview, "Review 2 – Design Review", 2, RoundStatuses.Closed, frameworks[1], At(-130));
        Round(term, MilestoneTypes.EligibilityCommittee, "Council 1.1 – Eligibility Committee", 3, RoundStatuses.Closed, frameworks[2], At(-100));

        for (var t = 0; t < DemoDataCatalog.Summer2026.Length; t++)
        {
            var (nameEn, nameVi) = DemoDataCatalog.Summer2026[t];
            var team = new Team
            {
                Term = term, ProjectCode = $"SU26SE{t + 31:D3}", NameEn = nameEn, NameVi = nameVi, Status = TeamStatuses.Completed,
                Description = "Đồ án đã bảo vệ ở kỳ Summer 2026.",
            };
            for (var m = 0; m < 4; m++)
                team.Members.Add(new TeamMember { Student = people.Summer[t * 4 + m], IsLeader = m == 0, JoinedAt = At(-178) });
            team.Supervisors.Add(new TeamSupervisor { Lecturer = people.Lecturers[t], IsPrimary = true });
            db.Teams.Add(team);
        }
    }

    private List<DemoTeam> SeedFallTeams(Term term, People people)
    {
        var L = people.Lecturers;
        // GVHD chính trước, phụ sau. FA26SE108 do Mai Anh Tuấn hướng dẫn — tài khoản đã bị vô hiệu hoá.
        Lecturer[][] supervisors = [[L[0], people.Pm], [L[1]], [L[2], L[3]], [L[3]], [L[4]], [L[5], L[0]], [L[6]], [L[9]]];

        var result = new List<DemoTeam>();
        for (var t = 0; t < DemoDataCatalog.Fall2026.Length; t++)
        {
            var project = DemoDataCatalog.Fall2026[t];
            var size = t == 7 ? 4 : 5;
            var members = people.Fall.Skip(t * 5).Take(size).ToArray();
            // FA26SE108 chưa chọn được leader — UAT cảnh báo "nhóm không đúng một leader" (FR-USR-06).
            var leader = t == 7 ? null : members[0];
            var team = new Team
            {
                Term = term, ProjectCode = $"FA26SE{101 + t}", NameEn = project.NameEn, NameVi = project.NameVi,
                Description = project.Description,
            };
            foreach (var student in members)
                team.Members.Add(new TeamMember { Student = student, IsLeader = student == leader, JoinedAt = At(-54) });
            for (var s = 0; s < supervisors[t].Length; s++)
                team.Supervisors.Add(new TeamSupervisor { Lecturer = supervisors[t][s], IsPrimary = s == 0 });
            db.Teams.Add(team);
            result.Add(new DemoTeam(team, project, members, leader, supervisors[t]));
        }
        return result;
    }

    private Dictionary<DemoTeam, TeamRepository> SeedRepositories(List<DemoTeam> teams)
    {
        // FA26SE108 chưa đăng ký repository — bộ minh chứng của nhóm đó niêm phong không có commit.
        var repos = new Dictionary<DemoTeam, TeamRepository>();
        foreach (var team in teams.Take(7))
        {
            var repo = new TeamRepository
            {
                Team = team.Team, Owner = RepositoryOwner, Name = Slug(team.Project), DefaultBranch = "main",
                LastSyncedAt = At(0, 6, 30), RegisteredByStudent = team.Actor,
            };
            db.TeamRepositories.Add(repo);
            repos[team] = repo;
        }
        return repos;
    }

    private static string Slug(DemoProject project) =>
        project.NameEn.Split(' ')[0].ToLowerInvariant().Replace("–", "", StringComparison.Ordinal);

    // ═══ Lịch review ═════════════════════════════════════════════════════════════════════════

    /// <summary>Năm slot mỗi ngày theo khuôn giờ mặc định, cho từng ngày (lệch so với hôm nay) đã cho.</summary>
    private Dictionary<(int Day, byte Slot), TimeSlot> Slots(AssessmentRound round, params int[] days)
    {
        var slots = new Dictionary<(int, byte), TimeSlot>();
        foreach (var day in days)
            foreach (var (number, start, end) in SlotTemplateSeed.Slots)
            {
                var slot = new TimeSlot
                {
                    Round = round, SlotNumber = number,
                    StartAt = At(day, start.Hour, start.Minute), EndAt = At(day, end.Hour, end.Minute),
                    CreatedAt = At(day - 20),
                };
                db.TimeSlots.Add(slot);
                slots[(day, number)] = slot;
            }
        return slots;
    }

    /// <summary>
    /// Các lần chạy thuật toán của một mốc: pha 1 + pha 2 đã áp dụng; <paramref name="withAlternatives"/> thêm
    /// một lần vô nghiệm và một phương án chưa áp dụng để UAT so sánh. Trả về lần pha 1 đã áp dụng.
    /// </summary>
    private ScheduleRun Runs(AssessmentRound round, User pm, DateTime appliedAt, bool applied, bool withAlternatives = false)
    {
        ScheduleRun Run(string type, string algorithm, string status, DateTime started, decimal? objective, int? unscheduled, int? roomChanges, string? log, bool isApplied)
        {
            var run = new ScheduleRun
            {
                Round = round, RunType = type, Algorithm = algorithm, Status = status, TriggeredByUser = pm,
                Parameters = "{}", StartedAt = started, FinishedAt = started.AddSeconds(14),
                ObjectiveValue = objective, UnscheduledTeams = unscheduled, RoomChanges = roomChanges, Log = log,
                IsApplied = isApplied, AppliedAt = isApplied ? appliedAt : null,
            };
            db.ScheduleRuns.Add(run);
            return run;
        }

        if (withAlternatives)
            Run(ScheduleRunTypes.TeamScheduling, ScheduleAlgorithms.Greedy, ScheduleRunStatuses.Infeasible, appliedAt.AddHours(-20), null, 3, null,
                "H3: ngày đầu chỉ có 3 giảng viên rảnh ở slot 1 — không lập đủ hội đồng 2 phản biện cho 3 nhóm. Đề xuất: nhắc giảng viên đăng ký thêm lịch rảnh rồi chạy lại.", false);
        var phase1 = Run(ScheduleRunTypes.TeamScheduling, ScheduleAlgorithms.Hybrid, ScheduleRunStatuses.Succeeded, appliedAt.AddMinutes(-30), 12.5m, 0, null,
            "Xếp đủ 8/8 nhóm vào 3 hội đồng. Không vi phạm ràng buộc cứng nào.", applied);
        if (withAlternatives)
            Run(ScheduleRunTypes.TeamScheduling, ScheduleAlgorithms.Greedy, ScheduleRunStatuses.Succeeded, appliedAt.AddMinutes(-20), 18.25m, 0, null,
                "Xếp đủ 8/8 nhóm nhưng dồn 2 hội đồng vào cùng một ngày — điểm mục tiêu kém hơn phương án Hybrid.", false);
        Run(ScheduleRunTypes.RoomAssignment, ScheduleAlgorithms.Greedy, ScheduleRunStatuses.Succeeded, appliedAt.AddMinutes(-10), 1m, null, 1,
            "Gán phòng cho 3 hội đồng; 1 hội đồng phải đổi phòng giữa hai ngày.", applied);
        return phase1;
    }

    private sealed record PlannedCouncil(Council Council, CouncilSlot Slot, Lecturer[] Members, (DemoTeam Team, ReviewSession Session)[] Sessions);

    /// <summary>
    /// Một hội đồng ở một slot. Thành viên đã được chọn tay để thoả BR-02 (GVHD không ngồi hội đồng nhóm mình)
    /// và BR-12 (Review 2 giữ ≥ 1 phản biện của Review 1). Trạng thái lượt thứ i lấy <paramref name="statuses"/>[i],
    /// thiếu thì lấy phần tử cuối.
    /// </summary>
    private PlannedCouncil Council(
        AssessmentRound round, string code, ScheduleRun run, Dictionary<(int, byte), TimeSlot> slots, (int Day, byte Slot) at,
        Room room, Lecturer[] members, DemoTeam[] teams, params string[] statuses)
    {
        var council = new Council { Round = round, Code = code, ScheduleRun = run };
        foreach (var lecturer in members)
            council.Members.Add(new CouncilMember { Lecturer = lecturer, CouncilRole = CouncilRoles.Reviewer });
        var timeSlot = slots[at];
        var councilSlot = new CouncilSlot
        {
            Council = council, TimeSlot = timeSlot, Room = room,
            MeetingUrl = at.Slot == 1 ? $"https://meet.google.com/{code.ToLowerInvariant().Replace("-", "", StringComparison.Ordinal)}-uat" : null,
        };
        council.Slots.Add(councilSlot);
        db.Councils.Add(council);

        var sessions = new (DemoTeam, ReviewSession)[teams.Length];
        for (var i = 0; i < teams.Length; i++)
        {
            var status = statuses[Math.Min(i, statuses.Length - 1)];
            var start = ReviewScheduleMath.SessionStartAt(timeSlot.StartAt, timeSlot.EndAt - timeSlot.StartAt, i + 1, round.TeamsPerCouncilSlot);
            var session = new ReviewSession
            {
                Round = round, CouncilSlot = councilSlot, Team = teams[i].Team, Position = (byte)(i + 1), Status = status,
                JudgmentLockedAt = status == ReviewSessionStatuses.Completed ? start.AddMinutes(40) : null,
                CancellationReason = status == ReviewSessionStatuses.Cancelled
                    ? "Nhóm chưa có leader và hai thành viên ốm cùng ngày — GVHD đề nghị dời sang đợt bù."
                    : null,
            };
            db.ReviewSessions.Add(session);
            sessions[i] = (teams[i], session);
        }
        return new PlannedCouncil(council, councilSlot, members, sessions);
    }

    /// <summary>
    /// Lịch rảnh. Mốc đã xếp (<paramref name="everyone"/>): mọi nhóm khai đủ, thành viên hội đồng rảnh mọi slot.
    /// Mốc đang mở đăng ký: mức độ khai khác nhau — có nhóm khai thiếu, có nhóm chưa khai, có giảng viên chưa khai.
    /// </summary>
    private void SeedAvailability(AssessmentRound round, Dictionary<(int, byte), TimeSlot> slots, List<DemoTeam> teams, People people, PlannedCouncil[] plan, bool everyone)
    {
        var ordered = slots.OrderBy(s => s.Key.Item1).ThenBy(s => s.Key.Item2).Select(s => s.Value).ToList();
        int[] teamSlotCounts = everyone ? teams.Select(_ => ordered.Count).ToArray() : [9, 8, 7, 6, 6, 3, 0, 0];
        for (var t = 0; t < teams.Count; t++)
            foreach (var slot in ordered.Take(teamSlotCounts[t]))
                db.TeamAvailabilities.Add(new TeamAvailability
                {
                    Team = teams[t].Team, TimeSlot = slot, RegisteredByStudent = teams[t].Actor, CreatedAt = slot.StartAt.AddDays(-12),
                });

        var councilMembers = plan.SelectMany(p => p.Members).ToHashSet();
        var lecturers = people.Lecturers.Take(9).Prepend(people.Pm).ToList(); // Tuấn đã nghỉ, Linh chưa vào hệ thống
        for (var l = 0; l < lecturers.Count; l++)
        {
            var mine = councilMembers.Contains(lecturers[l])
                ? ordered
                : ordered.Where((_, i) => (i + l) % (everyone ? 2 : 3) != 0).Take(everyone ? ordered.Count : 4 + l % 6).ToList();
            if (!everyone && l == 8) mine = []; // Đặng Văn Long chưa khai lịch rảnh cho Council 1.1
            foreach (var slot in mine)
                db.LecturerAvailabilities.Add(new LecturerAvailability { Lecturer = lecturers[l], TimeSlot = slot, CreatedAt = slot.StartAt.AddDays(-14) });
        }
    }

    // ═══ Minh chứng ══════════════════════════════════════════════════════════════════════════

    private static DateTime LockAt(ReviewSession session) =>
        ReviewScheduleMath.LockAtFor(session.CouncilSlot.TimeSlot.StartAt, FinalizeCutoffHours);

    private static string CommitSha(DemoTeam team, int round) =>
        Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes($"{team.Team.ProjectCode}-r{round}"))).ToLowerInvariant();

    /// <summary>Review 1: mọi nhóm đã niêm phong; FA26SE108 thiếu slide nên bị niêm phong tự động, đánh dấu thiếu.</summary>
    private async Task SeedReviewOneEvidenceAsync(AssessmentRound round, PlannedCouncil[] plan, List<DemoTeam> teams, Dictionary<DemoTeam, TeamRepository> repos, CancellationToken ct)
    {
        foreach (var (team, session) in plan.SelectMany(p => p.Sessions))
        {
            var incomplete = team == teams[7];
            var lockAt = LockAt(session);
            var submission = new Submission
            {
                Team = team.Team, Round = round, Status = SubmissionStatuses.Sealed, LockAt = lockAt,
                IsAutoFinalized = incomplete, IsIncomplete = incomplete,
                FinalizedAt = incomplete ? lockAt : lockAt.AddHours(-30), FinalizedByStudent = incomplete ? null : team.Actor,
                SealedAt = lockAt.AddMinutes(3), CommitSha = repos.ContainsKey(team) ? CommitSha(team, 1) : null,
                Note = incomplete ? "Tự động niêm phong khi tới hạn; thiếu slide trình bày." : null,
            };
            db.Submissions.Add(submission);
            string[] types = incomplete
                ? [ArtifactTypeCodes.Report1, ArtifactTypeCodes.Report2, ArtifactTypeCodes.Report3]
                : [ArtifactTypeCodes.Report1, ArtifactTypeCodes.Report2, ArtifactTypeCodes.Report3, ArtifactTypeCodes.Slide];
            for (var i = 0; i < types.Length; i++)
                await AddArtifactAsync(submission, team, types[i], 1, lockAt.AddDays(-3).AddHours(i), null, ct);
        }
    }

    /// <summary>
    /// Review 2: nhóm đã review thì niêm phong; nhóm review ngày kia thì một bộ đã chốt, một bộ còn nháp thiếu
    /// tài liệu. FA26SE102 nộp lại Report 4 lần hai.
    /// </summary>
    private async Task SeedReviewTwoEvidenceAsync(AssessmentRound round, PlannedCouncil[] plan, List<DemoTeam> teams, Dictionary<DemoTeam, TeamRepository> repos, CancellationToken ct)
    {
        string[] all = [ArtifactTypeCodes.Report4, ArtifactTypeCodes.Diagrams, ArtifactTypeCodes.DemoScript, ArtifactTypeCodes.Slide, ArtifactTypeCodes.ProjectTracking];
        foreach (var (team, session) in plan.SelectMany(p => p.Sessions))
        {
            var lockAt = LockAt(session);
            var sealedAlready = lockAt <= _now;
            var noLeader = team == teams[7];
            var draft = team == teams[6];
            var submission = new Submission { Team = team.Team, Round = round, LockAt = lockAt };
            if (sealedAlready)
            {
                submission.Status = SubmissionStatuses.Sealed;
                submission.IsAutoFinalized = noLeader;
                submission.IsIncomplete = noLeader;
                submission.FinalizedAt = noLeader ? lockAt : lockAt.AddHours(-20);
                submission.FinalizedByStudent = noLeader ? null : team.Actor;
                submission.SealedAt = lockAt.AddMinutes(4);
                submission.CommitSha = repos.ContainsKey(team) ? CommitSha(team, 2) : null;
                submission.Note = noLeader ? "Tự động niêm phong khi tới hạn; thiếu kịch bản demo và bảng tiến độ." : null;
            }
            else if (!draft)
            {
                submission.Status = SubmissionStatuses.Finalized;
                submission.FinalizedAt = At(-1, 22, 15);
                submission.FinalizedByStudent = team.Actor;
            }
            db.Submissions.Add(submission);

            var types = noLeader ? all[..2].Append(all[3]).ToArray() : draft ? all[..3] : all;
            var uploadedAt = sealedAlready ? lockAt.AddDays(-2) : At(-2, 20);
            for (var i = 0; i < types.Length; i++)
                await AddArtifactAsync(submission, team, types[i], 1, uploadedAt.AddHours(i), null, ct);
            if (team == teams[1])
                await AddArtifactAsync(submission, team, ArtifactTypeCodes.Report4, 2, uploadedAt.AddHours(10),
                    "Cập nhật sơ đồ tuần tự UC-04 và bổ sung thiết kế bảng Appointments theo góp ý của GVHD.", ct);
        }
    }

    private static readonly Dictionary<string, string> ArtifactTitles = new()
    {
        [ArtifactTypeCodes.Report1] = "Report 1 – Introduction",
        [ArtifactTypeCodes.Report2] = "Report 2 – Project Management Plan",
        [ArtifactTypeCodes.Report3] = "Report 3 – Software Requirement Specification",
        [ArtifactTypeCodes.Report4] = "Report 4 – Software Design Description",
        [ArtifactTypeCodes.Slide] = "Slide trình bày",
        [ArtifactTypeCodes.Diagrams] = "Sơ đồ thiết kế",
        [ArtifactTypeCodes.DemoScript] = "Kịch bản demo",
        [ArtifactTypeCodes.ProjectTracking] = "Bảng theo dõi tiến độ",
    };

    private async Task AddArtifactAsync(Submission submission, DemoTeam team, string type, int version, DateTime uploadedAt, string? changeNote, CancellationToken ct)
    {
        var project = team.Project;
        var title = $"{team.Team.ProjectCode} · {ArtifactTitles[type]}";
        var names = team.Members.Select(m => m.User.FullName).ToList();
        var (extension, bytes) = type switch
        {
            ArtifactTypeCodes.Slide or ArtifactTypeCodes.Diagrams => (".pdf", DemoDataFiles.Pdf(title,
                [project.NameEn, project.NameVi, $"Phien ban {version}", .. names])),
            ArtifactTypeCodes.ProjectTracking => (".xlsx", DemoDataFiles.TrackingXlsx(project.NameEn, names,
                project.Features.SelectMany(f => new[] { f.UseCase1, f.UseCase2 }).ToList())),
            ArtifactTypeCodes.DemoScript => (".md", DemoDataFiles.DemoScript(project.NameEn,
                project.Workflows.Select((w, i) => ($"WF-{i + 1:D2}", w.Title, w.ExpectedResult)))),
            _ => (".docx", DemoDataFiles.Docx(title,
                [project.NameEn, project.NameVi, project.Description, $"Phiên bản {version} — nhóm {string.Join(", ", names)}."])),
        };
        var stored = await artifactStore.SaveAsync(new MemoryStream(bytes), extension, ct);
        db.SubmissionArtifacts.Add(new SubmissionArtifact
        {
            Submission = submission, ArtifactTypeCode = type, Version = version,
            FileName = $"{team.Team.ProjectCode}_{type}_v{version}{extension}", StorageKey = stored.StorageKey,
            ContentType = ArtifactFileRules.ContentTypeFor(extension), SizeBytes = stored.SizeBytes, Sha256 = stored.Sha256,
            ChangeNote = changeNote, UploadedByStudent = team.Members[(version + type.Length) % team.Members.Length], CreatedAt = uploadedAt,
        });
    }

    // ═══ Phiếu đăng ký, use case, demo workflow ═══════════════════════════════════════════════

    private async Task SeedRegistrationAsync(List<DemoTeam> teams, CancellationToken ct)
    {
        for (var t = 0; t < teams.Count; t++)
        {
            var team = teams[t];
            var gvhd = team.Supervisors[0];

            // 1.0: GVHD nạp bản đầu (FR-REG-01) rồi chốt baseline trước hạn. FA26SE108 lỡ hạn nên chỉ Approved.
            var baselined = t != 7;
            var v10 = await VersionAsync(team, "1.0", 1, baselined ? RegistrationVersionStatuses.Baseline : RegistrationVersionStatuses.Approved,
                submittedAt: At(-45, 10), reviewer: gvhd, reviewedAt: At(-44, 15), ct);
            v10.BaselineAt = baselined ? At(-38, 16) : null;
            var features = AddFeatures(v10, team.Project);

            if (t == 0)
            {
                var v11 = await VersionAsync(team, "1.1", 2, RegistrationVersionStatuses.Approved, At(-22, 21), gvhd, At(-20, 9), ct);
                AddFeatures(v11, team.Project, outOfScope: 4);
                Change(v11, 1, RegistrationChangeTypes.Modified, "F04: đổi tác nhân từ \"Camera cổng\" thành \"Hệ thống nhận diện biển số\" cho đúng ranh giới hệ thống.", "Góp ý Review 1 – hội đồng R1-C01, mục 2");
                Change(v11, 2, RegistrationChangeTypes.Deleted, "F05 chuyển ra ngoài phạm vi: báo cáo doanh thu do hệ thống kế toán sẵn có đảm nhận.", "Góp ý Review 1 – hội đồng R1-C01, mục 4");
                var v12 = await VersionAsync(team, "1.2", 3, RegistrationVersionStatuses.Submitted, At(-2, 22), null, null, ct);
                AddFeatures(v12, team.Project, outOfScope: 4);
                v12.Features.Add(new RegisteredFeature { Code = "F06", Title = "Đăng nhập bằng tài khoản Google", ActorName = "Tài xế", Priority = FeaturePriorities.Should });
                Change(v12, 1, RegistrationChangeTypes.Added, "Thêm F06 đăng nhập bằng Google theo yêu cầu của bên đặt hàng.", "Biên bản họp với GVHD ngày " + At(-6).AddHours(7).ToString("dd/MM"));
            }
            else if (t == 1)
            {
                var v11 = await VersionAsync(team, "1.1", 2, RegistrationVersionStatuses.Submitted, At(-3, 20), null, null, ct);
                AddFeatures(v11, team.Project);
                Change(v11, 1, RegistrationChangeTypes.Modified, "F05: nhắc lịch qua email thay cho SMS để tránh chi phí nhà mạng.", "Góp ý Review 1 – hội đồng R1-C01, mục 3");
            }
            else if (t == 2)
            {
                // Bị GVHD trả lại: Draft có SubmittedAt thì phải có ReturnComment (CK_RegistrationFormVersions_ReturnedHasComment).
                var v11 = await VersionAsync(team, "1.1", 2, RegistrationVersionStatuses.Draft, At(-7, 21), null, null, ct);
                v11.ReturnComment = "Record of Changes chưa ghi căn cứ cho thay đổi ở F03, và F04 đổi độ ưu tiên mà không giải thích. Bổ sung rồi gửi lại.";
                AddFeatures(v11, team.Project);
                Change(v11, 1, RegistrationChangeTypes.Modified, "F04 chọn ghế: hạ từ Should xuống Nice.", "Thảo luận nội bộ nhóm");
            }

            var useCases = AddUseCases(team, features, t);
            AddWorkflows(team, useCases, frozen: t < 2);
        }
    }

    private async Task<RegistrationFormVersion> VersionAsync(
        DemoTeam team, string label, int sequence, string status, DateTime submittedAt, Lecturer? reviewer, DateTime? reviewedAt, CancellationToken ct)
    {
        var fileName = $"{team.Team.ProjectCode}_Registration_v{label}.docx";
        var bytes = DemoDataFiles.Docx($"Phiếu đăng ký đề tài — {team.Team.ProjectCode} v{label}",
        [
            team.Project.NameEn, team.Project.NameVi, team.Project.Description,
            .. team.Project.Features.Select((f, i) => $"F{i + 1:D2} · {f.Title} — tác nhân: {f.Actor}, ưu tiên: {f.Priority}"),
        ]);
        var stored = await formStore.SaveAsync(new MemoryStream(bytes), fileName, ct);
        var version = new RegistrationFormVersion
        {
            Team = team.Team, VersionLabel = label, Sequence = sequence, Status = status,
            FileName = fileName, StorageKey = stored.StorageKey, Sha256 = stored.Sha256, SubmittedAt = submittedAt,
            ApprovedByLecturer = reviewer, ApprovedAt = reviewedAt,
        };
        db.RegistrationFormVersions.Add(version);
        return version;
    }

    private static List<RegisteredFeature> AddFeatures(RegistrationFormVersion version, DemoProject project, int? outOfScope = null)
    {
        var list = project.Features.Select((f, i) => new RegisteredFeature
        {
            Code = $"F{i + 1:D2}", Title = f.Title, ActorName = f.Actor, Priority = f.Priority, IsOutOfScope = i == outOfScope,
        }).ToList();
        foreach (var feature in list) version.Features.Add(feature);
        return list;
    }

    private void Change(RegistrationFormVersion version, int sequence, string type, string description, string reference) =>
        db.RegistrationFormChanges.Add(new RegistrationFormChange
        {
            FormVersion = version, Sequence = sequence, ChangeType = type, Description = description, Reference = reference,
        });

    /// <summary>Hai use case mỗi tính năng; tiến độ giảm dần theo thứ tự nhóm để màn truy vết có đủ màu.</summary>
    private List<UseCase> AddUseCases(DemoTeam team, List<RegisteredFeature> features, int teamIndex)
    {
        var done = Math.Max(2, 8 - teamIndex);
        var list = new List<UseCase>();
        for (var f = 0; f < team.Project.Features.Length; f++)
            foreach (var name in new[] { team.Project.Features[f].UseCase1, team.Project.Features[f].UseCase2 })
            {
                var k = list.Count;
                var status = k < done ? UseCaseTeamStatuses.Completed : k < done + 2 ? UseCaseTeamStatuses.InProgress : UseCaseTeamStatuses.NotStarted;
                var useCase = new UseCase
                {
                    Team = team.Team, Feature = features[f], Code = $"UC-{k + 1:D2}", Name = name,
                    TransactionCount = 1 + (k * 3 + teamIndex) % 4, TeamStatus = status,
                    SupervisorConfirmedAt = status == UseCaseTeamStatuses.Completed && teamIndex < 4 ? At(-12 + k % 5, 16) : null,
                };
                list.Add(useCase);
            }
        if (teamIndex == 3)
        {
            list[^1].TeamStatus = UseCaseTeamStatuses.Dropped;
            list[^1].ChangeNote = "Bỏ theo góp ý Review 1: tính năng báo cáo vi phạm cần quy trình pháp lý ngoài phạm vi đồ án.";
        }
        db.UseCases.AddRange(list);
        return list;
    }

    private void AddWorkflows(DemoTeam team, List<UseCase> useCases, bool frozen)
    {
        var flows = team.Project.Workflows;
        for (var w = 0; w < flows.Length; w++)
        {
            var seed = flows[w];
            var workflow = new DemoWorkflow
            {
                Team = team.Team, Code = $"WF-{w + 1:D2}", Title = seed.Title, Actors = seed.Actors,
                Preconditions = w == 0 ? "Có sẵn dữ liệu mẫu: 3 tài khoản người dùng và cấu hình mặc định." : null,
                ExpectedResult = seed.ExpectedResult, HasExceptionBranch = seed.HasExceptionBranch,
                DurationMinutes = seed.Minutes, PresenterStudent = team.Members[w % team.Members.Length], SortOrder = w + 1,
                FrozenAt = frozen ? At(-10, 17) : null,
            };
            foreach (var number in seed.UseCases)
                workflow.UseCaseLinks.Add(new DemoWorkflowUseCase { UseCase = useCases[number - 1] });
            db.DemoWorkflows.Add(workflow);
        }
    }

    // ═══ Audit log ═══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Thay hàng nghìn dòng "Hệ thống · Tạo" mà interceptor sinh trong lúc seed bằng một nhật ký có chủ đích —
    /// đúng người, đúng thời điểm trong quá khứ — để màn Audit log và dashboard đọc được như dữ liệu thật.
    /// </summary>
    private async Task RewriteAuditTrailAsync(long lastAuditId, People people, Term fa26, AssessmentRound r1, AssessmentRound r2, AssessmentRound c11, List<DemoTeam> teams, CancellationToken ct)
    {
        // Chỉ xoá dòng do CHÍNH lần seed này sinh ra (Id lớn hơn mốc đọc trước khi seed); DB dev, không phải đường ghi nghiệp vụ.
        await db.AuditLogs.Where(a => a.Id > lastAuditId).ExecuteDeleteAsync(ct);

        static string Json(object value) => JsonSerializer.Serialize(value);
        var admin = people.Admin;
        var pm = people.Pm.User;
        var entries = new List<AuditLog>();
        void Log(User? user, string action, string entityType, object entityId, object? oldValues, object? newValues, DateTime at, string ip = "10.20.1.15") =>
            entries.Add(new AuditLog
            {
                UserId = user?.Id, Action = action, EntityType = entityType, EntityId = entityId.ToString()!,
                OldValues = oldValues is null ? null : Json(oldValues), NewValues = newValues is null ? null : Json(newValues),
                IpAddress = user is null ? null : ip, CreatedAt = at,
            });

        Log(admin, AuditActions.Create, "UserRole", $"{pm.Id}|{RoleNames.Ids.ProgramManager}", null,
            new { UserId = pm.Id, RoleId = RoleNames.Ids.ProgramManager, AssignedAt = At(-75) }, At(-75, 9, 12));
        Log(pm, AuditActions.Create, "Term", fa26.Id, null, new { fa26.Code, fa26.Name, fa26.Status, StartDate = fa26.StartDate.ToString("yyyy-MM-dd") }, At(-74, 10, 3), "10.20.3.41");
        foreach (var (round, from, to, day) in new[]
        {
            (r1, RoundStatuses.Draft, RoundStatuses.SlotRegistration, -45), (r1, RoundStatuses.SlotRegistration, RoundStatuses.Scheduling, -35),
            (r1, RoundStatuses.Scheduling, RoundStatuses.Submission, -33), (r1, RoundStatuses.Submission, RoundStatuses.Reviewing, -29),
            (r1, RoundStatuses.Reviewing, RoundStatuses.Closed, -24), (r2, RoundStatuses.Draft, RoundStatuses.SlotRegistration, -20),
            (r2, RoundStatuses.SlotRegistration, RoundStatuses.Scheduling, -10), (r2, RoundStatuses.Scheduling, RoundStatuses.Submission, -8),
            (r2, RoundStatuses.Submission, RoundStatuses.Reviewing, -2), (c11, RoundStatuses.Draft, RoundStatuses.SlotRegistration, -3),
        })
            Log(pm, AuditActions.RoundTransitioned, "AssessmentRound", round.Id, new { status = from },
                new { status = to, reason = (string?)null, milestoneType = round.MilestoneType, sequence = round.Sequence, deferredChecks = Array.Empty<object>() },
                At(day, 14, 30), "10.20.3.41");

        var regTeam = teams[0];
        Log(regTeam.Supervisors[0].User, AuditActions.Update, "RegistrationFormVersion", $"{regTeam.Team.ProjectCode} v1.1",
            new { Status = RegistrationVersionStatuses.Submitted }, new { Status = RegistrationVersionStatuses.Approved, ApprovedAt = At(-20, 9) }, At(-20, 9), "10.20.5.12");
        Log(teams[2].Supervisors[0].User, AuditActions.Update, "RegistrationFormVersion", $"{teams[2].Team.ProjectCode} v1.1",
            new { Status = RegistrationVersionStatuses.Submitted }, new { Status = RegistrationVersionStatuses.Draft, ReturnComment = "Record of Changes chưa ghi căn cứ cho thay đổi ở F03…" }, At(-6, 10, 20), "10.20.5.33");
        Log(teams[0].Supervisors[0].User, AuditActions.DemoWorkflowsFrozen, "Team", teams[0].Team.Id, null,
            new { teamId = teams[0].Team.Id, frozenAt = At(-10, 17), workflowCount = teams[0].Project.Workflows.Length }, At(-10, 17), "10.20.5.12");

        var released = people.Unassigned[2];
        Log(admin, AuditActions.GitHubUsernameReleased, "Student", released.UserId, new { gitHubUsername = released.GitHubUsername },
            new { gitHubUsername = (string?)null, reason = "Username bị một tài khoản khác chiếm; sinh viên đã gửi ảnh chụp hồ sơ GitHub làm minh chứng." }, At(-15, 11, 5));
        released.GitHubUsername = null;

        var inactive = people.Lecturers[9].User;
        Log(admin, AuditActions.Update, "User", inactive.Id, new { IsActive = true }, new { IsActive = false }, At(-6, 16, 45));

        foreach (var (user, day, hour) in new[] { (admin, 0, 8), (pm, 0, 7), (people.Lecturers[0].User, -1, 20), (teams[0].Actor.User, 0, 6), (people.Lecturers[7].User, -1, 9) })
            Log(user, AuditActions.Login, "User", user.Id, null, null, At(day, hour, 2), $"10.20.{day + 9}.{hour + 30}");

        db.AuditLogs.AddRange(entries);
        await db.SaveChangesAsync(ct);
    }
}
