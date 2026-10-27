using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Common;

/// <summary>
/// Chuyển entity của FWK sang DTO. Map ở một chỗ duy nhất nên list, get, create, publish và clone
/// không bao giờ trả ra hai hình dạng khác nhau cho cùng một khung.
/// </summary>
/// <remarks>
/// Map bằng tay chứ không AutoMapper (CLAUDE.md §2.3): ở đây việc map không tầm thường — nó còn
/// tính <c>usedByRoundCount</c>, <c>isEditable</c> và hai cờ <c>allows*</c> mà frontend dùng để
/// bật/tắt cả một vùng form.
/// </remarks>
internal static class FrameworkProjections
{
    /// <summary>Danh sách khung. Đếm nhận định, thành phần điểm và số mốc đang dùng ngay trong SQL.</summary>
    public static IQueryable<FrameworkListItemDto> ProjectToListItem(
        this IQueryable<AssessmentFramework> query,
        IApplicationDbContext db) =>
        query.Select(f => new FrameworkListItemDto
        {
            Id = f.Id,
            Code = f.Code,
            Version = f.Version,
            MilestoneType = f.MilestoneType,
            Name = f.Name,
            Status = f.Status,
            SupersedesFrameworkId = f.SupersedesFrameworkId,
            ClaimCount = f.Claims.Count,
            ScoreComponentCount = f.ScoreComponents.Count,
            UsedByRoundCount = db.AssessmentRounds.Count(r => r.FrameworkId == f.Id),
            PublishedAt = f.PublishedAt,
            IsEditable = f.Status == FrameworkStatuses.Draft,
            CreatedAt = f.CreatedAt,
        });

    /// <summary>
    /// Một khung kèm toàn bộ nhận định, nguồn, neo tiêu chuẩn và ma trận điểm. Dùng bởi mọi
    /// endpoint trả về một khung.
    /// </summary>
    public static async Task<FrameworkDto> ReadFrameworkAsync(
        this IApplicationDbContext db,
        int frameworkId,
        CancellationToken cancellationToken)
    {
        var dto = await db.AssessmentFrameworks
            .AsNoTracking()
            .Where(f => f.Id == frameworkId)
            .Select(f => new FrameworkDto
            {
                Id = f.Id,
                Code = f.Code,
                Version = f.Version,
                MilestoneType = f.MilestoneType,
                Name = f.Name,
                SourceDocument = f.SourceDocument,
                SupersedesFrameworkId = f.SupersedesFrameworkId,
                PassScoreThreshold = f.PassScoreThreshold,
                Status = f.Status,
                PublishedAt = f.PublishedAt,
                PublishedByUserId = f.PublishedByUserId,
                PublishedByName = db.Users
                    .Where(u => u.Id == f.PublishedByUserId)
                    .Select(u => u.FullName)
                    .FirstOrDefault(),
                CreatedByUserId = f.CreatedByUserId,
                CreatedAt = f.CreatedAt,
                IsEditable = f.Status == FrameworkStatuses.Draft,
                AllowsClaimCeilings = f.MilestoneType == MilestoneTypes.EligibilityCommittee,
                AllowsScoreComponents = f.MilestoneType == MilestoneTypes.DefenseCommittee,
                UsedByRoundCount = db.AssessmentRounds.Count(r => r.FrameworkId == f.Id),
                Claims = f.Claims
                    .OrderBy(c => c.SortOrder)
                    .ThenBy(c => c.Id)
                    .Select(c => new ClaimDto
                    {
                        Id = c.Id,
                        Code = c.Code,
                        Category = c.Category,
                        Title = c.Title,
                        Description = c.Description,
                        GuidanceForTeams = c.GuidanceForTeams,
                        ValueType = c.ValueType,
                        Scope = c.Scope,
                        Comparator = c.Comparator,
                        Threshold = c.Threshold,
                        Tolerance = c.Tolerance,
                        IsCritical = c.IsCritical,
                        ConsequenceScope = c.ConsequenceScope,
                        CeilingOnNotMet = c.CeilingOnNotMet,
                        CeilingOnNeedsRevision = c.CeilingOnNeedsRevision,
                        CeilingOnFail = c.CeilingOnFail,
                        SortOrder = c.SortOrder,
                        Sources = c.Sources
                            .OrderBy(s => s.Source)
                            .Select(s => new ClaimSourceDto
                            {
                                Source = s.Source,
                                IsRequired = s.IsRequired,
                                Origin = s.Origin,
                                CheckKey = s.CheckKey,
                                PassThreshold = s.PassThreshold,
                                FailThreshold = s.FailThreshold,
                                InputHint = s.InputHint,
                            })
                            .ToList(),
                        StandardRefs = c.StandardRefs
                            .OrderBy(r => r.Standard)
                            .ThenBy(r => r.Reference)
                            .Select(r => new ClaimStandardRefDto
                            {
                                Id = r.Id,
                                Standard = r.Standard,
                                Reference = r.Reference,
                                Note = r.Note,
                            })
                            .ToList(),
                    })
                    .ToList(),
                ScoreComponents = f.ScoreComponents
                    .OrderBy(s => s.DisplayOrder)
                    .ThenBy(s => s.Id)
                    .Select(s => new ScoreComponentDto
                    {
                        Id = s.Id,
                        Code = s.Code,
                        Name = s.Name,
                        Description = s.Description,
                        MaxScore = s.MaxScore,
                        WeightPercent = s.WeightPercent,
                        ScoreScope = s.ScoreScope,
                        PassFloor = s.PassFloor,
                        DisplayOrder = s.DisplayOrder,
                    })
                    .ToList(),
            })
            .FirstOrDefaultAsync(cancellationToken);

        return dto ?? throw new NotFoundException("khung đánh giá", frameworkId);
    }

