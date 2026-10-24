using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Academic.Queries;

/// <summary>
/// FR-ACD-09 · Xem TRƯỚC cái gì được clone và cái gì KHÔNG — api doc §4.2.
/// </summary>
/// <remarks>
/// Endpoint riêng vì danh sách "không clone" quan trọng không kém danh sách "clone": PM phải biết
/// trước rằng mọi hạn và slot sẽ về <c>null</c> và họ phải đặt lại, nếu không họ sẽ tưởng clone là
/// xong việc.
/// </remarks>
public sealed record GetCloneRoundsPreviewQuery(
    int TargetTermId,
    int SourceTermId,
    string? FrameworkStrategy) : IRequest<CloneRoundsPreviewDto>;

internal sealed class GetCloneRoundsPreviewQueryValidator : AbstractValidator<GetCloneRoundsPreviewQuery>
{
    public GetCloneRoundsPreviewQueryValidator()
    {
        RuleFor(x => x.FrameworkStrategy)
            .Must(FrameworkStrategies.IsValid)
            .When(x => x.FrameworkStrategy is not null)
            .WithMessage($"`frameworkStrategy` phải là một trong: {string.Join(", ", FrameworkStrategies.All)}.");

        RuleFor(x => x.SourceTermId)
            .NotEqual(x => x.TargetTermId)
            .WithMessage("Kỳ nguồn và kỳ đích phải khác nhau.");
    }
}

/// <summary>Kết quả xem trước một lần clone — api doc §4.2.</summary>
public sealed record CloneRoundsPreviewDto
{
    public required int SourceTermId { get; init; }
    public required int TargetTermId { get; init; }

    /// <summary>Chiến lược được xem trước; mặc định <c>KeepVersion</c>.</summary>
    public required string FrameworkStrategy { get; init; }

    /// <summary><c>true</c> = clone được ngay. <c>false</c> thì <c>blockers</c> nói vì sao không.</summary>
    public required bool CanClone { get; init; }

    /// <summary>Lý do chưa clone được; rỗng khi <c>canClone = true</c>.</summary>
    public required IReadOnlyList<string> Blockers { get; init; }

    /// <summary>Từng mốc sẽ được tạo, kèm khung mà nó sẽ trỏ tới theo chiến lược đã chọn.</summary>
    public required IReadOnlyList<CloneRoundPreviewItemDto> Rounds { get; init; }

    /// <summary>
    /// Những thứ KHÔNG được clone, nói bằng tiếng người. Danh sách này là nội dung chính của màn
    /// hình xác nhận clone.
    /// </summary>
    public required IReadOnlyList<string> NotCloned { get; init; }
}

/// <summary>Một mốc trong bản xem trước.</summary>
public sealed record CloneRoundPreviewItemDto
{
    public required int SourceRoundId { get; init; }
    public required int Sequence { get; init; }
    public required string MilestoneType { get; init; }
    public required string OutcomeMode { get; init; }
    public required string Name { get; init; }

    /// <summary>Số vai hội đồng sẽ được clone.</summary>
    public required int CouncilRoleCount { get; init; }

    /// <summary>Tag tài liệu bắt buộc sẽ được clone.</summary>
    public required IReadOnlyList<string> RequiredArtifactTypes { get; init; }

    /// <summary>Khung mà mốc đích sẽ trỏ tới; <c>null</c> với mốc <c>SecondDefense</c>.</summary>
    public required CloneFrameworkPreviewDto? Framework { get; init; }

    /// <summary>
    /// Thứ tự của mốc nguồn trong kỳ đích sau khi ÁNH XẠ LẠI; <c>null</c> nếu mốc không có mốc
    /// nguồn, hoặc mốc nguồn trỏ ra ngoài kỳ nên không ánh xạ được (FR-ACD-09).
    /// </summary>
    public required int? MappedSourceRoundSequence { get; init; }
}

/// <summary>Khung mà một mốc sẽ trỏ tới sau clone.</summary>
public sealed record CloneFrameworkPreviewDto
{
    public required int Id { get; init; }
    public required string Code { get; init; }
    public required int Version { get; init; }

    /// <summary>
    /// <c>true</c> = chiến lược <c>LatestPublished</c> đã chọn một phiên bản KHÁC phiên bản kỳ
    /// nguồn đang dùng. PM cần thấy rõ điều này trước khi bấm clone.
    /// </summary>
    public required bool ChangedFromSource { get; init; }
}

/// <summary>
/// FR-ACD-09 · Dựng bản xem trước: chuỗi mốc sẽ tạo, khung mỗi mốc sẽ trỏ tới, phần bị bỏ lại, và
/// các lý do chưa clone được.
/// </summary>
/// <remarks>
/// <para>Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// KHÔNG ném lỗi khi chưa clone được: query này tồn tại để TRẢ LỜI câu "clone được chưa", nên
/// "chưa được" là một câu trả lời hợp lệ, không phải một lỗi. Command clone mới là chỗ từ chối.
/// </para>
/// </remarks>
public sealed class GetCloneRoundsPreviewQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCloneRoundsPreviewQuery, CloneRoundsPreviewDto>
{
    /// <summary>Những thứ FR-ACD-09 nói rõ là KHÔNG clone.</summary>
    private static readonly IReadOnlyList<string> NotClonedItems =
    [
        "Ngày và các hạn cụ thể — mọi mốc mới có hạn đăng ký slot null, PM phải đặt lại",
        "Slot thời gian (TimeSlots) — phải sinh lại cho kỳ mới",
        "Đăng ký lịch rảnh của nhóm và giảng viên",
        "Hội đồng và thành viên hội đồng",
        "Nhóm, thành viên nhóm và phân công GVHD",
        "Minh chứng, quan sát, điểm và quyết định",
    ];

