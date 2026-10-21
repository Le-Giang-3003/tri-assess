using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Auth.Commands;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;

namespace TriAssess.Application.UnitTests.Auth;

/// <summary>
/// FR-AUTH-04 · Đăng nhập bằng mật khẩu.
/// </summary>
/// <remarks>
/// Trọng tâm của bộ test này là HAI điều mà review sẽ kiểm:
/// <list type="number">
/// <item>Bốn nguyên nhân khác nhau đều ra <c>INVALID_CREDENTIALS</c> — đó là yêu cầu chống dò
/// email của FR-AUTH-04, không phải sơ suất.</item>
/// <item><c>InternalReason</c> vẫn phân biệt được bốn nguyên nhân đó, để còn debug được.</item>
/// </list>
/// </remarks>
public sealed class SignInWithPasswordCommandHandlerTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 19, 10);
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakePrivacyNoticeProvider _privacyNotice = new();

    // Dùng CHUNG cho mọi handler trong một test: fake sinh token theo bộ đếm, nên hai instance
    // riêng sẽ cùng sinh "token-0001" và vi phạm unique index của RefreshTokens.TokenHash.
    private readonly FakeSecureTokenService _tokens = new();

    private SignInWithPasswordCommandHandler CreateHandler(int maxFailedAttempts = 5, int lockoutMinutes = 15)
    {
        var authOptions = TestOptions.Auth(o =>
        {
            o.MaxFailedLoginAttempts = maxFailedAttempts;
            o.LockoutMinutes = lockoutMinutes;
        });

        var sessionIssuer = new SessionIssuer(
            _db.Context,
            new FakeJwtTokenService(_clock),
            _tokens,
            _privacyNotice,
            _clock,
            new FakeCurrentUser(),
            authOptions);

        return new SignInWithPasswordCommandHandler(
            _db.Context, _hasher, sessionIssuer, _clock, authOptions,
            NullLogger<SignInWithPasswordCommandHandler>.Instance);
    }

    // ── Nhánh thành công ──────────────────────────────────────────────────────

    [Fact]
    public async Task Mat_khau_dung_thi_phat_phien_va_dat_lai_bo_dem_sai()
    {
        var user = _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("MatKhau12345"));
        user.FailedLoginCount = 3;
        await _db.Context.SaveChangesAsync();

        var result = await CreateHandler().Handle(
            new SignInWithPasswordCommand("a@fpt.edu.vn", "MatKhau12345"), default);

        result.AccessToken.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNullOrEmpty();
        result.ExpiresIn.Should().Be(900, "FR-AUTH-02 quy định access token sống 15 phút");
        result.User.Email.Should().Be("a@fpt.edu.vn");
        result.User.IsFirstSignIn.Should().BeFalse("isFirstSignIn chỉ đúng ở lần gắn GoogleSubjectId");

        _db.Context.Users.Single().FailedLoginCount.Should().Be(0);
    }

    [Fact]
    public async Task Email_khong_phan_biet_chu_hoa_chu_thuong()
    {
        _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("MatKhau12345"));

        var result = await CreateHandler().Handle(
            new SignInWithPasswordCommand("  A@FPT.EDU.VN  ", "MatKhau12345"), default);

        result.User.Email.Should().Be("a@fpt.edu.vn");
    }

    [Fact]
    public async Task Phien_moi_tra_ve_trang_thai_privacy_notice_de_frontend_biet_phai_chan()
    {
        var user = _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("MatKhau12345"));
        _privacyNotice.Notice = new PrivacyNoticeContent("1.2", "nội dung", null);

        var chuaXacNhan = await CreateHandler().Handle(
            new SignInWithPasswordCommand("a@fpt.edu.vn", "MatKhau12345"), default);

        chuaXacNhan.PrivacyNotice.CurrentVersion.Should().Be("1.2");
        chuaXacNhan.PrivacyNotice.AcknowledgedVersion.Should().BeNull();
        chuaXacNhan.PrivacyNotice.AcknowledgementRequired.Should().BeTrue();

        _privacyNotice.Acknowledgements.Add((user.Id, "1.2"));

        var daXacNhan = await CreateHandler().Handle(
            new SignInWithPasswordCommand("a@fpt.edu.vn", "MatKhau12345"), default);

        daXacNhan.PrivacyNotice.AcknowledgementRequired.Should().BeFalse();
        daXacNhan.PrivacyNotice.AcknowledgedVersion.Should().Be("1.2");
    }

    // ── Bốn nguyên nhân, MỘT mã lỗi (FR-AUTH-04) ──────────────────────────────

    [Fact]
    public async Task Email_khong_ton_tai_thi_INVALID_CREDENTIALS_voi_ly_do_noi_bo_EmailNotFound()
    {
        var act = () => CreateHandler().Handle(
            new SignInWithPasswordCommand("khong-ton-tai@fpt.edu.vn", "MatKhau12345"), default);

        var exception = await act.Should().ThrowAsync<UnauthenticatedException>();
        exception.Which.Code.Should().Be(ErrorCodes.InvalidCredentials);
        exception.Which.InternalReason.Should().Be("EmailNotFound");
    }

    [Fact]
    public async Task Chua_dat_mat_khau_thi_INVALID_CREDENTIALS_voi_ly_do_noi_bo_NoPasswordSet()
    {
        _db.AddUser("a@fpt.edu.vn", passwordHash: null);

        var act = () => CreateHandler().Handle(
            new SignInWithPasswordCommand("a@fpt.edu.vn", "MatKhau12345"), default);

        var exception = await act.Should().ThrowAsync<UnauthenticatedException>();
        exception.Which.Code.Should().Be(ErrorCodes.InvalidCredentials);
        exception.Which.InternalReason.Should().Be("NoPasswordSet");
    }

    [Fact]
    public async Task Mat_khau_sai_thi_INVALID_CREDENTIALS_voi_ly_do_noi_bo_PasswordMismatch()
    {
        _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("MatKhau12345"));

        var act = () => CreateHandler().Handle(
            new SignInWithPasswordCommand("a@fpt.edu.vn", "MatKhauSai999"), default);

        var exception = await act.Should().ThrowAsync<UnauthenticatedException>();
        exception.Which.Code.Should().Be(ErrorCodes.InvalidCredentials);
        exception.Which.InternalReason.Should().Be("PasswordMismatch");
    }

    [Fact]
    public async Task Tai_khoan_vo_hieu_hoa_thi_INVALID_CREDENTIALS_khong_phai_ACCOUNT_INACTIVE()
    {
        _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("MatKhau12345"), isActive: false);

        var act = () => CreateHandler().Handle(
            new SignInWithPasswordCommand("a@fpt.edu.vn", "MatKhau12345"), default);

        var exception = await act.Should().ThrowAsync<UnauthenticatedException>();

        // Đường Google trả ACCOUNT_INACTIVE vì người dùng đã được Google xác thực nên biết rõ
        // email của mình. Đường mật khẩu KHÔNG được tiết lộ điều đó.
        exception.Which.Code.Should().Be(ErrorCodes.InvalidCredentials);
        exception.Which.InternalReason.Should().Be("AccountInactive");
    }

    [Fact]
    public void Bon_nguyen_nhan_dung_cung_mot_title_de_khong_phan_biet_duoc_tu_ben_ngoai()
    {
        var titles = new[] { "EmailNotFound", "NoPasswordSet", "PasswordMismatch", "AccountInactive" }
            .Select(reason => AuthErrors.InvalidCredentials(reason).Title)
            .Distinct();

        titles.Should().HaveCount(1, "FR-AUTH-04 cấm thông điệp tiết lộ email có tồn tại hay không");
    }

    // ── Khoá tạm (NFR-06) ─────────────────────────────────────────────────────

    [Fact]
    public async Task Sai_du_so_lan_thi_tra_ACCOUNT_LOCKED_kem_lockoutEndAt()
    {
        _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("MatKhau12345"));
        var handler = CreateHandler(maxFailedAttempts: 3, lockoutMinutes: 15);
        var saiCommand = new SignInWithPasswordCommand("a@fpt.edu.vn", "SaiSaiSai111");

        // Hai lần đầu chỉ là INVALID_CREDENTIALS.
        for (var i = 0; i < 2; i++)
        {
            await handler.Invoking(h => h.Handle(saiCommand, default))
                .Should().ThrowAsync<UnauthenticatedException>();
        }

        // Lần thứ ba vượt ngưỡng → đổi sang 423.
        var exception = await handler.Invoking(h => h.Handle(saiCommand, default))
            .Should().ThrowAsync<LockedException>();

        exception.Which.Code.Should().Be(ErrorCodes.AccountLocked);
        exception.Which.StatusCode.Should().Be(423);
        exception.Which.Extensions.Should().ContainKey("lockoutEndAt");
        exception.Which.Extensions!["lockoutEndAt"].Should().Be(_clock.UtcNow.AddMinutes(15));
    }

    [Fact]
    public async Task Dang_bi_khoa_thi_mat_khau_DUNG_cung_bi_tu_choi()
    {
        var user = _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("MatKhau12345"));
        user.LockoutEndAt = _clock.UtcNow.AddMinutes(10);
        await _db.Context.SaveChangesAsync();

        var act = () => CreateHandler().Handle(
            new SignInWithPasswordCommand("a@fpt.edu.vn", "MatKhau12345"), default);

        var exception = await act.Should().ThrowAsync<LockedException>();
        exception.Which.Code.Should().Be(ErrorCodes.AccountLocked);
    }

    [Fact]
    public async Task Het_thoi_gian_khoa_thi_dang_nhap_lai_duoc()
    {
        var user = _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("MatKhau12345"));
        user.LockoutEndAt = _clock.UtcNow.AddMinutes(15);
        await _db.Context.SaveChangesAsync();

        _clock.Advance(TimeSpan.FromMinutes(16));

        var result = await CreateHandler().Handle(
            new SignInWithPasswordCommand("a@fpt.edu.vn", "MatKhau12345"), default);

        result.AccessToken.Should().NotBeNullOrEmpty();
    }

    public void Dispose() => _db.Dispose();
}
