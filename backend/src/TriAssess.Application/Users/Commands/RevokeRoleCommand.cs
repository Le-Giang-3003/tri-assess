using System.Data;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Users.Commands;

/// <summary>FR-USR-01 · Thu hồi một role tài khoản — api doc §4.1.4 <c>DELETE /users/{id}/roles/{role}</c>.</summary>
public sealed record RevokeRoleCommand(int UserId, string Role) : IRequest<UserRolesResponse>;

public sealed class RevokeRoleCommandValidator : AbstractValidator<RevokeRoleCommand>
{
    public RevokeRoleCommandValidator()
    {
        RuleFor(x => x.Role)
            .Must(UserRoleRules.AllRoles.Contains)
            .WithMessage("role phải là Admin, ProgramManager, Lecturer hoặc Student.");
    }
}

/// <summary>
/// FR-USR-01 · Thu hồi <c>Admin</c> hoặc <c>ProgramManager</c>. IDEMPOTENT — không có thì không ghi gì.
/// </summary>
/// <remarks>
/// <para>
/// Thu hồi <c>Admin</c> của một tài khoản đang hoạt động thì phải còn ít nhất một Admin hoạt động
/// khác. Kiểm và xoá chạy trong MỘT transaction <c>Serializable</c>: hai Admin thu hồi role của nhau
/// cùng lúc không thể cùng thành công — một bên nhận <c>LAST_ACTIVE_ADMIN</c> hoặc <c>409 CONFLICT</c>
/// (CLAUDE.md §2.5). Tự thu hồi của chính mình cũng đi qua đúng luật này.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · ROLE_NOT_GRANTABLE · LAST_ACTIVE_ADMIN · NOT_FOUND · CONFLICT.</para>
/// </remarks>
public sealed class RevokeRoleCommandHandler(IApplicationDbContext db, UserDetailReader reader)
    : IRequestHandler<RevokeRoleCommand, UserRolesResponse>
{
    public async Task<UserRolesResponse> Handle(RevokeRoleCommand request, CancellationToken cancellationToken)
    {
        if (!UserRoleRules.GrantableRoles.Contains(request.Role))
        {
            throw UserErrors.RoleNotGrantable(request.Role);
        }

        var userExists = await db.Users.AnyAsync(u => u.Id == request.UserId, cancellationToken);
        if (!userExists) throw new NotFoundException("tài khoản", request.UserId);

        var roleId = UserRoleRules.RoleIdOf(request.Role);

        await db.ExecuteInTransactionAsync(
            async ct =>
            {
                var userRole = await db.UserRoles
                    .Include(ur => ur.User)
                    .FirstOrDefaultAsync(ur => ur.UserId == request.UserId && ur.RoleId == roleId, ct);

                if (userRole is null) return false;

                if (roleId == RoleNames.Ids.Admin && userRole.User.IsActive)
                {
                    await UserRoleRules.EnsureAnotherActiveAdminAsync(db, request.UserId, ct);
                }

                db.UserRoles.Remove(userRole);
                await db.SaveChangesAsync(ct);
                return true;
            },
            IsolationLevel.Serializable,
            cancellationToken);

        return new UserRolesResponse
        {
            UserId = request.UserId,
            Roles = await reader.ReadRolesAsync(request.UserId, cancellationToken),
        };
    }
}
