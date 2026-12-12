using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Registration;
using TriAssess.Domain.SystemConfig;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Scheduling;
using TriAssess.Infrastructure.Persistence;
using TriAssess.Infrastructure.Persistence.Interceptors;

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

            // CHỈ interceptor concurrency token, không gắn hai interceptor kia: ở đây test tự đặt
            // CreatedAt / UpdatedAt và tự kiểm audit log, còn RowVersion thì KHÔNG tự tăng được —
            // không có nó thì mọi test về 409 CONFLICT sẽ xanh một cách sai (xem IVersioned).
            .AddInterceptors(new ConcurrencyTokenInterceptor())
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
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(new ConcurrencyTokenInterceptor())
            .Options);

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

    // ── FWK ──────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Thêm một nhận định vào một khung, kèm các trụ xác minh nó.
    /// </summary>
    /// <param name="sources">
    /// Các trụ ghi TAY. Truyền rỗng để test nhánh "nhận định chưa có nguồn" của FR-FWK-04.
    /// Nguồn dẫn xuất thì dùng <see cref="AddDerivedSource"/>.
    /// </param>
    public ClaimDefinition AddClaim(
        int frameworkId,
        string code = "TC1",
        string valueType = ClaimValueTypes.Level,
        string scope = ClaimScopes.Team,
        string? category = null,
        string? comparator = null,
        decimal? threshold = null,
        decimal tolerance = 0m,
        bool isCritical = false,
        string consequenceScope = ClaimConsequenceScopes.Team,
        string? ceilingOnNotMet = null,
        string? ceilingOnNeedsRevision = null,
        string? ceilingOnFail = null,
        int? sortOrder = null,
        params string[] sources)
    {
        var claim = new ClaimDefinition
        {
            FrameworkId = frameworkId,
            Code = code,
            Category = category ?? (valueType == ClaimValueTypes.Level
                ? ClaimCategories.Criterion
                : ClaimCategories.Condition),
            Title = $"Nhận định {code}",
            ValueType = valueType,
            Scope = scope,

            // Nhận định YesNo và Number phải có toán tử + ngưỡng mới publish được (FR-FWK-04);
            // mặc định điền sẵn để test nào không quan tâm tới luật đó không phải khai lại.
            Comparator = comparator ?? (valueType == ClaimValueTypes.Level ? null : ClaimComparators.Gte),
            Threshold = threshold ?? (valueType == ClaimValueTypes.Level ? null : 1m),
            Tolerance = tolerance,
            IsCritical = isCritical,
            ConsequenceScope = consequenceScope,
            CeilingOnNotMet = ceilingOnNotMet,
            CeilingOnNeedsRevision = ceilingOnNeedsRevision,
            CeilingOnFail = ceilingOnFail,
            SortOrder = sortOrder ?? Context.ClaimDefinitions.Count(c => c.FrameworkId == frameworkId) + 1,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        foreach (var pillar in sources)
        {
            claim.Sources.Add(new ClaimSource
            {
                Source = pillar,
                IsRequired = true,
                Origin = ClaimSourceOrigins.Manual,
            });
        }

        Context.ClaimDefinitions.Add(claim);
        Context.SaveChanges();

        return claim;
    }

    /// <summary>Thêm một nguồn DẪN XUẤT cho một nhận định đã có.</summary>
    public ClaimSource AddDerivedSource(
        int claimDefinitionId,
        string pillar = ClaimSourcePillars.Industry,
        string checkKey = FrameworkCheckKeys.MetricCommitShare,
        bool isRequired = false)
    {
        var source = new ClaimSource
        {
            ClaimDefinitionId = claimDefinitionId,
            Source = pillar,
            IsRequired = isRequired,
            Origin = ClaimSourceOrigins.Derived,
            CheckKey = checkKey,
        };

        Context.ClaimSources.Add(source);
        Context.SaveChanges();

        return source;
    }

    /// <summary>Thêm một thành phần của ma trận điểm — chỉ khung <c>DefenseCommittee</c>.</summary>
    public ScoreComponent AddScoreComponent(
        int frameworkId,
        string code = "SC1",
        decimal maxScore = 10m,
        decimal weightPercent = 100m,
        string scoreScope = ScoreComponentScopes.Team,
        decimal? passFloor = null)
    {
        var component = new ScoreComponent
        {
            FrameworkId = frameworkId,
            Code = code,
            Name = $"Thành phần {code}",
            MaxScore = maxScore,
            WeightPercent = weightPercent,
            ScoreScope = scoreScope,
            PassFloor = passFloor,
            DisplayOrder = Context.ScoreComponents.Count(s => s.FrameworkId == frameworkId) + 1,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.ScoreComponents.Add(component);
        Context.SaveChanges();

        return component;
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

    // ── REG ──────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Thêm một phiên bản phiếu đăng ký kèm tính năng. Mặc định là bản v1.0 ở <c>Approved</c> —
    /// trạng thái mà FR-REG-01 tạo ra, và là tiền đề của mọi test FR-REG-02…05.
    /// </summary>
    /// <param name="featureCodes">
    /// Mã của các tính năng được tạo. Mỗi tính năng lấy <c>ActorName</c> theo
    /// <paramref name="actorName"/>, để test BR-26 (phủ main actor) điều khiển được.
    /// </param>
    public RegistrationFormVersion AddRegistrationVersion(
        int teamId,
        int sequence = RegistrationVersionLabels.InitialSequence,
        string? status = null,
        int? approvedByLecturerId = null,
        string actorName = "Student",
        params string[] featureCodes)
    {
        status ??= sequence == RegistrationVersionLabels.InitialSequence
            ? RegistrationVersionStatuses.Approved
            : RegistrationVersionStatuses.Draft;

        var isReviewed = status is RegistrationVersionStatuses.Approved
            or RegistrationVersionStatuses.Baseline;

        var version = new RegistrationFormVersion
        {
            TeamId = teamId,
            Sequence = sequence,
            VersionLabel = sequence == RegistrationVersionLabels.InitialSequence
                ? RegistrationVersionLabels.InitialLabel
                : RegistrationVersionLabels.ForSequence(sequence),
            Status = status,

            // CHECK constraint của bảng đòi bản không-Draft phải có đủ file + SHA-256 +
            // SubmittedAt, nên dữ liệu dựng sẵn cũng phải có — nếu không, SQLite từ chối ngay.
            FileName = status == RegistrationVersionStatuses.Draft ? null : "phieu.pdf",
            StorageKey = status == RegistrationVersionStatuses.Draft ? null : "202610/seed.pdf",
            Sha256 = status == RegistrationVersionStatuses.Draft ? null : new string('a', 64),
            SubmittedAt = status == RegistrationVersionStatuses.Draft ? null : Now,
            ApprovedAt = isReviewed ? Now : null,
            ApprovedByLecturerId = isReviewed
                ? approvedByLecturerId ?? EnsureSeedLecturerId()
                : null,
            BaselineAt = status == RegistrationVersionStatuses.Baseline ? Now : null,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        foreach (var code in featureCodes)
        {
            version.Features.Add(new RegisteredFeature
            {
                Code = code,
                Title = $"Tính năng {code}",
                ActorName = actorName,
                Priority = FeaturePriorities.Must,
                CreatedAt = Now,
                UpdatedAt = Now,
            });
        }

        Context.RegistrationFormVersions.Add(version);
        Context.SaveChanges();

        return version;
    }

    /// <summary>Thêm một use case vào sổ use case của một nhóm.</summary>
    public UseCase AddUseCase(
        int teamId,
        string code = "UC-01",
        int? featureId = null,
        string teamStatus = UseCaseTeamStatuses.NotStarted,
        string demoResult = UseCaseDemoResults.NotDemoed,
        int transactionCount = 3,
        bool registeredInReport3 = true,
        string? changeNote = null,
        DateTime? supervisorConfirmedAt = null)
    {
        var useCase = new UseCase
        {
            TeamId = teamId,
            Code = code,
            Name = $"Use case {code}",
            FeatureId = featureId,
            RegisteredInReport3 = registeredInReport3,
            TransactionCount = transactionCount,
            TeamStatus = teamStatus,
            ChangeNote = changeNote,
            DemoResult = demoResult,
            SupervisorConfirmedAt = supervisorConfirmedAt,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.UseCases.Add(useCase);
        Context.SaveChanges();

        return useCase;
    }

    /// <summary>Thêm một demo workflow, kèm các use case nó bao phủ.</summary>
    public DemoWorkflow AddDemoWorkflow(
        int teamId,
        string code = "WF01",
        bool hasExceptionBranch = false,
        DateTime? frozenAt = null,
        string actors = "Student",
        int durationMinutes = 10,
        string demoResult = UseCaseDemoResults.NotDemoed,
        params int[] useCaseIds)
    {
        var workflow = new DemoWorkflow
        {
            TeamId = teamId,
            Code = code,
            Title = $"Workflow {code}",
            Actors = actors,
            ExpectedResult = "Quan sát được kết quả",
            HasExceptionBranch = hasExceptionBranch,
            DurationMinutes = durationMinutes,
            SortOrder = Context.DemoWorkflows.Count(w => w.TeamId == teamId) + 1,
            FrozenAt = frozenAt,
            DemoResult = demoResult,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        foreach (var useCaseId in useCaseIds)
        {
            workflow.UseCaseLinks.Add(new DemoWorkflowUseCase { UseCaseId = useCaseId });
        }

        Context.DemoWorkflows.Add(workflow);
        Context.SaveChanges();

        return workflow;
    }

    /// <summary>
    /// Một giảng viên dùng làm người duyệt cho dữ liệu dựng sẵn. Cần vì CHECK constraint đòi bản
    /// <c>Approved</c> phải có <c>ApprovedByLecturerId</c>, và SQLite ép khoá ngoại đó.
    /// </summary>
    private int EnsureSeedLecturerId()
    {
        var existing = Context.Lecturers.Select(l => l.UserId).FirstOrDefault();

        return existing != 0 ? existing : AddLecturer("seed-approver@fpt.edu.vn").UserId;
    }

    // ── SCH ──────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Sinh slot cho một mốc: <paramref name="dayCount"/> ngày × <paramref name="slotsPerDay"/>
    /// slot, bắt đầu từ <see cref="Now"/>. Trả về theo thứ tự thời gian.
    /// </summary>
    /// <remarks>
    /// Không đi qua command sinh slot: test của FR-SCH-03…13 cần slot làm TIỀN ĐỀ, và việc sinh
    /// slot đã có test riêng của FR-SCH-02.
    /// </remarks>
    public List<TimeSlot> AddTimeSlots(int roundId, int dayCount = 1, int slotsPerDay = 5)
    {
        var slots = new List<TimeSlot>();

        for (var day = 0; day < dayCount; day++)
        {
            for (var index = 0; index < slotsPerDay; index++)
            {
                var template = SlotTemplateSeed.Slots[index % SlotTemplateSeed.Slots.Count];
                var date = DateOnly.FromDateTime(Now).AddDays(day);

                var startAt = DateTime.SpecifyKind(
                    date.ToDateTime(template.Start) - ReviewScheduleMath.CampusUtcOffset,
                    DateTimeKind.Utc);

                var endAt = DateTime.SpecifyKind(
                    date.ToDateTime(template.End) - ReviewScheduleMath.CampusUtcOffset,
                    DateTimeKind.Utc);

                var slot = new TimeSlot
                {
                    RoundId = roundId,
                    SlotNumber = template.SlotNumber,
                    StartAt = startAt,
                    EndAt = endAt,
                    CreatedAt = Now,
                };

                Context.TimeSlots.Add(slot);
                slots.Add(slot);
            }
        }

        Context.SaveChanges();
        return slots.OrderBy(s => s.StartAt).ToList();
    }

    /// <summary>Khai một giảng viên rảnh ở các slot cho trước (FR-SCH-03).</summary>
    public void AddLecturerAvailability(int lecturerId, params int[] timeSlotIds)
    {
        foreach (var timeSlotId in timeSlotIds)
        {
            Context.LecturerAvailabilities.Add(new LecturerAvailability
            {
                LecturerId = lecturerId,
                TimeSlotId = timeSlotId,
                CreatedAt = Now,
            });
        }

        Context.SaveChanges();
    }

    /// <summary>Khai một nhóm rảnh ở các slot cho trước (FR-SCH-04).</summary>
    public void AddTeamAvailability(int teamId, int registeredByStudentId, params int[] timeSlotIds)
    {
        foreach (var timeSlotId in timeSlotIds)
        {
            Context.TeamAvailabilities.Add(new TeamAvailability
            {
                TeamId = teamId,
                TimeSlotId = timeSlotId,
                RegisteredByStudentId = registeredByStudentId,
                CreatedAt = Now,
            });
        }

        Context.SaveChanges();
    }

    /// <summary>Thêm một phòng (FR-SCH-08).</summary>
    public Room AddRoom(string code = "BE-301", string? building = "Beta", bool isActive = true)
    {
        var room = new Room
        {
            Code = code,
            Building = building,
            IsActive = isActive,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.Rooms.Add(room);
        Context.SaveChanges();

        return room;
    }

    /// <summary>
    /// Thêm một hội đồng kèm thành viên. <paramref name="members"/> là các cặp (giảng viên, vai).
    /// </summary>
    public Council AddCouncil(
        int roundId,
        string code = "C1-01",
        int? scheduleRunId = null,
        params (int LecturerId, string CouncilRole)[] members)
    {
        var council = new Council
        {
            RoundId = roundId,
            Code = code,
            ScheduleRunId = scheduleRunId,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        foreach (var (lecturerId, councilRole) in members)
        {
            council.Members.Add(new CouncilMember
            {
                LecturerId = lecturerId,
                CouncilRole = councilRole,
            });
        }

        Context.Councils.Add(council);
        Context.SaveChanges();

        return council;
    }

    /// <summary>Thêm một council slot (hội đồng chiếm một slot, có thể kèm phòng).</summary>
    public CouncilSlot AddCouncilSlot(int councilId, int timeSlotId, int? roomId = null)
    {
        var councilSlot = new CouncilSlot
        {
            CouncilId = councilId,
            TimeSlotId = timeSlotId,
            RoomId = roomId,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.CouncilSlots.Add(councilSlot);
        Context.SaveChanges();

        return councilSlot;
    }

    /// <summary>Thêm một lượt review.</summary>
    public ReviewSession AddReviewSession(
        int roundId,
        int councilSlotId,
        int teamId,
        byte position = 1,
        string status = ReviewSessionStatuses.Scheduled,
        DateTime? judgmentLockedAt = null,
        string? cancellationReason = null)
    {
        var session = new ReviewSession
        {
            RoundId = roundId,
            CouncilSlotId = councilSlotId,
            TeamId = teamId,
            Position = position,
            Status = status,

            // CHECK constraint đòi lượt Completed phải có mốc khoá đánh giá, và lượt Cancelled
            // phải có lý do — dữ liệu dựng sẵn cũng phải thoả, nếu không SQLite từ chối ngay.
            JudgmentLockedAt = judgmentLockedAt
                ?? (status == ReviewSessionStatuses.Completed ? Now : null),
            CancellationReason = cancellationReason
                ?? (status == ReviewSessionStatuses.Cancelled ? "Lý do thử" : null),
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.ReviewSessions.Add(session);
        Context.SaveChanges();

        return session;
    }

    /// <summary>Thêm một lần chạy xếp lịch (FR-SCH-05, FR-SCH-06).</summary>
    public ScheduleRun AddScheduleRun(
        int roundId,
        int triggeredByUserId,
        string runType = ScheduleRunTypes.TeamScheduling,
        string status = ScheduleRunStatuses.Succeeded,
        string? proposedPlan = null,
        bool isApplied = false)
    {
        var run = new ScheduleRun
        {
            RoundId = roundId,
            RunType = runType,
            Algorithm = ScheduleAlgorithms.Greedy,
            Parameters = "{}",
            Status = status,
            ProposedPlan = proposedPlan,
            IsApplied = isApplied,
            AppliedAt = isApplied ? Now : null,
            TriggeredByUserId = triggeredByUserId,
            StartedAt = Now,
            FinishedAt = status == ScheduleRunStatuses.Running ? null : Now,
        };

        Context.ScheduleRuns.Add(run);
        Context.SaveChanges();

        return run;
    }

    /// <summary>
    /// Thêm một bộ minh chứng. Dùng để test BR-19 (bản đã niêm phong giữ nguyên <c>LockAt</c>).
    /// </summary>
    public Submission AddSubmission(
        int teamId,
        int roundId,
        string status = SubmissionStatuses.Draft,
        DateTime? lockAt = null,
        bool isIncomplete = false)
    {
        var submission = new Submission
        {
            TeamId = teamId,
            RoundId = roundId,
            Status = status,
            LockAt = lockAt,
            FinalizedAt = status == SubmissionStatuses.Draft ? null : Now,
            SealedAt = status == SubmissionStatuses.Sealed ? Now : null,
            IsIncomplete = status == SubmissionStatuses.Sealed && isIncomplete,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.Submissions.Add(submission);
        Context.SaveChanges();

        return submission;
    }

    // ── EVD ──────────────────────────────────────────────────────────────────────

    /// <summary>Thêm một phiên bản tài liệu đã tải lên (FR-EVD-01).</summary>
    /// <param name="externalUrl">
    /// Khác <c>null</c> thì đây là tài liệu LIÊN KẾT, không có file — CHECK constraint của bảng đòi
    /// một trong hai.
    /// </param>
    public SubmissionArtifact AddArtifact(
        int submissionId,
        int uploadedByStudentId,
        string artifactTypeCode = ArtifactTypeCodes.Report3,
        int? version = null,
        string? fileName = "report.pdf",
        string? externalUrl = null,
        DateTime? createdAt = null)
    {
        var nextVersion = version ?? 1 + (Context.SubmissionArtifacts
            .Where(a => a.SubmissionId == submissionId && a.ArtifactTypeCode == artifactTypeCode)
            .Select(a => (int?)a.Version)
            .Max() ?? 0);

        var isExternal = externalUrl is not null;

        var artifact = new SubmissionArtifact
        {
            SubmissionId = submissionId,
            ArtifactTypeCode = artifactTypeCode,
            Version = nextVersion,
            FileName = isExternal ? null : fileName,
            StorageKey = isExternal ? null : $"202611/{Guid.NewGuid():N}.pdf",
            ExternalUrl = externalUrl,
            ContentType = isExternal ? null : "application/pdf",
            SizeBytes = isExternal ? null : 1024,
            Sha256 = isExternal ? null : new string('b', 64),
            UploadedByStudentId = uploadedByStudentId,
            CreatedAt = createdAt ?? Now,
        };

        Context.SubmissionArtifacts.Add(artifact);
        Context.SaveChanges();

        return artifact;
    }

    /// <summary>Khai tài liệu BẮT BUỘC của một mốc (FR-ACD-04) — đầu vào của <c>IsIncomplete</c>.</summary>
    public void AddRequiredArtifactTypes(int roundId, params string[] codes)
    {
        foreach (var code in codes)
        {
            Context.RoundRequiredArtifactTypes.Add(new RoundRequiredArtifactType
            {
                RoundId = roundId,
                ArtifactTypeCode = code,
            });
        }

        Context.SaveChanges();
    }

    /// <summary>Thêm repository GitHub cho một nhóm (FR-EVD-07).</summary>
    public TeamRepository AddTeamRepository(
        int teamId,
        int registeredByStudentId,
        string owner = "fa26se121",
        string name = "triassess",
        string defaultBranch = "main",
        bool isActive = true)
    {
        var repository = new TeamRepository
        {
            TeamId = teamId,
            TermId = Context.Teams.Single(t => t.Id == teamId).TermId,
            Provider = RepositoryProviders.GitHub,
            Owner = owner,
            Name = name,
            DefaultBranch = defaultBranch,
            IsActive = isActive,
            RegisteredByStudentId = registeredByStudentId,
            CreatedAt = Now,
            UpdatedAt = Now,
        };

        Context.TeamRepositories.Add(repository);
        Context.SaveChanges();

        return repository;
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
