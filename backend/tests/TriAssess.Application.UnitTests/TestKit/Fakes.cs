using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;

namespace TriAssess.Application.UnitTests.TestKit;

/// <summary>Đồng hồ điều khiển được, để test hết hạn token và khoá tạm không phải chờ thật.</summary>
public sealed class FakeClock(DateTime utcNow) : IDateTimeProvider
{
    public DateTime UtcNow { get; set; } = utcNow;

    public static FakeClock At(int year, int month, int day, int hour = 0, int minute = 0) =>
        new(new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc));

    public void Advance(TimeSpan amount) => UtcNow = UtcNow.Add(amount);
}

/// <summary>Người gọi giả.</summary>
public sealed class FakeCurrentUser : ICurrentUser
{
    public int? UserId { get; set; }
    public string? Email { get; set; }
    public IReadOnlyCollection<string> Roles { get; set; } = [];
    public int? SessionTokenId { get; set; }
    public string? IpAddress { get; set; } = "127.0.0.1";
    public bool IsAuthenticated => UserId.HasValue;

    public int RequireUserId() =>
        UserId ?? throw new UnauthenticatedException(
            ErrorCodes.Unauthenticated, "Chưa đăng nhập", internalReason: "FakeCurrentUserHadNoUserId");
}

/// <summary>
/// Hash mật khẩu bằng một phép biến đổi tầm thường, để test nhanh và kết quả dự đoán được.
/// </summary>
/// <remarks>
/// KHÔNG phải thứ để đánh giá chất lượng hash — việc đó thuộc <c>AspNetPasswordHasher</c>.
/// Ở đây chỉ cần "khớp" và "không khớp" hoạt động đúng.
/// </remarks>
public sealed class FakePasswordHasher : IPasswordHasher
{
    private const string Prefix = "fake-hash:";

    public string Hash(string password) => Prefix + password;

    public bool Verify(string hash, string password) =>
        string.Equals(hash, Prefix + password, StringComparison.Ordinal);
}

/// <summary>Sinh token dự đoán được, để test tra được bản ghi theo hash.</summary>
public sealed class FakeSecureTokenService : ISecureTokenService
{
    private int _counter;

    public string GenerateToken() => $"token-{++_counter:D4}";

    public string HashToken(string token) => "hash-of-" + token;
}

/// <summary>Phát access token giả — nội dung không quan trọng với test của handler.</summary>
public sealed class FakeJwtTokenService(IDateTimeProvider clock) : IJwtTokenService
{
    public AccessToken CreateAccessToken(
        int userId, string email, string fullName, IEnumerable<string> roles, int sessionTokenId)
    {
        var expiresAt = clock.UtcNow.AddMinutes(15);

        return new AccessToken(
            $"access-token-for-{userId}-session-{sessionTokenId}",
            expiresAt,
            (int)(expiresAt - clock.UtcNow).TotalSeconds);
    }
}

/// <summary>Thông báo xử lý dữ liệu giả, với trạng thái xác nhận điều khiển được.</summary>
public sealed class FakePrivacyNoticeProvider : IPrivacyNoticeProvider
{
    public PrivacyNoticeContent Notice { get; set; } = new("1.0", "## Thông báo thử", null);

    /// <summary>Các cặp (userId, version) coi như đã xác nhận.</summary>
    public HashSet<(int UserId, string Version)> Acknowledgements { get; } = [];

    public Task<PrivacyNoticeContent> GetCurrentAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Notice);

    public Task<string?> GetLastAcknowledgedVersionAsync(int userId, CancellationToken cancellationToken) =>
        Task.FromResult(Acknowledgements
            .Where(a => a.UserId == userId)
            .Select(a => a.Version)
            .OrderByDescending(v => v)
            .FirstOrDefault());

    public Task<bool> HasAcknowledgedAsync(int userId, string version, CancellationToken cancellationToken) =>
        Task.FromResult(Acknowledgements.Contains((userId, version)));

    public void InvalidateCache() { }
}

/// <summary>Ghi lại email đã gửi thay vì gửi thật.</summary>
public sealed class FakeEmailSender : IEmailSender
{
    public List<(string Email, string Link)> Sent { get; } = [];

    public Task SendPasswordResetAsync(
        string toEmail, string toFullName, string resetLink, TimeSpan validFor,
        CancellationToken cancellationToken)
    {
        Sent.Add((toEmail, resetLink));
        return Task.CompletedTask;
    }
}

/// <summary>Tiện ích dựng <see cref="IOptions{TOptions}"/> trong test.</summary>
public static class TestOptions
{
    public static IOptions<AuthOptions> Auth(Action<AuthOptions>? configure = null)
    {
        var options = new AuthOptions();
        configure?.Invoke(options);
        return Microsoft.Extensions.Options.Options.Create(options);
    }
}
