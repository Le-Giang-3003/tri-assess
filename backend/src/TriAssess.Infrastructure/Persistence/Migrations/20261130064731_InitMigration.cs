using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ArtifactTypes",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArtifactTypes", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentFrameworks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    MilestoneType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SourceDocument = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SupersedesFrameworkId = table.Column<int>(type: "int", nullable: true),
                    PassScoreThreshold = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PublishedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentFrameworks", x => x.Id);
                    table.CheckConstraint("CK_AssessmentFrameworks_MilestoneType", "[MilestoneType] IN ('ScopeReview', 'DesignReview', 'EligibilityCommittee', 'DefenseCommittee')");
                    table.CheckConstraint("CK_AssessmentFrameworks_PassScoreThreshold", "[MilestoneType] = 'DefenseCommittee' OR [PassScoreThreshold] IS NULL");
                    table.CheckConstraint("CK_AssessmentFrameworks_PublishedMetadata", "[Status] <> 'Published' OR ([PublishedAt] IS NOT NULL AND [PublishedByUserId] IS NOT NULL)");
                    table.CheckConstraint("CK_AssessmentFrameworks_Status", "[Status] IN ('Draft', 'Published', 'Archived')");
                    table.CheckConstraint("CK_AssessmentFrameworks_Version", "[Version] >= 1");
                    table.ForeignKey(
                        name: "FK_AssessmentFrameworks_AssessmentFrameworks_SupersedesFrameworkId",
                        column: x => x.SupersedesFrameworkId,
                        principalTable: "AssessmentFrameworks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    OldValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DailySlotTemplates",
                columns: table => new
                {
                    SlotNumber = table.Column<byte>(type: "tinyint", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailySlotTemplates", x => x.SlotNumber);
                    table.CheckConstraint("CK_DailySlotTemplates_EndAfterStart", "[EndTime] > [StartTime]");
                });

            migrationBuilder.CreateTable(
                name: "MetricDefinitions",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Provider = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Scope = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    HigherIsBetter = table.Column<bool>(type: "bit", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetricDefinitions", x => x.Key);
                    table.CheckConstraint("CK_MetricDefinitions_Provider", "[Provider] IN ('GitHub', 'SonarQube', 'Coverage')");
                    table.CheckConstraint("CK_MetricDefinitions_Scope", "[Scope] IN ('Team', 'Individual')");
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Rooms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Building = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rooms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SystemSettings",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemSettings", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "Terms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    BaselineDeadline = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AiEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Terms", x => x.Id);
                    table.CheckConstraint("CK_Terms_EndDateAfterStartDate", "[EndDate] > [StartDate]");
                    table.CheckConstraint("CK_Terms_Status", "[Status] IN ('Upcoming', 'Active', 'Closed')");
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    GoogleSubjectId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    PasswordSetAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FailedLoginCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    LockoutEndAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    LastLoginAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ClaimDefinitions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FrameworkId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GuidanceForTeams = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ValueType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Scope = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Comparator = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Threshold = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Tolerance = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    IsCritical = table.Column<bool>(type: "bit", nullable: false),
                    ConsequenceScope = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CeilingOnNotMet = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CeilingOnNeedsRevision = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CeilingOnFail = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimDefinitions", x => x.Id);
                    table.CheckConstraint("CK_ClaimDefinitions_Category", "[Category] IN ('Condition', 'Criterion')");
                    table.CheckConstraint("CK_ClaimDefinitions_CeilingOnFail", "[CeilingOnFail] IS NULL OR [CeilingOnFail] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')");
                    table.CheckConstraint("CK_ClaimDefinitions_CeilingOnNeedsRevision", "[CeilingOnNeedsRevision] IS NULL OR [CeilingOnNeedsRevision] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')");
                    table.CheckConstraint("CK_ClaimDefinitions_CeilingOnNotMet", "[CeilingOnNotMet] IS NULL OR [CeilingOnNotMet] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')");
                    table.CheckConstraint("CK_ClaimDefinitions_Comparator", "[Comparator] IS NULL OR [Comparator] IN ('Gte', 'Lte')");
                    table.CheckConstraint("CK_ClaimDefinitions_ConsequenceScope", "[ConsequenceScope] IN ('Team', 'Student')");
                    table.CheckConstraint("CK_ClaimDefinitions_Scope", "[Scope] IN ('Team', 'Individual')");
                    table.CheckConstraint("CK_ClaimDefinitions_Tolerance", "CAST([Tolerance] AS REAL) >= 0");
                    table.CheckConstraint("CK_ClaimDefinitions_ValueType", "[ValueType] IN ('Level', 'YesNo', 'Number')");
                    table.ForeignKey(
                        name: "FK_ClaimDefinitions_AssessmentFrameworks_FrameworkId",
                        column: x => x.FrameworkId,
                        principalTable: "AssessmentFrameworks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ScoreComponents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FrameworkId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MaxScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    WeightPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ScoreScope = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PassFloor = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScoreComponents", x => x.Id);
                    table.CheckConstraint("CK_ScoreComponents_MaxScore", "CAST([MaxScore] AS REAL) > 0");
                    table.CheckConstraint("CK_ScoreComponents_PassFloor", "[PassFloor] IS NULL OR CAST([PassFloor] AS REAL) <= CAST([MaxScore] AS REAL)");
                    table.CheckConstraint("CK_ScoreComponents_ScoreScope", "[ScoreScope] IN ('Team', 'Individual')");
                    table.CheckConstraint("CK_ScoreComponents_WeightPercent", "CAST([WeightPercent] AS REAL) > 0 AND CAST([WeightPercent] AS REAL) <= 100");
                    table.ForeignKey(
                        name: "FK_ScoreComponents_AssessmentFrameworks_FrameworkId",
                        column: x => x.FrameworkId,
                        principalTable: "AssessmentFrameworks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentRounds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TermId = table.Column<int>(type: "int", nullable: false),
                    MilestoneType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    OutcomeMode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    FrameworkId = table.Column<int>(type: "int", nullable: true),
                    SourceRoundId = table.Column<int>(type: "int", nullable: true),
                    SlotRegistrationDeadline = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinalizeCutoffHours = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    RequiredTeamSlots = table.Column<int>(type: "int", nullable: false, defaultValue: 10),
                    TeamsPerCouncilSlot = table.Column<int>(type: "int", nullable: false, defaultValue: 3),
                    MaxSessionsPerLecturer = table.Column<int>(type: "int", nullable: true),
                    ReviewerPolicy = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DecisionPublishHours = table.Column<int>(type: "int", nullable: false, defaultValue: 48),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentRounds", x => x.Id);
                    table.CheckConstraint("CK_AssessmentRounds_DecisionPublishHours", "[DecisionPublishHours] >= 1");
                    table.CheckConstraint("CK_AssessmentRounds_FinalizeCutoffHours", "[FinalizeCutoffHours] >= 0");
                    table.CheckConstraint("CK_AssessmentRounds_FrameworkOrSourceRound", "([MilestoneType] = 'SecondDefense' AND [FrameworkId] IS NULL AND [SourceRoundId] IS NOT NULL) OR ([MilestoneType] <> 'SecondDefense' AND [FrameworkId] IS NOT NULL AND [SourceRoundId] IS NULL)");
                    table.CheckConstraint("CK_AssessmentRounds_MilestoneType", "[MilestoneType] IN ('ScopeReview', 'DesignReview', 'EligibilityCommittee', 'DefenseCommittee', 'SecondDefense')");
                    table.CheckConstraint("CK_AssessmentRounds_OutcomeMode", "[OutcomeMode] IN ('None', 'ClaimCeiling', 'ScoreMatrix')");
                    table.CheckConstraint("CK_AssessmentRounds_RequiredTeamSlots", "[RequiredTeamSlots] >= 1");
                    table.CheckConstraint("CK_AssessmentRounds_ReviewerPolicy", "[ReviewerPolicy] IN ('Free', 'KeepAtLeastOne', 'AllNew')");
                    table.CheckConstraint("CK_AssessmentRounds_Sequence", "[Sequence] >= 1");
                    table.CheckConstraint("CK_AssessmentRounds_Status", "[Status] IN ('Draft', 'SlotRegistration', 'Scheduling', 'Submission', 'Reviewing', 'Closed')");
                    table.CheckConstraint("CK_AssessmentRounds_TeamsPerCouncilSlot", "[TeamsPerCouncilSlot] >= 1");
                    table.ForeignKey(
                        name: "FK_AssessmentRounds_AssessmentFrameworks_FrameworkId",
                        column: x => x.FrameworkId,
                        principalTable: "AssessmentFrameworks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssessmentRounds_AssessmentRounds_SourceRoundId",
                        column: x => x.SourceRoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssessmentRounds_Terms_TermId",
                        column: x => x.TermId,
                        principalTable: "Terms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OgaComponents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TermId = table.Column<int>(type: "int", nullable: false),
                    ReportNo = table.Column<byte>(type: "tinyint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    WeightPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MinPartScore = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false, defaultValue: 2m),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OgaComponents", x => x.Id);
                    table.CheckConstraint("CK_OgaComponents_MinPartScore", "CAST([MinPartScore] AS REAL) BETWEEN 0 AND 10");
                    table.CheckConstraint("CK_OgaComponents_ReportNo", "[ReportNo] BETWEEN 1 AND 7");
                    table.CheckConstraint("CK_OgaComponents_WeightPercent", "CAST([WeightPercent] AS REAL) >= 0");
                    table.ForeignKey(
                        name: "FK_OgaComponents_Terms_TermId",
                        column: x => x.TermId,
                        principalTable: "Terms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ImportBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImportType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TermId = table.Column<int>(type: "int", nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ImportedByUserId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TotalRows = table.Column<int>(type: "int", nullable: false),
                    SucceededRows = table.Column<int>(type: "int", nullable: false),
                    FailedRows = table.Column<int>(type: "int", nullable: false),
                    ErrorDetails = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportBatches", x => x.Id);
                    table.CheckConstraint("CK_ImportBatches_ImportType", "[ImportType] IN ('TeamList', 'LecturerList')");
                    table.CheckConstraint("CK_ImportBatches_Status", "[Status] IN ('Processing', 'Completed', 'Failed')");
                    table.CheckConstraint("CK_ImportBatches_TermRequiredForTeamList", "[ImportType] = 'LecturerList' OR [TermId] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ImportBatches_Terms_TermId",
                        column: x => x.TermId,
                        principalTable: "Terms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ImportBatches_Users_ImportedByUserId",
                        column: x => x.ImportedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Lecturers",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    LecturerCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Department = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lecturers", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_Lecturers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    LinkUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReadAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.CheckConstraint("CK_Notifications_Type", "[Type] IN ('RegistrationOpened', 'SchedulePublished', 'LockAtApproaching', 'SubmissionSealed', 'DecisionPublished', 'ActionItemDue', 'RevisionFollowUp', 'SessionCancelled', 'SessionRescheduled', 'CouncilMemberReplaced', 'CarriedOverToCouncil2', 'EarlyWarning')");
                    table.ForeignKey(
                        name: "FK_Notifications_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PasswordResetTokens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "char(64)", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PasswordResetTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PasswordResetTokens_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrivacyNoticeVersions",
                columns: table => new
                {
                    Version = table.Column<int>(type: "int", nullable: false),
                    DataCollected = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Purposes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Retention = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    LlmDisclosure = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Contact = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ContentMarkdown = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EffectiveAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PublishedByUserId = table.Column<int>(type: "int", nullable: true),
                    WithdrawnAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WithdrawnByUserId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrivacyNoticeVersions", x => x.Version);
                    table.CheckConstraint("CK_PrivacyNoticeVersions_Withdrawn", "([WithdrawnAt] IS NULL AND [WithdrawnByUserId] IS NULL) OR ([WithdrawnAt] IS NOT NULL AND [WithdrawnByUserId] IS NOT NULL)");
                    table.CheckConstraint("CK_PrivacyNoticeVersions_WithdrawnBeforeEffective", "[WithdrawnAt] IS NULL OR [WithdrawnAt] < [EffectiveAt]");
                    table.ForeignKey(
                        name: "FK_PrivacyNoticeVersions_Users_PublishedByUserId",
                        column: x => x.PublishedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrivacyNoticeVersions_Users_WithdrawnByUserId",
                        column: x => x.WithdrawnByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "char(64)", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReplacedByTokenId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_RefreshTokens_ReplacedByTokenId",
                        column: x => x.ReplacedByTokenId,
                        principalTable: "RefreshTokens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Students",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    StudentCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Major = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Cohort = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    GitHubUsername = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Students", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_Students_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TermClones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceTermId = table.Column<int>(type: "int", nullable: false),
                    TargetTermId = table.Column<int>(type: "int", nullable: false),
                    FrameworkStrategy = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedRoundIds = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ClonedByUserId = table.Column<int>(type: "int", nullable: false),
                    ClonedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TermClones", x => x.Id);
                    table.CheckConstraint("CK_TermClones_DifferentTerms", "[SourceTermId] <> [TargetTermId]");
                    table.CheckConstraint("CK_TermClones_FrameworkStrategy", "[FrameworkStrategy] IN ('KeepVersion', 'LatestPublished')");
                    table.ForeignKey(
                        name: "FK_TermClones_Terms_SourceTermId",
                        column: x => x.SourceTermId,
                        principalTable: "Terms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TermClones_Terms_TargetTermId",
                        column: x => x.TargetTermId,
                        principalTable: "Terms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TermClones_Users_ClonedByUserId",
                        column: x => x.ClonedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserRoles",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_UserRoles_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserRoles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ClaimSources",
                columns: table => new
                {
                    ClaimDefinitionId = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    Origin = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CheckKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PassThreshold = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    FailThreshold = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    InputHint = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimSources", x => new { x.ClaimDefinitionId, x.Source });
                    table.CheckConstraint("CK_ClaimSources_DerivedHasCheckKey", "[Origin] <> 'Derived' OR [CheckKey] IS NOT NULL");
                    table.CheckConstraint("CK_ClaimSources_Origin", "[Origin] IN ('Manual', 'Derived')");
                    table.CheckConstraint("CK_ClaimSources_Source", "[Source] IN ('Internal', 'External', 'Industry')");
                    table.ForeignKey(
                        name: "FK_ClaimSources_ClaimDefinitions_ClaimDefinitionId",
                        column: x => x.ClaimDefinitionId,
                        principalTable: "ClaimDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ClaimStandardRefs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClaimDefinitionId = table.Column<int>(type: "int", nullable: false),
                    Standard = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimStandardRefs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClaimStandardRefs_ClaimDefinitions_ClaimDefinitionId",
                        column: x => x.ClaimDefinitionId,
                        principalTable: "ClaimDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RoundCouncilRoles",
                columns: table => new
                {
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    CouncilRole = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MemberCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoundCouncilRoles", x => new { x.RoundId, x.CouncilRole });
                    table.CheckConstraint("CK_RoundCouncilRoles_CouncilRole", "[CouncilRole] IN ('Chair', 'Reviewer', 'Secretary')");
                    table.CheckConstraint("CK_RoundCouncilRoles_MemberCount", "[MemberCount] >= 1");
                    table.ForeignKey(
                        name: "FK_RoundCouncilRoles_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RoundRequiredArtifactTypes",
                columns: table => new
                {
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    ArtifactTypeCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoundRequiredArtifactTypes", x => new { x.RoundId, x.ArtifactTypeCode });
                    table.ForeignKey(
                        name: "FK_RoundRequiredArtifactTypes_ArtifactTypes_ArtifactTypeCode",
                        column: x => x.ArtifactTypeCode,
                        principalTable: "ArtifactTypes",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RoundRequiredArtifactTypes_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ScheduleRuns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    RunType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Algorithm = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Parameters = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProposedPlan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ObjectiveValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    UnscheduledTeams = table.Column<int>(type: "int", nullable: true),
                    RoomChanges = table.Column<int>(type: "int", nullable: true),
                    Log = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsApplied = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    AppliedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TriggeredByUserId = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleRuns", x => x.Id);
                    table.CheckConstraint("CK_ScheduleRuns_Algorithm", "[Algorithm] IN ('ILP', 'GA', 'Hybrid', 'Greedy')");
                    table.CheckConstraint("CK_ScheduleRuns_AppliedAt", "([IsApplied] = 0 AND [AppliedAt] IS NULL) OR ([IsApplied] = 1 AND [AppliedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_ScheduleRuns_RunType", "[RunType] IN ('TeamScheduling', 'RoomAssignment')");
                    table.CheckConstraint("CK_ScheduleRuns_Status", "[Status] IN ('Running', 'Succeeded', 'Infeasible', 'Failed')");
                    table.ForeignKey(
                        name: "FK_ScheduleRuns_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ScheduleRuns_Users_TriggeredByUserId",
                        column: x => x.TriggeredByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TimeSlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    SlotNumber = table.Column<byte>(type: "tinyint", nullable: false),
                    StartAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimeSlots", x => x.Id);
                    table.CheckConstraint("CK_TimeSlots_EndAfterStart", "[EndAt] > [StartAt]");
                    table.CheckConstraint("CK_TimeSlots_SlotNumber", "[SlotNumber] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_TimeSlots_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Teams",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TermId = table.Column<int>(type: "int", nullable: false),
                    ProjectCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    NameVi = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ImportBatchId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Teams", x => x.Id);
                    table.CheckConstraint("CK_Teams_Status", "[Status] IN ('Active', 'Suspended', 'Completed')");
                    table.ForeignKey(
                        name: "FK_Teams_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Teams_Terms_TermId",
                        column: x => x.TermId,
                        principalTable: "Terms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PrivacyNoticeAcknowledgements",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    NoticeVersion = table.Column<int>(type: "int", nullable: false),
                    AcknowledgedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    ResearchConsent = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrivacyNoticeAcknowledgements", x => new { x.UserId, x.NoticeVersion });
                    table.ForeignKey(
                        name: "FK_PrivacyNoticeAcknowledgements_PrivacyNoticeVersions_NoticeVersion",
                        column: x => x.NoticeVersion,
                        principalTable: "PrivacyNoticeVersions",
                        principalColumn: "Version",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrivacyNoticeAcknowledgements_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Councils",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ScheduleRunId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Councils", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Councils_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Councils_ScheduleRuns_ScheduleRunId",
                        column: x => x.ScheduleRunId,
                        principalTable: "ScheduleRuns",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LecturerAvailabilities",
                columns: table => new
                {
                    LecturerId = table.Column<int>(type: "int", nullable: false),
                    TimeSlotId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LecturerAvailabilities", x => new { x.LecturerId, x.TimeSlotId });
                    table.ForeignKey(
                        name: "FK_LecturerAvailabilities_Lecturers_LecturerId",
                        column: x => x.LecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LecturerAvailabilities_TimeSlots_TimeSlotId",
                        column: x => x.TimeSlotId,
                        principalTable: "TimeSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ClaimObservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    ClaimDefinitionId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Origin = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    InitialValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EvidenceRefs = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RecordedByUserId = table.Column<int>(type: "int", nullable: true),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConfirmedByLecturerId = table.Column<int>(type: "int", nullable: true),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AiRunId = table.Column<int>(type: "int", nullable: true),
                    SnapshotId = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimObservations", x => x.Id);
                    table.CheckConstraint("CK_ClaimObservations_InitialValue", "[Source] = 'External' OR [InitialValue] IS NULL");
                    table.CheckConstraint("CK_ClaimObservations_Origin", "[Origin] IN ('Manual', 'Derived')");
                    table.CheckConstraint("CK_ClaimObservations_Source", "[Source] IN ('Internal', 'External', 'Industry')");
                    table.CheckConstraint("CK_ClaimObservations_Status", "[Status] IN ('Declared', 'Confirmed', 'Recorded', 'Unavailable')");
                    table.CheckConstraint("CK_ClaimObservations_Value", "[Status] = 'Unavailable' OR [Value] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ClaimObservations_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClaimObservations_ClaimDefinitions_ClaimDefinitionId",
                        column: x => x.ClaimDefinitionId,
                        principalTable: "ClaimDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClaimObservations_Lecturers_ConfirmedByLecturerId",
                        column: x => x.ConfirmedByLecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClaimObservations_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClaimObservations_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClaimObservations_Users_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClaimResults",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    ClaimDefinitionId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SourceCount = table.Column<int>(type: "int", nullable: false),
                    Spread = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    FinalValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    FinalValueSource = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Verdict = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Ceiling = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    InsufficientEvidence = table.Column<bool>(type: "bit", nullable: false),
                    ResolutionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ResolvedByLecturerId = table.Column<int>(type: "int", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AlgorithmVersion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ComputedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimResults", x => x.Id);
                    table.CheckConstraint("CK_ClaimResults_Ceiling", "[Ceiling] IS NULL OR [Ceiling] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')");
                    table.CheckConstraint("CK_ClaimResults_FinalValue", "([Status] IN ('Pending', 'Conflict') AND [FinalValue] IS NULL) OR ([Status] NOT IN ('Pending', 'Conflict') AND [FinalValue] IS NOT NULL)");
                    table.CheckConstraint("CK_ClaimResults_Resolution", "[Status] <> 'Resolved' OR ([ResolutionNote] IS NOT NULL AND [ResolvedByLecturerId] IS NOT NULL AND [ResolvedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_ClaimResults_SourceCount", "[SourceCount] >= 0");
                    table.CheckConstraint("CK_ClaimResults_Status", "[Status] IN ('Pending', 'SingleSource', 'Consistent', 'Conflict', 'Resolved')");
                    table.CheckConstraint("CK_ClaimResults_Verdict", "[Verdict] IS NULL OR [Verdict] IN ('Met', 'NeedsRevision', 'NotMet')");
                    table.ForeignKey(
                        name: "FK_ClaimResults_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClaimResults_ClaimDefinitions_ClaimDefinitionId",
                        column: x => x.ClaimDefinitionId,
                        principalTable: "ClaimDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClaimResults_Lecturers_ResolvedByLecturerId",
                        column: x => x.ResolvedByLecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClaimResults_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClaimResults_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ContributionDeclarations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    RoleTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DevelopmentWork = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DocumentationWork = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    OwnedPaths = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ManHours = table.Column<decimal>(type: "decimal(7,1)", precision: 7, scale: 1, nullable: false),
                    SharePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SupervisorConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContributionDeclarations", x => x.Id);
                    table.CheckConstraint("CK_ContributionDeclarations_ManHours", "CAST([ManHours] AS REAL) >= 0");
                    table.CheckConstraint("CK_ContributionDeclarations_SharePercent", "CAST([SharePercent] AS REAL) BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_ContributionDeclarations_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContributionDeclarations_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContributionDeclarations_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DemoWorkflows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Actors = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Preconditions = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ExpectedResult = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    HasExceptionBranch = table.Column<bool>(type: "bit", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    PresenterStudentId = table.Column<int>(type: "int", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    FrozenAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DemoResult = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "NotDemoed"),
                    DemoNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DemoWorkflows", x => x.Id);
                    table.CheckConstraint("CK_DemoWorkflows_DemoResult", "[DemoResult] IN ('NotDemoed', 'Passed', 'Failed')");
                    table.CheckConstraint("CK_DemoWorkflows_DurationMinutes", "[DurationMinutes] BETWEEN 1 AND 60");
                    table.ForeignKey(
                        name: "FK_DemoWorkflows_Students_PresenterStudentId",
                        column: x => x.PresenterStudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_DemoWorkflows_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GeneratedReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReportType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Parameters = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TeamId = table.Column<int>(type: "int", nullable: true),
                    RoundId = table.Column<int>(type: "int", nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    StorageKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GeneratedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneratedReports", x => x.Id);
                    table.CheckConstraint("CK_GeneratedReports_ReportType", "[ReportType] IN ('EvidenceDossier', 'Minutes', 'RevisionRequests', 'RoundSummary', 'ResearchDataset', 'PermissionReport', 'ScoreSheet')");
                    table.CheckConstraint("CK_GeneratedReports_Status", "[Status] IN ('Queued', 'Running', 'Succeeded', 'Failed')");
                    table.CheckConstraint("CK_GeneratedReports_SucceededHasFile", "[Status] <> 'Succeeded' OR ([StorageKey] IS NOT NULL AND [FileName] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_GeneratedReports_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GeneratedReports_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GeneratedReports_Users_GeneratedByUserId",
                        column: x => x.GeneratedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MilestoneDecisions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    FrameworkId = table.Column<int>(type: "int", nullable: false),
                    FrameworkVersion = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Minutes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SuggestedOutcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SuggestedOutcomeClaimCodes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FinalOutcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    EffectiveOutcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    OutcomeNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RevisionDueAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FollowUpResult = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    FollowUpAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PreparedByLecturerId = table.Column<int>(type: "int", nullable: false),
                    SubmittedForApprovalAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PublishedByLecturerId = table.Column<int>(type: "int", nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PublishedLate = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MilestoneDecisions", x => x.Id);
                    table.CheckConstraint("CK_MilestoneDecisions_EffectiveOutcome", "[EffectiveOutcome] IS NULL OR [EffectiveOutcome] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')");
                    table.CheckConstraint("CK_MilestoneDecisions_FinalOutcome", "[FinalOutcome] IS NULL OR [FinalOutcome] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')");
                    table.CheckConstraint("CK_MilestoneDecisions_FollowUpResult", "[FollowUpResult] IS NULL OR [FollowUpResult] IN ('Completed', 'Failed')");
                    table.CheckConstraint("CK_MilestoneDecisions_FrameworkVersion", "[FrameworkVersion] >= 1");
                    table.CheckConstraint("CK_MilestoneDecisions_Publication", "[Status] <> 'Published' OR ([PublishedAt] IS NOT NULL AND [PublishedByLecturerId] IS NOT NULL)");
                    table.CheckConstraint("CK_MilestoneDecisions_RevisionDueAt", "[FinalOutcome] <> 'PassWithRevisions' OR [RevisionDueAt] IS NOT NULL");
                    table.CheckConstraint("CK_MilestoneDecisions_Status", "[Status] IN ('Draft', 'PendingApproval', 'Approved', 'Published')");
                    table.CheckConstraint("CK_MilestoneDecisions_SuggestedOutcome", "[SuggestedOutcome] IS NULL OR [SuggestedOutcome] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')");
                    table.ForeignKey(
                        name: "FK_MilestoneDecisions_AssessmentFrameworks_FrameworkId",
                        column: x => x.FrameworkId,
                        principalTable: "AssessmentFrameworks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MilestoneDecisions_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MilestoneDecisions_Lecturers_PreparedByLecturerId",
                        column: x => x.PreparedByLecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MilestoneDecisions_Lecturers_PublishedByLecturerId",
                        column: x => x.PublishedByLecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MilestoneDecisions_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OgaScores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    ReportNo = table.Column<byte>(type: "tinyint", nullable: false),
                    Score = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false),
                    EnteredByLecturerId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OgaScores", x => x.Id);
                    table.CheckConstraint("CK_OgaScores_ReportNo", "[ReportNo] BETWEEN 1 AND 7");
                    table.CheckConstraint("CK_OgaScores_Score", "CAST([Score] AS REAL) BETWEEN 0 AND 10");
                    table.ForeignKey(
                        name: "FK_OgaScores_Lecturers_EnteredByLecturerId",
                        column: x => x.EnteredByLecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OgaScores_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OgaScores_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RegistrationFormVersions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    VersionLabel = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    StorageKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Sha256 = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedByLecturerId = table.Column<int>(type: "int", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReturnComment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    BaselineAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrationFormVersions", x => x.Id);
                    table.CheckConstraint("CK_RegistrationFormVersions_ApprovedMetadata", "[Status] NOT IN ('Approved', 'Baseline') OR ([ApprovedAt] IS NOT NULL AND [ApprovedByLecturerId] IS NOT NULL)");
                    table.CheckConstraint("CK_RegistrationFormVersions_BaselineAt", "([Status] = 'Baseline' AND [BaselineAt] IS NOT NULL) OR ([Status] <> 'Baseline' AND [BaselineAt] IS NULL)");
                    table.CheckConstraint("CK_RegistrationFormVersions_ReturnedHasComment", "NOT ([Status] = 'Draft' AND [SubmittedAt] IS NOT NULL) OR [ReturnComment] IS NOT NULL");
                    table.CheckConstraint("CK_RegistrationFormVersions_Sequence", "[Sequence] >= 1");
                    table.CheckConstraint("CK_RegistrationFormVersions_Status", "[Status] IN ('Draft', 'Submitted', 'Approved', 'Baseline')");
                    table.CheckConstraint("CK_RegistrationFormVersions_SubmittedHasFile", "[Status] = 'Draft' OR ([FileName] IS NOT NULL AND [StorageKey] IS NOT NULL AND [Sha256] IS NOT NULL AND [SubmittedAt] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_RegistrationFormVersions_Lecturers_ApprovedByLecturerId",
                        column: x => x.ApprovedByLecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegistrationFormVersions_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Submissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsAutoFinalized = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsIncomplete = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    LockAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinalizedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinalizedByStudentId = table.Column<int>(type: "int", nullable: true),
                    SealedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CommitSha = table.Column<string>(type: "nchar(40)", fixedLength: true, maxLength: 40, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RowVersion = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Submissions", x => x.Id);
                    table.CheckConstraint("CK_Submissions_FinalizedAt", "[Status] <> 'Finalized' OR [FinalizedAt] IS NOT NULL");
                    table.CheckConstraint("CK_Submissions_IsIncomplete", "[IsIncomplete] = 0 OR [Status] = 'Sealed'");
                    table.CheckConstraint("CK_Submissions_SealedAt", "[Status] <> 'Sealed' OR [SealedAt] IS NOT NULL");
                    table.CheckConstraint("CK_Submissions_Status", "[Status] IN ('Draft', 'Finalized', 'Sealed')");
                    table.ForeignKey(
                        name: "FK_Submissions_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Submissions_Students_FinalizedByStudentId",
                        column: x => x.FinalizedByStudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Submissions_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeamAvailabilities",
                columns: table => new
                {
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    TimeSlotId = table.Column<int>(type: "int", nullable: false),
                    RegisteredByStudentId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamAvailabilities", x => new { x.TeamId, x.TimeSlotId });
                    table.ForeignKey(
                        name: "FK_TeamAvailabilities_Students_RegisteredByStudentId",
                        column: x => x.RegisteredByStudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeamAvailabilities_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TeamAvailabilities_TimeSlots_TimeSlotId",
                        column: x => x.TimeSlotId,
                        principalTable: "TimeSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TeamMembers",
                columns: table => new
                {
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    IsLeader = table.Column<bool>(type: "bit", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamMembers", x => new { x.TeamId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_TeamMembers_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeamMembers_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TeamRepositories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Owner = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DefaultBranch = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    LastSyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RegisteredByStudentId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamRepositories", x => x.Id);
                    table.CheckConstraint("CK_TeamRepositories_Provider", "[Provider] IN ('GitHub')");
                    table.ForeignKey(
                        name: "FK_TeamRepositories_Students_RegisteredByStudentId",
                        column: x => x.RegisteredByStudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeamRepositories_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeamSupervisors",
                columns: table => new
                {
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    LecturerId = table.Column<int>(type: "int", nullable: false),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamSupervisors", x => new { x.TeamId, x.LecturerId });
                    table.ForeignKey(
                        name: "FK_TeamSupervisors_Lecturers_LecturerId",
                        column: x => x.LecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeamSupervisors_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CouncilMembers",
                columns: table => new
                {
                    CouncilId = table.Column<int>(type: "int", nullable: false),
                    LecturerId = table.Column<int>(type: "int", nullable: false),
                    CouncilRole = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CouncilMembers", x => new { x.CouncilId, x.LecturerId });
                    table.CheckConstraint("CK_CouncilMembers_CouncilRole", "[CouncilRole] IN ('Chair', 'Reviewer', 'Secretary')");
                    table.ForeignKey(
                        name: "FK_CouncilMembers_Councils_CouncilId",
                        column: x => x.CouncilId,
                        principalTable: "Councils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CouncilMembers_Lecturers_LecturerId",
                        column: x => x.LecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CouncilSlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CouncilId = table.Column<int>(type: "int", nullable: false),
                    TimeSlotId = table.Column<int>(type: "int", nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: true),
                    MeetingUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CouncilSlots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CouncilSlots_Councils_CouncilId",
                        column: x => x.CouncilId,
                        principalTable: "Councils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CouncilSlots_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CouncilSlots_TimeSlots_TimeSlotId",
                        column: x => x.TimeSlotId,
                        principalTable: "TimeSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DecisionApprovals",
                columns: table => new
                {
                    DecisionId = table.Column<int>(type: "int", nullable: false),
                    LecturerId = table.Column<int>(type: "int", nullable: false),
                    Decision = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CouncilRole = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SignedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DecisionApprovals", x => new { x.DecisionId, x.LecturerId });
                    table.CheckConstraint("CK_DecisionApprovals_Comment", "[Decision] <> 'Rejected' OR [Comment] IS NOT NULL");
                    table.CheckConstraint("CK_DecisionApprovals_Decision", "[Decision] IN ('Approved', 'Rejected')");
                    table.ForeignKey(
                        name: "FK_DecisionApprovals_Lecturers_LecturerId",
                        column: x => x.LecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DecisionApprovals_MilestoneDecisions_DecisionId",
                        column: x => x.DecisionId,
                        principalTable: "MilestoneDecisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DecisionStudentOutcomes",
                columns: table => new
                {
                    DecisionId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SuggestedOutcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    FinalOutcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    EffectiveOutcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    OutcomeNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReasonClaimCodes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TotalScore = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    ScoreFormulaVersion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DecisionStudentOutcomes", x => new { x.DecisionId, x.StudentId });
                    table.CheckConstraint("CK_DecisionStudentOutcomes_EffectiveOutcome", "[EffectiveOutcome] IS NULL OR [EffectiveOutcome] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')");
                    table.CheckConstraint("CK_DecisionStudentOutcomes_FinalOutcome", "[FinalOutcome] IS NULL OR [FinalOutcome] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')");
                    table.CheckConstraint("CK_DecisionStudentOutcomes_SuggestedOutcome", "[SuggestedOutcome] IS NULL OR [SuggestedOutcome] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')");
                    table.CheckConstraint("CK_DecisionStudentOutcomes_TotalScore", "[TotalScore] IS NULL OR CAST([TotalScore] AS REAL) >= 0");
                    table.ForeignKey(
                        name: "FK_DecisionStudentOutcomes_MilestoneDecisions_DecisionId",
                        column: x => x.DecisionId,
                        principalTable: "MilestoneDecisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DecisionStudentOutcomes_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DefenseScoreAggregates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DecisionId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    ScoreComponentId = table.Column<int>(type: "int", nullable: false),
                    AverageScore = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    MinScore = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    MaxScore = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    ScorerCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DefenseScoreAggregates", x => x.Id);
                    table.CheckConstraint("CK_DefenseScoreAggregates_Range", "CAST([MinScore] AS REAL) <= CAST([AverageScore] AS REAL) AND CAST([AverageScore] AS REAL) <= CAST([MaxScore] AS REAL)");
                    table.CheckConstraint("CK_DefenseScoreAggregates_ScorerCount", "[ScorerCount] >= 1");
                    table.ForeignKey(
                        name: "FK_DefenseScoreAggregates_MilestoneDecisions_DecisionId",
                        column: x => x.DecisionId,
                        principalTable: "MilestoneDecisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DefenseScoreAggregates_ScoreComponents_ScoreComponentId",
                        column: x => x.ScoreComponentId,
                        principalTable: "ScoreComponents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DefenseScoreAggregates_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MilestoneCarryOvers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TargetRoundId = table.Column<int>(type: "int", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    ItemKind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ItemCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SourceDecisionId = table.Column<int>(type: "int", nullable: false),
                    ResolvedByDecisionId = table.Column<int>(type: "int", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MilestoneCarryOvers", x => x.Id);
                    table.CheckConstraint("CK_MilestoneCarryOvers_ItemKind", "[ItemKind] IN ('Claim', 'ScoreComponent')");
                    table.CheckConstraint("CK_MilestoneCarryOvers_Resolution", "([Status] IN ('Resolved', 'Failed') AND [ResolvedByDecisionId] IS NOT NULL) OR ([Status] NOT IN ('Resolved', 'Failed') AND [ResolvedByDecisionId] IS NULL)");
                    table.CheckConstraint("CK_MilestoneCarryOvers_Status", "[Status] IN ('Pending', 'Scheduled', 'Resolved', 'Failed')");
                    table.ForeignKey(
                        name: "FK_MilestoneCarryOvers_AssessmentRounds_TargetRoundId",
                        column: x => x.TargetRoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MilestoneCarryOvers_MilestoneDecisions_ResolvedByDecisionId",
                        column: x => x.ResolvedByDecisionId,
                        principalTable: "MilestoneDecisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MilestoneCarryOvers_MilestoneDecisions_SourceDecisionId",
                        column: x => x.SourceDecisionId,
                        principalTable: "MilestoneDecisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MilestoneCarryOvers_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MilestoneCarryOvers_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MilestoneCarryOvers_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RegisteredFeatures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FormVersionId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ActorName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsOutOfScope = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegisteredFeatures", x => x.Id);
                    table.CheckConstraint("CK_RegisteredFeatures_Priority", "[Priority] IN ('Must', 'Should', 'Nice')");
                    table.ForeignKey(
                        name: "FK_RegisteredFeatures_RegistrationFormVersions_FormVersionId",
                        column: x => x.FormVersionId,
                        principalTable: "RegistrationFormVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AiAssessmentRuns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SubmissionId = table.Column<int>(type: "int", nullable: false),
                    CommitSha = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PromptVersion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TriggeredByUserId = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PromptTokens = table.Column<int>(type: "int", nullable: true),
                    CompletionTokens = table.Column<int>(type: "int", nullable: true),
                    EstimatedCostUsd = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    RequestLog = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiAssessmentRuns", x => x.Id);
                    table.CheckConstraint("CK_AiAssessmentRuns_Error", "[Status] <> 'Failed' OR [Error] IS NOT NULL");
                    table.CheckConstraint("CK_AiAssessmentRuns_EstimatedCostUsd", "[EstimatedCostUsd] IS NULL OR CAST([EstimatedCostUsd] AS REAL) >= 0");
                    table.CheckConstraint("CK_AiAssessmentRuns_Status", "[Status] IN ('Queued', 'Running', 'Succeeded', 'Failed')");
                    table.CheckConstraint("CK_AiAssessmentRuns_Tokens", "([PromptTokens] IS NULL OR [PromptTokens] >= 0) AND ([CompletionTokens] IS NULL OR [CompletionTokens] >= 0)");
                    table.ForeignKey(
                        name: "FK_AiAssessmentRuns_Submissions_SubmissionId",
                        column: x => x.SubmissionId,
                        principalTable: "Submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AiAssessmentRuns_Users_TriggeredByUserId",
                        column: x => x.TriggeredByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SubmissionArtifacts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SubmissionId = table.Column<int>(type: "int", nullable: false),
                    ArtifactTypeCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    StorageKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ExternalUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    Sha256 = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: true),
                    ChangeNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UploadedByStudentId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubmissionArtifacts", x => x.Id);
                    table.CheckConstraint("CK_SubmissionArtifacts_HasContent", "[StorageKey] IS NOT NULL OR [ExternalUrl] IS NOT NULL");
                    table.CheckConstraint("CK_SubmissionArtifacts_SizeBytes", "[SizeBytes] IS NULL OR [SizeBytes] BETWEEN 0 AND 52428800");
                    table.CheckConstraint("CK_SubmissionArtifacts_Version", "[Version] >= 1");
                    table.ForeignKey(
                        name: "FK_SubmissionArtifacts_ArtifactTypes_ArtifactTypeCode",
                        column: x => x.ArtifactTypeCode,
                        principalTable: "ArtifactTypes",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubmissionArtifacts_Students_UploadedByStudentId",
                        column: x => x.UploadedByStudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubmissionArtifacts_Submissions_SubmissionId",
                        column: x => x.SubmissionId,
                        principalTable: "Submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AnalyticsSnapshots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RepositoryId = table.Column<int>(type: "int", nullable: false),
                    SubmissionId = table.Column<int>(type: "int", nullable: true),
                    CommitSha = table.Column<string>(type: "nchar(40)", fixedLength: true, maxLength: 40, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ToolVersions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CollectedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalyticsSnapshots", x => x.Id);
                    table.CheckConstraint("CK_AnalyticsSnapshots_ErrorMessage", "[Status] <> 'Failed' OR [ErrorMessage] IS NOT NULL");
                    table.CheckConstraint("CK_AnalyticsSnapshots_Status", "[Status] IN ('Running', 'Succeeded', 'Failed')");
                    table.ForeignKey(
                        name: "FK_AnalyticsSnapshots_Submissions_SubmissionId",
                        column: x => x.SubmissionId,
                        principalTable: "Submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AnalyticsSnapshots_TeamRepositories_RepositoryId",
                        column: x => x.RepositoryId,
                        principalTable: "TeamRepositories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RepoCommits",
                columns: table => new
                {
                    RepositoryId = table.Column<int>(type: "int", nullable: false),
                    Sha = table.Column<string>(type: "nchar(40)", fixedLength: true, maxLength: 40, nullable: false),
                    AuthorLogin = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AuthorEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CommittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Additions = table.Column<int>(type: "int", nullable: false),
                    Deletions = table.Column<int>(type: "int", nullable: false),
                    IsMerge = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepoCommits", x => new { x.RepositoryId, x.Sha });
                    table.CheckConstraint("CK_RepoCommits_Additions", "[Additions] >= 0");
                    table.CheckConstraint("CK_RepoCommits_Deletions", "[Deletions] >= 0");
                    table.ForeignKey(
                        name: "FK_RepoCommits_TeamRepositories_RepositoryId",
                        column: x => x.RepositoryId,
                        principalTable: "TeamRepositories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RepoPullRequests",
                columns: table => new
                {
                    RepositoryId = table.Column<int>(type: "int", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    AuthorLogin = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    State = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReviewCount = table.Column<int>(type: "int", nullable: false),
                    CommentCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MergedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepoPullRequests", x => new { x.RepositoryId, x.Number });
                    table.CheckConstraint("CK_RepoPullRequests_CommentCount", "[CommentCount] >= 0");
                    table.CheckConstraint("CK_RepoPullRequests_MergedAt", "[State] <> 'Merged' OR [MergedAt] IS NOT NULL");
                    table.CheckConstraint("CK_RepoPullRequests_ReviewCount", "[ReviewCount] >= 0");
                    table.CheckConstraint("CK_RepoPullRequests_State", "[State] IN ('Open', 'Merged', 'Closed')");
                    table.ForeignKey(
                        name: "FK_RepoPullRequests_TeamRepositories_RepositoryId",
                        column: x => x.RepositoryId,
                        principalTable: "TeamRepositories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ReviewSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    CouncilSlotId = table.Column<int>(type: "int", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    Position = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    JudgmentLockedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DemoBuildSha = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewSessions", x => x.Id);
                    table.CheckConstraint("CK_ReviewSessions_CancellationReason", "[Status] <> 'Cancelled' OR [CancellationReason] IS NOT NULL");
                    table.CheckConstraint("CK_ReviewSessions_CompletedRequiresJudgmentLock", "[Status] <> 'Completed' OR [JudgmentLockedAt] IS NOT NULL");
                    table.CheckConstraint("CK_ReviewSessions_Position", "[Position] >= 1");
                    table.CheckConstraint("CK_ReviewSessions_Status", "[Status] IN ('Scheduled', 'InProgress', 'Completed', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_ReviewSessions_AssessmentRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "AssessmentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReviewSessions_CouncilSlots_CouncilSlotId",
                        column: x => x.CouncilSlotId,
                        principalTable: "CouncilSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReviewSessions_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UseCases",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    FeatureId = table.Column<int>(type: "int", nullable: true),
                    RegisteredInReport3 = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    TransactionCount = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    TeamStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ChangeNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SupervisorConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DemoResult = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "NotDemoed"),
                    DemoTransactionsVerified = table.Column<bool>(type: "bit", nullable: true),
                    AiCodeEvidence = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "Unknown"),
                    AiRunId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UseCases", x => x.Id);
                    table.CheckConstraint("CK_UseCases_AiCodeEvidence", "[AiCodeEvidence] IN ('Unknown', 'Found', 'NotFound')");
                    table.CheckConstraint("CK_UseCases_DemoResult", "[DemoResult] IN ('NotDemoed', 'Passed', 'Failed')");
                    table.CheckConstraint("CK_UseCases_DroppedHasChangeNote", "[TeamStatus] <> 'Dropped' OR [ChangeNote] IS NOT NULL");
                    table.CheckConstraint("CK_UseCases_TeamStatus", "[TeamStatus] IN ('NotStarted', 'InProgress', 'Completed', 'Dropped')");
                    table.CheckConstraint("CK_UseCases_TransactionCount", "[TransactionCount] >= 1");
                    table.ForeignKey(
                        name: "FK_UseCases_RegisteredFeatures_FeatureId",
                        column: x => x.FeatureId,
                        principalTable: "RegisteredFeatures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_UseCases_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AiClaimResults",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RunId = table.Column<int>(type: "int", nullable: false),
                    ClaimDefinitionId = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Confidence = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: true),
                    Rationale = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    EvidenceLocations = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsAiGenerated = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiClaimResults", x => x.Id);
                    table.CheckConstraint("CK_AiClaimResults_Confidence", "[Confidence] IS NULL OR CAST([Confidence] AS REAL) BETWEEN 0 AND 1");
                    table.CheckConstraint("CK_AiClaimResults_IsAiGenerated", "[IsAiGenerated] = 1");
                    table.ForeignKey(
                        name: "FK_AiClaimResults_AiAssessmentRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "AiAssessmentRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AiClaimResults_ClaimDefinitions_ClaimDefinitionId",
                        column: x => x.ClaimDefinitionId,
                        principalTable: "ClaimDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AiFindings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RunId = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    ClaimDefinitionId = table.Column<int>(type: "int", nullable: true),
                    FindingType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Evidence = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReviewedByUserId = table.Column<int>(type: "int", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsAiGenerated = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiFindings", x => x.Id);
                    table.CheckConstraint("CK_AiFindings_FindingType", "[FindingType] IN ('DocCodeInconsistency', 'Risk', 'Recommendation')");
                    table.CheckConstraint("CK_AiFindings_IsAiGenerated", "[IsAiGenerated] = 1");
                    table.CheckConstraint("CK_AiFindings_Review", "([Status] = 'Open' AND [ReviewedByUserId] IS NULL AND [ReviewedAt] IS NULL) OR ([Status] <> 'Open' AND [ReviewedByUserId] IS NOT NULL AND [ReviewedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_AiFindings_Sequence", "[Sequence] >= 1");
                    table.CheckConstraint("CK_AiFindings_Severity", "[Severity] IN ('Low', 'Medium', 'High')");
                    table.CheckConstraint("CK_AiFindings_Status", "[Status] IN ('Open', 'Confirmed', 'Dismissed')");
                    table.ForeignKey(
                        name: "FK_AiFindings_AiAssessmentRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "AiAssessmentRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AiFindings_ClaimDefinitions_ClaimDefinitionId",
                        column: x => x.ClaimDefinitionId,
                        principalTable: "ClaimDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AiFindings_Users_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ActionItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DecisionId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ClaimDefinitionId = table.Column<int>(type: "int", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    DueAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Response = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ResponseArtifactId = table.Column<int>(type: "int", nullable: true),
                    RespondedByUserId = table.Column<int>(type: "int", nullable: true),
                    RespondedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedByLecturerId = table.Column<int>(type: "int", nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerificationNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActionItems", x => x.Id);
                    table.CheckConstraint("CK_ActionItems_Priority", "[Priority] IN ('Mandatory', 'Recommended')");
                    table.CheckConstraint("CK_ActionItems_Status", "[Status] IN ('Open', 'Submitted', 'Verified', 'Rejected')");
                    table.CheckConstraint("CK_ActionItems_Verification", "[Status] NOT IN ('Verified', 'Rejected') OR ([VerifiedByLecturerId] IS NOT NULL AND [VerifiedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_ActionItems_VerificationNote", "[Status] <> 'Rejected' OR [VerificationNote] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ActionItems_ClaimDefinitions_ClaimDefinitionId",
                        column: x => x.ClaimDefinitionId,
                        principalTable: "ClaimDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ActionItems_Lecturers_VerifiedByLecturerId",
                        column: x => x.VerifiedByLecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ActionItems_MilestoneDecisions_DecisionId",
                        column: x => x.DecisionId,
                        principalTable: "MilestoneDecisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ActionItems_SubmissionArtifacts_ResponseArtifactId",
                        column: x => x.ResponseArtifactId,
                        principalTable: "SubmissionArtifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ActionItems_Users_RespondedByUserId",
                        column: x => x.RespondedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MetricValues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SnapshotId = table.Column<int>(type: "int", nullable: false),
                    MetricKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    Value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetricValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MetricValues_AnalyticsSnapshots_SnapshotId",
                        column: x => x.SnapshotId,
                        principalTable: "AnalyticsSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MetricValues_MetricDefinitions_MetricKey",
                        column: x => x.MetricKey,
                        principalTable: "MetricDefinitions",
                        principalColumn: "Key",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MetricValues_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RepoCommitFiles",
                columns: table => new
                {
                    RepositoryId = table.Column<int>(type: "int", nullable: false),
                    Sha = table.Column<string>(type: "nchar(40)", fixedLength: true, maxLength: 40, nullable: false),
                    Path = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepoCommitFiles", x => new { x.RepositoryId, x.Sha, x.Path });
                    table.ForeignKey(
                        name: "FK_RepoCommitFiles_RepoCommits_RepositoryId_Sha",
                        columns: x => new { x.RepositoryId, x.Sha },
                        principalTable: "RepoCommits",
                        principalColumns: new[] { "RepositoryId", "Sha" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRecords",
                columns: table => new
                {
                    ReviewSessionId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    IsPresent = table.Column<bool>(type: "bit", nullable: false),
                    AbsenceReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedByLecturerId = table.Column<int>(type: "int", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRecords", x => new { x.ReviewSessionId, x.StudentId });
                    table.CheckConstraint("CK_AttendanceRecords_AbsenceReason", "[IsPresent] = 0 OR [AbsenceReason] IS NULL");
                    table.ForeignKey(
                        name: "FK_AttendanceRecords_Lecturers_RecordedByLecturerId",
                        column: x => x.RecordedByLecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRecords_ReviewSessions_ReviewSessionId",
                        column: x => x.ReviewSessionId,
                        principalTable: "ReviewSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRecords_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DefenseScores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReviewSessionId = table.Column<int>(type: "int", nullable: false),
                    ScoredByUserId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    ScoreComponentId = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ScoredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DefenseScores", x => x.Id);
                    table.CheckConstraint("CK_DefenseScores_Score", "CAST([Score] AS REAL) >= 0");
                    table.ForeignKey(
                        name: "FK_DefenseScores_ReviewSessions_ReviewSessionId",
                        column: x => x.ReviewSessionId,
                        principalTable: "ReviewSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DefenseScores_ScoreComponents_ScoreComponentId",
                        column: x => x.ScoreComponentId,
                        principalTable: "ScoreComponents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DefenseScores_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DefenseScores_Users_ScoredByUserId",
                        column: x => x.ScoredByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DemoIssues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReviewSessionId = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    StepsToReproduce = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ScreenshotStorageKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    WorkflowId = table.Column<int>(type: "int", nullable: true),
                    RecordedByLecturerId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DemoIssues", x => x.Id);
                    table.CheckConstraint("CK_DemoIssues_Sequence", "[Sequence] >= 1");
                    table.CheckConstraint("CK_DemoIssues_Severity", "[Severity] IN ('Minor', 'LogicError', 'ShowStopper')");
                    table.ForeignKey(
                        name: "FK_DemoIssues_DemoWorkflows_WorkflowId",
                        column: x => x.WorkflowId,
                        principalTable: "DemoWorkflows",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DemoIssues_Lecturers_RecordedByLecturerId",
                        column: x => x.RecordedByLecturerId,
                        principalTable: "Lecturers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DemoIssues_ReviewSessions_ReviewSessionId",
                        column: x => x.ReviewSessionId,
                        principalTable: "ReviewSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SessionMinuteEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReviewSessionId = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    AuthorUserId = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastEditedByUserId = table.Column<int>(type: "int", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedByUserId = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<int>(type: "int", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionMinuteEntries", x => x.Id);
                    table.CheckConstraint("CK_SessionMinuteEntries_Deleted", "([DeletedAt] IS NULL AND [DeletedByUserId] IS NULL) OR ([DeletedAt] IS NOT NULL AND [DeletedByUserId] IS NOT NULL)");
                    table.CheckConstraint("CK_SessionMinuteEntries_Sequence", "[Sequence] >= 1");
                    table.ForeignKey(
                        name: "FK_SessionMinuteEntries_ReviewSessions_ReviewSessionId",
                        column: x => x.ReviewSessionId,
                        principalTable: "ReviewSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessionMinuteEntries_Users_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessionMinuteEntries_Users_DeletedByUserId",
                        column: x => x.DeletedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessionMinuteEntries_Users_LastEditedByUserId",
                        column: x => x.LastEditedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DemoWorkflowUseCases",
                columns: table => new
                {
                    WorkflowId = table.Column<int>(type: "int", nullable: false),
                    UseCaseId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DemoWorkflowUseCases", x => new { x.WorkflowId, x.UseCaseId });
                    table.ForeignKey(
                        name: "FK_DemoWorkflowUseCases_DemoWorkflows_WorkflowId",
                        column: x => x.WorkflowId,
                        principalTable: "DemoWorkflows",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DemoWorkflowUseCases_UseCases_UseCaseId",
                        column: x => x.UseCaseId,
                        principalTable: "UseCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RegistrationFormChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FormVersionId = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    ChangeType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ReasonActionItemId = table.Column<int>(type: "int", nullable: true),
                    Reference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrationFormChanges", x => x.Id);
                    table.CheckConstraint("CK_RegistrationFormChanges_ChangeType", "[ChangeType] IN ('Added', 'Modified', 'Deleted')");
                    table.CheckConstraint("CK_RegistrationFormChanges_HasReason", "[ReasonActionItemId] IS NOT NULL OR [Reference] IS NOT NULL");
                    table.CheckConstraint("CK_RegistrationFormChanges_Sequence", "[Sequence] >= 1");
                    table.ForeignKey(
                        name: "FK_RegistrationFormChanges_ActionItems_ReasonActionItemId",
                        column: x => x.ReasonActionItemId,
                        principalTable: "ActionItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegistrationFormChanges_RegistrationFormVersions_FormVersionId",
                        column: x => x.FormVersionId,
                        principalTable: "RegistrationFormVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "ArtifactTypes",
                columns: new[] { "Code", "CreatedAt", "IsActive", "Name", "SortOrder", "UpdatedAt" },
                values: new object[,]
                {
                    { "DemoScript", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Kịch bản demo", 10, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "DemoVideo", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Video demo", 13, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "Diagrams", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Sơ đồ thiết kế", 11, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "ProjectTracking", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Project tracking", 9, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "Report1", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Report 1 — Project Introduction", 2, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "Report2", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Report 2 — Project Management Plan", 3, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "Report3", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Report 3 — Software Requirement Specification", 4, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "Report4", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Report 4 — Software Design Description", 5, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "Report5", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Report 5 — Software Testing Documentation", 6, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "Report6", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Report 6 — Installation Guide", 7, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "Slide", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Slide trình bày", 1, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "SourcePackage", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Gói mã nguồn", 12, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "TestReport", new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc), true, "Báo cáo kiểm thử", 8, new DateTime(2026, 10, 23, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.InsertData(
                table: "DailySlotTemplates",
                columns: new[] { "SlotNumber", "EndTime", "IsActive", "StartTime" },
                values: new object[,]
                {
                    { (byte)1, new TimeOnly(9, 15, 0), true, new TimeOnly(7, 0, 0) },
                    { (byte)2, new TimeOnly(11, 45, 0), true, new TimeOnly(9, 30, 0) },
                    { (byte)3, new TimeOnly(14, 45, 0), true, new TimeOnly(12, 30, 0) },
                    { (byte)4, new TimeOnly(17, 15, 0), true, new TimeOnly(15, 0, 0) },
                    { (byte)5, new TimeOnly(20, 30, 0), true, new TimeOnly(18, 15, 0) }
                });

            migrationBuilder.InsertData(
                table: "MetricDefinitions",
                columns: new[] { "Key", "Description", "HigherIsBetter", "Name", "Provider", "Scope", "Unit" },
                values: new object[,]
                {
                    { "active_weeks", "Số tuần ISO khác nhau có ít nhất một commit không phải merge, tính từ commit đầu tiên tới mốc chụp. Nuôi nhận định TC2 và quy tắc cảnh báo sớm (FR-ANL-04).", true, "Số tuần có commit", "GitHub", "Team", "week" },
                    { "commit_share", "Số commit KHÔNG phải merge của sinh viên (ghép theo GitHub username) chia tổng số commit không phải merge của nhóm, × 100. Commit merge bị loại vì chúng không mang thay đổi của riêng ai (FR-ANL-03). Nuôi nhận định C4 và R2-05.", true, "Tỉ lệ commit của sinh viên", "GitHub", "Individual", "percent" },
                    { "commit_week_concentration", "Số commit không phải merge trong 3 tuần cuối trước mốc chụp, chia tổng số commit không phải merge của nhóm, × 100. Cao nghĩa là nhóm làm dồn cuối kỳ. Nuôi nhận định TC2.", false, "Tỉ lệ commit dồn vào ba tuần cuối", "GitHub", "Team", "percent" },
                    { "line_coverage", "Độ phủ dòng đọc từ báo cáo Cobertura XML mà CI của nhóm sinh ra, tại commit đã niêm phong. Chưa có nguồn phủ thì metric này không có giá trị (BR-34). Tham khảo cho nhận định TC5.", true, "Độ phủ dòng", "Coverage", "Team", "percent" },
                    { "owned_path_commit_share", "Số commit không phải merge của sinh viên chia tổng số commit không phải merge của nhóm, tính TRÊN TẬP commit chạm vào các mẫu glob mà chính sinh viên đó khai ở bảng đóng góp (FR-OBS-02), × 100. Khai mà để trống `ownedPaths` thì metric này không có giá trị. Nuôi nhận định A1.", true, "Tỉ lệ commit trong đường dẫn đã khai phụ trách", "GitHub", "Individual", "percent" },
                    { "pr_review_ratio", "Số pull request có ít nhất một review chia tổng số pull request đã đồng bộ, × 100. Nhóm không dùng pull request thì metric này không có giá trị, KHÔNG phải 0 — \"không dùng\" và \"dùng mà không ai review\" là hai việc khác nhau. Tham khảo cho nhận định TC2.", true, "Tỉ lệ pull request có review", "GitHub", "Team", "percent" }
                });

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Admin" },
                    { 2, "ProgramManager" },
                    { 3, "Lecturer" },
                    { 4, "Student" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActionItems_ClaimDefinitionId",
                table: "ActionItems",
                column: "ClaimDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_ActionItems_DecisionId_Priority_Status",
                table: "ActionItems",
                columns: new[] { "DecisionId", "Priority", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ActionItems_RespondedByUserId",
                table: "ActionItems",
                column: "RespondedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ActionItems_ResponseArtifactId",
                table: "ActionItems",
                column: "ResponseArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_ActionItems_VerifiedByLecturerId",
                table: "ActionItems",
                column: "VerifiedByLecturerId");

            migrationBuilder.CreateIndex(
                name: "UX_ActionItems_BusinessKey",
                table: "ActionItems",
                columns: new[] { "DecisionId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AiAssessmentRuns_SubmissionId_Status",
                table: "AiAssessmentRuns",
                columns: new[] { "SubmissionId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AiAssessmentRuns_TriggeredByUserId",
                table: "AiAssessmentRuns",
                column: "TriggeredByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_AiAssessmentRuns_BusinessKey",
                table: "AiAssessmentRuns",
                columns: new[] { "SubmissionId", "StartedAt" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AiClaimResults_ClaimDefinitionId",
                table: "AiClaimResults",
                column: "ClaimDefinitionId");

            migrationBuilder.CreateIndex(
                name: "UX_AiClaimResults_BusinessKey",
                table: "AiClaimResults",
                columns: new[] { "RunId", "ClaimDefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AiFindings_ClaimDefinitionId",
                table: "AiFindings",
                column: "ClaimDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_AiFindings_ReviewedByUserId",
                table: "AiFindings",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AiFindings_Status",
                table: "AiFindings",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_AiFindings_BusinessKey",
                table: "AiFindings",
                columns: new[] { "RunId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnalyticsSnapshots_SubmissionId",
                table: "AnalyticsSnapshots",
                column: "SubmissionId",
                filter: "[SubmissionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_AnalyticsSnapshots_RepositoryId_CommitSha_CollectedAt",
                table: "AnalyticsSnapshots",
                columns: new[] { "RepositoryId", "CommitSha", "CollectedAt" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentFrameworks_MilestoneType_Status_Version",
                table: "AssessmentFrameworks",
                columns: new[] { "MilestoneType", "Status", "Version" });

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentFrameworks_SupersedesFrameworkId",
                table: "AssessmentFrameworks",
                column: "SupersedesFrameworkId");

            migrationBuilder.CreateIndex(
                name: "UX_AssessmentFrameworks_Code_Version",
                table: "AssessmentFrameworks",
                columns: new[] { "Code", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentRounds_FrameworkId",
                table: "AssessmentRounds",
                column: "FrameworkId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentRounds_SourceRoundId",
                table: "AssessmentRounds",
                column: "SourceRoundId");

            migrationBuilder.CreateIndex(
                name: "UX_AssessmentRounds_TermId_Sequence",
                table: "AssessmentRounds",
                columns: new[] { "TermId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_RecordedByLecturerId",
                table: "AttendanceRecords",
                column: "RecordedByLecturerId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_StudentId",
                table: "AttendanceRecords",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Entity",
                table: "AuditLogs",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId_CreatedAt",
                table: "AuditLogs",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_ClaimDefinitions_FrameworkId_Code",
                table: "ClaimDefinitions",
                columns: new[] { "FrameworkId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClaimObservations_ClaimDefinitionId",
                table: "ClaimObservations",
                column: "ClaimDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimObservations_ConfirmedByLecturerId",
                table: "ClaimObservations",
                column: "ConfirmedByLecturerId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimObservations_RecordedByUserId",
                table: "ClaimObservations",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimObservations_RoundId",
                table: "ClaimObservations",
                column: "RoundId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimObservations_StudentId",
                table: "ClaimObservations",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimObservations_TeamId_RoundId",
                table: "ClaimObservations",
                columns: new[] { "TeamId", "RoundId" });

            migrationBuilder.CreateIndex(
                name: "UX_ClaimObservations_BusinessKey",
                table: "ClaimObservations",
                columns: new[] { "TeamId", "RoundId", "ClaimDefinitionId", "StudentId", "Source" },
                unique: true,
                filter: "[StudentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimResults_ClaimDefinitionId",
                table: "ClaimResults",
                column: "ClaimDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimResults_ResolvedByLecturerId",
                table: "ClaimResults",
                column: "ResolvedByLecturerId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimResults_RoundId",
                table: "ClaimResults",
                column: "RoundId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimResults_StudentId",
                table: "ClaimResults",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimResults_TeamId_RoundId",
                table: "ClaimResults",
                columns: new[] { "TeamId", "RoundId" });

            migrationBuilder.CreateIndex(
                name: "UX_ClaimResults_BusinessKey",
                table: "ClaimResults",
                columns: new[] { "TeamId", "RoundId", "ClaimDefinitionId", "StudentId" },
                unique: true,
                filter: "[StudentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ClaimStandardRefs_ClaimDefinitionId_Standard_Reference",
                table: "ClaimStandardRefs",
                columns: new[] { "ClaimDefinitionId", "Standard", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContributionDeclarations_RoundId",
                table: "ContributionDeclarations",
                column: "RoundId");

            migrationBuilder.CreateIndex(
                name: "IX_ContributionDeclarations_StudentId",
                table: "ContributionDeclarations",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_ContributionDeclarations_TeamId_RoundId_StudentId",
                table: "ContributionDeclarations",
                columns: new[] { "TeamId", "RoundId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_LecturerId",
                table: "CouncilMembers",
                column: "LecturerId");

            migrationBuilder.CreateIndex(
                name: "IX_Councils_ScheduleRunId",
                table: "Councils",
                column: "ScheduleRunId");

            migrationBuilder.CreateIndex(
                name: "UX_Councils_RoundId_Code",
                table: "Councils",
                columns: new[] { "RoundId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CouncilSlots_RoomId",
                table: "CouncilSlots",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "UX_CouncilSlots_CouncilId_TimeSlotId",
                table: "CouncilSlots",
                columns: new[] { "CouncilId", "TimeSlotId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_CouncilSlots_TimeSlotId_RoomId",
                table: "CouncilSlots",
                columns: new[] { "TimeSlotId", "RoomId" },
                unique: true,
                filter: "[RoomId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DecisionApprovals_LecturerId",
                table: "DecisionApprovals",
                column: "LecturerId");

            migrationBuilder.CreateIndex(
                name: "IX_DecisionStudentOutcomes_StudentId",
                table: "DecisionStudentOutcomes",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_DefenseScoreAggregates_ScoreComponentId",
                table: "DefenseScoreAggregates",
                column: "ScoreComponentId");

            migrationBuilder.CreateIndex(
                name: "IX_DefenseScoreAggregates_StudentId",
                table: "DefenseScoreAggregates",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_DefenseScoreAggregates_BusinessKey",
                table: "DefenseScoreAggregates",
                columns: new[] { "DecisionId", "StudentId", "ScoreComponentId" },
                unique: true,
                filter: "[StudentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DefenseScores_ReviewSessionId_ScoredByUserId",
                table: "DefenseScores",
                columns: new[] { "ReviewSessionId", "ScoredByUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_DefenseScores_ScoreComponentId",
                table: "DefenseScores",
                column: "ScoreComponentId");

            migrationBuilder.CreateIndex(
                name: "IX_DefenseScores_ScoredByUserId",
                table: "DefenseScores",
                column: "ScoredByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DefenseScores_StudentId",
                table: "DefenseScores",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_DefenseScores_BusinessKey",
                table: "DefenseScores",
                columns: new[] { "ReviewSessionId", "ScoredByUserId", "StudentId", "ScoreComponentId" },
                unique: true,
                filter: "[StudentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DemoIssues_RecordedByLecturerId",
                table: "DemoIssues",
                column: "RecordedByLecturerId");

            migrationBuilder.CreateIndex(
                name: "IX_DemoIssues_WorkflowId",
                table: "DemoIssues",
                column: "WorkflowId");

            migrationBuilder.CreateIndex(
                name: "UX_DemoIssues_ReviewSessionId_Sequence",
                table: "DemoIssues",
                columns: new[] { "ReviewSessionId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DemoWorkflows_PresenterStudentId",
                table: "DemoWorkflows",
                column: "PresenterStudentId");

            migrationBuilder.CreateIndex(
                name: "UX_DemoWorkflows_TeamId_Code",
                table: "DemoWorkflows",
                columns: new[] { "TeamId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DemoWorkflowUseCases_UseCaseId",
                table: "DemoWorkflowUseCases",
                column: "UseCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedReports_GeneratedByUserId",
                table: "GeneratedReports",
                column: "GeneratedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedReports_ReportType_CreatedAt",
                table: "GeneratedReports",
                columns: new[] { "ReportType", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedReports_RoundId",
                table: "GeneratedReports",
                column: "RoundId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedReports_TeamId",
                table: "GeneratedReports",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_ImportedByUserId",
                table: "ImportBatches",
                column: "ImportedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_TermId_CreatedAt",
                table: "ImportBatches",
                columns: new[] { "TermId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_LecturerAvailabilities_TimeSlotId",
                table: "LecturerAvailabilities",
                column: "TimeSlotId");

            migrationBuilder.CreateIndex(
                name: "UX_Lecturers_LecturerCode",
                table: "Lecturers",
                column: "LecturerCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MetricValues_MetricKey_StudentId",
                table: "MetricValues",
                columns: new[] { "MetricKey", "StudentId" });

            migrationBuilder.CreateIndex(
                name: "IX_MetricValues_StudentId",
                table: "MetricValues",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_MetricValues_SnapshotId_MetricKey_StudentId",
                table: "MetricValues",
                columns: new[] { "SnapshotId", "MetricKey", "StudentId" },
                unique: true,
                filter: "[StudentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneCarryOvers_CreatedByUserId",
                table: "MilestoneCarryOvers",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneCarryOvers_ResolvedByDecisionId",
                table: "MilestoneCarryOvers",
                column: "ResolvedByDecisionId");

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneCarryOvers_SourceDecisionId",
                table: "MilestoneCarryOvers",
                column: "SourceDecisionId");

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneCarryOvers_StudentId",
                table: "MilestoneCarryOvers",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneCarryOvers_TargetRoundId_Status",
                table: "MilestoneCarryOvers",
                columns: new[] { "TargetRoundId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneCarryOvers_TeamId",
                table: "MilestoneCarryOvers",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "UX_MilestoneCarryOvers_BusinessKey",
                table: "MilestoneCarryOvers",
                columns: new[] { "TargetRoundId", "TeamId", "StudentId", "ItemCode" },
                unique: true,
                filter: "[StudentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneDecisions_FrameworkId",
                table: "MilestoneDecisions",
                column: "FrameworkId");

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneDecisions_PreparedByLecturerId",
                table: "MilestoneDecisions",
                column: "PreparedByLecturerId");

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneDecisions_PublishedByLecturerId",
                table: "MilestoneDecisions",
                column: "PublishedByLecturerId");

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneDecisions_RoundId_Status",
                table: "MilestoneDecisions",
                columns: new[] { "RoundId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneDecisions_Status_RevisionDueAt",
                table: "MilestoneDecisions",
                columns: new[] { "Status", "RevisionDueAt" });

            migrationBuilder.CreateIndex(
                name: "UX_MilestoneDecisions_BusinessKey",
                table: "MilestoneDecisions",
                columns: new[] { "TeamId", "RoundId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_IsRead_CreatedAt",
                table: "Notifications",
                columns: new[] { "UserId", "IsRead", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_OgaComponents_TermId_ReportNo",
                table: "OgaComponents",
                columns: new[] { "TermId", "ReportNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OgaScores_EnteredByLecturerId",
                table: "OgaScores",
                column: "EnteredByLecturerId");

            migrationBuilder.CreateIndex(
                name: "IX_OgaScores_StudentId",
                table: "OgaScores",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_OgaScores_TeamId_StudentId_ReportNo",
                table: "OgaScores",
                columns: new[] { "TeamId", "StudentId", "ReportNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PasswordResetTokens_UserId_CreatedAt",
                table: "PasswordResetTokens",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_PasswordResetTokens_TokenHash",
                table: "PasswordResetTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrivacyNoticeAcknowledgements_NoticeVersion",
                table: "PrivacyNoticeAcknowledgements",
                column: "NoticeVersion");

            migrationBuilder.CreateIndex(
                name: "IX_PrivacyNoticeVersions_EffectiveAt",
                table: "PrivacyNoticeVersions",
                column: "EffectiveAt",
                filter: "[WithdrawnAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PrivacyNoticeVersions_PublishedByUserId",
                table: "PrivacyNoticeVersions",
                column: "PublishedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PrivacyNoticeVersions_WithdrawnByUserId",
                table: "PrivacyNoticeVersions",
                column: "WithdrawnByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_ReplacedByTokenId",
                table: "RefreshTokens",
                column: "ReplacedByTokenId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId_RevokedAt",
                table: "RefreshTokens",
                columns: new[] { "UserId", "RevokedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_RegisteredFeatures_FormVersionId_Code",
                table: "RegisteredFeatures",
                columns: new[] { "FormVersionId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationFormChanges_ReasonActionItemId",
                table: "RegistrationFormChanges",
                column: "ReasonActionItemId");

            migrationBuilder.CreateIndex(
                name: "UX_RegistrationFormChanges_FormVersionId_Sequence",
                table: "RegistrationFormChanges",
                columns: new[] { "FormVersionId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationFormVersions_ApprovedByLecturerId",
                table: "RegistrationFormVersions",
                column: "ApprovedByLecturerId");

            migrationBuilder.CreateIndex(
                name: "UX_RegistrationFormVersions_TeamId_Baseline",
                table: "RegistrationFormVersions",
                column: "TeamId",
                unique: true,
                filter: "[Status] = 'Baseline'");

            migrationBuilder.CreateIndex(
                name: "UX_RegistrationFormVersions_TeamId_Sequence",
                table: "RegistrationFormVersions",
                columns: new[] { "TeamId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_RegistrationFormVersions_TeamId_VersionLabel",
                table: "RegistrationFormVersions",
                columns: new[] { "TeamId", "VersionLabel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RepoCommits_RepositoryId_AuthorLogin",
                table: "RepoCommits",
                columns: new[] { "RepositoryId", "AuthorLogin" });

            migrationBuilder.CreateIndex(
                name: "IX_RepoCommits_RepositoryId_CommittedAt",
                table: "RepoCommits",
                columns: new[] { "RepositoryId", "CommittedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_RepoPullRequests_RepositoryId_CreatedAt",
                table: "RepoPullRequests",
                columns: new[] { "RepositoryId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ReviewSessions_TeamId",
                table: "ReviewSessions",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "UX_ReviewSessions_CouncilSlotId_Position",
                table: "ReviewSessions",
                columns: new[] { "CouncilSlotId", "Position" },
                unique: true,
                filter: "[Status] <> 'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "UX_ReviewSessions_RoundId_TeamId",
                table: "ReviewSessions",
                columns: new[] { "RoundId", "TeamId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Roles_Name",
                table: "Roles",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Rooms_Code",
                table: "Rooms",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RoundRequiredArtifactTypes_ArtifactTypeCode",
                table: "RoundRequiredArtifactTypes",
                column: "ArtifactTypeCode");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleRuns_TriggeredByUserId",
                table: "ScheduleRuns",
                column: "TriggeredByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_ScheduleRuns_RoundId_RunType_Applied",
                table: "ScheduleRuns",
                columns: new[] { "RoundId", "RunType" },
                unique: true,
                filter: "[IsApplied] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_ScoreComponents_FrameworkId_Code",
                table: "ScoreComponents",
                columns: new[] { "FrameworkId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SessionMinuteEntries_AuthorUserId",
                table: "SessionMinuteEntries",
                column: "AuthorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SessionMinuteEntries_DeletedByUserId",
                table: "SessionMinuteEntries",
                column: "DeletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SessionMinuteEntries_LastEditedByUserId",
                table: "SessionMinuteEntries",
                column: "LastEditedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SessionMinuteEntries_ReviewSessionId_Active",
                table: "SessionMinuteEntries",
                column: "ReviewSessionId",
                filter: "[DeletedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_SessionMinuteEntries_ReviewSessionId_Sequence",
                table: "SessionMinuteEntries",
                columns: new[] { "ReviewSessionId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Students_GitHubUsername",
                table: "Students",
                column: "GitHubUsername",
                unique: true,
                filter: "[GitHubUsername] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Students_StudentCode",
                table: "Students",
                column: "StudentCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionArtifacts_ArtifactTypeCode",
                table: "SubmissionArtifacts",
                column: "ArtifactTypeCode");

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionArtifacts_SubmissionId_CreatedAt",
                table: "SubmissionArtifacts",
                columns: new[] { "SubmissionId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionArtifacts_UploadedByStudentId",
                table: "SubmissionArtifacts",
                column: "UploadedByStudentId");

            migrationBuilder.CreateIndex(
                name: "UX_SubmissionArtifacts_SubmissionId_ArtifactTypeCode_Version",
                table: "SubmissionArtifacts",
                columns: new[] { "SubmissionId", "ArtifactTypeCode", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_FinalizedByStudentId",
                table: "Submissions",
                column: "FinalizedByStudentId");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_RoundId",
                table: "Submissions",
                column: "RoundId");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_Status_LockAt",
                table: "Submissions",
                columns: new[] { "Status", "LockAt" });

            migrationBuilder.CreateIndex(
                name: "UX_Submissions_TeamId_RoundId",
                table: "Submissions",
                columns: new[] { "TeamId", "RoundId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamAvailabilities_RegisteredByStudentId",
                table: "TeamAvailabilities",
                column: "RegisteredByStudentId");

            migrationBuilder.CreateIndex(
                name: "IX_TeamAvailabilities_TimeSlotId",
                table: "TeamAvailabilities",
                column: "TimeSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_TeamMembers_StudentId",
                table: "TeamMembers",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_TeamMembers_TeamId_Leader",
                table: "TeamMembers",
                column: "TeamId",
                unique: true,
                filter: "[IsLeader] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_TeamRepositories_RegisteredByStudentId",
                table: "TeamRepositories",
                column: "RegisteredByStudentId");

            migrationBuilder.CreateIndex(
                name: "UX_TeamRepositories_Provider_Owner_Name",
                table: "TeamRepositories",
                columns: new[] { "Provider", "Owner", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_TeamRepositories_TeamId_Active",
                table: "TeamRepositories",
                column: "TeamId",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Teams_ImportBatchId",
                table: "Teams",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "UX_Teams_TermId_ProjectCode",
                table: "Teams",
                columns: new[] { "TermId", "ProjectCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamSupervisors_LecturerId",
                table: "TeamSupervisors",
                column: "LecturerId");

            migrationBuilder.CreateIndex(
                name: "UX_TeamSupervisors_TeamId_Primary",
                table: "TeamSupervisors",
                column: "TeamId",
                unique: true,
                filter: "[IsPrimary] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_TermClones_ClonedByUserId",
                table: "TermClones",
                column: "ClonedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TermClones_SourceTermId",
                table: "TermClones",
                column: "SourceTermId");

            migrationBuilder.CreateIndex(
                name: "UX_TermClones_TargetTermId",
                table: "TermClones",
                column: "TargetTermId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Terms_Code",
                table: "Terms",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_TimeSlots_RoundId_StartAt",
                table: "TimeSlots",
                columns: new[] { "RoundId", "StartAt" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UseCases_FeatureId",
                table: "UseCases",
                column: "FeatureId");

            migrationBuilder.CreateIndex(
                name: "UX_UseCases_TeamId_Code",
                table: "UseCases",
                columns: new[] { "TeamId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_RoleId",
                table: "UserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "UX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Users_GoogleSubjectId",
                table: "Users",
                column: "GoogleSubjectId",
                unique: true,
                filter: "[GoogleSubjectId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiClaimResults");

            migrationBuilder.DropTable(
                name: "AiFindings");

            migrationBuilder.DropTable(
                name: "AttendanceRecords");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "ClaimObservations");

            migrationBuilder.DropTable(
                name: "ClaimResults");

            migrationBuilder.DropTable(
                name: "ClaimSources");

            migrationBuilder.DropTable(
                name: "ClaimStandardRefs");

            migrationBuilder.DropTable(
                name: "ContributionDeclarations");

            migrationBuilder.DropTable(
                name: "CouncilMembers");

            migrationBuilder.DropTable(
                name: "DailySlotTemplates");

            migrationBuilder.DropTable(
                name: "DecisionApprovals");

            migrationBuilder.DropTable(
                name: "DecisionStudentOutcomes");

            migrationBuilder.DropTable(
                name: "DefenseScoreAggregates");

            migrationBuilder.DropTable(
                name: "DefenseScores");

            migrationBuilder.DropTable(
                name: "DemoIssues");

            migrationBuilder.DropTable(
                name: "DemoWorkflowUseCases");

            migrationBuilder.DropTable(
                name: "GeneratedReports");

            migrationBuilder.DropTable(
                name: "LecturerAvailabilities");

            migrationBuilder.DropTable(
                name: "MetricValues");

            migrationBuilder.DropTable(
                name: "MilestoneCarryOvers");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "OgaComponents");

            migrationBuilder.DropTable(
                name: "OgaScores");

            migrationBuilder.DropTable(
                name: "PasswordResetTokens");

            migrationBuilder.DropTable(
                name: "PrivacyNoticeAcknowledgements");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropTable(
                name: "RegistrationFormChanges");

            migrationBuilder.DropTable(
                name: "RepoCommitFiles");

            migrationBuilder.DropTable(
                name: "RepoPullRequests");

            migrationBuilder.DropTable(
                name: "RoundCouncilRoles");

            migrationBuilder.DropTable(
                name: "RoundRequiredArtifactTypes");

            migrationBuilder.DropTable(
                name: "SessionMinuteEntries");

            migrationBuilder.DropTable(
                name: "SystemSettings");

            migrationBuilder.DropTable(
                name: "TeamAvailabilities");

            migrationBuilder.DropTable(
                name: "TeamMembers");

            migrationBuilder.DropTable(
                name: "TeamSupervisors");

            migrationBuilder.DropTable(
                name: "TermClones");

            migrationBuilder.DropTable(
                name: "UserRoles");

            migrationBuilder.DropTable(
                name: "AiAssessmentRuns");

            migrationBuilder.DropTable(
                name: "ScoreComponents");

            migrationBuilder.DropTable(
                name: "DemoWorkflows");

            migrationBuilder.DropTable(
                name: "UseCases");

            migrationBuilder.DropTable(
                name: "AnalyticsSnapshots");

            migrationBuilder.DropTable(
                name: "MetricDefinitions");

            migrationBuilder.DropTable(
                name: "PrivacyNoticeVersions");

            migrationBuilder.DropTable(
                name: "ActionItems");

            migrationBuilder.DropTable(
                name: "RepoCommits");

            migrationBuilder.DropTable(
                name: "ReviewSessions");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "RegisteredFeatures");

            migrationBuilder.DropTable(
                name: "ClaimDefinitions");

            migrationBuilder.DropTable(
                name: "MilestoneDecisions");

            migrationBuilder.DropTable(
                name: "SubmissionArtifacts");

            migrationBuilder.DropTable(
                name: "TeamRepositories");

            migrationBuilder.DropTable(
                name: "CouncilSlots");

            migrationBuilder.DropTable(
                name: "RegistrationFormVersions");

            migrationBuilder.DropTable(
                name: "ArtifactTypes");

            migrationBuilder.DropTable(
                name: "Submissions");

            migrationBuilder.DropTable(
                name: "Councils");

            migrationBuilder.DropTable(
                name: "Rooms");

            migrationBuilder.DropTable(
                name: "TimeSlots");

            migrationBuilder.DropTable(
                name: "Lecturers");

            migrationBuilder.DropTable(
                name: "Students");

            migrationBuilder.DropTable(
                name: "Teams");

            migrationBuilder.DropTable(
                name: "ScheduleRuns");

            migrationBuilder.DropTable(
                name: "ImportBatches");

            migrationBuilder.DropTable(
                name: "AssessmentRounds");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "AssessmentFrameworks");

            migrationBuilder.DropTable(
                name: "Terms");
        }
    }
}
