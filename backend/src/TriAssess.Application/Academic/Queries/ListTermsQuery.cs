using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Queries;

/// <summary>
/// FR-ACD-01 · Danh sách kỳ học — api doc §4.2. Quyền <c>any</c>: mọi người đăng nhập đều cần
/// biết kỳ nào đang chạy để chọn ở màn hình của mình.
/// </summary>
public sealed record ListTermsQuery(
    string? Q,
    string? Status,
    int Page = 1,
    int PageSize = Paging.DefaultPageSize,
    string? Sort = null) : IRequest<PagedResult<TermDto>>;

internal sealed class ListTermsQueryValidator : AbstractValidator<ListTermsQuery>
{
    public ListTermsQueryValidator()
    {
        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();

        RuleFor(x => x.Status)
            .Must(TermStatuses.IsValid)
            .When(x => x.Status is not null)
            .WithMessage($"Trạng thái kỳ phải là một trong: {string.Join(", ", TermStatuses.All)}.");

        RuleFor(x => x.Sort)
            .Must(TermSorting.IsSupported)
            .When(x => !string.IsNullOrWhiteSpace(x.Sort))
            .WithMessage($"`sort` chỉ nhận: {string.Join(", ", TermSorting.Supported)}.");
    }
}

/// <summary>
/// FR-ACD-01 · Lọc theo trạng thái và tìm theo mã hoặc tên kỳ, sắp mặc định theo kỳ
/// MỚI TẠO trước — ngày bắt đầu là tuỳ chọn nên không dùng làm thứ tự mặc định được.
/// </summary>
/// <remarks>Lỗi: VALIDATION_FAILED.</remarks>
public sealed class ListTermsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListTermsQuery, PagedResult<TermDto>>
{
    public Task<PagedResult<TermDto>> Handle(ListTermsQuery request, CancellationToken cancellationToken)
    {
        var query = db.Terms.AsNoTracking();

        if (request.Status is not null)
        {
            query = query.Where(t => t.Status == request.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim();
            query = query.Where(t => EF.Functions.Like(t.Code, $"%{term}%")
                                     || EF.Functions.Like(t.Name, $"%{term}%"));
        }

        return TermSorting
            .Apply(query, request.Sort)
            .ProjectToDto()
            .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);
    }
}

/// <summary>
/// Sắp xếp cho danh sách kỳ — api doc §1.6. Danh sách field cho phép là HỮU HẠN và khai tường
/// minh: nhận field tuỳ ý từ query string rồi dựng biểu thức động là một đường để người gọi sắp
/// theo cột mà họ không được xem.
/// </summary>
internal static class TermSorting
{
    public static readonly IReadOnlyList<string> Supported =
        ["code", "-code", "name", "-name", "startDate", "-startDate"];

    public static bool IsSupported(string? sort) => sort is not null && Supported.Contains(sort);

    public static IQueryable<Term> Apply(IQueryable<Term> query, string? sort) => sort switch
    {
        "code" => query.OrderBy(t => t.Code),
        "-code" => query.OrderByDescending(t => t.Code),
        "name" => query.OrderBy(t => t.Name),
        "-name" => query.OrderByDescending(t => t.Name),
        "startDate" => query.OrderBy(t => t.StartDate).ThenBy(t => t.Id),
        "-startDate" => query.OrderByDescending(t => t.StartDate).ThenByDescending(t => t.Id),

        // Mặc định: kỳ mới tạo trước.
        _ => query.OrderByDescending(t => t.Id),
    };
}

/// <summary>FR-ACD-01 · Chi tiết một kỳ — api doc §4.2.</summary>
public sealed record GetTermQuery(int TermId) : IRequest<TermDto>;

/// <summary>FR-ACD-01 · Một kỳ theo id.</summary>
/// <remarks>Lỗi: NOT_FOUND.</remarks>
public sealed class GetTermQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetTermQuery, TermDto>
{
    public async Task<TermDto> Handle(GetTermQuery request, CancellationToken cancellationToken) =>
        await db.Terms
            .AsNoTracking()
            .Where(t => t.Id == request.TermId)
            .ProjectToDto()
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("kỳ học", request.TermId);
}
