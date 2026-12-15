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

    /// <summary>
    /// Chạy ngay trong lúc verify — chỗ để test chen một request song song vào GIỮA lúc handler đọc
    /// tài khoản và lúc nó lưu (test tranh chấp đồng thời của NFR-06).
    /// </summary>
    public Action? OnVerify { get; set; }

    public bool Verify(string hash, string password)
    {
        OnVerify?.Invoke();
        return string.Equals(hash, Prefix + password, StringComparison.Ordinal);
    }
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
    public PrivacyNoticeContent Notice { get; set; } =
        new(1, "## Thông báo thử", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc));

    /// <summary>Phiên bản chờ hiệu lực; <c>null</c> = không có.</summary>
    public PrivacyNoticeContent? Upcoming { get; set; }

    /// <summary>Các cặp (userId, version) coi như đã xác nhận.</summary>
    public HashSet<(int UserId, int Version)> Acknowledgements { get; } = [];

    public Task<PrivacyNoticeContent> GetCurrentAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Notice);

    public Task<PrivacyNoticeContent?> GetUpcomingAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Upcoming);

    /// <summary>Người dùng nào đã đồng ý tham gia nghiên cứu ở bản xác nhận gần nhất.</summary>
    public HashSet<int> ResearchConsents { get; } = [];

    public Task<LastAcknowledgement?> GetLastAcknowledgementAsync(int userId, CancellationToken cancellationToken) =>
        Task.FromResult(Acknowledgements
            .Where(a => a.UserId == userId)
            .Select(a => a.Version)
            .OrderByDescending(v => v)
            .Select(v => new LastAcknowledgement(v, ResearchConsents.Contains(userId)))
            .FirstOrDefault());

    public Task<bool> HasAcknowledgedAsync(int userId, int version, CancellationToken cancellationToken) =>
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

    /// <summary>Thư thông báo chốt baseline của FR-REG-05.</summary>
    public List<(string Email, string ProjectCode, string VersionLabel)> BaselineNotices { get; } = [];

    public Task SendRegistrationBaselineSetAsync(
        string toEmail, string toFullName, string projectCode, string versionLabel,
        CancellationToken cancellationToken)
    {
        BaselineNotices.Add((toEmail, projectCode, versionLabel));
        return Task.CompletedTask;
    }

    /// <summary>Thư lịch review của FR-SCH-10 và FR-SCH-12.</summary>
    public List<(string Email, string Role, DateTime StartAt, string? RoomCode, string? ChangeNote)>
        ScheduleNotices { get; } = [];

    public Task SendReviewScheduleAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        string role,
        DateTime startAtUtc,
        string? roomCode,
        string? changeNote,
        CancellationToken cancellationToken)
    {
        ScheduleNotices.Add((toEmail, role, startAtUtc, roomCode, changeNote));
        return Task.CompletedTask;
    }

    /// <summary>Thư thay thành viên hội đồng của FR-SCH-13.</summary>
    public List<(string Email, string CouncilCode, string CouncilRole, string Reason)>
        MemberReplacementNotices { get; } = [];

    public Task SendCouncilMemberReplacedAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string councilCode,
        string councilRole,
        string reason,
        CancellationToken cancellationToken)
    {
        MemberReplacementNotices.Add((toEmail, councilCode, councilRole, reason));
        return Task.CompletedTask;
    }

    /// <summary>Thư công bố quyết định của FR-TRI-09.</summary>
    public List<(string Email, string ProjectCode, string? Outcome, DateTime? RevisionDueAt)>
        DecisionPublishedNotices { get; } = [];

    /// <inheritdoc />
    public Task SendDecisionPublishedAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        string? outcome,
        DateTime? revisionDueAt,
        CancellationToken cancellationToken)
    {
        DecisionPublishedNotices.Add((toEmail, projectCode, outcome, revisionDueAt));
        return Task.CompletedTask;
    }

    /// <summary>Thư kết quả theo dõi hạn sửa của FR-TRI-10.</summary>
    public List<(string Email, string FollowUpResult, string? EffectiveOutcome, int PendingCount)>
        RevisionFollowUpNotices { get; } = [];

    /// <inheritdoc />
    public Task SendRevisionFollowUpAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        string followUpResult,
        string? effectiveOutcome,
        IReadOnlyCollection<string> pendingItemCodes,
        CancellationToken cancellationToken)
    {
        RevisionFollowUpNotices.Add(
            (toEmail, followUpResult, effectiveOutcome, pendingItemCodes.Count));

        return Task.CompletedTask;
    }

    /// <summary>Thư chuyển hạng mục sang Council 2 của FR-TRI-14.</summary>
    public List<(string Email, string TargetRoundName, IReadOnlyCollection<string> ItemCodes)>
        CarryOverNotices { get; } = [];

    /// <inheritdoc />
    public Task SendCarryOverTransferredAsync(
        string toEmail,
        string toFullName,
        string targetRoundName,
        string projectCode,
        IReadOnlyCollection<string> itemCodes,
        CancellationToken cancellationToken)
    {
        CarryOverNotices.Add((toEmail, targetRoundName, itemCodes));
        return Task.CompletedTask;
    }

    /// <summary>Cảnh báo công bố muộn của BR-29.</summary>
    public List<(string Email, int AllowedHours, double ActualHours)> OverdueNotices { get; } = [];

    /// <inheritdoc />
    public Task SendDecisionPublicationOverdueAsync(
        string toEmail,
        string toFullName,
        string roundName,
        string projectCode,
        int allowedHours,
        double actualHours,
        CancellationToken cancellationToken)
    {
        OverdueNotices.Add((toEmail, allowedHours, actualHours));
        return Task.CompletedTask;
    }
}

