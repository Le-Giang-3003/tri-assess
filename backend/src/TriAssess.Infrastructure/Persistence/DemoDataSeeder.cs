using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Infrastructure.Persistence;

/// <summary>
/// Seed DỮ LIỆU GIẢ cho môi trường dev để xem dashboard có dữ liệu: một kỳ <c>FA26-DEMO</c>,
/// 3 mốc, 4 nhóm, hội đồng + lượt review (SCH), bộ minh chứng + repository (EVD), phiếu đăng ký (REG).
/// Bật bằng <c>Seed:DemoData = true</c>; KHÔNG bao giờ bật ở Production.
/// </summary>
/// <remarks>
/// Idempotent theo mã kỳ: kỳ đã có thì bỏ qua hẳn. Muốn seed lại thì xoá kỳ đó (hoặc drop DB dev).
/// Mọi mốc thời gian tính theo ngày chạy seed để lượt review luôn "gần hôm nay".
/// </remarks>
public sealed class DemoDataSeeder(
    ApplicationDbContext db,
    IPasswordHasher passwordHasher,
    IDateTimeProvider clock,
    ILogger<DemoDataSeeder> logger)
{
    public const string TermCode = "FA26-DEMO";
    // Chỉ dùng cho tài khoản dev giả, không phải credential thật.
#pragma warning disable S2068
    private const string DemoSecret = "DevPass12345!";
#pragma warning restore S2068
    private const int FinalizeCutoffHours = 12;

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await db.Terms.AnyAsync(t => t.Code == TermCode, ct)) return;

        var now = clock.UtcNow;
        var today = now.Date;
        var hash = passwordHasher.Hash(DemoSecret);

        // Khung do FR-FWK-06 seed; không có thì mốc không thoả CK_AssessmentRounds_FrameworkOrSourceRound.
        var fw = await db.AssessmentFrameworks
            .Where(f => f.Version == 1)
            .ToDictionaryAsync(f => f.Code, f => f, ct);
        if (!fw.TryGetValue("SE-REVIEW-1", out var fw1)
            || !fw.TryGetValue("SE-REVIEW-2", out var fw2)
            || !fw.TryGetValue("SE-COMMITTEE-1.1", out var fw3))
        {
            logger.LogWarning("Chưa có 3 khung seed của FWK nên bỏ qua dữ liệu giả.");
            return;
        }

        // ── Người dùng ────────────────────────────────────────────────────────
        var lecturers = new List<Lecturer>
        {
            await LecturerAsync("lecturer.dev@fpt.edu.vn", "Dev Lecturer", "LECDEV", hash, now, ct),
            await LecturerAsync("demo.lec1@fpt.edu.vn", "Nguyễn Văn An", "LECD01", hash, now, ct),
            await LecturerAsync("demo.lec2@fpt.edu.vn", "Trần Thị Bình", "LECD02", hash, now, ct),
            await LecturerAsync("demo.lec3@fpt.edu.vn", "Lê Hoàng Cường", "LECD03", hash, now, ct),
            // Không hướng dẫn nhóm nào: đủ người để Review 1 có 2 Phản biện mà không vi phạm BR-02.
            await LecturerAsync("demo.lec4@fpt.edu.vn", "Phạm Minh Đức", "LECD04", hash, now, ct),
        };

        var students = new List<Student>
        {
            await StudentAsync("student.dev@fpt.edu.vn", "Dev Student", "SE900000", hash, now, ct),
        };
        for (var i = 1; i <= 11; i++)
            students.Add(await StudentAsync($"demo.student{i:00}@fpt.edu.vn", $"Sinh viên Demo {i:00}", $"SE9000{i:00}", hash, now, ct));

        // ── Kỳ và mốc ─────────────────────────────────────────────────────────
        var term = new Term
        {
            Code = TermCode,
            Name = "Fall 2026 (dữ liệu giả)",
            StartDate = DateOnly.FromDateTime(today.AddDays(-60)),
            EndDate = DateOnly.FromDateTime(today.AddDays(70)),
            BaselineDeadline = today.AddDays(-30),
            AiEnabled = true,
            Status = TermStatuses.Active,
        };

        AssessmentRound Round(string type, string name, int seq, string status, AssessmentFramework f)
        {
            var round = new AssessmentRound
            {
                Term = term, MilestoneType = type, OutcomeMode = OutcomeModes.ClaimCeiling, Name = name,
                Sequence = seq, Framework = f, Status = status, FinalizeCutoffHours = FinalizeCutoffHours,
                SlotRegistrationDeadline = today.AddDays(-5),
            };
            // Thành phần hội đồng theo SRS §4.2 (Review 1/2: 2 Phản biện; Council 1.1: Chủ tịch + Phản biện + Thư ký),
            // cùng nguồn mặc định với CreateRoundCommand để H9 của SCH chạy đúng trên dữ liệu seed.
            foreach (var (role, count) in AcademicDefaults.ByMilestoneType[type].CouncilRoleCounts)
                round.CouncilRoles.Add(new RoundCouncilRole { CouncilRole = role, MemberCount = count });
            return round;
        }
        var r1 = Round(MilestoneTypes.ScopeReview, "Review 1", 1, RoundStatuses.Reviewing, fw1);
        var r2 = Round(MilestoneTypes.DesignReview, "Review 2", 2, RoundStatuses.SlotRegistration, fw2);
        var r3 = Round(MilestoneTypes.EligibilityCommittee, "Council 1.1", 3, RoundStatuses.Draft, fw3);
        db.AssessmentRounds.AddRange(r1, r2, r3);

        // ── Nhóm: dev student/lecturer nằm ở nhóm 1 (và GVHD nhóm 2) ──────────
        var teams = new List<Team>();
        for (var t = 0; t < 4; t++)
        {
            var team = new Team
            {
                Term = term, ProjectCode = $"DEMO-{t + 1:00}", NameEn = $"Demo Project {t + 1}",
                NameVi = $"Đồ án mẫu {t + 1}", Description = "Nhóm dữ liệu giả để xem giao diện.",
            };
            for (var m = 0; m < 3; m++)
                team.Members.Add(new TeamMember { Student = students[t * 3 + m], IsLeader = m == 0, JoinedAt = now });
            team.Supervisors.Add(new TeamSupervisor { Lecturer = lecturers[t < 2 ? 0 : t - 1], IsPrimary = true });
            teams.Add(team);
        }
        db.Teams.AddRange(teams);

        // ── SCH: phòng, slot, hội đồng, lượt review của Review 1 ───────────────
        var rooms = new[]
        {
            await RoomAsync("DEMO-101", "Alpha", ct),
            await RoomAsync("DEMO-102", "Alpha", ct),
        };

        // Giờ địa phương 07:00–09:15 và 09:30–11:45 (UTC+7).
        TimeSlot Slot(AssessmentRound r, int dayOffset, byte n, int hh, int mm) => new()
        {
            Round = r, SlotNumber = n,
            StartAt = today.AddDays(dayOffset).AddHours(hh).AddMinutes(mm) - ReviewScheduleMath.CampusUtcOffset,
            EndAt = today.AddDays(dayOffset).AddHours(hh).AddMinutes(mm).AddMinutes(135) - ReviewScheduleMath.CampusUtcOffset,
        };
        var s1 = Slot(r1, 0, 1, 7, 0);
        var s2 = Slot(r1, 1, 1, 7, 0);
        db.TimeSlots.AddRange(s1, s2, Slot(r1, 0, 2, 9, 30), Slot(r1, 1, 2, 9, 30));

        var council = new Council { Round = r1, Code = "C1" };
        // Review 1 = 2 Phản biện, không Chủ tịch/Thư ký (SRS §4.2); BR-02: không ai là GVHD của 4 nhóm này.
        council.Members.Add(new CouncilMember { Lecturer = lecturers[3], CouncilRole = CouncilRoles.Reviewer });
        council.Members.Add(new CouncilMember { Lecturer = lecturers[4], CouncilRole = CouncilRoles.Reviewer });
