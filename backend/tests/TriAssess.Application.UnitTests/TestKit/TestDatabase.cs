using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Application.UnitTests.TestKit;

/// <summary>
/// Một <see cref="ApplicationDbContext"/> trên SQLite in-memory, dùng cho test handler.
/// </summary>
/// <remarks>
/// <para>
/// Dùng SQLite chứ không dùng provider InMemory của EF: InMemory KHÔNG ép unique index và
/// không có ngữ nghĩa quan hệ, nên test sẽ xanh trong khi production đỏ. SQLite ép được
/// unique index, cả loại có điều kiện.
/// </para>
/// <para>
/// Connection phải được GIỮ MỞ suốt đời test: SQLite in-memory xoá database ngay khi
/// connection cuối cùng đóng lại.
/// </para>
/// </remarks>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new ApplicationDbContext(options);
        Context.Database.EnsureCreated();
    }

    public ApplicationDbContext Context { get; }

    /// <summary>
    /// Một context KHÁC trên cùng database — đóng vai một request chạy song song, để test tranh
    /// chấp đồng thời. Người gọi chịu trách nhiệm dispose.
    /// </summary>
    public ApplicationDbContext CreateSecondContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);

    /// <summary>
    /// Thêm một tài khoản kèm role. Trả về entity đã được lưu để test lấy <c>Id</c>.
    /// </summary>
    public User AddUser(
        string email,
        string fullName = "Người dùng thử",
        string? passwordHash = null,
        bool isActive = true,
        string? googleSubjectId = null,
        int roleId = RoleNames.Ids.Student)
    {
        var now = new DateTime(2026, 10, 19, 0, 0, 0, DateTimeKind.Utc);

        var user = new User
        {
            Email = email,
            FullName = fullName,
            PasswordHash = passwordHash,
            PasswordSetAt = passwordHash is null ? null : now,
            IsActive = isActive,
            GoogleSubjectId = googleSubjectId,
            CreatedAt = now,
            UpdatedAt = now,
        };

        Context.Users.Add(user);
        Context.SaveChanges();

        Context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId, AssignedAt = now });
        Context.SaveChanges();

        return user;
    }

    /// <summary>
    /// Thêm một phiên bản thông báo xử lý dữ liệu. Cần trước khi thêm bản xác nhận: SQLite ép khoá
    /// ngoại <c>PrivacyNoticeAcknowledgements.NoticeVersion</c>.
    /// </summary>
    public PrivacyNoticeVersion AddPrivacyNoticeVersion(int version, DateTime effectiveAt, DateTime? withdrawnAt = null, int? withdrawnByUserId = null)
    {
        var entity = new PrivacyNoticeVersion
        {
            Version = version,
            DataCollected = "Mục 1",
            Purposes = "Mục 2",
            Retention = "Mục 3",
            LlmDisclosure = "Mục 4",
            Contact = "Mục 5",
            ContentMarkdown = $"## Phiên bản {version}",
            EffectiveAt = effectiveAt,
            PublishedAt = effectiveAt,
            WithdrawnAt = withdrawnAt,
            WithdrawnByUserId = withdrawnByUserId,
        };

        Context.PrivacyNoticeVersions.Add(entity);
        Context.SaveChanges();
        return entity;
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
