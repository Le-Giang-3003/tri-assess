using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Identity;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>Bảng <c>Users</c> — Database Design §2.</summary>
internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.Property(u => u.GoogleSubjectId).HasMaxLength(64);
        builder.Property(u => u.FullName).HasMaxLength(150).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(255);
        builder.Property(u => u.FailedLoginCount).HasDefaultValue(0);
        builder.Property(u => u.IsActive).HasDefaultValue(true);

        // NFR-06: bộ đếm sai là đọc–tăng–ghi. Không có concurrency token thì N lần sai gửi SONG SONG
        // cùng đọc giá trị cũ, cùng ghi "cũ + 1", và khoá tạm không bao giờ bật. Hai cột này biến lệnh
        // ghi thành `UPDATE … WHERE FailedLoginCount = @cũ AND LockoutEndAt = @cũ`; bên thua nhận
        // DbUpdateConcurrencyException, đọc lại rồi đếm tiếp (SignInWithPasswordCommandHandler).
        builder.Property(u => u.FailedLoginCount).IsConcurrencyToken();
        builder.Property(u => u.LockoutEndAt).IsConcurrencyToken();

        // Khoá nghiệp vụ.
        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UX_Users_Email");

        // UNIQUE CÓ ĐIỀU KIỆN: nhiều tài khoản chưa đăng nhập Google đều có GoogleSubjectId null,
        // nên null phải được loại khỏi ràng buộc unique.
        builder.HasIndex(u => u.GoogleSubjectId)
            .IsUnique()
            .HasFilter("[GoogleSubjectId] IS NOT NULL")
            .HasDatabaseName("UX_Users_GoogleSubjectId");
    }
}

/// <summary>Bảng <c>Roles</c> — lookup, seed lúc deploy.</summary>
internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(r => r.Id);

        // Id của lookup do seed quyết định, không để database tự sinh.
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Name).HasMaxLength(30).IsRequired();
        builder.HasIndex(r => r.Name).IsUnique().HasDatabaseName("UX_Roles_Name");

        // HasData chỉ dùng cho lookup cố định (Database Design v3.8 §0).
        builder.HasData(
            new Role { Id = RoleNames.Ids.Admin, Name = RoleNames.Admin },
            new Role { Id = RoleNames.Ids.ProgramManager, Name = RoleNames.ProgramManager },
            new Role { Id = RoleNames.Ids.Lecturer, Name = RoleNames.Lecturer },
            new Role { Id = RoleNames.Ids.Student, Name = RoleNames.Student });
    }
}

/// <summary>Bảng <c>UserRoles</c> — nhiều–nhiều, vì một PM thường cũng là Lecturer (BR-01).</summary>
internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRoles");
        builder.HasKey(ur => new { ur.UserId, ur.RoleId });

        builder.HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>RefreshTokens</c> — bảng kỹ thuật, không có API.</summary>
internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(t => t.Id);

        // char(64) vì luôn là SHA-256 dạng hex — độ dài cố định, so sánh nhanh hơn nvarchar.
        builder.Property(t => t.TokenHash).HasColumnType("char(64)").IsRequired();

        builder.HasIndex(t => t.TokenHash).IsUnique().HasDatabaseName("UX_RefreshTokens_TokenHash");

        // FR-AUTH-02: hai request xoay vòng CÙNG một token cùng lúc đều đọc thấy RevokedAt = null.
        // Concurrency token biến lệnh thu hồi thành `UPDATE … WHERE RevokedAt IS NULL`, nên chỉ một
        // bên thắng; bên kia nhận DbUpdateConcurrencyException và bị xử lý như token dùng lại.
        builder.Property(t => t.RevokedAt).IsConcurrencyToken();

        // Dùng khi thu hồi cả chuỗi của một tài khoản (FR-AUTH-02).
        builder.HasIndex(t => new { t.UserId, t.RevokedAt }).HasDatabaseName("IX_RefreshTokens_UserId_RevokedAt");

        builder.HasOne(t => t.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Tự tham chiếu để lần được chuỗi xoay vòng. Restrict vì xoá một token giữa chuỗi
        // sẽ làm mất dấu vết phát hiện token dùng lại.
        builder.HasOne(t => t.ReplacedByToken)
            .WithMany()
            .HasForeignKey(t => t.ReplacedByTokenId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>PasswordResetTokens</c> — bảng kỹ thuật, không có API.</summary>
internal sealed class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.ToTable("PasswordResetTokens");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TokenHash).HasColumnType("char(64)").IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique().HasDatabaseName("UX_PasswordResetTokens_TokenHash");

        // Dùng khi đếm hạn mức yêu cầu trong một giờ (FR-AUTH-05).
        builder.HasIndex(t => new { t.UserId, t.CreatedAt }).HasDatabaseName("IX_PasswordResetTokens_UserId_CreatedAt");

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Bảng <c>Students</c> — 1–1 với <c>Users</c> qua khoá chính dùng chung.</summary>
internal sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");
        builder.HasKey(s => s.UserId);
        builder.Property(s => s.UserId).ValueGeneratedNever();

        builder.Property(s => s.StudentCode).HasMaxLength(20).IsRequired();
        builder.Property(s => s.Major).HasMaxLength(50);
        builder.Property(s => s.Cohort).HasMaxLength(10);
        builder.Property(s => s.GitHubUsername).HasMaxLength(100);

        builder.HasIndex(s => s.StudentCode).IsUnique().HasDatabaseName("UX_Students_StudentCode");

        // FR-USR-04: duy nhất trong TOÀN BỘ sinh viên, không chỉ trong một nhóm — Analytics
        // Engine quy commit cho sinh viên qua cột này. Unique có điều kiện vì phần lớn là null
        // cho tới khi sinh viên tự khai.
        builder.HasIndex(s => s.GitHubUsername)
            .IsUnique()
            .HasFilter("[GitHubUsername] IS NOT NULL")
            .HasDatabaseName("UX_Students_GitHubUsername");

        builder.HasOne(s => s.User)
            .WithOne(u => u.Student)
            .HasForeignKey<Student>(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Bảng <c>Lecturers</c> — 1–1 với <c>Users</c> qua khoá chính dùng chung.</summary>
internal sealed class LecturerConfiguration : IEntityTypeConfiguration<Lecturer>
{
    public void Configure(EntityTypeBuilder<Lecturer> builder)
    {
        builder.ToTable("Lecturers");
        builder.HasKey(l => l.UserId);
        builder.Property(l => l.UserId).ValueGeneratedNever();

        builder.Property(l => l.LecturerCode).HasMaxLength(20).IsRequired();
        builder.Property(l => l.Department).HasMaxLength(100);

        builder.HasIndex(l => l.LecturerCode).IsUnique().HasDatabaseName("UX_Lecturers_LecturerCode");

        builder.HasOne(l => l.User)
            .WithOne(u => u.Lecturer)
            .HasForeignKey<Lecturer>(l => l.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
