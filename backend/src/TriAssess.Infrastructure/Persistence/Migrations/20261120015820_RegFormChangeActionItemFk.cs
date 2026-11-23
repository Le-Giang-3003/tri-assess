using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RegFormChangeActionItemFk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_RegistrationFormChanges_ReasonActionItemId",
                table: "RegistrationFormChanges",
                column: "ReasonActionItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_RegistrationFormChanges_ActionItems_ReasonActionItemId",
                table: "RegistrationFormChanges",
                column: "ReasonActionItemId",
                principalTable: "ActionItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RegistrationFormChanges_ActionItems_ReasonActionItemId",
                table: "RegistrationFormChanges");

            migrationBuilder.DropIndex(
                name: "IX_RegistrationFormChanges_ReasonActionItemId",
                table: "RegistrationFormChanges");
        }
    }
}
