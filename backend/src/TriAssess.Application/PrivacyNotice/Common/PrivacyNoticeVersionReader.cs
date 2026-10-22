using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.PrivacyNotice.Common;

/// <summary>Một phiên bản thông báo ở dạng danh sách — api doc §4.1.10 <c>PrivacyNoticeVersionSummary</c>.</summary>
public record PrivacyNoticeVersionSummaryDto
{
    public required int Version { get; init; }

    /// <summary><c>Current</c> · <c>Pending</c> · <c>Superseded</c> · <c>Withdrawn</c>.</summary>
    public required string Status { get; init; }

    public required DateTime EffectiveAt { get; init; }
    public required DateTime PublishedAt { get; init; }

    /// <summary><c>null</c> với phiên bản seed lúc deploy.</summary>
    public required UserReferenceDto? PublishedBy { get; init; }

    public required DateTime? WithdrawnAt { get; init; }

    /// <summary>Số tài khoản ĐANG HOẠT ĐỘNG đã xác nhận phiên bản này.</summary>
    public required int AcknowledgedCount { get; init; }
}

/// <summary>Một phiên bản thông báo kèm năm mục nội dung — api doc §4.1.10 <c>PrivacyNoticeVersionDetail</c>.</summary>
public sealed record PrivacyNoticeVersionDetailDto : PrivacyNoticeVersionSummaryDto
{
    public required string DataCollected { get; init; }
    public required string Purposes { get; init; }
    public required string Retention { get; init; }
    public required string LlmDisclosure { get; init; }
    public required string Contact { get; init; }
    public required string ContentMarkdown { get; init; }
}

/// <summary>Bốn trạng thái của một phiên bản — tính lúc đọc, không lưu.</summary>
public static class PrivacyNoticeStatuses
{
    public const string Current = "Current";
    public const string Pending = "Pending";
    public const string Superseded = "Superseded";
    public const string Withdrawn = "Withdrawn";
}

/// <summary>
/// Đọc phiên bản thông báo ở dạng ADM xem — dùng chung bởi các query và command của FR-USR-05 để mọi
/// chỗ tính trạng thái theo đúng một cách (Database Design v3.8 §12.5).
/// </summary>
public sealed class PrivacyNoticeVersionReader(IApplicationDbContext db, IDateTimeProvider clock)
{
    /// <summary>Mọi phiên bản, mới nhất trước.</summary>
    public async Task<IReadOnlyList<PrivacyNoticeVersionSummaryDto>> ListAsync(CancellationToken cancellationToken)
    {
        var versions = await db.PrivacyNoticeVersions.AsNoTracking()
            .OrderByDescending(v => v.Version)
            .ToListAsync(cancellationToken);

        var context = await LoadContextAsync(versions, cancellationToken);
        return versions.Select(v => ToSummary(v, context)).ToList();
    }

    /// <summary><c>null</c> nếu không có phiên bản đó.</summary>
    public async Task<PrivacyNoticeVersionDetailDto?> GetAsync(int version, CancellationToken cancellationToken)
    {
        var entity = await db.PrivacyNoticeVersions.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Version == version, cancellationToken);

        if (entity is null) return null;

        var context = await LoadContextAsync([entity], cancellationToken);
        var summary = ToSummary(entity, context);

        return new PrivacyNoticeVersionDetailDto
        {
            Version = summary.Version,
            Status = summary.Status,
            EffectiveAt = summary.EffectiveAt,
            PublishedAt = summary.PublishedAt,
            PublishedBy = summary.PublishedBy,
            WithdrawnAt = summary.WithdrawnAt,
            AcknowledgedCount = summary.AcknowledgedCount,
            DataCollected = entity.DataCollected,
            Purposes = entity.Purposes,
            Retention = entity.Retention,
            LlmDisclosure = entity.LlmDisclosure,
            Contact = entity.Contact,
            ContentMarkdown = entity.ContentMarkdown,
        };
    }

    /// <summary>
    /// Số của phiên bản hiện hành: phiên bản chưa rút có <c>EffectiveAt</c> muộn nhất đã tới.
    /// <c>null</c> nếu chưa có.
    /// </summary>
    public Task<int?> GetCurrentVersionNumberAsync(DateTime utcNow, CancellationToken cancellationToken) =>
        db.PrivacyNoticeVersions.AsNoTracking()
            .Where(v => v.WithdrawnAt == null && v.EffectiveAt <= utcNow)
            .OrderByDescending(v => v.EffectiveAt)
            .ThenByDescending(v => v.Version)
            .Select(v => (int?)v.Version)
            .FirstOrDefaultAsync(cancellationToken);

    private sealed record ReadContext(
        DateTime Now,
        int? CurrentVersion,
        IReadOnlyDictionary<int, int> AcknowledgedCounts,
        IReadOnlyDictionary<int, UserReferenceDto> Publishers);

    private async Task<ReadContext> LoadContextAsync(
        IReadOnlyCollection<PrivacyNoticeVersion> versions,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var versionNumbers = versions.Select(v => v.Version).ToList();

        var counts = await db.PrivacyNoticeAcknowledgements.AsNoTracking()
            .Where(a => versionNumbers.Contains(a.NoticeVersion) && a.User.IsActive)
            .GroupBy(a => a.NoticeVersion)
            .Select(g => new { Version = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Version, x => x.Count, cancellationToken);

        var publisherIds = versions.Where(v => v.PublishedByUserId.HasValue)
            .Select(v => v.PublishedByUserId!.Value).Distinct().ToList();

        var publishers = await db.Users.AsNoTracking()
            .Where(u => publisherIds.Contains(u.Id))
            .Select(u => new UserReferenceDto { Id = u.Id, Email = u.Email, FullName = u.FullName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        return new ReadContext(now, await GetCurrentVersionNumberAsync(now, cancellationToken), counts, publishers);
    }

    private static PrivacyNoticeVersionSummaryDto ToSummary(PrivacyNoticeVersion v, ReadContext context) => new()
    {
        Version = v.Version,
        Status = v.IsWithdrawn ? PrivacyNoticeStatuses.Withdrawn
            : !v.HasTakenEffect(context.Now) ? PrivacyNoticeStatuses.Pending
            : v.Version == context.CurrentVersion ? PrivacyNoticeStatuses.Current
            : PrivacyNoticeStatuses.Superseded,
        EffectiveAt = v.EffectiveAt,
        PublishedAt = v.PublishedAt,
        PublishedBy = v.PublishedByUserId is { } id && context.Publishers.TryGetValue(id, out var user) ? user : null,
        WithdrawnAt = v.WithdrawnAt,
        AcknowledgedCount = context.AcknowledgedCounts.GetValueOrDefault(v.Version),
    };
}
