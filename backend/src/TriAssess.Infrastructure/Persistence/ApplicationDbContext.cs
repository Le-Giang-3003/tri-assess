using System.Reflection;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Infrastructure.Persistence;

/// <summary>
/// DbContext duy nhất của hệ thống. Application chỉ thấy <see cref="IApplicationDbContext"/>.
/// </summary>
/// <remarks>
/// Quy ước dữ liệu (Database Design §0): khoá chính <c>int IDENTITY</c> · enum là
/// <c>nvarchar(30)</c> + CHECK · thời gian là <c>datetime2</c> UTC, tên cột kết thúc bằng <c>At</c> ·
/// mọi bảng nghiệp vụ có một KHOÁ NGHIỆP VỤ được ép bằng UNIQUE index · không xoá cứng dữ liệu
/// đánh giá.
/// </remarks>
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Lecturer> Lecturers => Set<Lecturer>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<PrivacyNoticeAcknowledgement> PrivacyNoticeAcknowledgements => Set<PrivacyNoticeAcknowledgement>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // SaveChangesAsync của DbContext đã khớp IApplicationDbContext nên không cần khai lại.

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }
}
