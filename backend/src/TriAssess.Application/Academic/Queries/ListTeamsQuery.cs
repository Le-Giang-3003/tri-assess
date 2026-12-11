using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Academic.Queries;

/// <summary>FR-ACD-03 · Danh sách nhóm của một kỳ — api doc §4.2.</summary>
public sealed record ListTeamsQuery(
    int TermId,
    string? Q,
    string? Status,
    bool? MissingLeader,
    bool? MissingSupervisor,
    int Page = 1,
    int PageSize = Paging.DefaultPageSize,
    string? Sort = null) : IRequest<PagedResult<TeamListItemDto>>;

internal sealed class ListTeamsQueryValidator : AbstractValidator<ListTeamsQuery>
{
    public ListTeamsQueryValidator()
    {
        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();

        RuleFor(x => x.Status)
            .Must(TeamStatuses.IsValid)
            .When(x => x.Status is not null)
            .WithMessage($"`status` phải là một trong: {string.Join(", ", TeamStatuses.All)}.");

        RuleFor(x => x.Sort)
            .Must(TeamSorting.IsSupported)
            .When(x => !string.IsNullOrWhiteSpace(x.Sort))
            .WithMessage($"`sort` chỉ nhận: {string.Join(", ", TeamSorting.Supported)}.");
    }
}

/// <summary>
/// FR-ACD-03 · Lọc nhóm của một kỳ. Hai bộ lọc <c>missingLeader</c> và <c>missingSupervisor</c>
/// tồn tại vì đó là HAI LỖI DỮ LIỆU hay gặp nhất sau một lần import, và PM phải tìm được chúng
/// trước khi mở đăng ký slot.
/// </summary>
/// <remarks>Lỗi: VALIDATION_FAILED · NOT_FOUND.</remarks>
public sealed class ListTeamsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListTeamsQuery, PagedResult<TeamListItemDto>>
{
    public async Task<PagedResult<TeamListItemDto>> Handle(
        ListTeamsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.Terms.AnyAsync(t => t.Id == request.TermId, cancellationToken))
        {
            throw new NotFoundException("kỳ học", request.TermId);
        }

        var query = db.Teams
            .AsNoTracking()
            .Where(t => t.TermId == request.TermId);

        if (request.Status is not null)
        {
            query = query.Where(t => t.Status == request.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim();
            query = query.Where(t => EF.Functions.Like(t.ProjectCode, $"%{term}%")
                                     || EF.Functions.Like(t.NameEn, $"%{term}%")
                                     || (t.NameVi != null && EF.Functions.Like(t.NameVi, $"%{term}%")));
        }

        if (request.MissingLeader == true)
        {
            query = query.Where(t => !t.Members.Any(m => m.IsLeader));
        }

        if (request.MissingSupervisor == true)
        {
            query = query.Where(t => !t.Supervisors.Any());
        }

        return await TeamSorting
            .Apply(query, request.Sort)
            .ProjectToListItem()
            .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);
    }
}

/// <summary>Sắp xếp cho danh sách nhóm — api doc §1.6. Danh sách field cho phép là hữu hạn.</summary>
internal static class TeamSorting
{
    public static readonly IReadOnlyList<string> Supported =
        ["projectCode", "-projectCode", "nameEn", "-nameEn"];

    public static bool IsSupported(string? sort) => sort is not null && Supported.Contains(sort);

    public static IQueryable<Team> Apply(IQueryable<Team> query, string? sort) => sort switch
    {
        "-projectCode" => query.OrderByDescending(t => t.ProjectCode),
        "nameEn" => query.OrderBy(t => t.NameEn).ThenBy(t => t.Id),
        "-nameEn" => query.OrderByDescending(t => t.NameEn).ThenBy(t => t.Id),
        _ => query.OrderBy(t => t.ProjectCode),
    };
}

/// <summary>FR-ACD-03 · Chi tiết một nhóm kèm thành viên và GVHD — api doc §4.2.</summary>
public sealed record GetTeamQuery(int TeamId) : IRequest<TeamDetailDto>;

/// <summary>FR-ACD-03 · Một nhóm theo id.</summary>
/// <remarks>
/// <para>
/// Endpoint mở cho mọi người đăng nhập, nhưng <b>định danh cá nhân bị che</b> với người không có
/// quan hệ với nhóm: <c>studentCode</c>, <c>lecturerCode</c> và <c>email</c> về <c>null</c>.
/// Luật đó sống ở <see cref="TeamIdentifierVisibility"/> — đừng kiểm lại ở đây và đừng thêm phép
/// kiểm thứ hai ở handler khác, vì <c>ProjectToDetail</c> còn được ba command của PM và của
/// leader dùng, nơi KHÔNG che gì cả (FR-ACD-03, FR-ACD-05).
/// </para>
/// <para>Lỗi: NOT_FOUND.</para>
/// </remarks>
public sealed class GetTeamQueryHandler(
    IApplicationDbContext db,
    TeamIdentifierVisibility identifierVisibility)
    : IRequestHandler<GetTeamQuery, TeamDetailDto>
{
    public async Task<TeamDetailDto> Handle(GetTeamQuery request, CancellationToken cancellationToken)
    {
        var team = await db.Teams
                .AsNoTracking()
                .Where(t => t.Id == request.TeamId)
                .ProjectToDetail()
                .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("nhóm", request.TeamId);

        return await identifierVisibility.ApplyAsync(team, cancellationToken);
    }
}
