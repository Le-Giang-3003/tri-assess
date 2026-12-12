using System.Data;
using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace TriAssess.Api.DevTools;

/// <summary>
/// ⚠ DEV-ONLY. Chạy SQL thô trên connection của <c>DbContext</c> hiện tại.
/// </summary>
/// <remarks>
/// Bộ công cụ không đi qua change tracker của EF Core một cách CÓ CHỦ Ý: nó phải xoá được cả
/// những dòng mà nghiệp vụ cấm xoá, đó là lý do nó tồn tại. Hệ quả là
/// <c>AuditLogInterceptor</c> không thấy các thao tác này, nên controller tự ghi một dòng
/// <c>AuditLogs</c> cho từng thao tác — <c>NFR-13</c> vẫn được giữ.
/// <para>
/// Tên bảng và tên cột ghép vào câu SQL LUÔN đến từ model của EF
/// (<see cref="DevEntityCatalog"/>), còn mọi GIÁ TRỊ đi qua tham số. Đầu vào của người gọi chỉ
/// được dùng để TRA trong danh mục, không bao giờ đi thẳng vào câu lệnh — bộ công cụ không có
/// đường chạy SQL tuỳ ý.
/// </para>
/// </remarks>
internal static class DevToolsSql
{
    /// <summary>Đọc nhiều dòng. Mỗi dòng là map tên cột → giá trị.</summary>
    public static async Task<List<Dictionary<string, object?>>> QueryAsync(
        DbContext context,
        string sql,
        IReadOnlyList<object?> parameters,
        int maxRows,
        CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        var opened = await EnsureOpenAsync(connection, cancellationToken);

        try
        {
            await using var command = Command(context, connection, sql, parameters);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            var rows = new List<Dictionary<string, object?>>();

            while (rows.Count < maxRows && await reader.ReadAsync(cancellationToken))
            {
                var row = new Dictionary<string, object?>(reader.FieldCount, StringComparer.Ordinal);

                for (var i = 0; i < reader.FieldCount; i++)
                {
                    row[reader.GetName(i)] = Normalize(reader.IsDBNull(i) ? null : reader.GetValue(i));
                }

                rows.Add(row);
            }

            return rows;
        }
        finally
        {
            if (opened) await connection.CloseAsync();
        }
    }

    /// <summary>Chạy một câu ghi. Trả số dòng bị ảnh hưởng.</summary>
    public static async Task<int> ExecuteAsync(
        DbContext context,
        string sql,
        IReadOnlyList<object?> parameters,
        CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        var opened = await EnsureOpenAsync(connection, cancellationToken);

        try
        {
            await using var command = Command(context, connection, sql, parameters);
            return await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            if (opened) await connection.CloseAsync();
        }
    }

    /// <summary>Chạy một câu trả về MỘT giá trị.</summary>
    public static async Task<object?> ScalarAsync(
        DbContext context,
        string sql,
        IReadOnlyList<object?> parameters,
        CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        var opened = await EnsureOpenAsync(connection, cancellationToken);

        try
        {
            await using var command = Command(context, connection, sql, parameters);
            var value = await command.ExecuteScalarAsync(cancellationToken);
            return value is DBNull ? null : value;
        }
        finally
        {
            if (opened) await connection.CloseAsync();
        }
    }

    private static async Task<bool> EnsureOpenAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        if (connection.State == ConnectionState.Open) return false;

        await connection.OpenAsync(cancellationToken);
        return true;
    }

    private static DbCommand Command(
        DbContext context,
        DbConnection connection,
        string sql,
        IReadOnlyList<object?> parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;

        // Reset chạy trong một transaction tường minh: câu lệnh phải nằm trong đúng transaction đó,
        // nếu không SQL Server từ chối vì connection đang có transaction chưa commit.
        command.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();

        for (var i = 0; i < parameters.Count; i++)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = "@p" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            parameter.Value = parameters[i] ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }

        return command;
    }

    /// <summary>
    /// <c>datetime2</c> đọc lên có <c>Kind = Unspecified</c>, và System.Text.Json in ra KHÔNG có
    /// hậu tố <c>Z</c>. Mọi thời gian trong database này là UTC nên gắn lại Kind ngay tại đây.
    /// </summary>
    private static object? Normalize(object? value) => value switch
    {
        DateTime { Kind: DateTimeKind.Unspecified } time => DateTime.SpecifyKind(time, DateTimeKind.Utc),
        byte[] bytes => Convert.ToBase64String(bytes),
        _ => value,
    };

    /// <summary>Ghép danh sách tên cột đã quote.</summary>
    public static string ColumnList(IEnumerable<DevColumn> columns) =>
        string.Join(", ", columns.Select(column => DevEntity.Quote(column.Column)));

    /// <summary>Đổi một giá trị lấy từ route (luôn là chuỗi) sang kiểu của cột.</summary>
    public static object? FromRouteText(string text, DevColumn column)
    {
        if (column.Type == typeof(string)) return text;

        // Thử dạng chuỗi JSON trước (ngày, GUID, enum), rồi dạng thô (số, bool). Một trong hai sẽ
        // đúng; cả hai sai thì giá trị thật sự không dùng được cho cột này.
        foreach (var candidate in new[] { JsonSerializer.Serialize(text), text })
        {
            try
            {
                return DevEntityCatalog.FromJson(
                    JsonSerializer.Deserialize<JsonElement>(candidate),
                    column.Type,
                    column.Property);
            }
            catch
            {
                // thử dạng còn lại
            }
        }

        throw new DevToolsInputException(
            column.Property,
            $"\"{text}\" không đổi được sang {column.Type.Name}.");
    }
}
