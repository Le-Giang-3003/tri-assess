using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EvdEvidenceSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SubmissionArtifacts");

            migrationBuilder.DropTable(
                name: "TeamRepositories");
        }
    }
}
