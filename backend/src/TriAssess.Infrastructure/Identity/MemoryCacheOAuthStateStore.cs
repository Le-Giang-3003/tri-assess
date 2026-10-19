using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;

namespace TriAssess.Infrastructure.Identity;

/// <summary>
/// Giữ <c>state</c> và <c>code_verifier</c> của luồng OAuth trong bộ nhớ tiến trình.
/// </summary>
/// <remarks>
/// <para>
/// HẠN CHẾ ĐÃ BIẾT, có chủ ý: dữ liệu mất khi tiến trình khởi động lại, và không chia sẻ được
/// giữa nhiều instance. Hệ quả duy nhất là người dùng đang ở trang Google phải bấm đăng nhập
/// lại — không mất dữ liệu nghiệp vụ nào.
/// </para>
/// <para>
/// Khi chạy nhiều instance thì đổi sang Redis hoặc một bảng, chỉ cần thay implementation của
/// <see cref="IOAuthStateStore"/>. Dựng sẵn hạ tầng phân tán cho việc này lúc này là phức tạp
/// ở chỗ không cần phức tạp (CLAUDE.md §2.4).
/// </para>
/// </remarks>
public sealed class MemoryCacheOAuthStateStore(
    IMemoryCache cache,
    IOptions<AuthOptions> authOptions,
    IDateTimeProvider clock)
    : IOAuthStateStore
{
    private const string KeyPrefix = "oauth-state:";

    private readonly AuthOptions _auth = authOptions.Value;

    public DateTime Save(string state, OAuthStateEntry entry)
    {
        var lifetime = TimeSpan.FromMinutes(_auth.OAuthStateLifetimeMinutes);
        var expiresAt = clock.UtcNow.Add(lifetime);

        cache.Set(KeyPrefix + state, entry, lifetime);

        return expiresAt;
    }

    /// <summary>
    /// Lấy ra và XOÁ ngay. Nhờ vậy một <c>state</c> chỉ dùng được một lần — gửi lại cùng giá trị
    /// sẽ ra <c>INVALID_STATE</c>.
    /// </summary>
    public OAuthStateEntry? Consume(string state)
    {
        var key = KeyPrefix + state;

        if (!cache.TryGetValue(key, out OAuthStateEntry? entry)) return null;

        cache.Remove(key);
        return entry;
    }
}
