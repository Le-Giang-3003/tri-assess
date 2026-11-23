using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AnlAnalyticsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MetricValues");

            migrationBuilder.DropTable(
                name: "RepoCommitFiles");

            migrationBuilder.DropTable(
                name: "RepoPullRequests");

            migrationBuilder.DropTable(
                name: "AnalyticsSnapshots");

            migrationBuilder.DropTable(
                name: "MetricDefinitions");

            migrationBuilder.DropTable(
                name: "RepoCommits");
        }
    }
}
