using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Models;

namespace TriAssess.Application.Users.Common;

/// <summary>
/// Đọc <see cref="UserDetailDto"/> và tập role — dùng chung bởi query chi tiết và hai command cấp/thu
/// hồi role, để ba chỗ trả cùng một hình dạng.
/// </summary>
public sealed class UserDetailReader(IApplicationDbContext db, IAssignmentGuard assignmentGuard)
{
    /// <summary><c>null</c> nếu không có tài khoản.</summary>
    public async Task<UserDetailDto?> ReadAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.Student)
            .Include(u => u.Lecturer)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null) return null;

        var lastAcknowledgement = await db.PrivacyNoticeAcknowledgements
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.AcknowledgedAt)
            .Select(a => new { a.NoticeVersion, a.AcknowledgedAt })
            .FirstOrDefaultAsync(cancellationToken);

        return new UserDetailDto
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            IsActive = user.IsActive,
            LastLoginAt = user.LastLoginAt,
            Roles = await ReadRolesAsync(userId, cancellationToken),
            Student = user.Student is null
                ? null
                : new UserStudentProfileDto
                {
                    StudentCode = user.Student.StudentCode,
                    Major = user.Student.Major,
                    Cohort = user.Student.Cohort,
                    GitHubUsername = user.Student.GitHubUsername,
                },
            Lecturer = user.Lecturer is null
                ? null
                : new UserLecturerProfileDto
                {
                    LecturerCode = user.Lecturer.LecturerCode,
                    Department = user.Lecturer.Department,
                },
            HasPassword = user.HasPassword,
            GoogleLinked = user.IsGoogleLinked,
            LockoutEndAt = user.LockoutEndAt,
            PrivacyNotice = new UserPrivacyNoticeSummaryDto
            {
                AcknowledgedVersion = lastAcknowledgement?.NoticeVersion,
                AcknowledgedAt = lastAcknowledgement?.AcknowledgedAt,
            },

            // Cùng service với lớp 2 của NFR-05; `councilMemberships` còn rỗng tới khi SCH lên
            // (api doc §4.1.1).
            Assignments = await assignmentGuard.GetAssignmentsAsync(userId, cancellationToken),
            CreatedAt = user.CreatedAt,
        };
    }

    /// <summary>Tập role của một tài khoản, sắp theo tên.</summary>
    public async Task<IReadOnlyList<UserRoleDto>> ReadRolesAsync(int userId, CancellationToken cancellationToken)
    {
        var roles = await db.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Select(ur => new { ur.Role.Name, ur.AssignedAt })
            .ToListAsync(cancellationToken);

        return roles
            .OrderBy(r => r.Name, StringComparer.Ordinal)
            .Select(r => new UserRoleDto
            {
                Name = r.Name,
                AssignedAt = r.AssignedAt,
                ManagedBy = UserRoleRules.ManagedBy(r.Name),
            })
            .ToList();
    }
}
