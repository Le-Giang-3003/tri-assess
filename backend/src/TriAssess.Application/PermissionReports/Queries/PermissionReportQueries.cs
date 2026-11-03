using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;
using TriAssess.Application.PermissionReports.Common;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.PermissionReports.Queries;

/// <summary>FR-USR-06 · Trạng thái một lần xuất báo cáo phân quyền — client poll endpoint này.</summary>
public sealed record GetPermissionReportExportQuery(int GeneratedReportId) : IRequest<GeneratedReportDto>;

/// <summary>FR-USR-06 · Đọc một dòng <c>GeneratedReports</c> loại <c>PermissionReport</c>.</summary>
/// <remarks>Lỗi: NOT_FOUND (kể cả id của loại báo cáo khác) · FORBIDDEN_ROLE.</remarks>
public sealed class GetPermissionReportExportQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetPermissionReportExportQuery, GeneratedReportDto>
{
    public async Task<GeneratedReportDto> Handle(
        GetPermissionReportExportQuery request, CancellationToken cancellationToken)
    {
        var found = await db.GeneratedReports
            .Where(r => r.Id == request.GeneratedReportId && r.ReportType == GeneratedReportTypes.PermissionReport)
            .Select(r => new { Report = r, Email = r.GeneratedByUser == null ? null : r.GeneratedByUser.Email })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("báo cáo phân quyền", request.GeneratedReportId);

        return GeneratedReportMapping.ToDto(found.Report, found.Email);
    }
}

/// <summary>
/// FR-USR-06 · Lịch sử các lần xuất báo cáo phân quyền, mới nhất trước — "lưu vào
/// <c>GeneratedReports</c> kèm người xuất và thời điểm".
/// </summary>
public sealed record ListPermissionReportExportsQuery(int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<GeneratedReportDto>>;

internal sealed class ListPermissionReportExportsQueryValidator : AbstractValidator<ListPermissionReportExportsQuery>
{
    public ListPermissionReportExportsQueryValidator()
    {
        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();
    }
}

/// <summary>FR-USR-06 · Phân trang các dòng <c>GeneratedReports</c> loại <c>PermissionReport</c>.</summary>
/// <remarks>Lỗi: VALIDATION_FAILED · FORBIDDEN_ROLE.</remarks>
public sealed class ListPermissionReportExportsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListPermissionReportExportsQuery, PagedResult<GeneratedReportDto>>
{
    public async Task<PagedResult<GeneratedReportDto>> Handle(
        ListPermissionReportExportsQuery request, CancellationToken cancellationToken)
    {
        var page = await db.GeneratedReports
            .Where(r => r.ReportType == GeneratedReportTypes.PermissionReport)
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Select(r => new { Report = r, Email = r.GeneratedByUser == null ? null : r.GeneratedByUser.Email })
            .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);

        return new PagedResult<GeneratedReportDto>
        {
            Items = page.Items.Select(x => GeneratedReportMapping.ToDto(x.Report, x.Email)).ToList(),
            Page = page.Page,
            PageSize = page.PageSize,
            TotalItems = page.TotalItems,
            TotalPages = page.TotalPages,
        };
    }
}

/// <summary>
/// FR-USR-06 · Mục kiểm tra xung đột của báo cáo phân quyền, không xuất file. PM xem ở màn hình xếp
/// lịch của mốc; Admin xem ở SCR-12.
/// </summary>
public sealed record GetPermissionConflictsQuery(int? TermId, int? RoundId, int? TeamId)
    : IRequest<IReadOnlyList<PermissionConflictDto>>;

internal sealed class GetPermissionConflictsQueryValidator : AbstractValidator<GetPermissionConflictsQuery>
{
    public GetPermissionConflictsQueryValidator()
    {
        // Không cho kiểm cả hệ thống trong một request đồng bộ (NFR-01) — muốn toàn bộ thì xuất file.
        RuleFor(x => x)
            .Must(x => x.TermId is not null || x.RoundId is not null || x.TeamId is not null)
            .OverridePropertyName("roundId")
            .WithMessage("Phải chọn ít nhất một trong `termId`, `roundId`, `teamId`.");
    }
}

/// <summary>
/// FR-USR-06 · Chạy bốn mục kiểm tra trong phạm vi đã chọn: GVHD ngồi hội đồng nhóm mình (BR-02),
/// số thành viên mỗi vai lệch <c>RoundCouncilRoles</c>, nhóm không có đúng một leader, tài khoản bị
/// vô hiệu hoá còn phân công đang hiệu lực.
/// </summary>
/// <remarks>
/// <para>
/// <c>Admin</c> và <c>ProgramManager</c>. Không có lớp 2 của NFR-05: PM không được phân công theo mốc
/// trong schema hiện tại — mọi PM xếp lịch được mọi mốc (FR-SCH-05), nên mọi PM xem được xung đột
/// của mọi mốc. Không trả dữ liệu Industry nên không cần kiểm <c>JudgmentLockedAt</c> (BR-31).
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class GetPermissionConflictsQueryHandler(PermissionReportBuilder builder)
    : IRequestHandler<GetPermissionConflictsQuery, IReadOnlyList<PermissionConflictDto>>
{
    public async Task<IReadOnlyList<PermissionConflictDto>> Handle(
        GetPermissionConflictsQuery request, CancellationToken cancellationToken)
    {
        var filter = new PermissionReportFilter(request.TermId, request.RoundId, request.TeamId, Role: null);

        await builder.EnsureScopeExistsAsync(filter, cancellationToken);

        return await builder.BuildConflictsAsync(filter, cancellationToken);
    }
}
