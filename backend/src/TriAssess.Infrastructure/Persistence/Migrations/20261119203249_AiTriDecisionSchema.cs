using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AiTriDecisionSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActionItems");

            migrationBuilder.DropTable(
                name: "AiClaimResults");

            migrationBuilder.DropTable(
                name: "AiFindings");

            migrationBuilder.DropTable(
                name: "ClaimResults");

            migrationBuilder.DropTable(
                name: "DecisionApprovals");

            migrationBuilder.DropTable(
                name: "DecisionStudentOutcomes");

            migrationBuilder.DropTable(
                name: "DefenseScoreAggregates");

            migrationBuilder.DropTable(
                name: "DefenseScores");

            migrationBuilder.DropTable(
                name: "MilestoneCarryOvers");

            migrationBuilder.DropTable(
                name: "AiAssessmentRuns");

            migrationBuilder.DropTable(
                name: "MilestoneDecisions");
        }
    }
}
