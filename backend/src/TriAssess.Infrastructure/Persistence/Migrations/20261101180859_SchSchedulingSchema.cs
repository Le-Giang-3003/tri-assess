using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SchSchedulingSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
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
                name: "IX_LecturerAvailabilities_TimeSlotId",
                table: "LecturerAvailabilities",
                column: "TimeSlotId");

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
                name: "UX_Rooms_Code",
                table: "Rooms",
                column: "Code",
                unique: true);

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
                name: "UX_TimeSlots_RoundId_StartAt",
                table: "TimeSlots",
                columns: new[] { "RoundId", "StartAt" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CouncilMembers");

            migrationBuilder.DropTable(
                name: "DailySlotTemplates");

            migrationBuilder.DropTable(
                name: "LecturerAvailabilities");

            migrationBuilder.DropTable(
                name: "ReviewSessions");

            migrationBuilder.DropTable(
                name: "Submissions");

            migrationBuilder.DropTable(
                name: "TeamAvailabilities");

            migrationBuilder.DropTable(
                name: "CouncilSlots");

            migrationBuilder.DropTable(
                name: "Councils");

            migrationBuilder.DropTable(
                name: "Rooms");

            migrationBuilder.DropTable(
                name: "TimeSlots");

            migrationBuilder.DropTable(
                name: "ScheduleRuns");
        }
    }
}
