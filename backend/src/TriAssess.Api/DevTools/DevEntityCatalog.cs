using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Api.DevTools;

/// <summary>⚠ DEV-ONLY. Một cột của bảng, đọc từ model của EF Core.</summary>
public sealed record DevColumn(
    string Property,
    string Column,
    string ClrType,
    bool IsKey,
    bool IsGenerated,
    bool IsNullable)
{
    internal Type Type { get; init; } = typeof(object);
}

/// <summary>⚠ DEV-ONLY. Một bảng của database, đọc từ model của EF Core.</summary>
public sealed record DevEntity(
    string Name,
    string Table,
    string? Schema,
    IReadOnlyList<DevColumn> Columns,
    IReadOnlyList<DevColumn> Keys,
    bool HasSeedData)
{
    /// <summary>Tên bảng đã quote — nguồn của nó là model của EF, không phải đầu vào của người gọi.</summary>
    public string QuotedTable => Schema is null
        ? Quote(Table)
        : $"{Quote(Schema)}.{Quote(Table)}";

    /// <summary>Tìm cột theo tên property HOẶC tên cột, không phân biệt chữ hoa chữ thường.</summary>
    public DevColumn? FindColumn(string name) => Columns.FirstOrDefault(column =>
        string.Equals(column.Property, name, StringComparison.OrdinalIgnoreCase)
        || string.Equals(column.Column, name, StringComparison.OrdinalIgnoreCase));

    internal static string Quote(string identifier) => $"[{identifier.Replace("]", "]]", StringComparison.Ordinal)}]";
}

/// <summary>
/// ⚠ DEV-ONLY. Danh mục 71 bảng, dựng TỪ MODEL của EF Core chứ không khai bằng tay.
/// </summary>
/// <remarks>
/// Vì sao đọc model thay vì liệt kê: thêm một entity mới là bộ công cụ tự có CRUD cho nó, không ai
/// phải nhớ cập nhật ở đây. Cũng nhờ vậy mọi tên bảng và tên cột mà bộ công cụ ghép vào SQL đều
/// đến từ model — đầu vào của người gọi chỉ được dùng để TRA trong danh mục này, không bao giờ
/// đi thẳng vào câu SQL.
/// </remarks>
public static class DevEntityCatalog
{
    private static readonly ConcurrentDictionary<IModel, IReadOnlyList<DevEntity>> Cache = new();

    /// <summary>Toàn bộ bảng của model, sắp theo tên.</summary>
    public static IReadOnlyList<DevEntity> For(IModel model) => Cache.GetOrAdd(model, Build);

