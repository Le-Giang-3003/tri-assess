using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace TriAssess.Infrastructure.Persistence;

/// <summary>
/// Nhận ra một <see cref="DbUpdateException"/> thực chất là VI PHẠM UNIQUE INDEX.
/// </summary>
/// <remarks>
/// <para>
/// Vì sao cần: CLAUDE.md §2.5 nói thao tác <i>kiểm rồi ghi</i> phải chọn cơ chế RẺ NHẤT mà vẫn
/// đúng, và với "mã kỳ chưa ai dùng" hay "mã đề tài chưa ai dùng" thì cơ chế đó là unique index.
/// Hệ quả: handler kiểm trước để có thông điệp tử tế, nhưng hai request SONG SONG vẫn cùng vượt
/// qua lần kiểm đó và một bên bị database từ chối. Nếu không nhận ra lỗi đó thì người gọi nhận
/// <c>500 INTERNAL_ERROR</c> — sai, vì đây đúng là xung đột đồng thời mà thử lại là xong.
/// </para>
/// <para>
/// Đặt ở Infrastructure vì nó là kiến thức về PROVIDER. Hai provider được nhận: SQL Server
/// (production) và SQLite (test tích hợp). SQLite được nhận qua tên kiểu và thông điệp thay vì
/// tham chiếu package, để Infrastructure không phải phụ thuộc provider chỉ dùng trong test.
/// </para>
/// </remarks>
public static class UniqueConstraintClassifier
{
    /// <summary>SQL Server: 2627 là ràng buộc UNIQUE / PRIMARY KEY, 2601 là unique index.</summary>
    private static readonly int[] SqlServerUniqueViolationNumbers = [2601, 2627];

    /// <summary>Có phải vi phạm unique index không (duyệt cả chuỗi <c>InnerException</c>).</summary>
    public static bool IsUniqueViolation(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sql && SqlServerUniqueViolationNumbers.Contains(sql.Number))
            {
                return true;
            }

            // SqliteException. Không so theo kiểu vì Infrastructure không tham chiếu provider SQLite;
            // thông điệp của SQLite cho trường hợp này là ổn định: "UNIQUE constraint failed: ...".
            if (current.GetType().Name == "SqliteException"
                && current.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
