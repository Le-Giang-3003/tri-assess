using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Auth.Commands;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.Auth;

/// <summary>
/// FR-AUTH-02 · Xoay vòng refresh token và phát hiện token bị dùng lại.
/// </summary>
/// <remarks>
/// Phát hiện dùng lại là yêu cầu BẢO MẬT, không phải tiện nghi: một token đã bị xoay vòng mà
/// vẫn được gửi lên nghĩa là hai bên đang giữ cùng một token. Bộ test này khoá hành vi đó lại.
/// </remarks>
public sealed class RefreshSessionCommandHandlerTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 19, 10);
    private readonly FakeSecureTokenService _tokens = new();
    private readonly FakePrivacyNoticeProvider _privacyNotice = new();

    private RefreshSessionCommandHandler CreateHandler()
    {
        var authOptions = TestOptions.Auth();

        var sessionIssuer = new SessionIssuer(
            _db.Context, new FakeJwtTokenService(_clock), _tokens, _privacyNotice, _clock,
            new FakeCurrentUser(), authOptions);

        return new RefreshSessionCommandHandler(
            _db.Context, _tokens, sessionIssuer, _clock,
            NullLogger<RefreshSessionCommandHandler>.Instance);
    }

    /// <summary>Tạo một refresh token còn hiệu lực và trả về chuỗi thô của nó.</summary>
    private string AddUsableToken(int userId, string rawToken = "token-goc")
    {
        _db.Context.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = _tokens.HashToken(rawToken),
            CreatedAt = _clock.UtcNow,
            ExpiresAt = _clock.UtcNow.AddDays(7),
        });

        _db.Context.SaveChanges();
        return rawToken;
    }

    [Fact]
    public async Task Token_hop_le_thi_phat_phien_moi_va_thu_hoi_token_cu()
    {
        var user = _db.AddUser("a@fpt.edu.vn");
        var rawToken = AddUsableToken(user.Id);

        var result = await CreateHandler().Handle(new RefreshSessionCommand(rawToken), default);

        result.RefreshToken.Should().NotBe(rawToken, "refresh token phải được XOAY VÒNG, không trả lại cái cũ");
        result.User.IsFirstSignIn.Should().BeFalse();

        var oldToken = await _db.Context.RefreshTokens
            .FirstAsync(t => t.TokenHash == _tokens.HashToken(rawToken));

        oldToken.IsRevoked.Should().BeTrue();
        oldToken.ReplacedByTokenId.Should().NotBeNull("phải trỏ sang token mới để phát hiện dùng lại về sau");
    }

    [Fact]
    public async Task Token_khong_ton_tai_thi_REFRESH_TOKEN_INVALID()
    {
        var act = () => CreateHandler().Handle(new RefreshSessionCommand("token-la"), default);

        var exception = await act.Should().ThrowAsync<UnauthenticatedException>();
        exception.Which.Code.Should().Be(ErrorCodes.RefreshTokenInvalid);
        exception.Which.InternalReason.Should().Be("TokenNotFound");
    }

    [Fact]
    public async Task Token_het_han_thi_REFRESH_TOKEN_INVALID_voi_ly_do_TokenExpired()
    {
        var user = _db.AddUser("a@fpt.edu.vn");
        var rawToken = AddUsableToken(user.Id);

        _clock.Advance(TimeSpan.FromDays(8));

        var act = () => CreateHandler().Handle(new RefreshSessionCommand(rawToken), default);

        var exception = await act.Should().ThrowAsync<UnauthenticatedException>();
        exception.Which.Code.Should().Be(ErrorCodes.RefreshTokenInvalid);
        exception.Which.InternalReason.Should().Be("TokenExpired");
    }

    [Fact]
    public async Task Token_da_thu_hoi_thi_REFRESH_TOKEN_INVALID_voi_ly_do_TokenRevoked()
    {
        var user = _db.AddUser("a@fpt.edu.vn");
        var rawToken = AddUsableToken(user.Id);

        var token = await _db.Context.RefreshTokens.FirstAsync();
        token.Revoke(_clock.UtcNow);
        await _db.Context.SaveChangesAsync();

        var act = () => CreateHandler().Handle(new RefreshSessionCommand(rawToken), default);

        var exception = await act.Should().ThrowAsync<UnauthenticatedException>();
        exception.Which.Code.Should().Be(ErrorCodes.RefreshTokenInvalid);
        exception.Which.InternalReason.Should().Be("TokenRevoked");
    }

    [Fact]
    public async Task Dung_lai_token_da_xoay_vong_thi_THU_HOI_CA_CHUOI()
    {
        var user = _db.AddUser("a@fpt.edu.vn");
        var rawToken = AddUsableToken(user.Id);

        // Lần refresh hợp lệ: token cũ bị xoay vòng, token mới được phát.
        var firstRefresh = await CreateHandler().Handle(new RefreshSessionCommand(rawToken), default);

        // Kẻ tấn công dùng lại token CŨ.
        var act = () => CreateHandler().Handle(new RefreshSessionCommand(rawToken), default);

        var exception = await act.Should().ThrowAsync<UnauthenticatedException>();
        exception.Which.Code.Should().Be(ErrorCodes.RefreshTokenReused);

        // Mọi token của tài khoản đều bị thu hồi — kể cả token mới mà người dùng thật đang giữ,
        // vì tại thời điểm này không biết bên nào là người thật.
        var allTokens = await _db.Context.RefreshTokens.Where(t => t.UserId == user.Id).ToListAsync();
        allTokens.Should().HaveCountGreaterThan(1);
        allTokens.Should().OnlyContain(t => t.RevokedAt != null);

        // Và token mới cũng không dùng được nữa.
        var actWithNewToken = () => CreateHandler().Handle(
            new RefreshSessionCommand(firstRefresh.RefreshToken), default);

        await actWithNewToken.Should().ThrowAsync<UnauthenticatedException>();
    }

    [Fact]
    public async Task Tai_khoan_bi_vo_hieu_hoa_sau_khi_phat_token_thi_ACCOUNT_INACTIVE()
    {
        var user = _db.AddUser("a@fpt.edu.vn");
        var rawToken = AddUsableToken(user.Id);

        user.IsActive = false;
        await _db.Context.SaveChangesAsync();

        var act = () => CreateHandler().Handle(new RefreshSessionCommand(rawToken), default);

        var exception = await act.Should().ThrowAsync<ForbiddenException>();
        exception.Which.Code.Should().Be(ErrorCodes.AccountInactive);
        exception.Which.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task Hai_request_cung_xoay_mot_token_cung_luc_thi_ben_thua_bi_coi_la_dung_lai()
    {
        var user = _db.AddUser("a@fpt.edu.vn");
        var rawToken = AddUsableToken(user.Id);

        // Request A đã đọc token (lúc đó còn dùng được) và giữ bản đó trong change tracker...
        var staleCopy = await _db.Context.RefreshTokens.SingleAsync(t => t.TokenHash == _tokens.HashToken(rawToken));

        // ...thì request B xoay vòng xong cùng token đó và phát cho mình một token mới.
        int winnerTokenId;
        await using (var requestB = _db.CreateSecondContext())
        {
            var winnerToken = new RefreshToken
            {
                UserId = user.Id,
                TokenHash = _tokens.HashToken("token-cua-ben-thang"),
                CreatedAt = _clock.UtcNow,
                ExpiresAt = _clock.UtcNow.AddDays(7),
            };
            requestB.RefreshTokens.Add(winnerToken);
            await requestB.SaveChangesAsync();

            var token = await requestB.RefreshTokens.SingleAsync(t => t.Id == staleCopy.Id);
            token.Revoke(_clock.UtcNow);
            token.ReplacedByTokenId = winnerToken.Id;
            await requestB.SaveChangesAsync();
            winnerTokenId = winnerToken.Id;
        }

        // Request A đi tiếp với bản cũ: nó vẫn thấy token chưa xoay vòng.
        staleCopy.IsRotated.Should().BeFalse("điều kiện của race: A không thấy thay đổi của B");

        var act = () => CreateHandler().Handle(new RefreshSessionCommand(rawToken), default);

        (await act.Should().ThrowAsync<UnauthenticatedException>())
            .Which.Code.Should().Be(ErrorCodes.RefreshTokenReused);

        var tokens = await _db.Context.RefreshTokens.AsNoTracking().ToListAsync();
        tokens.Should().HaveCount(2, "token mới của A phải bị rollback, không được lưu");
        tokens.Should().OnlyContain(t => t.IsRevoked, "cả token của bên thắng cũng bị thu hồi — thu hồi CẢ CHUỖI");
        tokens.Single(t => t.Id == winnerTokenId).IsRevoked.Should().BeTrue();
    }

    [Fact]
    public async Task Refresh_khong_tinh_la_dang_nhap_nen_khong_go_khoa_tam_cua_duong_mat_khau()
    {
        // Kẻ dò mật khẩu vừa làm tài khoản bị khoá tạm, trong khi trình duyệt của chủ tài khoản
        // vẫn refresh nền. Lần refresh đó KHÔNG được gỡ khoá — nếu gỡ, kẻ dò thử tiếp được ngay.
        var user = _db.AddUser("a@fpt.edu.vn");
        var lastLoginAt = _clock.UtcNow.AddHours(-2);
        user.LastLoginAt = lastLoginAt;
        user.FailedLoginCount = 3;
        user.LockoutEndAt = _clock.UtcNow.AddMinutes(10);
        await _db.Context.SaveChangesAsync();

        var rawToken = AddUsableToken(user.Id);

        await CreateHandler().Handle(new RefreshSessionCommand(rawToken), default);

        var stored = await _db.Context.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        stored.LockoutEndAt.Should().Be(user.LockoutEndAt);
        stored.FailedLoginCount.Should().Be(3);
        stored.LastLoginAt.Should().Be(lastLoginAt, "lastLoginAt là lần ĐĂNG NHẬP, không phải lần refresh");

        _db.Context.AuditLogs.Should().NotContain(a => a.Action == AuditActions.Login);
    }

    public void Dispose() => _db.Dispose();
}
