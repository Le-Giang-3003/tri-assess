using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.AuditLogs;

/// <summary>
/// NFR-13 · Khoá chính của MỌI bảng phải ghi vừa <c>AuditLogs.EntityId</c>.
/// </summary>
/// <remarks>
/// Kiểm trên MODEL chứ không bằng một lần ghi: SQLite của test không ép độ dài <c>nvarchar</c>, nên
/// một lần ghi quá dài vẫn xanh ở đây trong khi SQL Server trả lỗi cắt chuỗi, và cả lần lưu nghiệp
/// vụ hỏng theo (<c>POST /teams/{id}/repository/sync</c> trả 500).
/// </remarks>
public sealed class AuditLogEntityIdLengthTests : IDisposable
{
    private readonly TestDatabase _db = new();

    [Fact]
    public void Khoa_chinh_dai_nhat_cua_moi_bang_ghi_vua_cot_EntityId()
    {
        var model = _db.Context.Model;
        var limit = model.FindEntityType(typeof(AuditLog))!
            .FindProperty(nameof(AuditLog.EntityId))!.GetMaxLength();

        var tooLong = model.GetEntityTypes()
            .Select(e => new { Name = e.ClrType.Name, Length = LongestKey(e.FindPrimaryKey()!) })
            .Where(e => e.Length > limit)
            .Select(e => $"{e.Name}: {e.Length} > {limit}");

        string.Join("; ", tooLong).Should().BeEmpty();
        LongestKey(model.FindEntityType(typeof(RepoCommitFile))!.FindPrimaryKey()!)
            .Should().Be(453, "11 (int) + 40 (SHA) + 400 (đường dẫn) + 2 dấu nối");
    }

    /// <summary>Độ dài lớn nhất mà <c>AuditLogInterceptor</c> sinh ra: các phần khoá nối bằng <c>|</c>.</summary>
    private static int LongestKey(IKey key) =>
        key.Properties.Sum(MaxTextLength) + key.Properties.Count - 1;

    private static int MaxTextLength(IProperty property) => property.ClrType switch
    {
        var t when t == typeof(string) => property.GetMaxLength() ?? int.MaxValue / 8,
        var t when t == typeof(int) => int.MinValue.ToString().Length,
        var t when t == typeof(long) => long.MinValue.ToString().Length,
        var t when t == typeof(byte) => byte.MaxValue.ToString().Length,
        var t => throw new NotSupportedException($"Khoá kiểu {t.Name} chưa có độ dài tối đa ở test này."),
    };

    public void Dispose() => _db.Dispose();
}
