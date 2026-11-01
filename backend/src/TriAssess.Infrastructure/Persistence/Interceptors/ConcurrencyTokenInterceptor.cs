using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TriAssess.Domain.Common;

namespace TriAssess.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Tăng <see cref="IVersioned.RowVersion"/> ở mỗi lần ghi, để handler không phải gán tay — và
/// không thể quên.
/// </summary>
/// <remarks>
/// <para>
/// EF so khớp concurrency token bằng cách đưa giá trị GỐC (<c>OriginalValue</c>) vào <c>WHERE</c>
/// của lệnh <c>UPDATE</c>. Interceptor này chỉ sửa <c>CurrentValue</c>, nên câu lệnh thành
/// <c>UPDATE … SET RowVersion = @old + 1 WHERE Id = @id AND RowVersion = @old</c> — đúng ngữ nghĩa
/// lạc quan, và hoạt động giống nhau trên SQL Server lẫn SQLite (xem <see cref="IVersioned"/> để
/// biết vì sao điều đó quan trọng).
/// </para>
/// <para>
/// Đặt sau <c>AuditableEntityInterceptor</c> trong danh sách đăng ký không quan trọng: hai
/// interceptor chạm hai tập cột rời nhau.
/// </para>
/// </remarks>
public sealed class ConcurrencyTokenInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        Bump(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Bump(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Bump(DbContext? context)
    {
        if (context is null) return;

        foreach (EntityEntry<IVersioned> entry in context.ChangeTracker.Entries<IVersioned>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.RowVersion = 1;
            }
            else if (entry.State == EntityState.Modified)
            {
                // Lấy từ OriginalValue chứ không từ entity: nếu handler đã chạm vào thuộc tính
                // (hoặc một lần lưu trước đó trong cùng context đã tăng nó), giá trị trên entity
                // không còn là giá trị đang có trong database.
                var original = entry.Property(e => e.RowVersion).OriginalValue;
                entry.Entity.RowVersion = original + 1;
            }
        }
    }
}
