using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace TriAssess.Application.Common.Models;

/// <summary>Envelope của mọi endpoint danh sách — api doc §1.6.</summary>
public record PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }

    /// <summary>1-based.</summary>
    public required int Page { get; init; }

    public required int PageSize { get; init; }

    /// <summary>Tổng SAU khi lọc và SAU khi áp phân quyền.</summary>
    public required int TotalItems { get; init; }

    public required int TotalPages { get; init; }
}

/// <summary>Phân trang dùng chung — api doc §1.6.</summary>
public static class Paging
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 200;

    /// <summary>
    /// Đếm rồi lấy đúng một trang. Query đã phải được sắp xếp — phân trang trên tập không có thứ
    /// tự cho kết quả khác nhau giữa các lần gọi.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> orderedQuery,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var totalItems = await orderedQuery.CountAsync(cancellationToken);

        var items = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = totalItems == 0 ? 0 : (int)Math.Ceiling(totalItems / (double)pageSize),
        };
    }

    /// <summary>Luật của <c>page</c> — dùng trong validator của mọi query danh sách.</summary>
    public static IRuleBuilderOptions<T, int> MustBeValidPage<T>(this IRuleBuilder<T, int> rule) =>
        rule.GreaterThanOrEqualTo(1).WithMessage("page phải ≥ 1.");

    /// <summary>Luật của <c>pageSize</c> — dùng trong validator của mọi query danh sách.</summary>
    public static IRuleBuilderOptions<T, int> MustBeValidPageSize<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1, MaxPageSize).WithMessage($"pageSize phải trong khoảng 1–{MaxPageSize}.");
}
