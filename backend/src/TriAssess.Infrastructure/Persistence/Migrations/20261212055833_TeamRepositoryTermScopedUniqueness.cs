using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TeamRepositoryTermScopedUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_TeamRepositories_Provider_Owner_Name",
                table: "TeamRepositories");

            migrationBuilder.AddColumn<int>(
                name: "TermId",
                table: "TeamRepositories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Điền kỳ cho các dòng đã có TRƯỚC khi dựng khoá ngoại: cột mới mặc định 0, mà không
            // có kỳ nào mang Id 0 nên AddForeignKey sẽ đỏ ngay trên database đang có dữ liệu.
            migrationBuilder.Sql(
                """
                UPDATE r
                SET r.TermId = t.TermId
                FROM TeamRepositories r
                INNER JOIN Teams t ON t.Id = r.TeamId;
                """);

            migrationBuilder.CreateIndex(
                name: "UX_TeamRepositories_Term_Provider_Owner_Name",
                table: "TeamRepositories",
                columns: new[] { "TermId", "Provider", "Owner", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_TeamRepositories_Terms_TermId",
                table: "TeamRepositories",
                column: "TermId",
                principalTable: "Terms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TeamRepositories_Terms_TermId",
                table: "TeamRepositories");

            migrationBuilder.DropIndex(
                name: "UX_TeamRepositories_Term_Provider_Owner_Name",
                table: "TeamRepositories");

            migrationBuilder.DropColumn(
                name: "TermId",
                table: "TeamRepositories");

            migrationBuilder.CreateIndex(
                name: "UX_TeamRepositories_Provider_Owner_Name",
                table: "TeamRepositories",
                columns: new[] { "Provider", "Owner", "Name" },
                unique: true);
        }
    }
}