    public async Task<CloneRoundsPreviewDto> Handle(
        GetCloneRoundsPreviewQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.Terms.AnyAsync(t => t.Id == request.SourceTermId, cancellationToken))
        {
            throw new NotFoundException("kỳ nguồn", request.SourceTermId);
        }

        if (!await db.Terms.AnyAsync(t => t.Id == request.TargetTermId, cancellationToken))
        {
            throw new NotFoundException("kỳ đích", request.TargetTermId);
        }

        var strategy = request.FrameworkStrategy ?? FrameworkStrategies.KeepVersion;
        var blockers = new List<string>();

        var targetRoundCount = await db.AssessmentRounds
            .CountAsync(r => r.TermId == request.TargetTermId, cancellationToken);

        if (targetRoundCount > 0)
        {
            blockers.Add($"Kỳ đích đã có {targetRoundCount} mốc; FR-ACD-09 chỉ clone vào kỳ chưa có mốc nào.");
        }

        var sourceRounds = await db.AssessmentRounds
            .AsNoTracking()
            .Include(r => r.CouncilRoles)
            .Include(r => r.RequiredArtifactTypes)
            .Include(r => r.Framework)
            .Where(r => r.TermId == request.SourceTermId)
            .OrderBy(r => r.Sequence)
            .ToListAsync(cancellationToken);

        if (sourceRounds.Count == 0)
        {
            blockers.Add("Kỳ nguồn không có mốc nào để clone.");
        }

        var sequenceBySourceRoundId = sourceRounds.ToDictionary(r => r.Id, r => r.Sequence);
        var rounds = new List<CloneRoundPreviewItemDto>(sourceRounds.Count);

        foreach (var source in sourceRounds)
        {
            var (framework, frameworkBlocker) =
                await ResolveFrameworkPreviewAsync(source, strategy, cancellationToken);

            if (frameworkBlocker is not null) blockers.Add(frameworkBlocker);

            rounds.Add(new CloneRoundPreviewItemDto
            {
                SourceRoundId = source.Id,
                Sequence = source.Sequence,
                MilestoneType = source.MilestoneType,
                OutcomeMode = source.OutcomeMode,
                Name = source.Name,
                CouncilRoleCount = source.CouncilRoles.Count,
                RequiredArtifactTypes = source.RequiredArtifactTypes
                    .Select(a => a.ArtifactTypeCode)
                    .OrderBy(code => code)
                    .ToList(),
                Framework = framework,
                MappedSourceRoundSequence = source.SourceRoundId is null
                    ? null
                    : sequenceBySourceRoundId.TryGetValue(source.SourceRoundId.Value, out var sequence)
                        ? sequence
                        : null,
            });
        }

        return new CloneRoundsPreviewDto
        {
            SourceTermId = request.SourceTermId,
            TargetTermId = request.TargetTermId,
            FrameworkStrategy = strategy,
            CanClone = blockers.Count == 0,
            Blockers = blockers,
            Rounds = rounds,
            NotCloned = NotClonedItems,
        };
    }

    /// <summary>
    /// Khung mà một mốc sẽ trỏ tới, hoặc lý do không chọn được khung nào.
    /// </summary>
    private async Task<(CloneFrameworkPreviewDto? Framework, string? Blocker)> ResolveFrameworkPreviewAsync(
        AssessmentRound source,
        string strategy,
        CancellationToken cancellationToken)
    {
        if (source.Framework is null) return (null, null);

        if (strategy == FrameworkStrategies.KeepVersion)
        {
            return (new CloneFrameworkPreviewDto
            {
                Id = source.Framework.Id,
                Code = source.Framework.Code,
                Version = source.Framework.Version,
                ChangedFromSource = false,
            }, null);
        }

        var latest = await db.AssessmentFrameworks
            .AsNoTracking()
            .Where(f => f.Code == source.Framework.Code
                        && f.MilestoneType == source.MilestoneType
                        && f.Status == FrameworkStatuses.Published)
            .OrderByDescending(f => f.Version)
            .Select(f => new { f.Id, f.Code, f.Version })
            .FirstOrDefaultAsync(cancellationToken);

        if (latest is null)
        {
            return (null,
                $"Mốc \"{source.Name}\": không có phiên bản Published nào của khung "
                + $"{source.Framework.Code} cho loại mốc {source.MilestoneType}.");
        }

        return (new CloneFrameworkPreviewDto
        {
            Id = latest.Id,
            Code = latest.Code,
            Version = latest.Version,
            ChangedFromSource = latest.Id != source.Framework.Id,
        }, null);
    }
}
