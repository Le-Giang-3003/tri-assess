using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;
using TriAssess.Application.PrivacyNotice.Common;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.PrivacyNotice.Queries;

/// <summary>FR-USR-05 · Ai đã / chưa xác nhận một phiên bản thông báo — api doc §4.1.10.</summary>
/// <param name="Version"><c>null</c> = phiên bản hiện hành.</param>
/// <param name="Acknowledged">Mặc định <c>false</c> — trả những người đang bị chặn.</param>
public sealed record ListPrivacyNoticeAcknowledgementsQuery(
    int? Version,
    bool Acknowledged = false,
    string? Role = null,
    string? Q = null,
    int Page = 1,
    int PageSize = Paging.DefaultPageSize)
    : IRequest<PrivacyNoticeAcknowledgementListDto>;

/// <summary>Response của <see cref="ListPrivacyNoticeAcknowledgementsQuery"/>.</summary>
public sealed record PrivacyNoticeAcknowledgementListDto : PagedResult<PrivacyNoticeAcknowledgementItemDto>
{
    public required int Version { get; init; }

    /// <summary>Tổng tài khoản đang hoạt động đã xác nhận — không phụ thuộc bộ lọc.</summary>
    public required int AcknowledgedCount { get; init; }

    /// <summary>Tổng tài khoản đang hoạt động chưa xác nhận — không phụ thuộc bộ lọc.</summary>
    public required int NotAcknowledgedCount { get; init; }
}

public sealed record PrivacyNoticeAcknowledgementItemDto
{
    public required AcknowledgementUserDto User { get; init; }

    /// <summary><c>null</c> = chưa xác nhận.</summary>
    public required DateTime? AcknowledgedAt { get; init; }
}

public sealed record AcknowledgementUserDto
{
    public required int Id { get; init; }
    public required string Email { get; init; }
    public required string FullName { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }
}

public sealed class ListPrivacyNoticeAcknowledgementsQueryValidator : AbstractValidator<ListPrivacyNoticeAcknowledgementsQuery>
{
    public ListPrivacyNoticeAcknowledgementsQueryValidator()
    {
        RuleFor(x => x.Version).GreaterThanOrEqualTo(1).When(x => x.Version.HasValue).WithMessage("version phải ≥ 1.");
        RuleFor(x => x.Role)
            .Must(r => r is null || UserRoleRules.AllRoles.Contains(r))
            .WithMessage("role phải là Admin, ProgramManager, Lecturer hoặc Student.");
        RuleFor(x => x.Q).MaximumLength(100).WithMessage("q dài tối đa 100 ký tự.");
        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();
    }
}

/// <summary>
/// FR-USR-05 · Liệt kê tài khoản ĐANG HOẠT ĐỘNG theo trạng thái xác nhận một phiên bản, để ADM biết
/// còn ai sẽ bị chặn trước tuần review. Sắp theo email.
/// </summary>
/// <remarks>Lỗi: VALIDATION_FAILED · NOT_FOUND (phiên bản không tồn tại).</remarks>
public sealed class ListPrivacyNoticeAcknowledgementsQueryHandler(
    IApplicationDbContext db,
    IDateTimeProvider clock,
    PrivacyNoticeVersionReader reader)
    : IRequestHandler<ListPrivacyNoticeAcknowledgementsQuery, PrivacyNoticeAcknowledgementListDto>
{
    public async Task<PrivacyNoticeAcknowledgementListDto> Handle(
        ListPrivacyNoticeAcknowledgementsQuery request,
        CancellationToken cancellationToken)
    {
        var version = request.Version
            ?? await reader.GetCurrentVersionNumberAsync(clock.UtcNow, cancellationToken)
            ?? throw new NotFoundException("phiên bản thông báo hiện hành");

        if (!await db.PrivacyNoticeVersions.AnyAsync(v => v.Version == version, cancellationToken))
        {
            throw new NotFoundException("phiên bản thông báo", version);
        }

        var activeUsers = db.Users.AsNoTracking().Where(u => u.IsActive);

        var acknowledgedCount = await activeUsers.CountAsync(
            u => db.PrivacyNoticeAcknowledgements.Any(a => a.UserId == u.Id && a.NoticeVersion == version),
            cancellationToken);
        var totalActive = await activeUsers.CountAsync(cancellationToken);

        IQueryable<User> users = activeUsers;

        if (request.Role is not null)
        {
            var roleId = UserRoleRules.RoleIdOf(request.Role);
            users = users.Where(u => u.UserRoles.Any(ur => ur.RoleId == roleId));
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var q = request.Q.Trim().ToLower();
            users = users.Where(u => u.Email.ToLower().Contains(q) || u.FullName.ToLower().Contains(q));
        }

        users = request.Acknowledged
            ? users.Where(u => db.PrivacyNoticeAcknowledgements.Any(a => a.UserId == u.Id && a.NoticeVersion == version))
            : users.Where(u => !db.PrivacyNoticeAcknowledgements.Any(a => a.UserId == u.Id && a.NoticeVersion == version));

        var page = await users
            .OrderBy(u => u.Email)
            .ThenBy(u => u.Id)
            .Select(u => new PrivacyNoticeAcknowledgementItemDto
            {
                User = new AcknowledgementUserDto
                {
                    Id = u.Id,
                    Email = u.Email,
                    FullName = u.FullName,
                    Roles = u.UserRoles.Select(ur => ur.Role.Name).OrderBy(name => name).ToList(),
                },
                AcknowledgedAt = db.PrivacyNoticeAcknowledgements
                    .Where(a => a.UserId == u.Id && a.NoticeVersion == version)
                    .Select(a => (DateTime?)a.AcknowledgedAt)
                    .FirstOrDefault(),
            })
            .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);

        return new PrivacyNoticeAcknowledgementListDto
        {
            Version = version,
            AcknowledgedCount = acknowledgedCount,
            NotAcknowledgedCount = totalActive - acknowledgedCount,
            Items = page.Items,
            Page = page.Page,
            PageSize = page.PageSize,
            TotalItems = page.TotalItems,
            TotalPages = page.TotalPages,
        };
    }
}
