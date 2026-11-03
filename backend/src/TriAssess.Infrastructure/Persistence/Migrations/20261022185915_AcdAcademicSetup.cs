using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AcdAcademicSetup : Migration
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
                name: "IX_ImportBatches_ImportedByUserId",
                table: "ImportBatches",
                column: "ImportedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_TermId_CreatedAt",
                table: "ImportBatches",
                columns: new[] { "TermId", "CreatedAt" });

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
                name: "IX_RoundRequiredArtifactTypes_ArtifactTypeCode",
                table: "RoundRequiredArtifactTypes",
                column: "ArtifactTypeCode");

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OgaComponents");

            migrationBuilder.DropTable(
                name: "OgaScores");

            migrationBuilder.DropTable(
                name: "RoundCouncilRoles");

            migrationBuilder.DropTable(
                name: "RoundRequiredArtifactTypes");

            migrationBuilder.DropTable(
                name: "TeamMembers");

            migrationBuilder.DropTable(
                name: "TeamSupervisors");

            migrationBuilder.DropTable(
                name: "TermClones");

            migrationBuilder.DropTable(
                name: "ArtifactTypes");

            migrationBuilder.DropTable(
                name: "AssessmentRounds");

            migrationBuilder.DropTable(
                name: "Teams");

            migrationBuilder.DropTable(
                name: "AssessmentFrameworks");

            migrationBuilder.DropTable(
                name: "ImportBatches");

            migrationBuilder.DropTable(
                name: "Terms");
        }
    }
}
