using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Queries;

/// <summary>
/// FR-ACD-04 · Chuỗi mốc của một kỳ, theo ĐÚNG THỨ TỰ <c>Sequence</c> — api doc §4.2.
/// Quyền <c>any</c> đọc: mọi vai đều cần biết mốc nào đang mở để biết việc của mình.
/// </summary>
/// <remarks>
/// Không phân trang: một kỳ có 5 mốc (Fall 2026), và cả chuỗi phải đọc được trong một lần gọi để
/// vẽ được màn hình chuỗi mốc (SCR-22). Đây là ngoại lệ có chủ ý của api doc §1.6 — danh sách có
/// trần tự nhiên theo nghiệp vụ thì không cần envelope phân trang.
/// </remarks>
public sealed record ListRoundsQuery(int TermId, string? Status) : IRequest<IReadOnlyList<RoundDto>>;

internal sealed class ListRoundsQueryValidator : AbstractValidator<ListRoundsQuery>
{
    public ListRoundsQueryValidator()
    {
        RuleFor(x => x.Status)
            .Must(RoundStatuses.IsValid)
            .When(x => x.Status is not null)
            .WithMessage($"`status` phải là một trong: {string.Join(", ", RoundStatuses.All)}.");
    }
}

/// <summary>FR-ACD-04 · Đọc chuỗi mốc của kỳ.</summary>
/// <remarks>Lỗi: VALIDATION_FAILED · NOT_FOUND.</remarks>
public sealed class ListRoundsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListRoundsQuery, IReadOnlyList<RoundDto>>
{
    public async Task<IReadOnlyList<RoundDto>> Handle(
        ListRoundsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.Terms.AnyAsync(t => t.Id == request.TermId, cancellationToken))
        {
            throw new NotFoundException("kỳ học", request.TermId);
        }

        var query = db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.TermId == request.TermId);

        if (request.Status is not null)
        {
            query = query.Where(r => r.Status == request.Status);
        }

        return await query
            .OrderBy(r => r.Sequence)
            .ProjectToDto()
            .ToListAsync(cancellationToken);
    }
}

/// <summary>FR-ACD-04 · Chi tiết một mốc — api doc §4.2.</summary>
public sealed record GetRoundQuery(int RoundId) : IRequest<RoundDto>;

/// <summary>FR-ACD-04 · Một mốc kèm vai hội đồng, tài liệu bắt buộc và khung đang trỏ tới.</summary>
/// <remarks>Lỗi: NOT_FOUND.</remarks>
public sealed class GetRoundQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetRoundQuery, RoundDto>
{
    public async Task<RoundDto> Handle(GetRoundQuery request, CancellationToken cancellationToken) =>
        await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == request.RoundId)
            .ProjectToDto()
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("mốc đánh giá", request.RoundId);
}

/// <summary>FR-ACD-04 · Tập tài liệu bắt buộc của một mốc — api doc §4.2.</summary>
public sealed record GetRoundRequiredArtifactTypesQuery(int RoundId)
    : IRequest<RoundRequiredArtifactTypesDto>;

/// <summary>Response của <see cref="GetRoundRequiredArtifactTypesQuery"/>.</summary>
public sealed record RoundRequiredArtifactTypesDto
{
    public required int RoundId { get; init; }

    /// <summary>Tag đang bắt buộc, theo <c>SortOrder</c> của tag.</summary>
    public required IReadOnlyList<RoundArtifactTypeDto> Required { get; init; }

    /// <summary>
    /// Mọi tag đang <c>IsActive = 1</c> — để frontend vẽ được danh sách chọn mà không phải gọi
    /// thêm endpoint của module EVD (chưa có).
    /// </summary>
    public required IReadOnlyList<RoundArtifactTypeDto> Available { get; init; }

    /// <summary><c>true</c> = mốc còn <c>Draft</c>/<c>SlotRegistration</c> nên tập này sửa được.</summary>
    public required bool IsConfigurable { get; init; }
}

/// <summary>Một tag tài liệu.</summary>
public sealed record RoundArtifactTypeDto
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required int SortOrder { get; init; }
    public required bool IsActive { get; init; }
}

/// <summary>
/// FR-ACD-04 · Đọc tập tài liệu bắt buộc của mốc, kèm danh mục tag đang hoạt động.
/// </summary>
/// <remarks>
/// Trả cả <c>required</c> và <c>available</c> trong một lần gọi: màn hình cấu hình mốc cần đúng
/// hai danh sách này cạnh nhau, và tag đã bị vô hiệu hoá nhưng VẪN đang bắt buộc phải hiện ra —
/// đó là một cấu hình cũ mà PM cần biết để sửa.
/// </remarks>
public sealed class GetRoundRequiredArtifactTypesQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetRoundRequiredArtifactTypesQuery, RoundRequiredArtifactTypesDto>
{
    public async Task<RoundRequiredArtifactTypesDto> Handle(
        GetRoundRequiredArtifactTypesQuery request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == request.RoundId)
            .Select(r => new { r.Id, r.Status })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        var required = await db.RoundRequiredArtifactTypes
            .AsNoTracking()
            .Where(a => a.RoundId == request.RoundId)
            .OrderBy(a => a.ArtifactType.SortOrder)
            .Select(a => new RoundArtifactTypeDto
            {
                Code = a.ArtifactTypeCode,
                Name = a.ArtifactType.Name,
                SortOrder = a.ArtifactType.SortOrder,
                IsActive = a.ArtifactType.IsActive,
            })
            .ToListAsync(cancellationToken);

        var available = await db.ArtifactTypes
            .AsNoTracking()
            .Where(a => a.IsActive)
            .OrderBy(a => a.SortOrder)
            .Select(a => new RoundArtifactTypeDto
            {
                Code = a.Code,
                Name = a.Name,
                SortOrder = a.SortOrder,
                IsActive = a.IsActive,
            })
            .ToListAsync(cancellationToken);

        return new RoundRequiredArtifactTypesDto
        {
            RoundId = round.Id,
            Required = required,
            Available = available,
            IsConfigurable = round.Status is RoundStatuses.Draft or RoundStatuses.SlotRegistration,
        };
    }
}
