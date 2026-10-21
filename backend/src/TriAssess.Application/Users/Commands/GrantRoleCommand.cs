using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Users.Commands;

/// <summary>FR-USR-01 · Cấp một role tài khoản — api doc §4.1.4 <c>PUT /users/{id}/roles/{role}</c>.</summary>
public sealed record GrantRoleCommand(int UserId, string Role) : IRequest<UserRolesResponse>;

public sealed class GrantRoleCommandValidator : AbstractValidator<GrantRoleCommand>
{
    public GrantRoleCommandValidator()
    {
        RuleFor(x => x.Role)
            .Must(UserRoleRules.AllRoles.Contains)
            .WithMessage("role phải là Admin, ProgramManager, Lecturer hoặc Student.");
    }
}

/// <summary>
/// FR-USR-01 · Cấp <c>Admin</c> hoặc <c>ProgramManager</c> cho một tài khoản. IDEMPOTENT — đã có thì
/// không ghi gì.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc (SRS 1.2 §3.2.2): <c>Lecturer</c>/<c>Student</c> chỉ do import gán (<c>BR-06</c>) ·
/// <c>ProgramManager</c> cần hồ sơ giảng viên · <c>Admin</c> không cấp cho sinh viên — sinh viên là
/// đối tượng được đánh giá.
/// </para>
/// <para>
/// Hai lần cấp song song cùng role: khoá chính của <c>UserRoles</c> chặn lần sau; bắt lỗi đó và trả
/// kết quả như lần gọi lặp, đúng nghĩa idempotent (CLAUDE.md §2.5).
/// </para>
/// <para>
/// Lỗi: VALIDATION_FAILED · ROLE_NOT_GRANTABLE · PROGRAM_MANAGER_REQUIRES_LECTURER ·
/// ADMIN_NOT_ALLOWED_FOR_STUDENT · NOT_FOUND.
/// </para>
/// </remarks>
public sealed class GrantRoleCommandHandler(
    IApplicationDbContext db,
    UserDetailReader reader,
    IDateTimeProvider clock)
    : IRequestHandler<GrantRoleCommand, UserRolesResponse>
{
    public async Task<UserRolesResponse> Handle(GrantRoleCommand request, CancellationToken cancellationToken)
    {
        if (!UserRoleRules.GrantableRoles.Contains(request.Role))
        {
            throw UserErrors.RoleNotGrantable(request.Role);
        }

        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == request.UserId)
            .Select(u => new { u.Id, HasLecturerProfile = u.Lecturer != null })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("tài khoản", request.UserId);

        var roleIds = await db.UserRoles
            .Where(ur => ur.UserId == user.Id)
            .Select(ur => ur.RoleId)
            .ToListAsync(cancellationToken);

        var roleId = UserRoleRules.RoleIdOf(request.Role);

        if (!roleIds.Contains(roleId))
        {
            if (roleId == RoleNames.Ids.ProgramManager && !user.HasLecturerProfile)
            {
                throw UserErrors.ProgramManagerRequiresLecturer();
            }

            if (roleId == RoleNames.Ids.Admin && roleIds.Contains(RoleNames.Ids.Student))
            {
                throw UserErrors.AdminNotAllowedForStudent();
            }

            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId, AssignedAt = clock.UtcNow });

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                db.ChangeTracker.Clear();
                var grantedConcurrently = await db.UserRoles
                    .AnyAsync(ur => ur.UserId == user.Id && ur.RoleId == roleId, cancellationToken);

                if (!grantedConcurrently) throw;
            }
        }

        return new UserRolesResponse
        {
            UserId = user.Id,
            Roles = await reader.ReadRolesAsync(user.Id, cancellationToken),
        };
    }
}
