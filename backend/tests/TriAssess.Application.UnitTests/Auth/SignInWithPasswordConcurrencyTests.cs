using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Auth.Commands;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.Auth;

/// <summary>
/// NFR-06 · Khoá tạm sau 5 lần sai phải đúng cả khi các lần sai gửi SONG SONG.
/// </summary>
/// <remarks>
/// Bộ đếm sai là đọc–tăng–ghi. Trước khi có concurrency token, hai lần sai đồng thời cùng đọc 3 và
/// cùng ghi 4 — một lần bị nuốt, và kẻ dò chỉ cần gửi song song là không bao giờ bị khoá. Mỗi test
/// chen một request khác vào giữa lúc handler đọc tài khoản và lúc nó lưu, bằng hook của
/// <see cref="FakePasswordHasher"/>, và lưu request chen ngang qua MỘT CONTEXT KHÁC.
/// </remarks>
public sealed class SignInWithPasswordConcurrencyTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 21, 10);
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeSecureTokenService _tokens = new();

    private SignInWithPasswordCommandHandler CreateHandler()
    {
        var authOptions = TestOptions.Auth(o =>
        {
            o.MaxFailedLoginAttempts = 5;
            o.LockoutMinutes = 15;
        });

        var sessionIssuer = new SessionIssuer(
            _db.Context, new FakeJwtTokenService(_clock), _tokens, new FakePrivacyNoticeProvider(),
            _clock, new FakeCurrentUser(), authOptions);

        return new SignInWithPasswordCommandHandler(
            _db.Context, _hasher, sessionIssuer, _clock, authOptions,
            NullLogger<SignInWithPasswordCommandHandler>.Instance);
    }

    /// <summary>Một lần sai khác của cùng tài khoản, lưu xong TRƯỚC khi handler đang chạy kịp lưu.</summary>
    private void InjectConcurrentFailedAttemptOnce(int userId)
    {
        var fired = false;
        _hasher.OnVerify = () =>
        {
            if (fired) return;
            fired = true;

            using var other = _db.CreateSecondContext();
            var user = other.Users.Single(u => u.Id == userId);
            user.FailedLoginCount++;
            other.SaveChanges();
        };
    }

    private async Task<(int FailedLoginCount, DateTime? LockoutEndAt, DateTime? LastLoginAt)> ReadCountersAsync(int userId)
    {
        await using var fresh = _db.CreateSecondContext();
        var user = await fresh.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
        return (user.FailedLoginCount, user.LockoutEndAt, user.LastLoginAt);
    }

    [Fact]
    public async Task Hai_lan_sai_song_song_deu_duoc_dem_va_lan_thu_5_bat_khoa_tam()
    {
        var user = _db.AddUser("race-fail@fpt.edu.vn", passwordHash: _hasher.Hash("MatKhau12345"));
        user.FailedLoginCount = 3;
        await _db.Context.SaveChangesAsync();

        InjectConcurrentFailedAttemptOnce(user.Id);   // lần sai thứ 4, chen ngang

        var act = () => CreateHandler().Handle(new SignInWithPasswordCommand(user.Email, "sai-mat-khau-1"), default);

        // Handler đọc được 3; lần chen ngang đã đẩy lên 4; lần này phải thành 5 → khoá tạm.
        (await act.Should().ThrowAsync<LockedException>())
            .Which.Code.Should().Be(ErrorCodes.AccountLocked);

        var counters = await ReadCountersAsync(user.Id);
        counters.LockoutEndAt.Should().Be(_clock.UtcNow.AddMinutes(15),
            "không lần sai nào được phép bị ghi đè mất (NFR-06)");
    }

    [Fact]
    public async Task Dang_nhap_dung_van_thang_khi_xung_dot_voi_mot_lan_sai_song_song()
    {
        var user = _db.AddUser("race-ok@fpt.edu.vn", passwordHash: _hasher.Hash("MatKhau12345"));
        user.FailedLoginCount = 2;
        await _db.Context.SaveChangesAsync();

        InjectConcurrentFailedAttemptOnce(user.Id);

        var session = await CreateHandler().Handle(new SignInWithPasswordCommand(user.Email, "MatKhau12345"), default);

        session.AccessToken.Should().NotBeNullOrEmpty();

        var counters = await ReadCountersAsync(user.Id);
        counters.FailedLoginCount.Should().Be(0);
        counters.LastLoginAt.Should().Be(_clock.UtcNow);

        (await _db.Context.AuditLogs.AsNoTracking()
                .CountAsync(a => a.UserId == user.Id && a.Action == AuditActions.Login))
            .Should().Be(1, "lần lưu bị xung đột không được để lại dòng audit Login thứ hai");

        (await _db.Context.RefreshTokens.AsNoTracking().CountAsync(t => t.UserId == user.Id))
            .Should().Be(1, "lần lưu bị xung đột không được để lại phiên thừa");
    }

    public void Dispose() => _db.Dispose();
}
