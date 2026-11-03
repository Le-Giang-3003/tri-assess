using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// FR-USR-05 (SRS 1.2) · Thêm <c>PrivacyNoticeVersions</c> để lưu MỌI phiên bản thông báo, và đổi
    /// <c>PrivacyNoticeAcknowledgements.NoticeVersion</c> sang <c>int</c> có FK trỏ vào nó — Database
    /// Design v3.8 §12.4, §12.5.
    /// </summary>
    public partial class PrivacyNoticeVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ACID tradeoff: XOÁ bản xác nhận và ba khoá privacy.* cũ thay vì chuyển đổi chúng — đổi
            // lấy một lược đồ sạch (NoticeVersion là int có FK). Chấp nhận được vì hệ thống CHƯA deploy
            // ở môi trường nào ngoài máy dev: dữ liệu bị xoá chỉ là bản nháp "0.1-draft" của seeder.
            // Bù: DatabaseSeeder tạo lại phiên bản 1 lúc khởi động, người dùng xác nhận lại một lần.
            // Sau khi đã deploy thật thì KHÔNG được viết migration kiểu này.
            migrationBuilder.Sql("DELETE FROM [PrivacyNoticeAcknowledgements];");
            migrationBuilder.Sql("DELETE FROM [SystemSettings] WHERE [Key] LIKE 'privacy.%';");

            // SQL Server không cho ALTER COLUMN một cột thuộc khoá chính: bỏ PK, đổi kiểu, tạo lại.
            migrationBuilder.DropPrimaryKey(
                name: "PK_PrivacyNoticeAcknowledgements",
                table: "PrivacyNoticeAcknowledgements");

            migrationBuilder.AlterColumn<int>(
                name: "NoticeVersion",
                table: "PrivacyNoticeAcknowledgements",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AddPrimaryKey(
                name: "PK_PrivacyNoticeAcknowledgements",
                table: "PrivacyNoticeAcknowledgements",
                columns: new[] { "UserId", "NoticeVersion" });

            migrationBuilder.CreateTable(
                name: "PrivacyNoticeVersions",
                columns: table => new
                {
                    Version = table.Column<int>(type: "int", nullable: false),
                    DataCollected = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Purposes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Retention = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    LlmDisclosure = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Contact = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ContentMarkdown = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EffectiveAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PublishedByUserId = table.Column<int>(type: "int", nullable: true),
                    WithdrawnAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WithdrawnByUserId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrivacyNoticeVersions", x => x.Version);
                    table.CheckConstraint("CK_PrivacyNoticeVersions_Withdrawn", "([WithdrawnAt] IS NULL AND [WithdrawnByUserId] IS NULL) OR ([WithdrawnAt] IS NOT NULL AND [WithdrawnByUserId] IS NOT NULL)");
                    table.CheckConstraint("CK_PrivacyNoticeVersions_WithdrawnBeforeEffective", "[WithdrawnAt] IS NULL OR [WithdrawnAt] < [EffectiveAt]");
                    table.ForeignKey(
                        name: "FK_PrivacyNoticeVersions_Users_PublishedByUserId",
                        column: x => x.PublishedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrivacyNoticeVersions_Users_WithdrawnByUserId",
                        column: x => x.WithdrawnByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrivacyNoticeAcknowledgements_NoticeVersion",
                table: "PrivacyNoticeAcknowledgements",
                column: "NoticeVersion");

            migrationBuilder.CreateIndex(
                name: "IX_PrivacyNoticeVersions_EffectiveAt",
                table: "PrivacyNoticeVersions",
                column: "EffectiveAt",
                filter: "[WithdrawnAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PrivacyNoticeVersions_PublishedByUserId",
                table: "PrivacyNoticeVersions",
                column: "PublishedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PrivacyNoticeVersions_WithdrawnByUserId",
                table: "PrivacyNoticeVersions",
                column: "WithdrawnByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_PrivacyNoticeAcknowledgements_PrivacyNoticeVersions_NoticeVersion",
                table: "PrivacyNoticeAcknowledgements",
                column: "NoticeVersion",
                principalTable: "PrivacyNoticeVersions",
                principalColumn: "Version",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PrivacyNoticeAcknowledgements_PrivacyNoticeVersions_NoticeVersion",
                table: "PrivacyNoticeAcknowledgements");

            migrationBuilder.DropTable(
                name: "PrivacyNoticeVersions");

            migrationBuilder.DropIndex(
                name: "IX_PrivacyNoticeAcknowledgements_NoticeVersion",
                table: "PrivacyNoticeAcknowledgements");

            migrationBuilder.Sql("DELETE FROM [PrivacyNoticeAcknowledgements];");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PrivacyNoticeAcknowledgements",
                table: "PrivacyNoticeAcknowledgements");

            migrationBuilder.AlterColumn<string>(
                name: "NoticeVersion",
                table: "PrivacyNoticeAcknowledgements",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PrivacyNoticeAcknowledgements",
                table: "PrivacyNoticeAcknowledgements",
                columns: new[] { "UserId", "NoticeVersion" });
        }
    }
}
