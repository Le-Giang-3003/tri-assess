using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TriAssess.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// NFR-06 · Đánh dấu <c>Users.FailedLoginCount</c> và <c>Users.LockoutEndAt</c> là concurrency
    /// token, để các lần đăng nhập sai gửi song song không ghi đè mất nhau. RỖNG có chủ ý:
    /// concurrency token chỉ đổi câu UPDATE mà EF sinh ra, không đổi schema — migration này tồn tại
    /// để model snapshot khớp với model.
    /// </summary>
    public partial class UserLoginCountersConcurrencyTokens : Migration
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
