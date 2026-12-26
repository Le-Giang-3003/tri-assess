using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Ghi MỌI thay đổi trên bảng nghiệp vụ vào <c>AuditLogs</c> (NFR-13).
/// </summary>
/// <remarks>
/// <para>
/// Một cơ chế duy nhất thay cho các bảng <c>*_History</c>. Hệ quả quan trọng: có đường ghi dữ
/// liệu nào đi vòng qua interceptor này — raw SQL, <c>ExecuteUpdate</c>, bulk copy — là đã làm
/// sai NFR-13, vì thay đổi đó sẽ không có dấu vết.
/// </para>
/// <para>
/// Bảng KỸ THUẬT bị loại khỏi audit: <c>AuditLogs</c> (tự ghi chính nó là vòng lặp),
/// <c>RefreshTokens</c> và <c>PasswordResetTokens</c> (mỗi lần refresh sẽ sinh hai dòng log vô
/// nghĩa, và chúng chứa hash của token).
/// </para>
/// <para>
/// Cột chứa bí mật bị loại khỏi <c>OldValues</c> / <c>NewValues</c>: hash mật khẩu không bao giờ
/// được chép sang bảng khác.
/// </para>
/// </remarks>
public sealed class AuditLogInterceptor(IDateTimeProvider clock, ICurrentUser currentUser)
    : SaveChangesInterceptor
{
    /// <summary>Bảng kỹ thuật không ghi audit — xem phần ghi chú của lớp.</summary>
    private static readonly HashSet<string> ExcludedEntities =
    [
        nameof(AuditLog),
        "RefreshToken",
        "PasswordResetToken",
    ];

    /// <summary>Cột không bao giờ được chép vào audit log.</summary>
    private static readonly HashSet<string> RedactedProperties =
    [
        "PasswordHash",
        "TokenHash",
    ];

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            WriteAuditEntries(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        if (eventData.Context is not null)
        {
            WriteAuditEntries(eventData.Context);
        }

        return base.SavingChanges(eventData, result);
    }

    private void WriteAuditEntries(DbContext context)
    {
        var now = clock.UtcNow;
        var userId = currentUser.UserId;
        var ipAddress = currentUser.IpAddress;

        // Chụp danh sách trước khi thêm log, vì thêm vào ChangeTracker trong lúc duyệt nó
        // sẽ ném InvalidOperationException.
        var auditable = context.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Where(e => !ExcludedEntities.Contains(e.Metadata.ClrType.Name))
            .ToList();

        if (auditable.Count == 0) return;

        var logs = new List<AuditLog>(auditable.Count);

        foreach (var entry in auditable)
        {
            var (oldValues, newValues) = Capture(entry);

            // Entity Modified mà không có cột nghiệp vụ nào đổi (ví dụ chỉ UpdatedAt) vẫn được
            // ghi: NFR-13 nói "mọi thay đổi", và việc biết ai chạm vào bản ghi lúc nào là có ích.
            logs.Add(new AuditLog
            {
                UserId = userId,
                Action = entry.State switch
                {
                    EntityState.Added => AuditActions.Create,
                    EntityState.Deleted => AuditActions.Delete,
                    _ => AuditActions.Update,
                },
                EntityType = entry.Metadata.ClrType.Name,
                EntityId = DescribePrimaryKey(entry),
                OldValues = oldValues,
                NewValues = newValues,
                IpAddress = ipAddress,
                CreatedAt = now,
            });
        }

        context.Set<AuditLog>().AddRange(logs);
    }

    /// <summary>
    /// Chỉ chụp những cột THỰC SỰ đổi, để audit log không phình ra vì chép lại cả bản ghi.
    /// </summary>
    private static (string? OldValues, string? NewValues) Capture(EntityEntry entry)
    {
        var oldValues = new Dictionary<string, object?>();
        var newValues = new Dictionary<string, object?>();

        foreach (var property in entry.Properties)
        {
            var name = property.Metadata.Name;
            if (RedactedProperties.Contains(name)) continue;

            switch (entry.State)
            {
                case EntityState.Added:
                    newValues[name] = property.CurrentValue;
                    break;

                case EntityState.Deleted:
                    oldValues[name] = property.OriginalValue;
                    break;

                case EntityState.Modified when property.IsModified:
                    oldValues[name] = property.OriginalValue;
                    newValues[name] = property.CurrentValue;
                    break;
            }
        }

        return (Serialize(oldValues), Serialize(newValues));
    }

    private static string? Serialize(Dictionary<string, object?> values) =>
        values.Count == 0 ? null : JsonSerializer.Serialize(values);

    /// <summary>
    /// Khoá chính dưới dạng chuỗi. Khoá phức hợp được nối bằng <c>|</c> — đây là lý do cột
    /// <c>EntityId</c> là chuỗi chứ không phải <c>int</c>. Khoá dài hơn cột thì cả lần lưu nghiệp vụ hỏng;
    /// <c>AuditLogEntityIdLengthTests</c> chặn trước điều đó.
    /// </summary>
    private static string DescribePrimaryKey(EntityEntry entry)
    {
        var keyProperties = entry.Metadata.FindPrimaryKey()?.Properties;
        if (keyProperties is null || keyProperties.Count == 0) return string.Empty;

        var parts = keyProperties
            .Select(p => entry.Property(p.Name).CurrentValue?.ToString() ?? string.Empty);

        return string.Join('|', parts);
    }
}
