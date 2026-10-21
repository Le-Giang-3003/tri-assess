using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Cửa duy nhất để Application nói chuyện với database. Handler nhận interface này,
/// không nhận <c>ApplicationDbContext</c> — nhờ vậy Application không biết EF provider nào
/// đang chạy, và test thay được bằng SQLite in-memory.
/// </summary>
/// <remarks>
/// Không bọc thêm <c>IUserRepository</c> hay specification pattern: với dự án cỡ này chúng là
/// lớp vỏ rỗng, và interface này đã đủ để test (CLAUDE.md §2.4).
/// </remarks>
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<PasswordResetToken> PasswordResetTokens { get; }
    DbSet<Student> Students { get; }
    DbSet<Lecturer> Lecturers { get; }
    DbSet<SystemSetting> SystemSettings { get; }
    DbSet<PrivacyNoticeAcknowledgement> PrivacyNoticeAcknowledgements { get; }
    DbSet<AuditLog> AuditLogs { get; }

    /// <summary>
    /// Lưu thay đổi. Audit log và các cột <c>CreatedAt</c> / <c>UpdatedAt</c> do interceptor
    /// của Infrastructure tự xử lý, handler không gán tay (NFR-13).
    /// </summary>
    /// <summary>
    /// Cần để bỏ các thay đổi đang chờ sau một lần <c>SaveChangesAsync</c> thất bại vì xung đột
    /// đồng thời — nếu không, lần lưu kế tiếp sẽ ghi lại đúng những thay đổi vừa bị từ chối.
    /// </summary>
    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
