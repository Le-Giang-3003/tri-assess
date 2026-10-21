using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// FR-AUTH-02 · Đánh dấu <c>RefreshTokens.RevokedAt</c> là concurrency token. RỖNG có chủ ý:
    /// concurrency token chỉ đổi câu UPDATE mà EF sinh ra, không đổi schema — migration này tồn tại
    /// để model snapshot khớp với model.
    /// </summary>
    public partial class RefreshTokenRevokedAtConcurrencyToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
