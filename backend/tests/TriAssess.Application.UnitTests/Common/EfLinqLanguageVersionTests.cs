using Microsoft.EntityFrameworkCore;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.Common;

/// <summary>
/// Test hồi quy cho một cái bẫy của phiên bản ngôn ngữ, đã gặp thật ở
/// <c>CachedPrivacyNoticeProvider</c>.
/// </summary>
/// <remarks>
/// <para>
/// Với <c>LangVersion=latest</c> trên SDK 10, C# 14 bật "first-class span conversions". Khi đó
/// <c>mangString.Contains(x)</c> trong một LINQ query không còn bind vào
/// <c>Enumerable.Contains</c> mà bind vào <c>MemoryExtensions.Contains(ReadOnlySpan&lt;T&gt;, T)</c>.
/// EF Core phải compile expression tree đó và nổ LÚC CHẠY:
/// </para>
/// <code>
/// System.ArgumentException: GenericArguments[1], 'System.ReadOnlySpan`1[System.String]',
/// on 'FuncCallInstruction`2[T0,TRet]' violates the constraint of type parameter 'TRet'
/// </code>
/// <para>
/// Không có cảnh báo lúc build, và thông điệp lỗi không hề nhắc tới <c>Contains</c>.
/// <c>Directory.Build.props</c> ghim <c>LangVersion=12.0</c> để chặn; bộ test này khoá lại
/// quyết định đó, để ai đổi về <c>latest</c> sẽ thấy test đỏ ngay thay vì thấy một lỗi 500 lạ
/// trên môi trường chạy thật.
/// </para>
/// </remarks>
public sealed class EfLinqLanguageVersionTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private async Task SeedSettingsAsync()
    {
        var now = DateTime.UtcNow;

        _db.Context.SystemSettings.AddRange(
            new SystemSetting { Key = "a.one", Value = "1", UpdatedAt = now },
            new SystemSetting { Key = "a.two", Value = "2", UpdatedAt = now },
            new SystemSetting { Key = "b.three", Value = "3", UpdatedAt = now });

        await _db.Context.SaveChangesAsync();
    }

    [Fact]
    public async Task Mang_string_Contains_trong_LINQ_query_phai_chay_duoc()
    {
        await SeedSettingsAsync();

        // ĐÂY là dạng code sẽ nổ nếu LangVersion về `latest`.
        var keys = new[] { "a.one", "a.two" };

        var found = await _db.Context.SystemSettings
            .AsNoTracking()
            .Where(s => keys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, s => s.Value);

        found.Should().HaveCount(2);
        found.Should().ContainKeys("a.one", "a.two");
    }

    [Fact]
    public async Task List_string_Contains_trong_LINQ_query_phai_chay_duoc()
    {
        await SeedSettingsAsync();

        // `List<T>.Contains` là method của instance nên không bị bind sang span — dạng này an
        // toàn ở mọi LangVersion. Giữ test để so sánh với test trên.
        var keys = new List<string> { "a.one", "b.three" };

        var found = await _db.Context.SystemSettings
            .AsNoTracking()
            .Where(s => keys.Contains(s.Key))
            .Select(s => s.Key)
            .ToListAsync();

        found.Should().BeEquivalentTo(["a.one", "b.three"]);
    }

    [Fact]
    public async Task Doc_duoc_setting_bang_so_sanh_tuong_minh_cach_CachedPrivacyNoticeProvider_dang_lam()
    {
        await SeedSettingsAsync();

        var found = await _db.Context.SystemSettings
            .AsNoTracking()
            .Where(s => s.Key == "a.one" || s.Key == "a.two")
            .ToDictionaryAsync(s => s.Key, s => s.Value);

        found.Should().HaveCount(2);
    }

    public void Dispose() => _db.Dispose();
}
