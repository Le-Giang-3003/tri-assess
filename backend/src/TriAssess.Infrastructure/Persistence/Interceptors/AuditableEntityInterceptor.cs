using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Common;

namespace TriAssess.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Tự điền <c>CreatedAt</c> và <c>UpdatedAt</c> cho mọi entity đánh dấu
/// <see cref="IAuditable"/>, để handler không phải gán tay ở từng chỗ.
/// </summary>
public sealed class AuditableEntityInterceptor(IDateTimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        Stamp(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Stamp(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Stamp(DbContext? context)
    {
        if (context is null) return;

        var now = clock.UtcNow;

        foreach (EntityEntry<IAuditable> entry in context.ChangeTracker.Entries<IAuditable>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;

                // Không cho sửa CreatedAt về sau, kể cả do lỗi lập trình.
                entry.Property(e => e.CreatedAt).IsModified = false;
            }
        }
    }
}
