using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.SystemConfig;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Application.UnitTests.TestKit;

/// <summary>
/// Một <see cref="ApplicationDbContext"/> trên SQLite in-memory, dùng cho test handler.
/// </summary>
/// <remarks>
/// <para>
/// Dùng SQLite chứ không dùng provider InMemory của EF: InMemory KHÔNG ép unique index và
/// không có ngữ nghĩa quan hệ, nên test sẽ xanh trong khi production đỏ. SQLite ép được
/// unique index, cả loại có điều kiện.
/// </para>
/// <para>
/// Connection phải được GIỮ MỞ suốt đời test: SQLite in-memory xoá database ngay khi
/// connection cuối cùng đóng lại.
/// </para>
/// </remarks>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new ApplicationDbContext(options);
        Context.Database.EnsureCreated();
    }

    public ApplicationDbContext Context { get; }

    /// <summary>
    /// Một context KHÁC trên cùng database — đóng vai một request chạy song song, để test tranh
    /// chấp đồng thời. Người gọi chịu trách nhiệm dispose.
    /// </summary>
    public ApplicationDbContext CreateSecondContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);

    /// <summary>
    /// Thêm một tài khoản kèm role. Trả về entity đã được lưu để test lấy <c>Id</c>.
    /// </summary>
    public User AddUser(
        string email,
        string fullName = "Người dùng thử",
        string? passwordHash = null,
        bool isActive = true,
        string? googleSubjectId = null,
        int roleId = RoleNames.Ids.Student)
    {
        var now = new DateTime(2026, 10, 19, 0, 0, 0, DateTimeKind.Utc);

        var user = new User
        {
            Email = email,
            FullName = fullName,
            PasswordHash = passwordHash,
            PasswordSetAt = passwordHash is null ? null : now,
            IsActive = isActive,
            GoogleSubjectId = googleSubjectId,
            CreatedAt = now,
            UpdatedAt = now,
        };

        Context.Users.Add(user);
        Context.SaveChanges();

        Context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId, AssignedAt = now });
        Context.SaveChanges();

        return user;
    }

    /// <summary>
    /// Thêm một phiên bản thông báo xử lý dữ liệu. Cần trước khi thêm bản xác nhận: SQLite ép khoá
    /// ngoại <c>PrivacyNoticeAcknowledgements.NoticeVersion</c>.
    /// </summary>
    public PrivacyNoticeVersion AddPrivacyNoticeVersion(int version, DateTime effectiveAt, DateTime? withdrawnAt = null, int? withdrawnByUserId = null)
    {
        var entity = new PrivacyNoticeVersion
        {
            Version = version,
            DataCollected = "Mục 1",
            Purposes = "Mục 2",
            Retention = "Mục 3",
            LlmDisclosure = "Mục 4",
            Contact = "Mục 5",
            ContentMarkdown = $"## Phiên bản {version}",
            EffectiveAt = effectiveAt,
            PublishedAt = effectiveAt,
            WithdrawnAt = withdrawnAt,
            WithdrawnByUserId = withdrawnByUserId,
        };

        Context.PrivacyNoticeVersions.Add(entity);
        Context.SaveChanges();
        return entity;
    }

    // ── ACD ──────────────────────────────────────────────────────────────────────

    /// <summary>Mốc thời gian cố định của mọi dữ liệu dựng sẵn, để test không phụ thuộc đồng hồ thật.</summary>
    public static readonly DateTime Now = new(2026, 10, 23, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Thêm một kỳ. KHÔNG seed phần OGA — command tạo kỳ mới làm việc đó.</summary>
    public Term AddTerm(
        string code = "FA26",
        string? name = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        string status = TermStatuses.Active,
        DateTime? baselineDeadline = null)
    {
        var term = new Term
        {
            Code = code,
            Name = name ?? $"Kỳ {code}",
            StartDate = startDate ?? new DateOnly(2026, 9, 1),
            EndDate = endDate ?? new DateOnly(2026, 12, 31),
            Status = status,
            BaselineDeadline = baselineDeadline,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.Terms.Add(term);
        Context.SaveChanges();

        return term;
    }

    /// <summary>Thêm bảy phần OGA của syllabus cho một kỳ.</summary>
    public void AddOgaComponents(int termId)
    {
        foreach (var seed in OgaSyllabus.Seed)
        {
            Context.OgaComponents.Add(new OgaComponent
            {
                TermId = termId,
                ReportNo = seed.ReportNo,
                Name = seed.Name,
                WeightPercent = seed.WeightPercent,
                MinPartScore = OgaSyllabus.DefaultMinPartScore,
                CreatedAt = Now,
                UpdatedAt = Now,
            });
        }

        Context.SaveChanges();
    }

    /// <summary>
    /// Thêm một khung đánh giá. Mặc định là <c>Published</c> vì đó là trạng thái duy nhất gán được
    /// cho một mốc (FR-ACD-04, BR-21).
    /// </summary>
    public AssessmentFramework AddFramework(
        string milestoneType = MilestoneTypes.ScopeReview,
        string? code = null,
        int version = 1,
        string status = FrameworkStatuses.Published,
        int? createdByUserId = null)
    {
        var framework = new AssessmentFramework
        {
            Code = code ?? $"SE-{milestoneType}",
            Version = version,
            MilestoneType = milestoneType,
            Name = $"Khung {milestoneType} v{version}",
            Status = status,
            PublishedAt = status == FrameworkStatuses.Published ? Now : null,
            PublishedByUserId = status == FrameworkStatuses.Published ? createdByUserId ?? 1 : null,
            CreatedByUserId = createdByUserId ?? 1,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.AssessmentFrameworks.Add(framework);
        Context.SaveChanges();

        return framework;
    }

    /// <summary>
    /// Thêm một mốc kèm vai hội đồng mặc định của loại mốc. Mốc <c>SecondDefense</c> thì truyền
    /// <paramref name="sourceRoundId"/> thay cho <paramref name="frameworkId"/>.
    /// </summary>
    public AssessmentRound AddRound(
        int termId,
        string milestoneType = MilestoneTypes.ScopeReview,
        int sequence = 1,
        int? frameworkId = null,
        int? sourceRoundId = null,
        string status = RoundStatuses.Draft,
        DateTime? slotRegistrationDeadline = null,
        bool withCouncilRoles = true)
    {
        var defaults = AcademicDefaults.ByMilestoneType[milestoneType];

        var round = new AssessmentRound
        {
            TermId = termId,
            MilestoneType = milestoneType,
            OutcomeMode = defaults.OutcomeMode,
            Name = $"{milestoneType} #{sequence}",
            Sequence = sequence,
            FrameworkId = milestoneType == MilestoneTypes.SecondDefense ? null : frameworkId,
            SourceRoundId = milestoneType == MilestoneTypes.SecondDefense ? sourceRoundId : null,
            SlotRegistrationDeadline = slotRegistrationDeadline,
            ReviewerPolicy = defaults.ReviewerPolicy,
            Status = status,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        if (withCouncilRoles)
        {
            foreach (var (councilRole, memberCount) in defaults.CouncilRoleCounts)
            {
                round.CouncilRoles.Add(new RoundCouncilRole
                {
                    CouncilRole = councilRole,
                    MemberCount = memberCount,
                });
            }
        }

        Context.AssessmentRounds.Add(round);
        Context.SaveChanges();

        return round;
    }

    /// <summary>Thêm một tài khoản kèm hồ sơ sinh viên.</summary>
    public Student AddStudent(string email, string? studentCode = null, string? fullName = null)
    {
        var user = AddUser(email, fullName ?? email.Split('@')[0], roleId: RoleNames.Ids.Student);

        var student = new Student
        {
            UserId = user.Id,
            StudentCode = studentCode ?? "SE" + user.Id.ToString("D6"),
            Major = "SE",
            Cohort = "K18",
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.Students.Add(student);
        Context.SaveChanges();

        return student;
    }

    /// <summary>Thêm một tài khoản kèm hồ sơ giảng viên.</summary>
    public Lecturer AddLecturer(string email, string? lecturerCode = null, string? fullName = null)
    {
        var user = AddUser(email, fullName ?? email.Split('@')[0], roleId: RoleNames.Ids.Lecturer);

        var lecturer = new Lecturer
        {
            UserId = user.Id,
            LecturerCode = lecturerCode ?? "LEC" + user.Id.ToString("D4"),
            Department = "SE",
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.Lecturers.Add(lecturer);
        Context.SaveChanges();

        return lecturer;
    }

    /// <summary>Thêm một nhóm kèm leader và GVHD chính.</summary>
    public Team AddTeam(
        int termId,
        string projectCode = "FA26SE001",
        int? leaderStudentId = null,
        int? supervisorLecturerId = null,
        string status = TeamStatuses.Active)
    {
        var team = new Team
        {
            TermId = termId,
            ProjectCode = projectCode,
            NameEn = $"Project {projectCode}",
            Status = status,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        if (leaderStudentId is not null)
        {
            team.Members.Add(new TeamMember
            {
                StudentId = leaderStudentId.Value,
                IsLeader = true,
                JoinedAt = Now,
            });
        }

        if (supervisorLecturerId is not null)
        {
            team.Supervisors.Add(new TeamSupervisor
            {
                LecturerId = supervisorLecturerId.Value,
                IsPrimary = true,
            });
        }

        Context.Teams.Add(team);
        Context.SaveChanges();

        return team;
    }

    /// <summary>
    /// Thêm một điểm OGA — thứ KHOÁ cấu hình OGA của kỳ lại (FR-ACD-07).
    /// </summary>
    public OgaScore AddOgaScore(int teamId, int studentId, int lecturerId, byte reportNo = 1, decimal score = 8m)
    {
        var ogaScore = new OgaScore
        {
            TeamId = teamId,
            StudentId = studentId,
            ReportNo = reportNo,
            Score = score,
            EnteredByLecturerId = lecturerId,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.OgaScores.Add(ogaScore);
        Context.SaveChanges();

        return ogaScore;
    }

    /// <summary>
    /// Thêm một bản ghi <c>ImportBatches</c>. Cần trước khi nhập danh sách nhóm: SQLite ép khoá
    /// ngoại <c>Teams.ImportBatchId</c>.
    /// </summary>
    public ImportBatch AddImportBatch(
        string importType = ImportTypes.TeamList,
        int? termId = null,
        int? importedByUserId = null,
        string status = ImportBatchStatuses.Processing)
    {
        var userId = importedByUserId
            ?? Context.Users.Select(u => u.Id).FirstOrDefault();

        if (userId == 0)
        {
            userId = AddUser("importer@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager).Id;
        }

        var batch = new ImportBatch
        {
            ImportType = importType,
            TermId = termId,
            FileName = "danh-sach.xlsx",
            StorageKey = "20261023-test.xlsx",
            ImportedByUserId = userId,
            Status = status,
            CreatedAt = Now,
        };

        Context.ImportBatches.Add(batch);
        Context.SaveChanges();

        return batch;
    }

    /// <summary>Thêm một khoá cấu hình hệ thống.</summary>
    public void AddSystemSetting(string key, string value)
    {
        Context.SystemSettings.Add(new SystemSetting
        {
            Key = key,
            Value = value,
            IsRequired = false,
            UpdatedAt = Now,
        });

        Context.SaveChanges();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
