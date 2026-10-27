using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Models;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Queries;

/// <summary>FR-FWK-01 · Danh sách khung đánh giá — <c>docs/api/fwk.md</c>, màn hình SCR-17.</summary>
public sealed record ListFrameworksQuery(
    string? Q,
    string? MilestoneType,
    string? Status,
    int Page = 1,
    int PageSize = Paging.DefaultPageSize,
    string? Sort = null) : IRequest<PagedResult<FrameworkListItemDto>>;

internal sealed class ListFrameworksQueryValidator : AbstractValidator<ListFrameworksQuery>
{
    public ListFrameworksQueryValidator()
    {
        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();

        RuleFor(x => x.MilestoneType)
            .Must(value => value is not null && MilestoneTypes.WithOwnFramework.Contains(value))
            .When(x => x.MilestoneType is not null)
            .WithMessage($"`milestoneType` phải là một trong: {string.Join(", ", MilestoneTypes.WithOwnFramework)}.");

        RuleFor(x => x.Status)
            .Must(FrameworkStatuses.IsValid)
            .When(x => x.Status is not null)
            .WithMessage($"`status` phải là một trong: {string.Join(", ", FrameworkStatuses.All)}.");

        RuleFor(x => x.Sort)
            .Must(FrameworkSorting.IsSupported)
            .When(x => !string.IsNullOrWhiteSpace(x.Sort))
            .WithMessage($"`sort` chỉ nhận: {string.Join(", ", FrameworkSorting.Supported)}.");
    }
}

/// <summary>
/// FR-FWK-01 · Lọc theo loại mốc và trạng thái, tìm theo mã hoặc tên. Sắp mặc định theo mã TĂNG
/// rồi phiên bản GIẢM — mọi phiên bản của một mã nằm liền nhau, bản mới nhất ở trên.
/// </summary>
/// <remarks>Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.</remarks>
public sealed class ListFrameworksQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListFrameworksQuery, PagedResult<FrameworkListItemDto>>
{
    public Task<PagedResult<FrameworkListItemDto>> Handle(
        ListFrameworksQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.AssessmentFrameworks.AsNoTracking();

        if (request.MilestoneType is not null)
        {
            query = query.Where(f => f.MilestoneType == request.MilestoneType);
        }

        if (request.Status is not null)
        {
            query = query.Where(f => f.Status == request.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim();
            query = query.Where(f => EF.Functions.Like(f.Code, $"%{term}%")
                                     || EF.Functions.Like(f.Name, $"%{term}%"));
        }

        return FrameworkSorting
            .Apply(query, request.Sort)
            .ProjectToListItem(db)
            .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);
    }
}

/// <summary>
/// Sắp xếp cho danh sách khung — api doc README §1.5. Danh sách field cho phép là HỮU HẠN và khai
/// tường minh: nhận field tuỳ ý từ query string rồi dựng biểu thức động là một đường để người gọi
/// sắp theo cột họ không được xem.
/// </summary>
internal static class FrameworkSorting
{
    public static readonly IReadOnlyList<string> Supported =
        ["code", "-code", "version", "-version", "publishedAt", "-publishedAt", "createdAt", "-createdAt"];

    public static bool IsSupported(string? sort) => sort is not null && Supported.Contains(sort);

    public static IQueryable<AssessmentFramework> Apply(IQueryable<AssessmentFramework> query, string? sort) =>
        sort switch
        {
            "code" => query.OrderBy(f => f.Code).ThenByDescending(f => f.Version),
            "-code" => query.OrderByDescending(f => f.Code).ThenByDescending(f => f.Version),
            "version" => query.OrderBy(f => f.Version).ThenBy(f => f.Code),
            "-version" => query.OrderByDescending(f => f.Version).ThenBy(f => f.Code),
            "publishedAt" => query.OrderBy(f => f.PublishedAt).ThenBy(f => f.Id),
            "-publishedAt" => query.OrderByDescending(f => f.PublishedAt).ThenByDescending(f => f.Id),
            "createdAt" => query.OrderBy(f => f.CreatedAt).ThenBy(f => f.Id),
            "-createdAt" => query.OrderByDescending(f => f.CreatedAt).ThenByDescending(f => f.Id),

            // Mặc định: mọi phiên bản của một mã nằm liền nhau, bản mới nhất ở trên.
            _ => query.OrderBy(f => f.Code).ThenByDescending(f => f.Version),
        };
}

/// <summary>FR-FWK-01 · Chi tiết một khung kèm toàn bộ nhận định — <c>docs/api/fwk.md</c>, SCR-18.</summary>
public sealed record GetFrameworkQuery(int FrameworkId) : IRequest<FrameworkDto>;

/// <summary>FR-FWK-01 · Một khung theo id.</summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class GetFrameworkQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetFrameworkQuery, FrameworkDto>
{
    public Task<FrameworkDto> Handle(GetFrameworkQuery request, CancellationToken cancellationToken) =>
        db.ReadFrameworkAsync(request.FrameworkId, cancellationToken);
}
