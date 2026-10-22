using FluentValidation;
using MediatR;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Models;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Users.Queries;

/// <summary>FR-USR-01, FR-USR-04 · Tra cứu người dùng cho màn hình quản trị — api doc §4.1.2.</summary>
/// <param name="Q">Tìm CHỨA trong email, họ tên, mã sinh viên, mã giảng viên; không phân biệt hoa thường.</param>
/// <param name="Role">Một trong bốn tên role.</param>
/// <param name="IsActive"><c>null</c> = cả hai.</param>
/// <param name="GitHubUsername">KHỚP CHÍNH XÁC, không phân biệt hoa thường — tìm người đang giữ một username.</param>
/// <param name="Sort"><c>email</c> · <c>fullName</c> · <c>lastLoginAt</c> · <c>createdAt</c>, thêm <c>-</c> để giảm dần.</param>
public sealed record ListUsersQuery(
    string? Q,
    string? Role,
    bool? IsActive,
    string? GitHubUsername,
    int Page = 1,
    int PageSize = Paging.DefaultPageSize,
    string? Sort = null)
    : IRequest<PagedResult<UserListItemDto>>;

public sealed class ListUsersQueryValidator : AbstractValidator<ListUsersQuery>
{
    private static readonly string[] SortFields = ["email", "fullName", "lastLoginAt", "createdAt"];

    public ListUsersQueryValidator()
    {
        RuleFor(x => x.Q).MaximumLength(100).WithMessage("q dài tối đa 100 ký tự.");
        RuleFor(x => x.Role)
            .Must(r => r is null || UserRoleRules.AllRoles.Contains(r))
            .WithMessage("role phải là Admin, ProgramManager, Lecturer hoặc Student.");
        RuleFor(x => x.GitHubUsername).MaximumLength(39).WithMessage("gitHubUsername dài tối đa 39 ký tự.");
        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();
        RuleFor(x => x.Sort)
            .Must(s => s is null || SortFields.Contains(s.TrimStart('-')))
            .WithMessage("sort phải là email, fullName, lastLoginAt hoặc createdAt (thêm - để giảm dần).");
    }
}

/// <summary>
/// FR-USR-01 · Lọc, sắp xếp và phân trang danh sách tài khoản.
/// </summary>
/// <remarks>
/// <para>
/// So khớp không phân biệt hoa thường bằng <c>ToLower()</c> ở cả hai vế: SQL Server dùng collation
/// CI nên đằng nào cũng đúng, nhưng SQLite (test) thì phân biệt — viết một kiểu chạy đúng ở cả hai.
/// Bảng người dùng chỉ vài nghìn dòng mỗi kỳ, quét không dùng index là chấp nhận được.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED.</para>
/// </remarks>
public sealed class ListUsersQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListUsersQuery, PagedResult<UserListItemDto>>
{
    public Task<PagedResult<UserListItemDto>> Handle(ListUsersQuery request, CancellationToken cancellationToken)
    {
        IQueryable<User> users = db.Users;

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var q = request.Q.Trim().ToLower();
            users = users.Where(u =>
                u.Email.ToLower().Contains(q)
                || u.FullName.ToLower().Contains(q)
                || (u.Student != null && u.Student.StudentCode.ToLower().Contains(q))
                || (u.Lecturer != null && u.Lecturer.LecturerCode.ToLower().Contains(q)));
        }

        if (request.Role is not null)
        {
            var roleId = UserRoleRules.RoleIdOf(request.Role);
            users = users.Where(u => u.UserRoles.Any(ur => ur.RoleId == roleId));
        }

        if (request.IsActive is { } isActive)
        {
            users = users.Where(u => u.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.GitHubUsername))
        {
            // Đã lưu chữ thường (FR-USR-04), nên chỉ cần hạ vế tìm kiếm.
            var username = request.GitHubUsername.Trim().ToLowerInvariant();
            users = users.Where(u => u.Student != null && u.Student.GitHubUsername == username);
        }

        var descending = request.Sort?.StartsWith('-') == true;
        users = (request.Sort?.TrimStart('-')) switch
        {
            "fullName" => descending ? users.OrderByDescending(u => u.FullName) : users.OrderBy(u => u.FullName),
            "lastLoginAt" => descending ? users.OrderByDescending(u => u.LastLoginAt) : users.OrderBy(u => u.LastLoginAt),
            "createdAt" => descending ? users.OrderByDescending(u => u.CreatedAt) : users.OrderBy(u => u.CreatedAt),
            _ => descending ? users.OrderByDescending(u => u.Email) : users.OrderBy(u => u.Email),
        };

        // Id là khoá phụ để thứ tự ổn định giữa các trang khi khoá chính bằng nhau.
        var ordered = ((IOrderedQueryable<User>)users).ThenBy(u => u.Id);

        return ordered
            .Select(u => new UserListItemDto
            {
                Id = u.Id,
                Email = u.Email,
                FullName = u.FullName,
                Roles = u.UserRoles.Select(ur => ur.Role.Name).OrderBy(name => name).ToList(),
                IsActive = u.IsActive,
                LastLoginAt = u.LastLoginAt,
                StudentCode = u.Student != null ? u.Student.StudentCode : null,
                LecturerCode = u.Lecturer != null ? u.Lecturer.LecturerCode : null,
                GitHubUsername = u.Student != null ? u.Student.GitHubUsername : null,
            })
            .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);
    }
}
