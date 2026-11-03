using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Auth.Commands;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Auth;

/// <summary>
/// FR-AUTH-03 (đổi mật khẩu khi đã đăng nhập) và FR-AUTH-05 (đặt lại bằng token).
/// </summary>
/// <remarks>
/// Hai handler đặt cạnh nhau vì khác biệt giữa chúng chính là thứ cần khoá lại:
/// FR-AUTH-03 thu hồi các phiên KHÁC nhưng giữ phiên đang gọi; FR-AUTH-05 thu hồi TẤT CẢ.
/// </remarks>
public sealed class PasswordChangeHandlerTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 19, 10);
    private readonly FakeSecureTokenService _tokens = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeCurrentUser _currentUser = new();

    private SetPasswordCommandHandler CreateSetPasswordHandler() =>
        new(_db.Context, _currentUser, _hasher, _clock);

    private ResetPasswordCommandHandler CreateResetHandler() =>
        new(_db.Context, _tokens, _hasher, _clock, NullLogger<ResetPasswordCommandHandler>.Instance);

    private RefreshToken AddSession(int userId, string rawToken)
    {
        var token = new RefreshToken
        {
            UserId = userId,
            TokenHash = _tokens.HashToken(rawToken),
            CreatedAt = _clock.UtcNow,
            ExpiresAt = _clock.UtcNow.AddDays(7),
        };

        _db.Context.RefreshTokens.Add(token);
        _db.Context.SaveChanges();
        return token;
    }

    private void AddResetToken(int userId, string rawToken, DateTime expiresAt, DateTime? usedAt = null)
    {
        _db.Context.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = userId,
            TokenHash = _tokens.HashToken(rawToken),
            CreatedAt = _clock.UtcNow,
            ExpiresAt = expiresAt,
            UsedAt = usedAt,
        });

        _db.Context.SaveChanges();
    }

    private async Task<List<RefreshToken>> SessionsOf(int userId) =>
        await _db.Context.RefreshTokens.AsNoTracking().Where(t => t.UserId == userId).ToListAsync();

    // ── FR-AUTH-03 ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Doi_mat_khau_thu_hoi_phien_khac_nhung_giu_phien_dang_goi()
    {
        var user = _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("matkhaucu1"));
        var current = AddSession(user.Id, "phien-dang-goi");
        var other = AddSession(user.Id, "phien-tren-may-khac");

        _currentUser.UserId = user.Id;
        _currentUser.SessionTokenId = current.Id;

        await CreateSetPasswordHandler().Handle(new SetPasswordCommand("matkhaucu1", "matkhaumoi2"), default);

        var sessions = await SessionsOf(user.Id);
        sessions.Single(t => t.Id == current.Id).IsRevoked.Should().BeFalse();
        sessions.Single(t => t.Id == other.Id).IsRevoked.Should().BeTrue();

        var stored = await _db.Context.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        _hasher.Verify(stored.PasswordHash!, "matkhaumoi2").Should().BeTrue();
    }

    [Fact]
    public async Task Doi_mat_khau_voi_currentPassword_sai_thi_401_INVALID_CREDENTIALS_va_khong_doi_gi()
    {
        var user = _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("matkhaucu1"));
        var other = AddSession(user.Id, "phien-khac");
        _currentUser.UserId = user.Id;

        var act = () => CreateSetPasswordHandler().Handle(new SetPasswordCommand("sai-roi-123", "matkhaumoi2"), default);

        (await act.Should().ThrowAsync<UnauthenticatedException>())
            .Which.Code.Should().Be(ErrorCodes.InvalidCredentials);

        (await SessionsOf(user.Id)).Single(t => t.Id == other.Id).IsRevoked.Should().BeFalse();
    }

    // ── FR-AUTH-05 ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Dat_lai_bang_token_thi_doi_mat_khau_danh_dau_da_dung_va_thu_hoi_MOI_phien()
    {
        var user = _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("matkhaucu1"));
        AddSession(user.Id, "phien-1");
        AddSession(user.Id, "phien-2");
        AddResetToken(user.Id, "reset-token", expiresAt: _clock.UtcNow.AddMinutes(30));

        await CreateResetHandler().Handle(new ResetPasswordCommand("reset-token", "matkhaumoi2"), default);

        (await SessionsOf(user.Id)).Should().OnlyContain(t => t.IsRevoked, "không giữ lại phiên nào");

        var resetToken = await _db.Context.PasswordResetTokens.AsNoTracking().SingleAsync();
        resetToken.UsedAt.Should().Be(_clock.UtcNow);

        var stored = await _db.Context.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        _hasher.Verify(stored.PasswordHash!, "matkhaumoi2").Should().BeTrue();
    }

    [Fact]
    public async Task Token_dat_lai_chi_dung_duoc_mot_lan()
    {
        var user = _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("matkhaucu1"));
        AddResetToken(user.Id, "reset-token", expiresAt: _clock.UtcNow.AddMinutes(30));
        var handler = CreateResetHandler();

        await handler.Handle(new ResetPasswordCommand("reset-token", "matkhaumoi2"), default);
        var second = () => handler.Handle(new ResetPasswordCommand("reset-token", "matkhaumoi3"), default);

        var exception = await second.Should().ThrowAsync<BadRequestException>();
        exception.Which.Code.Should().Be(ErrorCodes.ResetTokenInvalid);
        exception.Which.InternalReason.Should().Be("TokenAlreadyUsed");
    }

    [Fact]
    public async Task Token_dat_lai_qua_30_phut_thi_RESET_TOKEN_INVALID()
    {
        var user = _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("matkhaucu1"));
        AddResetToken(user.Id, "reset-token", expiresAt: _clock.UtcNow.AddMinutes(30));
        _clock.Advance(TimeSpan.FromMinutes(31));

        var act = () => CreateResetHandler().Handle(new ResetPasswordCommand("reset-token", "matkhaumoi2"), default);

        var exception = await act.Should().ThrowAsync<BadRequestException>();
        exception.Which.Code.Should().Be(ErrorCodes.ResetTokenInvalid);
        exception.Which.InternalReason.Should().Be("TokenExpired");
    }

    public void Dispose() => _db.Dispose();
}
