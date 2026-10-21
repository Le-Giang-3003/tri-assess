using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TriAssess.Infrastructure.Persistence;

/// <summary>Gắn <see cref="DateTimeKind.Utc"/> cho mọi <see cref="DateTime"/> đọc từ database.</summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
