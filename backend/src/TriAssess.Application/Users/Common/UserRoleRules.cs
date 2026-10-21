using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Users.Common;

/// <summary>
/// Luật role của FR-USR-01 (SRS 1.2 §3.2.2) — một chỗ duy nhất cho cấp, thu hồi và vô hiệu hoá.
/// </summary>
public static class UserRoleRules
{
    /// <summary>Hai role ADM cấp và thu hồi được. <c>Lecturer</c>, <c>Student</c> chỉ do import gán.</summary>
    public static readonly IReadOnlySet<string> GrantableRoles =
        new HashSet<string>(StringComparer.Ordinal) { RoleNames.Admin, RoleNames.ProgramManager };

    /// <summary>Bốn tên role hợp lệ — dùng trong validator.</summary>
    public static readonly IReadOnlySet<string> AllRoles =
        new HashSet<string>(StringComparer.Ordinal)
        {
            RoleNames.Admin, RoleNames.ProgramManager, RoleNames.Lecturer, RoleNames.Student,
        };

    /// <summary><c>Import</c> hoặc <c>Admin</c> — frontend khoá nút với role do import quản (api doc §4.1.1).</summary>
    public static string ManagedBy(string roleName) =>
        GrantableRoles.Contains(roleName) ? "Admin" : "Import";

    public static int RoleIdOf(string roleName) =>
        RoleNames.ById.Single(pair => pair.Value == roleName).Key;

    /// <summary>
    /// Ném <c>LAST_ACTIVE_ADMIN</c> nếu không còn Admin nào đang hoạt động NGOÀI <paramref name="userId"/>.
    /// </summary>
    /// <remarks>
    /// PHẢI gọi bên trong <c>ExecuteInTransactionAsync(..., Serializable)</c> cùng với lệnh ghi: kiểm ngoài
    /// transaction thì hai Admin thu hồi role của nhau cùng lúc đều thấy "còn một người kia" và cùng
    /// thành công — hệ thống mất Admin cuối cùng (CLAUDE.md §2.5).
    /// </remarks>
    public static async Task EnsureAnotherActiveAdminAsync(
        IApplicationDbContext db,
        int userId,
        CancellationToken cancellationToken)
    {
        var anotherActiveAdmin = await db.UserRoles
            .AnyAsync(
                ur => ur.RoleId == RoleNames.Ids.Admin && ur.UserId != userId && ur.User.IsActive,
                cancellationToken);

        if (!anotherActiveAdmin) throw UserErrors.LastActiveAdmin();
    }
}
