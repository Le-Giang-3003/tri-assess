using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Infrastructure.SystemConfig;

/// <summary>
/// Đọc thông báo xử lý dữ liệu từ <c>PrivacyNoticeVersions</c>, có cache.
/// </summary>
/// <remarks>
/// Cache là cần thiết chứ không phải tối ưu sớm: màn chặn của BR-38 kiểm phiên bản hiện hành ở
/// MỌI request. Cache chứa DANH SÁCH phiên bản chưa rút (chỉ vài dòng mỗi kỳ), còn việc phiên bản
/// nào là hiện hành thì tính theo đồng hồ ở mỗi lần gọi — tới <c>EffectiveAt</c> là đổi ngay dù
/// cache chưa hết hạn. Đăng hoặc rút phiên bản gọi <see cref="InvalidateCache"/>.
/// </remarks>
public sealed class CachedPrivacyNoticeProvider(
    ApplicationDbContext db,
    IMemoryCache cache,
    IDateTimeProvider clock)
    : IPrivacyNoticeProvider
{
    private const string CacheKey = "privacy-notice:versions";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);

    public async Task<PrivacyNoticeContent> GetCurrentAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var versions = await GetEffectiveVersionsAsync(cancellationToken);

        return versions.LastOrDefault(v => v.EffectiveAtUtc <= now)
            ?? throw new PrivacyNoticeNotConfiguredException();
    }

    public async Task<PrivacyNoticeContent?> GetUpcomingAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var versions = await GetEffectiveVersionsAsync(cancellationToken);

        return versions.FirstOrDefault(v => v.EffectiveAtUtc > now);
    }

    public Task<LastAcknowledgement?> GetLastAcknowledgementAsync(int userId, CancellationToken cancellationToken) =>
        db.PrivacyNoticeAcknowledgements
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.AcknowledgedAt)
            .Select(a => new LastAcknowledgement(a.NoticeVersion, a.ResearchConsent))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> HasAcknowledgedAsync(int userId, int version, CancellationToken cancellationToken) =>
        db.PrivacyNoticeAcknowledgements
            .AsNoTracking()
            .AnyAsync(a => a.UserId == userId && a.NoticeVersion == version, cancellationToken);

    public void InvalidateCache() => cache.Remove(CacheKey);

    /// <summary>Phiên bản chưa rút, sắp theo <c>EffectiveAt</c> tăng dần.</summary>
    private async Task<IReadOnlyList<PrivacyNoticeContent>> GetEffectiveVersionsAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey, out IReadOnlyList<PrivacyNoticeContent>? cached) && cached is not null)
        {
            return cached;
        }

        var versions = await db.PrivacyNoticeVersions
            .AsNoTracking()
            .Where(v => v.WithdrawnAt == null)
            .OrderBy(v => v.EffectiveAt)
            .ThenBy(v => v.Version)
            .Select(v => new PrivacyNoticeContent(
                v.Version,
                v.ContentMarkdown,
                DateTime.SpecifyKind(v.EffectiveAt, DateTimeKind.Utc)))
            .ToListAsync(cancellationToken);

        cache.Set(CacheKey, (IReadOnlyList<PrivacyNoticeContent>)versions, CacheDuration);

        return versions;
    }
}

/// <summary>
/// 500 · Chưa có phiên bản thông báo xử lý dữ liệu nào đang hiệu lực.
/// </summary>
/// <remarks>
/// Để ở Infrastructure vì chỉ provider này phát hiện được. Kế thừa <see cref="AppException"/>
/// nên middleware vẫn biến nó thành Problem Details có mã rõ ràng, thay vì ra
/// <c>INTERNAL_ERROR</c> chung chung.
/// </remarks>
public sealed class PrivacyNoticeNotConfiguredException()
    : AppException(
        ErrorCodes.PrivacyNoticeNotConfigured,
        "Chưa cấu hình thông báo xử lý dữ liệu",
        "Chưa có phiên bản thông báo xử lý dữ liệu nào đang hiệu lực. Seeder tạo phiên bản 1 lúc khởi động; "
        + "Admin đăng phiên bản chính thức qua POST /privacy-notice/versions (FR-USR-05).")
{
    public override int StatusCode => 500;
    public override ErrorSource ErrorSource => ErrorSource.Unexpected;
}
