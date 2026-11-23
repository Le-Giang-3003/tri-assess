using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;
using TriAssess.Application.Reporting.Common;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Reporting.Queries;

/// <summary>
/// FR-RPT-02, FR-RPT-05 · Trạng thái một lần xuất — client poll endpoint này tới khi <c>Succeeded</c>.
/// </summary>
/// <param name="ReportType">
/// Loại mà endpoint gọi tới, để một id của loại khác trả 404 thay vì lộ trạng thái của nó.
/// </param>
public sealed record GetReportExportQuery(int GeneratedReportId, string ReportType)
    : IRequest<ReportJobDto>;

/// <inheritdoc cref="GetReportExportQuery"/>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class GetReportExportQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetReportExportQuery, ReportJobDto>
{
    public async Task<ReportJobDto> Handle(
        GetReportExportQuery request, CancellationToken cancellationToken)
    {
        var report = await db.GeneratedReports
            .AsNoTracking()
            .FirstOrDefaultAsync(
                r => r.Id == request.GeneratedReportId && r.ReportType == request.ReportType,
                cancellationToken)
            ?? throw new NotFoundException("lần xuất báo cáo", request.GeneratedReportId);

        return ReportJobMapping.ToDto(report, ReportJobMapping.FormatOf(report));
    }
}

/// <summary>
/// FR-RPT-02, FR-RPT-05 · Các lần xuất đã yêu cầu của một loại, mới nhất trước.
/// </summary>
public sealed record ListReportExportsQuery(string ReportType, int Page, int PageSize)
    : IRequest<PagedResult<ReportJobDto>>;

internal sealed class ListReportExportsQueryValidator : AbstractValidator<ListReportExportsQuery>
{
    public ListReportExportsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("`page` phải lớn hơn 0.");
        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, Paging.MaxPageSize)
            .WithMessage($"`pageSize` phải trong khoảng 1–{Paging.MaxPageSize}.");
    }
}

/// <summary>
/// FR-RPT-02, FR-RPT-05 · Liệt kê các lần xuất của MỘT loại báo cáo.
/// </summary>
/// <remarks>
/// <para>
/// Lọc theo <c>ReportType</c> chứ không trả cả bảng: <c>GeneratedReports</c> dùng chung bởi bảy loại
/// báo cáo của bốn module, nên một danh sách không lọc sẽ trộn hồ sơ minh chứng của OBS và báo cáo
/// phân quyền của USR vào màn hình xuất file của RPT.
/// </para>
/// <para>
/// Index <c>IX_GeneratedReports_ReportType_CreatedAt</c> phục vụ đúng truy vấn này.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class ListReportExportsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListReportExportsQuery, PagedResult<ReportJobDto>>
{
    public async Task<PagedResult<ReportJobDto>> Handle(
        ListReportExportsQuery request, CancellationToken cancellationToken)
    {
        var page = await db.GeneratedReports
            .AsNoTracking()
            .Where(r => r.ReportType == request.ReportType)
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);

        return new PagedResult<ReportJobDto>
        {
            Items = page.Items
                .Select(r => ReportJobMapping.ToDto(r, ReportJobMapping.FormatOf(r)))
                .ToList(),
            Page = page.Page,
            PageSize = page.PageSize,
            TotalItems = page.TotalItems,
            TotalPages = page.TotalPages,
        };
    }
}
