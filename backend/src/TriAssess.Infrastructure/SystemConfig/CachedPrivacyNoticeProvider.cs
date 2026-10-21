using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.SystemConfig;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Infrastructure.SystemConfig;

/// <summary>
/// Đọc thông báo xử lý dữ liệu hiện hành từ <c>SystemSettings</c>, có cache.
/// </summary>
/// <remarks>
/// Cache là cần thiết chứ không phải tối ưu sớm: màn chặn của BR-38 kiểm phiên bản hiện hành ở
/// MỌI request, nên không cache sẽ thành một truy vấn settings cho mỗi request.
/// Thời gian cache ngắn (60 giây) để Admin publish phiên bản mới thì có hiệu lực gần như ngay;
/// endpoint publish gọi <see cref="InvalidateCache"/> nên thực tế là tức thì.
/// </remarks>
public sealed class CachedPrivacyNoticeProvider(
    ApplicationDbContext db,
    IMemoryCache cache)
    : IPrivacyNoticeProvider
{
    private const string CacheKey = "privacy-notice:current";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);

    public async Task<PrivacyNoticeContent> GetCurrentAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey, out PrivacyNoticeContent? cached) && cached is not null)
        {
            return cached;
        }

        var settings = await db.SystemSettings
            .AsNoTracking()
            .Where(s => s.Key == SystemSettingKeys.PrivacyNoticeVersion
                     || s.Key == SystemSettingKeys.PrivacyNoticeText
                     || s.Key == SystemSettingKeys.PrivacyNoticeEffectiveAt)
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        if (!settings.TryGetValue(SystemSettingKeys.PrivacyNoticeVersion, out var version)
            || string.IsNullOrWhiteSpace(version))
        {
            // Lỗi CẤU HÌNH của Admin, không phải lỗi của người dùng — nên 500 kèm mã riêng
            // chứ không 403, để người vận hành biết phải đi sửa settings.
            throw new PrivacyNoticeNotConfiguredException();
        }

        settings.TryGetValue(SystemSettingKeys.PrivacyNoticeText, out var text);
        settings.TryGetValue(SystemSettingKeys.PrivacyNoticeEffectiveAt, out var effectiveAtRaw);

        DateTime? effectiveAt = DateTime.TryParse(
            effectiveAtRaw,
            null,
            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal,
            out var parsed)
            ? parsed
            : null;

        var notice = new PrivacyNoticeContent(version, text ?? string.Empty, effectiveAt);

        cache.Set(CacheKey, notice, CacheDuration);

        return notice;
    }

    public Task<LastAcknowledgement?> GetLastAcknowledgementAsync(int userId, CancellationToken cancellationToken) =>
        db.PrivacyNoticeAcknowledgements
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.AcknowledgedAt)
            .Select(a => new LastAcknowledgement(a.NoticeVersion, a.ResearchConsent))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> HasAcknowledgedAsync(int userId, string version, CancellationToken cancellationToken) =>
        db.PrivacyNoticeAcknowledgements
            .AsNoTracking()
            .AnyAsync(a => a.UserId == userId && a.NoticeVersion == version, cancellationToken);

    public void InvalidateCache() => cache.Remove(CacheKey);
}

/// <summary>
/// 500 · Chưa cấu hình <c>privacy.notice_version</c> trong <c>SystemSettings</c>.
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
        $"Thiếu setting '{SystemSettingKeys.PrivacyNoticeVersion}'. Admin phải soạn thông báo trước khi người dùng đăng nhập (FR-USR-05).")
{
    public override int StatusCode => 500;
    public override ErrorSource ErrorSource => ErrorSource.Unexpected;
}
