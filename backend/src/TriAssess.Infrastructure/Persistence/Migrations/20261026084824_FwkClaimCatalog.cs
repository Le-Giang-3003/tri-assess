using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FwkClaimCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.CreateIndex(
                name: "UX_ClaimDefinitions_FrameworkId_Code",
                table: "ClaimDefinitions",
                columns: new[] { "FrameworkId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ClaimStandardRefs_ClaimDefinitionId_Standard_Reference",
                table: "ClaimStandardRefs",
                columns: new[] { "ClaimDefinitionId", "Standard", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ScoreComponents_FrameworkId_Code",
                table: "ScoreComponents",
                columns: new[] { "FrameworkId", "Code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClaimSources");

            migrationBuilder.DropTable(
                name: "ClaimStandardRefs");

            migrationBuilder.DropTable(
                name: "ScoreComponents");

            migrationBuilder.DropTable(
                name: "ClaimDefinitions");
        }
    }
}