#pragma warning disable S1075 // URL giả của dữ liệu demo
        var cs1 = new CouncilSlot { Council = council, TimeSlot = s1, Room = rooms[0], MeetingUrl = "https://meet.example.com/demo-c1" };
#pragma warning restore S1075
        var cs2 = new CouncilSlot { Council = council, TimeSlot = s2, Room = rooms[1] };
        council.Slots.Add(cs1);
        council.Slots.Add(cs2);
        db.Councils.Add(council);

        ReviewSession Session(CouncilSlot cs, Team team, byte pos, string status) => new()
        {
            Round = r1, CouncilSlot = cs, Team = team, Position = pos, Status = status,
            JudgmentLockedAt = status == ReviewSessionStatuses.Completed ? now.AddHours(-2) : null,
        };
        db.ReviewSessions.AddRange(
            Session(cs1, teams[0], 1, ReviewSessionStatuses.Completed),
            Session(cs1, teams[1], 2, ReviewSessionStatuses.InProgress),
            Session(cs1, teams[2], 3, ReviewSessionStatuses.Scheduled),
            Session(cs2, teams[3], 1, ReviewSessionStatuses.Scheduled));

        AddEvidence(teams, students, r1, cs1, cs2, now);
        AddRegistration(teams, lecturers[0], now);

        await db.SaveChangesAsync(ct);
        logger.LogWarning(
            "Đã seed DỮ LIỆU GIẢ kỳ {Term}: 3 mốc, 4 nhóm, 1 hội đồng, 4 lượt review. Không dùng ở Production.", TermCode);
    }

    /// <summary>EVD: repository của nhóm 1–2 và bộ minh chứng đủ bốn trạng thái.</summary>
    private void AddEvidence(
        List<Team> teams, List<Student> students, AssessmentRound round,
        CouncilSlot cs1, CouncilSlot cs2, DateTime now)
    {
        for (var t = 0; t < 2; t++)
            db.TeamRepositories.Add(new TeamRepository
            {
                Team = teams[t], Owner = "triassess-demo", Name = $"demo-project-{t + 1}", DefaultBranch = "main",
                LastSyncedAt = now.AddMinutes(-10), RegisteredByStudent = students[t * 3],
            });

        DateTime LockAt(CouncilSlot cs) =>
            ReviewScheduleMath.LockAtFor(cs.TimeSlot.StartAt, FinalizeCutoffHours);

        db.Submissions.AddRange(
            new Submission { Team = teams[0], Round = round, Status = SubmissionStatuses.Sealed, LockAt = LockAt(cs1),
                FinalizedAt = now.AddDays(-1), FinalizedByStudent = students[0], SealedAt = now.AddHours(-12),
                CommitSha = "9f2c1a7d4b6e8f0a1c3d5e7f9a1b3c5d7e9f0a1b" },
            new Submission { Team = teams[1], Round = round, Status = SubmissionStatuses.Finalized, LockAt = LockAt(cs1),
                FinalizedAt = now.AddHours(-6), FinalizedByStudent = students[3] },
            new Submission { Team = teams[2], Round = round, Status = SubmissionStatuses.Draft, LockAt = LockAt(cs1) },
            new Submission { Team = teams[3], Round = round, Status = SubmissionStatuses.Draft, LockAt = LockAt(cs2) });
    }

    /// <summary>REG: phiếu 1.0 (nhóm 1 đã Baseline, nhóm 2 mới Submitted) kèm chức năng và use case.</summary>
    private void AddRegistration(List<Team> teams, Lecturer approver, DateTime now)
    {
        for (var t = 0; t < 2; t++)
        {
            var baseline = t == 0;
            var form = new RegistrationFormVersion
            {
                Team = teams[t], VersionLabel = RegistrationVersionLabels.InitialLabel,
                Sequence = RegistrationVersionLabels.InitialSequence,
                Status = baseline ? RegistrationVersionStatuses.Baseline : RegistrationVersionStatuses.Submitted,
                FileName = "Report3.docx", StorageKey = $"demo/{TermCode}/team{t + 1}/report3.docx",
                Sha256 = new string((char)('a' + t), 64), SubmittedAt = now.AddDays(-20),
                ApprovedByLecturer = baseline ? approver : null,
                ApprovedAt = baseline ? now.AddDays(-18) : null,
                BaselineAt = baseline ? now.AddDays(-18) : null,
            };
            var f1 = new RegisteredFeature { FormVersion = form, Code = "F01", Title = "Quản lý đơn hàng", ActorName = "Customer", Priority = FeaturePriorities.Must };
            var f2 = new RegisteredFeature { FormVersion = form, Code = "F02", Title = "Báo cáo doanh thu", ActorName = "Manager", Priority = FeaturePriorities.Should };
            form.Features.Add(f1);
            form.Features.Add(f2);
            db.RegistrationFormVersions.Add(form);

            db.UseCases.AddRange(
                new UseCase { Team = teams[t], Feature = f1, Code = "UC-01", Name = "Đặt hàng", TeamStatus = UseCaseTeamStatuses.Completed, TransactionCount = 3 },
                new UseCase { Team = teams[t], Feature = f1, Code = "UC-02", Name = "Huỷ đơn", TeamStatus = UseCaseTeamStatuses.InProgress, TransactionCount = 2 },
                new UseCase { Team = teams[t], Feature = f2, Code = "UC-03", Name = "Xem báo cáo", TeamStatus = UseCaseTeamStatuses.NotStarted, TransactionCount = 1 });
        }
    }

    // Tạo hoặc lấy tài khoản; thêm hồ sơ Student/Lecturer nếu thiếu (tài khoản dev đã có sẵn từ DevAccounts).
    private async Task<Lecturer> LecturerAsync(string email, string name, string code, string hash, DateTime now, CancellationToken ct)
    {
        var user = await UserAsync(email, name, RoleNames.Ids.Lecturer, hash, now, ct);
        return user.Lecturer ??= new Lecturer { User = user, LecturerCode = code, Department = "Software Engineering" };
    }

    private async Task<Student> StudentAsync(string email, string name, string code, string hash, DateTime now, CancellationToken ct)
    {
        var user = await UserAsync(email, name, RoleNames.Ids.Student, hash, now, ct);
        return user.Student ??= new Student { User = user, StudentCode = code, Major = "SE", Cohort = "K19" };
    }

    private async Task<User> UserAsync(string email, string name, int roleId, string hash, DateTime now, CancellationToken ct)
    {
        var lower = email.ToLowerInvariant();
        var user = await db.Users.Include(u => u.Student).Include(u => u.Lecturer)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == lower, ct);
        if (user is not null) return user;

        user = new User { Email = email, FullName = name, IsActive = true };
        user.SetPassword(hash, now);
        user.UserRoles.Add(new UserRole { RoleId = roleId, AssignedAt = now });
        db.Users.Add(user);
        return user;
    }

    private async Task<Room> RoomAsync(string code, string building, CancellationToken ct)
    {
        var room = await db.Rooms.FirstOrDefaultAsync(r => r.Code == code, ct);
        if (room is not null) return room;
        room = new Room { Code = code, Building = building, IsActive = true };
        db.Rooms.Add(room);
        return room;
    }
}