/// <summary>
/// Kho file phiếu đăng ký giả: giữ nội dung trong bộ nhớ và tính SHA-256 THẬT.
/// </summary>
/// <remarks>
/// Băm vẫn là băm thật chứ không phải chuỗi dựng sẵn: <c>NFR-12</c> nói mã băm phải khớp với
/// file, nên một fake trả chuỗi cố định sẽ làm test xanh mà không nghiệm thu được điều đó. Phần
/// được thay là việc GHI RA ĐĨA — thứ test không cần.
/// </remarks>
public sealed class FakeRegistrationFormStore : IRegistrationFormStore
{
    private readonly Dictionary<string, byte[]> _files = [];
    private int _counter;

    /// <summary>Các khoá lưu trữ đã phát ra, theo thứ tự gọi.</summary>
    public List<string> SavedKeys { get; } = [];

    public async Task<StoredRegistrationForm> SaveAsync(
        Stream content, string fileName, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        var bytes = buffer.ToArray();
        var storageKey = $"202610/form-{++_counter:D4}{Path.GetExtension(fileName)}";

        _files[storageKey] = bytes;
        SavedKeys.Add(storageKey);

        var hash = System.Security.Cryptography.SHA256.HashData(bytes);

        return new StoredRegistrationForm(
            storageKey, Convert.ToHexString(hash).ToLowerInvariant(), bytes.Length);
    }

    public Task<Stream> OpenAsync(string storageKey, CancellationToken cancellationToken) =>
        _files.TryGetValue(storageKey, out var bytes)
            ? Task.FromResult<Stream>(new MemoryStream(bytes))
            : throw new FileNotFoundException(storageKey);
}

/// <summary>Google giả: đổi code nào cũng trả về <see cref="Identity"/> do test đặt.</summary>
public sealed class FakeGoogleOAuthClient : IGoogleOAuthClient
{
    public GoogleIdentity Identity { get; set; } =
        new("google-sub-1", "a@fpt.edu.vn", EmailVerified: true, "Người dùng thử", "fpt.edu.vn");

    public bool IsRedirectUriAllowed(string redirectUri) => true;

    public string BuildAuthorizationUrl(string redirectUri, string state, string codeChallenge) =>
        $"https://google.test/auth?state={state}";

    public Task<GoogleIdentity> ExchangeCodeAsync(
        string code, string redirectUri, string codeVerifier, CancellationToken cancellationToken) =>
        Task.FromResult(Identity);
}

/// <summary>Kho <c>state</c> trong một dictionary — đủ để kiểm "dùng một lần".</summary>
public sealed class FakeOAuthStateStore : IOAuthStateStore
{
    private readonly Dictionary<string, OAuthStateEntry> _entries = [];

    public DateTime Save(string state, OAuthStateEntry entry)
    {
        _entries[state] = entry;
        return DateTime.UtcNow.AddMinutes(10);
    }

    public OAuthStateEntry? Consume(string state) =>
        _entries.Remove(state, out var entry) ? entry : null;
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

    public static IOptions<SchedulingOptions> Scheduling() =>
        Microsoft.Extensions.Options.Options.Create(new SchedulingOptions());

    public static IOptions<AcademicOptions> Academic(Action<AcademicOptions>? configure = null)
    {
        var options = new AcademicOptions();
        configure?.Invoke(options);
        return Microsoft.Extensions.Options.Options.Create(options);
    }

    public static IOptions<FrontendOptions> Frontend(Action<FrontendOptions>? configure = null)
    {
        var options = new FrontendOptions();
        configure?.Invoke(options);
        return Microsoft.Extensions.Options.Options.Create(options);
    }
}
