using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UseCaseAndObservationProvenanceForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_UseCases_AiRunId",
                table: "UseCases",
                column: "AiRunId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimObservations_AiRunId",
                table: "ClaimObservations",
                column: "AiRunId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimObservations_SnapshotId",
                table: "ClaimObservations",
                column: "SnapshotId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClaimObservations_AiAssessmentRuns_AiRunId",
                table: "ClaimObservations",
                column: "AiRunId",
                principalTable: "AiAssessmentRuns",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ClaimObservations_AnalyticsSnapshots_SnapshotId",
                table: "ClaimObservations",
                column: "SnapshotId",
                principalTable: "AnalyticsSnapshots",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_UseCases_AiAssessmentRuns_AiRunId",
                table: "UseCases",
                column: "AiRunId",
                principalTable: "AiAssessmentRuns",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClaimObservations_AiAssessmentRuns_AiRunId",
                table: "ClaimObservations");

            migrationBuilder.DropForeignKey(
                name: "FK_ClaimObservations_AnalyticsSnapshots_SnapshotId",
                table: "ClaimObservations");

            migrationBuilder.DropForeignKey(
                name: "FK_UseCases_AiAssessmentRuns_AiRunId",
                table: "UseCases");

            migrationBuilder.DropIndex(
                name: "IX_UseCases_AiRunId",
                table: "UseCases");

            migrationBuilder.DropIndex(
                name: "IX_ClaimObservations_AiRunId",
                table: "ClaimObservations");

            migrationBuilder.DropIndex(
                name: "IX_ClaimObservations_SnapshotId",
                table: "ClaimObservations");
        }
    }
}
