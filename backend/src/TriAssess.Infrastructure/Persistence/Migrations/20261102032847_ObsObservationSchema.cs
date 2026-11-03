using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ObsObservationSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_RecordedByLecturerId",
                table: "AttendanceRecords",
                column: "RecordedByLecturerId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_StudentId",
                table: "AttendanceRecords",
                column: "StudentId");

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttendanceRecords");

            migrationBuilder.DropTable(
                name: "ClaimObservations");

            migrationBuilder.DropTable(
                name: "ContributionDeclarations");

            migrationBuilder.DropTable(
                name: "DemoIssues");

            migrationBuilder.DropTable(
                name: "SessionMinuteEntries");
        }
    }
}