    /// <summary>Tra một bảng theo tên entity hoặc tên bảng. <c>null</c> nếu không có.</summary>
    public static DevEntity? Find(IModel model, string name) => For(model).FirstOrDefault(entity =>
        string.Equals(entity.Name, name, StringComparison.OrdinalIgnoreCase)
        || string.Equals(entity.Table, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Mọi khoá ngoại TRỎ TỚI <paramref name="entity"/> — dùng cho xoá lan truyền.</summary>
    public static IReadOnlyList<IForeignKey> ReferencesTo(IModel model, DevEntity entity)
    {
        var entityType = model.GetEntityTypes().FirstOrDefault(type => type.ClrType.Name == entity.Name);
        return entityType is null ? [] : entityType.GetReferencingForeignKeys().ToList();
    }

    private static IReadOnlyList<DevEntity> Build(IModel model)
    {
        var entities = new List<DevEntity>();

        foreach (var entityType in model.GetEntityTypes())
        {
            var table = entityType.GetTableName();
            if (table is null) continue;

            var store = StoreObjectIdentifier.Table(table, entityType.GetSchema());

            var columns = entityType.GetProperties()
                .Select(property =>
                {
                    var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                    return new DevColumn(
                        property.Name,
                        property.GetColumnName(store) ?? property.Name,
                        type.Name,
                        property.IsKey(),
                        property.ValueGenerated != ValueGenerated.Never,
                        property.IsNullable)
                    {
                        Type = type,
                    };
                })
                .ToList();

            entities.Add(new DevEntity(
                entityType.ClrType.Name,
                table,
                entityType.GetSchema(),
                columns,
                columns.Where(column => column.IsKey).ToList(),
                // Bảng có HasData thì dữ liệu của nó đến từ MIGRATION: xoá đi là mất, vì seeder lúc
                // khởi động không dựng lại. Vì vậy /dev/reset giữ chúng lại theo mặc định.
                entityType.GetSeedData().Any()));
        }

        return entities.OrderBy(entity => entity.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// Đổi một giá trị JSON thành giá trị gửi được cho SQL Server, theo kiểu CLR của cột.
    /// </summary>
    /// <remarks>
    /// Thời gian: mọi <c>DateTime</c> trong database này là UTC (Database Design §0), nên chuỗi vào
    /// được chuẩn hoá về UTC dù có hậu tố <c>Z</c> hay không — nếu không thì một chuỗi thiếu <c>Z</c>
    /// sẽ được hiểu là giờ địa phương và lệch 7 tiếng một cách IM LẶNG.
    /// <c>DateOnly</c> và <c>TimeOnly</c> đổi sang <c>DateTime</c> / <c>TimeSpan</c> vì driver
    /// không nhận hai kiểu đó làm tham số.
    /// </remarks>
    internal static object? FromJson(JsonElement element, Type target, string column)
    {
        if (element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;

        try
        {
            if (target == typeof(DateTime))
            {
                return ParseUtc(element);
            }

            if (target == typeof(DateOnly))
            {
                var date = element.ValueKind == JsonValueKind.String
                    ? DateOnly.Parse(element.GetString()!, CultureInfo.InvariantCulture)
                    : JsonSerializer.Deserialize<DateOnly>(element.GetRawText());
                return date.ToDateTime(TimeOnly.MinValue);
            }

            if (target == typeof(TimeOnly))
            {
                var time = element.ValueKind == JsonValueKind.String
                    ? TimeOnly.Parse(element.GetString()!, CultureInfo.InvariantCulture)
                    : JsonSerializer.Deserialize<TimeOnly>(element.GetRawText());
                return time.ToTimeSpan();
            }

            if (target.IsEnum)
            {
                return element.ValueKind == JsonValueKind.String
                    ? Enum.Parse(target, element.GetString()!, ignoreCase: true).ToString()
                    : Enum.ToObject(target, element.GetInt32()).ToString();
            }

            return JsonSerializer.Deserialize(element.GetRawText(), target);
        }
        catch (Exception exception) when (exception is JsonException or FormatException or ArgumentException or OverflowException)
        {
            throw new DevToolsInputException(column, $"Không đổi được giá trị sang {target.Name}.");
        }
    }

    private static DateTime ParseUtc(JsonElement element)
    {
        var text = element.ValueKind == JsonValueKind.String ? element.GetString()! : element.GetRawText();

        return DateTime.Parse(
            text,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
    }
}

/// <summary>⚠ DEV-ONLY. Đầu vào của bộ công cụ sai — ra 400 kèm tên field.</summary>
/// <remarks>
/// PHẢI kế thừa <see cref="AppException"/>: <c>AppExceptionHandler</c> coi mọi exception khác là
/// lỗi không lường trước và trả 500, nên một exception thường ở đây sẽ biến "gõ sai tên cột"
/// thành một lỗi hệ thống.
/// </remarks>
public sealed class DevToolsInputException : AppException
{
    public DevToolsInputException(string field, string message)
        : base(
            ErrorCodes.ValidationFailed,
            "Dữ liệu không hợp lệ",
            message,
            errors: new Dictionary<string, string[]> { [field] = [message] })
    {
        Field = field;
    }

    public string Field { get; }

    public override int StatusCode => 400;

    public override ErrorSource ErrorSource => ErrorSource.Validation;
}