    /// <summary>Ma trận điểm của một khung, kèm tổng trọng số và trạng thái khoá.</summary>
    public static async Task<ScoreComponentSetDto> ReadScoreComponentsAsync(
        this IApplicationDbContext db,
        int frameworkId,
        CancellationToken cancellationToken)
    {
        var framework = await db.AssessmentFrameworks
            .AsNoTracking()
            .Where(f => f.Id == frameworkId)
            .Select(f => new { f.Status, f.PassScoreThreshold })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("khung đánh giá", frameworkId);

        var components = await db.ScoreComponents
            .AsNoTracking()
            .Where(s => s.FrameworkId == frameworkId)
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Id)
            .Select(s => new ScoreComponentDto
            {
                Id = s.Id,
                Code = s.Code,
                Name = s.Name,
                Description = s.Description,
                MaxScore = s.MaxScore,
                WeightPercent = s.WeightPercent,
                ScoreScope = s.ScoreScope,
                PassFloor = s.PassFloor,
                DisplayOrder = s.DisplayOrder,
            })
            .ToListAsync(cancellationToken);

        return new ScoreComponentSetDto
        {
            FrameworkId = frameworkId,
            Components = components,
            TotalWeightPercent = components.Sum(c => c.WeightPercent),
            PassScoreThreshold = framework.PassScoreThreshold,
            IsEditable = framework.Status == FrameworkStatuses.Draft,
        };
    }

    /// <summary>Một nhận định kèm nguồn và neo tiêu chuẩn — dùng bởi mọi endpoint ghi nhận định.</summary>
    public static async Task<ClaimDto> ReadClaimAsync(
        this IApplicationDbContext db,
        int claimId,
        CancellationToken cancellationToken) =>
        await db.ClaimDefinitions
            .AsNoTracking()
            .Where(c => c.Id == claimId)
            .ProjectToClaim()
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("nhận định", claimId);

    /// <summary>
    /// Nhận định sang DTO. Tách thành extension riêng để endpoint danh sách nhận định và endpoint
    /// một nhận định dùng CÙNG một phép chiếu.
    /// </summary>
    public static IQueryable<ClaimDto> ProjectToClaim(this IQueryable<ClaimDefinition> query) =>
        query.Select(c => new ClaimDto
        {
            Id = c.Id,
            Code = c.Code,
            Category = c.Category,
            Title = c.Title,
            Description = c.Description,
            GuidanceForTeams = c.GuidanceForTeams,
            ValueType = c.ValueType,
            Scope = c.Scope,
            Comparator = c.Comparator,
            Threshold = c.Threshold,
            Tolerance = c.Tolerance,
            IsCritical = c.IsCritical,
            ConsequenceScope = c.ConsequenceScope,
            CeilingOnNotMet = c.CeilingOnNotMet,
            CeilingOnNeedsRevision = c.CeilingOnNeedsRevision,
            CeilingOnFail = c.CeilingOnFail,
            SortOrder = c.SortOrder,
            Sources = c.Sources
                .OrderBy(s => s.Source)
                .Select(s => new ClaimSourceDto
                {
                    Source = s.Source,
                    IsRequired = s.IsRequired,
                    Origin = s.Origin,
                    CheckKey = s.CheckKey,
                    PassThreshold = s.PassThreshold,
                    FailThreshold = s.FailThreshold,
                    InputHint = s.InputHint,
                })
                .ToList(),
            StandardRefs = c.StandardRefs
                .OrderBy(r => r.Standard)
                .ThenBy(r => r.Reference)
                .Select(r => new ClaimStandardRefDto
                {
                    Id = r.Id,
                    Standard = r.Standard,
                    Reference = r.Reference,
                    Note = r.Note,
                })
                .ToList(),
        });
}
