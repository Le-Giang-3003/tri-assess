using System.Data;
using System.Data.Common;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using TriAssess.Api.Authorization;
using TriAssess.Api.Contracts;
using TriAssess.Api.Controllers;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Api.DevTools;

/// <summary>
/// ⚠ DEV-ONLY — KHÔNG thuộc đặc tả. CRUD thô trên MỌI bảng, để test tay không bị kẹt khi tạo
/// nhầm dữ liệu. Gỡ cả thư mục này trước khi nộp: <c>docs/dev-only-crud-endpoints.md</c>.
/// </summary>
/// <remarks>
/// Vì sao MỘT controller tổng quát chứ không thêm <c>DELETE</c> vào từng controller nghiệp vụ:
/// <list type="number">
/// <item>71 bảng mà chỉ một thư mục — thêm entity mới là tự có CRUD, không ai phải nhớ.</item>
/// <item>Gỡ là xoá một thư mục cộng hai dòng ở <c>Program.cs</c>; không phải lần lại 30 chỗ sửa
/// trong các controller thật, nơi một nhát xoá sai sẽ gỡ cả endpoint CÓ trong đặc tả.</item>
/// <item>Thư mục này nằm NGOÀI <c>Controllers/</c> nên <c>docs/api/build-endpoint-notes.mjs</c>
/// không quét tới: số đếm "217 action trên 40 controller" của tài liệu không bị lệch.</item>
/// </list>
/// <para>
/// Nó KHÔNG đi qua Application: không command, không handler, không business rule, không
/// <c>IAssignmentGuard</c>. Đó chính là điều làm nó hữu ích khi test và là điều làm nó KHÔNG được
/// tồn tại trong bản nộp.
/// </para>
/// <para>
/// Một thứ nó KHÔNG bỏ qua: <c>NFR-13</c>. Thao tác ghi dữ liệu đi bằng SQL nên interceptor audit
/// không thấy, vì vậy mỗi thao tác tự ghi MỘT dòng <c>AuditLogs</c> với <c>Action</c> mang tiền tố
/// <c>DevTools</c> — tra <c>GET /api/v1/audit-logs</c> là thấy hết những gì bộ công cụ đã làm.
/// </para>
/// </remarks>
[Route("api/v1/dev")]
[Authorize(Roles = RoleNames.Admin)]
[SkipPrivacyNoticeGate]
[DevToolsGate]
public sealed class DevToolsController(
    ApplicationDbContext db,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    ILogger<DevToolsController> logger) : ApiControllerBase
{
    private const int MaxRows = 500;

    // ── Danh mục ──────────────────────────────────────────────────────────────

    /// <summary>⚠ DEV-ONLY. Mọi bảng của model: tên entity, tên bảng, khoá chính.</summary>
    [HttpGet("entities")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<object>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<object>>>> Entities(
        [FromQuery] bool counts,
        CancellationToken cancellationToken)
    {
        var entities = DevEntityCatalog.For(DevModel);
        var result = new List<object>(entities.Count);

        foreach (var entity in entities)
        {
            long? rows = null;

            if (counts)
            {
                rows = await DevToolsSql.ScalarAsync(
                    db, $"SELECT COUNT_BIG(*) FROM {entity.QuotedTable}", [], cancellationToken) as long?;
            }

            result.Add(new
            {
                name = entity.Name,
                table = entity.Table,
                keys = entity.Keys.Select(key => key.Property).ToArray(),
                columns = entity.Columns.Count,
                seeded = entity.HasSeedData,
                rows,
            });
        }

        return Payload<IReadOnlyList<object>>(result);
    }

    /// <summary>⚠ DEV-ONLY. Cột, kiểu dữ liệu và khoá của một bảng — biết mà gửi body cho đúng.</summary>
    [HttpGet("entities/{entity}/schema")]
    [ProducesResponseType<ApiResponse<DevEntity>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public ActionResult<ApiResponse<DevEntity>> Schema(string entity) => Payload(Resolve(entity));

    // ── Đọc ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⚠ DEV-ONLY. Danh sách dòng của một bảng. Mọi query param KHÔNG thuộc
    /// <c>take · skip · orderBy · desc</c> được hiểu là bộ lọc <c>cột = giá trị</c>.
    /// </summary>
    [HttpGet("entities/{entity}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> List(
        string entity,
        [FromQuery] int take,
        [FromQuery] int skip,
        [FromQuery] string? orderBy,
        [FromQuery] bool desc,
        CancellationToken cancellationToken)
    {
        var target = Resolve(entity);
        var limit = take <= 0 ? 50 : Math.Min(take, MaxRows);

        var (where, parameters) = BuildFilter(target);
        var order = OrderColumn(target, orderBy);

        var sql = new StringBuilder()
            .Append("SELECT * FROM ").Append(target.QuotedTable)
            .Append(where)
            .Append(" ORDER BY ").Append(DevEntity.Quote(order.Column)).Append(desc ? " DESC" : " ASC")
            .Append(" OFFSET ").Append(Math.Max(skip, 0))
            .Append(" ROWS FETCH NEXT ").Append(limit).Append(" ROWS ONLY")
            .ToString();

        var rows = await DevToolsSql.QueryAsync(db, sql, parameters, limit, cancellationToken);

        var total = await DevToolsSql.ScalarAsync(
            db, $"SELECT COUNT_BIG(*) FROM {target.QuotedTable}{where}", parameters, cancellationToken);

        return Payload<object>(new { table = target.Table, total, count = rows.Count, items = rows });
    }

    /// <summary>
    /// ⚠ DEV-ONLY. Một dòng theo khoá chính. Khoá ghép thì truyền các giá trị cách nhau bằng
    /// dấu phẩy, đúng thứ tự khoá ở <c>/schema</c>.
    /// </summary>
    [HttpGet("entities/{entity}/{id}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> Get(
        string entity,
        string id,
        CancellationToken cancellationToken)
    {
        var target = Resolve(entity);
        var row = await ReadByKeyAsync(target, KeyValues(target, id), cancellationToken);

        if (row is null) throw new NotFoundException(target.Table, id);

        return Payload<object>(row);
    }

    // ── Ghi ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⚠ DEV-ONLY. Thêm một dòng. Body là map <c>tên cột → giá trị</c>; cột IDENTITY bỏ trống thì
    /// database tự sinh.
    /// </summary>
    [HttpPost("entities/{entity}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<object>>> Create(
        string entity,
        [FromBody] Dictionary<string, JsonElement> body,
        CancellationToken cancellationToken)
    {
        var target = Resolve(entity);
        var assignments = Bind(target, body, allowKeys: true);

        if (assignments.Count == 0) throw new DevToolsInputException("body", "Body không có cột nào.");

        var identity = target.Keys.Count == 1
            && target.Keys[0].IsGenerated
            && !assignments.Exists(assignment => assignment.Column.IsKey);

        var sql = new StringBuilder()
            .Append("INSERT INTO ").Append(target.QuotedTable)
            .Append(" (").Append(DevToolsSql.ColumnList(assignments.Select(a => a.Column))).Append(')')
            .Append(" VALUES (")
            .Append(string.Join(", ", assignments.Select((_, index) => "@p" + index)))
            .Append(')');

        if (identity) sql.Append("; SELECT CAST(SCOPE_IDENTITY() AS bigint)");

        var parameters = assignments.ConvertAll(assignment => assignment.Value);
        object?[] keyValues;

        if (identity)
        {
            var generated = await DevToolsSql.ScalarAsync(db, sql.ToString(), parameters, cancellationToken);

            keyValues =
            [
                generated is null
                    ? null
                    : Convert.ChangeType(generated, target.Keys[0].Type, System.Globalization.CultureInfo.InvariantCulture),
            ];
        }
        else
        {
            await DevToolsSql.ExecuteAsync(db, sql.ToString(), parameters, cancellationToken);

            keyValues = target.Keys
                .Select(key => assignments.First(a => a.Column.Property == key.Property).Value)
                .ToArray();
        }

        var id = string.Join(",", keyValues.Select(value => value?.ToString()));
        await AuditAsync(DevToolsAuditActions.Create, target, id, Describe(assignments), cancellationToken);

        var row = await ReadByKeyAsync(target, keyValues, cancellationToken);

        return CreatedPayload<object>(row ?? new Dictionary<string, object?>());
    }

    /// <summary>⚠ DEV-ONLY. Sửa các cột có trong body của một dòng. Cột không gửi thì giữ nguyên.</summary>
    [HttpPatch("entities/{entity}/{id}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> Update(
        string entity,
        string id,
        [FromBody] Dictionary<string, JsonElement> body,
        CancellationToken cancellationToken)
    {
        var target = Resolve(entity);
        var keys = KeyValues(target, id);
        var assignments = Bind(target, body, allowKeys: false);

        if (assignments.Count == 0) throw new DevToolsInputException("body", "Body không có cột nào sửa được.");

        var parameters = assignments.ConvertAll(assignment => assignment.Value);
        var keyClause = KeyClause(target, parameters.Count);
        parameters.AddRange(keys);

        var sql = new StringBuilder()
            .Append("UPDATE ").Append(target.QuotedTable).Append(" SET ")
            .Append(string.Join(", ", assignments.Select((assignment, index) =>
                $"{DevEntity.Quote(assignment.Column.Column)} = @p{index}")))
            .Append(keyClause)
            .ToString();

        var affected = await DevToolsSql.ExecuteAsync(db, sql, parameters, cancellationToken);

        if (affected == 0) throw new NotFoundException(target.Table, id);

        await AuditAsync(DevToolsAuditActions.Update, target, id, Describe(assignments), cancellationToken);

        var row = await ReadByKeyAsync(target, keys, cancellationToken);

        return Payload<object>(row ?? new Dictionary<string, object?>());
    }

    // ── Xoá ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⚠ DEV-ONLY. Xoá một dòng. <c>cascade=true</c> thì xoá trước mọi dòng ở bảng khác đang trỏ
    /// tới nó (đệ quy), vì khoá ngoại của hệ thống là <c>OnDelete(Restrict)</c>.
    /// </summary>
    [HttpDelete("entities/{entity}/{id}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(
        string entity,
        string id,
        [FromQuery] bool cascade,
        CancellationToken cancellationToken)
    {
        var target = Resolve(entity);
        var keys = KeyValues(target, id);
        var deleted = new Dictionary<string, int>(StringComparer.Ordinal);

        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted, cancellationToken);

            deleted.Clear();

            if (cascade) await CascadeAsync(target, keys, deleted, depth: 0, cancellationToken);

            var affected = await DevToolsSql.ExecuteAsync(
                db, $"DELETE FROM {target.QuotedTable}{KeyClause(target, 0)}", keys, cancellationToken);

            if (affected == 0) throw new NotFoundException(target.Table, id);

            deleted[target.Table] = deleted.GetValueOrDefault(target.Table) + affected;

            await transaction.CommitAsync(cancellationToken);
        });

        await AuditAsync(
            DevToolsAuditActions.Delete,
            target,
            id,
            Summary(deleted),
            cancellationToken);

        return Payload<object>(new { deleted, total = deleted.Values.Sum() });
    }

    /// <summary>
    /// ⚠ DEV-ONLY. Xoá MỌI dòng của một bảng. Phải truyền <c>confirm</c> đúng tên bảng, để một
    /// lần Send lạc tay không xoá sạch một bảng.
    /// </summary>
    [HttpDelete("entities/{entity}/all")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> Clear(
        string entity,
        [FromQuery] string? confirm,
        [FromQuery] bool resetIdentity,
        CancellationToken cancellationToken)
    {
        var target = Resolve(entity);

        if (!string.Equals(confirm, target.Table, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(confirm, target.Name, StringComparison.OrdinalIgnoreCase))
        {
            throw new DevToolsInputException("confirm", $"Truyền ?confirm={target.Table} để xác nhận.");
        }

        var affected = await DevToolsSql.ExecuteAsync(
            db, $"DELETE FROM {target.QuotedTable}", [], cancellationToken);

        if (resetIdentity) await ReseedAsync(target, cancellationToken);

        await AuditAsync(
            DevToolsAuditActions.Clear, target, "*", $"{affected} dòng", cancellationToken);

        return Payload<object>(new { table = target.Table, deleted = affected });
    }

    /// <summary>
    /// ⚠ DEV-ONLY. Xoá sạch dữ liệu test của cả database, giữ lại dữ liệu đăng nhập và dữ liệu
    /// seed theo migration.
    /// </summary>
    /// <remarks>
    /// Mặc định giữ: mọi bảng có <c>HasData</c> (dữ liệu của chúng đến từ migration nên xoá đi là
    /// mất), cộng <c>Users</c> · <c>UserRoles</c> · <c>Roles</c> · bản thông báo và bản xác nhận —
    /// để không phải tạo lại Admin rồi xác nhận lại thông báo.
    /// <para>
    /// Xoá theo NHIỀU LƯỢT chứ không tắt ràng buộc khoá ngoại: mỗi lượt xoá những bảng hiện không
    /// còn ai trỏ tới, rồi lượt sau xoá lớp tiếp theo. Chậm hơn một chút nhưng ràng buộc toàn vẹn
    /// của database KHÔNG bao giờ bị tắt, kể cả giữa lúc lệnh đang chạy, và bảng nào không xoá
    /// được thì báo đúng tên bảng đó thay vì để lại dữ liệu mồ côi.
    /// </para>
    /// </remarks>
    [HttpPost("reset")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<object>>> Reset(
        [FromBody] DevResetRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(request.Confirm, "RESET", StringComparison.Ordinal))
        {
            throw new DevToolsInputException("confirm", "Gửi \"confirm\": \"RESET\" để xác nhận.");
        }

        var all = DevEntityCatalog.For(DevModel);
        var keep = new HashSet<string>(DefaultKeep, StringComparer.OrdinalIgnoreCase);
        foreach (var name in request.Keep ?? []) keep.Add(name);

        var pending = all
            .Where(entity => !keep.Contains(entity.Table) && !keep.Contains(entity.Name))
            .Where(entity => !(request.KeepSeeded && entity.HasSeedData))
            .ToList();

        var deleted = new Dictionary<string, int>(StringComparer.Ordinal);
        var blocked = new Dictionary<string, string>(StringComparer.Ordinal);

        // Mỗi lượt xoá được thêm một lớp của đồ thị phụ thuộc. Chặn ở số bảng + 1 lượt: nhiều hơn
        // thế nghĩa là phần còn lại có vòng, và lượt sau sẽ không xoá thêm được gì.
        for (var pass = 0; pass <= all.Count && pending.Count > 0; pass++)
        {
            var progressed = false;
            var next = new List<DevEntity>();

            foreach (var entity in pending)
            {
                try
                {
                    var affected = await DevToolsSql.ExecuteAsync(
                        db, $"DELETE FROM {entity.QuotedTable}", [], cancellationToken);

                    if (affected > 0) deleted[entity.Table] = deleted.GetValueOrDefault(entity.Table) + affected;

                    if (request.ResetIdentity) await ReseedAsync(entity, cancellationToken);

                    blocked.Remove(entity.Table);
                    progressed = true;
                }
                catch (DbException exception)
                {
                    // Còn bảng khác trỏ tới — thử lại ở lượt sau, khi bảng đó đã trống.
                    blocked[entity.Table] = exception.Message;
                    next.Add(entity);
                }
            }

            if (!progressed) break;

            pending = next;
        }

        await AuditAsync(
            DevToolsAuditActions.Reset,
            entityType: "Database",
            entityId: "reset",
            details: Summary(deleted),
            cancellationToken);

        if (blocked.Count > 0)
        {
            logger.LogWarning(
                "DEV-ONLY: reset còn {Count} bảng không xoá được: {Tables}",
                blocked.Count,
                string.Join(", ", blocked.Keys));
        }

        return Payload<object>(new
        {
            cleared = deleted.Count,
            rows = deleted.Values.Sum(),
            deleted,
            blocked,
        });
    }

    // ── Phần dùng chung ───────────────────────────────────────────────────────

    /// <summary>
    /// Bảng giữ lại theo mặc định khi reset: dữ liệu đăng nhập và bản xác nhận thông báo. Dữ liệu
    /// seed theo migration được giữ bằng cờ <c>keepSeeded</c>, không liệt kê ở đây.
    /// </summary>
    private static readonly string[] DefaultKeep =
    [
        "Users",
        "UserRoles",
        "Roles",
        "PrivacyNoticeVersions",
        "PrivacyNoticeAcknowledgements",
    ];

    /// <summary>
    /// Model dùng để dựng danh mục bảng. <b>Phải là model design-time</b>, không phải
    /// <c>db.Model</c>: model lúc chạy đã được tối ưu cho đọc nên <c>GetSeedData()</c> ném
    /// <c>InvalidOperationException</c>, và vì danh mục được dựng ở ngay bước tra tên bảng nên
    /// MỌI endpoint <c>/dev/entities/*</c> sẽ trả 500 chứ không chỉ phần đọc dữ liệu seed.
    /// </summary>
    private IModel DevModel => db.GetService<IDesignTimeModel>().Model;

    private DevEntity Resolve(string entity) =>
        DevEntityCatalog.Find(DevModel, entity) ?? throw new NotFoundException("bảng", entity);

    private object?[] KeyValues(DevEntity target, string id)
    {
        var parts = id.Split(',', StringSplitOptions.TrimEntries);

        if (parts.Length != target.Keys.Count)
        {
            throw new DevToolsInputException(
                "id",
                $"{target.Table} có khoá chính {target.Keys.Count} cột "
                + $"({string.Join(", ", target.Keys.Select(key => key.Property))}) "
                + "— truyền đủ, cách nhau bằng dấu phẩy.");
        }

        return target.Keys
            .Select((key, index) => DevToolsSql.FromRouteText(parts[index], key))
            .ToArray();
    }

    /// <summary>Mệnh đề WHERE theo khoá chính, dùng tham số bắt đầu từ <paramref name="offset"/>.</summary>
    private static string KeyClause(DevEntity target, int offset) =>
        " WHERE " + string.Join(" AND ", target.Keys.Select((key, index) =>
            $"{DevEntity.Quote(key.Column)} = @p{offset + index}"));

    private async Task<Dictionary<string, object?>?> ReadByKeyAsync(
        DevEntity target,
        IReadOnlyList<object?> keys,
        CancellationToken cancellationToken)
    {
        var rows = await DevToolsSql.QueryAsync(
            db,
            $"SELECT * FROM {target.QuotedTable}{KeyClause(target, 0)}",
            keys,
            1,
            cancellationToken);

        return rows.FirstOrDefault();
    }

    /// <summary>
    /// Bộ lọc lấy từ query string: mọi key không phải tham số phân trang được coi là một cột.
    /// Key không khớp cột nào thì ra 400 kèm danh sách cột — gõ sai tên cột mà vẫn trả 200 với
    /// bộ lọc bị bỏ qua là cái bẫy tệ nhất của một công cụ test.
    /// </summary>
    private (string Where, List<object?> Parameters) BuildFilter(DevEntity target)
    {
        string[] reserved = ["take", "skip", "orderBy", "desc"];

        var conditions = new List<string>();
        var parameters = new List<object?>();

        foreach (var pair in Request.Query)
        {
            if (reserved.Contains(pair.Key, StringComparer.OrdinalIgnoreCase)) continue;

            var column = target.FindColumn(pair.Key) ?? throw UnknownColumn(target, pair.Key);
            var text = pair.Value.ToString();

            if (string.Equals(text, "null", StringComparison.OrdinalIgnoreCase))
            {
                conditions.Add($"{DevEntity.Quote(column.Column)} IS NULL");
                continue;
            }

            conditions.Add($"{DevEntity.Quote(column.Column)} = @p{parameters.Count}");
            parameters.Add(DevToolsSql.FromRouteText(text, column));
        }

        return (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions), parameters);
    }

    private static DevColumn OrderColumn(DevEntity target, string? orderBy)
    {
        if (string.IsNullOrWhiteSpace(orderBy))
        {
            return target.Keys.Count > 0 ? target.Keys[0] : target.Columns[0];
        }

        return target.FindColumn(orderBy) ?? throw UnknownColumn(target, orderBy);
    }

    private static DevToolsInputException UnknownColumn(DevEntity target, string name) => new(
        name,
        $"{target.Table} không có cột này. Cột có: "
        + string.Join(", ", target.Columns.Select(column => column.Property)));

    private List<(DevColumn Column, object? Value)> Bind(
        DevEntity target,
        Dictionary<string, JsonElement> body,
        bool allowKeys)
    {
        var assignments = new List<(DevColumn Column, object? Value)>();

        foreach (var pair in body)
        {
            var column = target.FindColumn(pair.Key) ?? throw UnknownColumn(target, pair.Key);

            if (!allowKeys && column.IsKey)
            {
                throw new DevToolsInputException(pair.Key, "Không sửa được cột khoá chính — xoá rồi tạo lại.");
            }

            assignments.Add((column, DevEntityCatalog.FromJson(pair.Value, column.Type, column.Property)));
        }

        return assignments;
    }

    /// <summary>
    /// Xoá đệ quy mọi dòng đang trỏ tới một dòng của <paramref name="target"/>.
    /// </summary>
    /// <remarks>
    /// Chặn độ sâu ở 10: đồ thị khoá ngoại của hệ thống có cả khoá ngoại tự trỏ (một mốc nguồn trỏ
    /// về một mốc khác), nên đệ quy không có chặn sẽ không dừng với một dữ liệu dựng vòng.
    /// </remarks>
    private async Task CascadeAsync(
        DevEntity target,
        IReadOnlyList<object?> keys,
        Dictionary<string, int> deleted,
        int depth,
        CancellationToken cancellationToken)
    {
        if (depth >= 10)
        {
            throw new ConflictException(
                "Chuỗi phụ thuộc sâu quá 10 cấp — xoá bằng tay từ bảng con, "
                + "hoặc dùng POST /api/v1/dev/reset.");
        }

        foreach (var foreignKey in DevEntityCatalog.ReferencesTo(DevModel, target))
        {
            var dependent = DevEntityCatalog.Find(DevModel, foreignKey.DeclaringEntityType.ClrType.Name);
            if (dependent is null) continue;

            // Khoá ngoại có thể trỏ tới một khoá thay thế (alternate key), không nhất thiết khoá
            // chính — khi đó giá trị để so không phải `keys`, nên bỏ qua cho an toàn.
            var principal = foreignKey.PrincipalKey.Properties.Select(property => property.Name).ToList();
            if (!principal.SequenceEqual(target.Keys.Select(key => key.Property), StringComparer.Ordinal)) continue;

            var columns = foreignKey.Properties
                .Select(property => dependent.FindColumn(property.Name))
                .ToList();

            if (columns.Exists(column => column is null)) continue;

            var clause = " WHERE " + string.Join(" AND ", columns.Select((column, index) =>
                $"{DevEntity.Quote(column!.Column)} = @p{index}"));

            // Phải lấy khoá của từng dòng con TRƯỚC khi xoá, để đi tiếp xuống cháu của nó.
            var children = await DevToolsSql.QueryAsync(
                db,
                $"SELECT {DevToolsSql.ColumnList(dependent.Keys)} FROM {dependent.QuotedTable}{clause}",
                keys,
                MaxRows,
                cancellationToken);

            foreach (var child in children)
            {
                var childKeys = dependent.Keys.Select(key => child[key.Column]).ToArray();
                await CascadeAsync(dependent, childKeys, deleted, depth + 1, cancellationToken);
            }

            var affected = await DevToolsSql.ExecuteAsync(
                db, $"DELETE FROM {dependent.QuotedTable}{clause}", keys, cancellationToken);

            if (affected > 0) deleted[dependent.Table] = deleted.GetValueOrDefault(dependent.Table) + affected;
        }
    }

    /// <summary>Đặt lại bộ đếm IDENTITY về 0 để id của lần test sau bắt đầu từ 1.</summary>
    private async Task ReseedAsync(DevEntity target, CancellationToken cancellationToken)
    {
        if (!target.Keys.Any(key => key.IsGenerated)) return;

        var name = target.Schema is null ? target.Table : $"{target.Schema}.{target.Table}";

        try
        {
            await DevToolsSql.ExecuteAsync(
                db, "DBCC CHECKIDENT (@p0, RESEED, 0) WITH NO_INFOMSGS", [name], cancellationToken);
        }
        catch (DbException exception)
        {
            // Đặt lại bộ đếm là thứ CÓ CŨNG ĐƯỢC: id bắt đầu từ 1 chỉ để đọc log dễ hơn. Thất bại
            // ở đây không được làm đỏ cả lần xoá — nếu không, một bảng mà DBCC không nhận sẽ chặn
            // luôn việc dọn dữ liệu.
            logger.LogWarning(
                exception, "DEV-ONLY: không đặt lại được IDENTITY của {Table}.", target.Table);
        }
    }

    private Task AuditAsync(
        string action,
        DevEntity target,
        string entityId,
        string? details,
        CancellationToken cancellationToken) =>
        AuditAsync(action, target.Name, entityId, details, cancellationToken);

    /// <summary>
    /// Ghi MỘT dòng <c>AuditLogs</c> cho thao tác vừa rồi (<c>NFR-13</c>).
    /// </summary>
    /// <remarks>
    /// Phải ghi tay vì phần ghi dữ liệu đi bằng SQL nên <c>AuditLogInterceptor</c> không thấy.
    /// Ghi qua EF chứ không qua SQL, để dòng audit vẫn chịu đúng mọi ràng buộc của bảng.
    /// Ghi SAU khi thao tác đã thành công: một dòng audit cho việc chưa xảy ra còn tệ hơn là không có.
    /// </remarks>
    private async Task AuditAsync(
        string action,
        string entityType,
        string entityId,
        string? details,
        CancellationToken cancellationToken)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = currentUser.UserId,
            Action = action,
            EntityType = Clamp(entityType, 100),
            EntityId = Clamp(entityId, AuditLog.EntityIdMaxLength),
            NewValues = details,
            IpAddress = currentUser.IpAddress,
            CreatedAt = clock.UtcNow,
        });

        await db.SaveChangesAsync(cancellationToken);

        logger.LogWarning(
            "DEV-ONLY {Action} {EntityType}#{EntityId} bởi user {UserId} — {Details}",
            action, entityType, entityId, currentUser.UserId, details);
    }

    /// <summary>Tên cột đã gán — KHÔNG kèm giá trị, vì cột có thể là dữ liệu cá nhân (NFR-26).</summary>
    private static string Describe(List<(DevColumn Column, object? Value)> assignments) =>
        string.Join(", ", assignments.Select(assignment => assignment.Column.Property));

    private static string Summary(Dictionary<string, int> deleted) =>
        string.Join(", ", deleted.Select(pair => $"{pair.Key}×{pair.Value}"));

    private static string Clamp(string value, int max) =>
        value.Length <= max ? value : value[..max];
}

/// <summary>⚠ DEV-ONLY. Giá trị <c>AuditLogs.Action</c> của bộ công cụ — tiền tố <c>DevTools</c>
/// để tra ra ngay mọi thao tác ngoài đặc tả.</summary>
public static class DevToolsAuditActions
{
    public const string Create = "DevToolsCreate";
    public const string Update = "DevToolsUpdate";
    public const string Delete = "DevToolsDelete";
    public const string Clear = "DevToolsClear";
    public const string Reset = "DevToolsReset";
}

/// <summary>⚠ DEV-ONLY. Body của <c>POST /api/v1/dev/reset</c>.</summary>
public sealed record DevResetRequest(
    string? Confirm,
    bool KeepSeeded = true,
    bool ResetIdentity = true,
    string[]? Keep = null);
