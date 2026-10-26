using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RegScopeAndTraceability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
                        name: "FK_RegistrationFormChanges_RegistrationFormVersions_FormVersionId",
                        column: x => x.FormVersionId,
                        principalTable: "RegistrationFormVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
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
                name: "UX_RegisteredFeatures_FormVersionId_Code",
                table: "RegisteredFeatures",
                columns: new[] { "FormVersionId", "Code" },
                unique: true);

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
                name: "IX_UseCases_FeatureId",
                table: "UseCases",
                column: "FeatureId");

            migrationBuilder.CreateIndex(
                name: "UX_UseCases_TeamId_Code",
                table: "UseCases",
                columns: new[] { "TeamId", "Code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DemoWorkflowUseCases");

            migrationBuilder.DropTable(
                name: "RegistrationFormChanges");

            migrationBuilder.DropTable(
                name: "DemoWorkflows");

            migrationBuilder.DropTable(
                name: "UseCases");

            migrationBuilder.DropTable(
                name: "RegisteredFeatures");

            migrationBuilder.DropTable(
                name: "RegistrationFormVersions");
        }
    }
}
