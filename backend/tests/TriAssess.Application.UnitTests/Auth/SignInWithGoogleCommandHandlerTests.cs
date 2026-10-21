using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Auth.Commands;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.Auth;

/// <summary>
/// FR-AUTH-01 · Đăng nhập Google OAuth.
/// </summary>
/// <remarks>
/// Ba tiêu chí chấp nhận của SRS mà bộ test này khoá lại:
/// <list type="number">
/// <item>Email lạ → <c>ACCOUNT_NOT_PROVISIONED</c> (BR-20), kể cả khi Google đã xác thực.</item>
/// <item>Lần đầu lưu <c>GoogleSubjectId</c>; các lần sau khớp theo nó, KHÔNG khớp theo email —
/// nên một email được cấp lại cho người khác không thừa hưởng được tài khoản cũ.</item>
/// <item>Tài khoản <c>IsActive = 0</c> bị từ chối.</item>
/// </list>
/// </remarks>
public sealed class SignInWithGoogleCommandHandlerTests : IDisposable
{
    private const string RedirectUri = "https://app.test/auth/callback";

    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 19, 10);
    private readonly FakeSecureTokenService _tokens = new();
    private readonly FakeGoogleOAuthClient _google = new();
    private readonly FakeOAuthStateStore _stateStore = new();

    private SignInWithGoogleCommandHandler CreateHandler(string? allowedHostedDomain = null)
    {
        var sessionIssuer = new SessionIssuer(
            _db.Context, new FakeJwtTokenService(_clock), _tokens, new FakePrivacyNoticeProvider(),
            _clock, new FakeCurrentUser(), TestOptions.Auth());

        var policy = Microsoft.Extensions.Options.Options.Create(
            new GoogleSignInPolicy { AllowedHostedDomain = allowedHostedDomain });

        return new SignInWithGoogleCommandHandler(
            _db.Context, _google, _stateStore, sessionIssuer, policy,
            NullLogger<SignInWithGoogleCommandHandler>.Instance);
    }

    /// <summary>Giả lập bước <c>/auth/google/start</c> rồi trả về command callback tương ứng.</summary>
    private SignInWithGoogleCommand StartedCallback(string state = "state-1")
    {
        _stateStore.Save(state, new OAuthStateEntry("verifier", RedirectUri));
        return new SignInWithGoogleCommand("code", state, RedirectUri);
    }

    private void GoogleReturns(string subject, string email, bool emailVerified = true, string? hostedDomain = "fpt.edu.vn") =>
        _google.Identity = new GoogleIdentity(subject, email, emailVerified, "Người dùng thử", hostedDomain);

    [Fact]
    public async Task Lan_dau_khop_theo_email_roi_luu_sub_va_bao_isFirstSignIn()
    {
        var user = _db.AddUser("a@fpt.edu.vn");
        GoogleReturns("sub-A", "A@FPT.edu.vn");

        var session = await CreateHandler().Handle(StartedCallback(), default);

        session.User.Id.Should().Be(user.Id);
        session.User.IsFirstSignIn.Should().BeTrue();

        var saved = await _db.Context.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        saved.GoogleSubjectId.Should().Be("sub-A");
        saved.LastLoginAt.Should().Be(_clock.UtcNow);
    }

    [Fact]
    public async Task Lan_sau_khop_theo_sub_du_email_cua_Google_da_doi()
    {
        var user = _db.AddUser("a@fpt.edu.vn", googleSubjectId: "sub-A");
        GoogleReturns("sub-A", "ten-moi@fpt.edu.vn");

        var session = await CreateHandler().Handle(StartedCallback(), default);

        session.User.Id.Should().Be(user.Id, "khớp theo sub bất biến, không theo email");
        session.User.IsFirstSignIn.Should().BeFalse();
    }

    [Fact]
    public async Task Email_duoc_cap_lai_cho_nguoi_khac_thi_KHONG_thua_huong_tai_khoan_cu()
    {
        _db.AddUser("a@fpt.edu.vn", googleSubjectId: "sub-cua-chu-cu");
        GoogleReturns("sub-cua-nguoi-moi", "a@fpt.edu.vn");

        var act = () => CreateHandler().Handle(StartedCallback(), default);

        var exception = await act.Should().ThrowAsync<ForbiddenException>();
        exception.Which.Code.Should().Be(ErrorCodes.AccountNotProvisioned);
        exception.Which.InternalReason.Should().Contain("EmailLinkedToDifferentGoogleSubject");

        var stored = await _db.Context.Users.AsNoTracking().SingleAsync();
        stored.GoogleSubjectId.Should().Be("sub-cua-chu-cu", "không được ghi đè sub của chủ cũ");
        _db.Context.RefreshTokens.Should().BeEmpty("không được phát phiên nào");
    }

    [Fact]
    public async Task Email_khong_co_trong_he_thong_thi_403_ACCOUNT_NOT_PROVISIONED()
    {
        GoogleReturns("sub-X", "nguoi-la@fpt.edu.vn");

        var act = () => CreateHandler().Handle(StartedCallback(), default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.AccountNotProvisioned);
    }

    [Theory]
    [InlineData(null)]       // lần đầu, khớp theo email
    [InlineData("sub-A")]    // lần sau, khớp theo sub
    public async Task Tai_khoan_vo_hieu_hoa_thi_403_ACCOUNT_INACTIVE(string? linkedSubject)
    {
        _db.AddUser("a@fpt.edu.vn", isActive: false, googleSubjectId: linkedSubject);
        GoogleReturns("sub-A", "a@fpt.edu.vn");

        var act = () => CreateHandler().Handle(StartedCallback(), default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.AccountInactive);
    }

    [Fact]
    public async Task Tai_khoan_vo_hieu_hoa_lan_dau_thi_khong_luu_sub()
    {
        var user = _db.AddUser("a@fpt.edu.vn", isActive: false);
        GoogleReturns("sub-A", "a@fpt.edu.vn");

        var act = () => CreateHandler().Handle(StartedCallback(), default);
        await act.Should().ThrowAsync<ForbiddenException>();

        var stored = await _db.Context.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        stored.GoogleSubjectId.Should().BeNull();
    }

    [Fact]
    public async Task Email_chua_duoc_Google_xac_thuc_thi_400_GOOGLE_EXCHANGE_FAILED()
    {
        _db.AddUser("a@fpt.edu.vn");
        GoogleReturns("sub-A", "a@fpt.edu.vn", emailVerified: false);

        var act = () => CreateHandler().Handle(StartedCallback(), default);

        (await act.Should().ThrowAsync<BadRequestException>())
            .Which.Code.Should().Be(ErrorCodes.GoogleExchangeFailed);
    }

    [Fact]
    public async Task Ten_mien_khong_duoc_phep_thi_403_ACCOUNT_NOT_PROVISIONED()
    {
        _db.AddUser("a@gmail.com");
        GoogleReturns("sub-A", "a@gmail.com", hostedDomain: null);

        var act = () => CreateHandler(allowedHostedDomain: "fpt.edu.vn").Handle(StartedCallback(), default);

        (await act.Should().ThrowAsync<ForbiddenException>())
            .Which.Code.Should().Be(ErrorCodes.AccountNotProvisioned);
    }

    [Fact]
    public async Task Dang_nhap_thanh_cong_thi_ghi_audit_Login_gan_dung_UserId()
    {
        var user = _db.AddUser("a@fpt.edu.vn");
        GoogleReturns("sub-A", "a@fpt.edu.vn");

        await CreateHandler().Handle(StartedCallback(), default);

        var login = await _db.Context.AuditLogs.SingleAsync(a => a.Action == AuditActions.Login);
        login.UserId.Should().Be(user.Id);
        login.EntityId.Should().Be(user.Id.ToString());
    }

    public void Dispose() => _db.Dispose();
}
