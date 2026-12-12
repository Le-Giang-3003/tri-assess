using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TriAssess.Application.Auth.Commands;
using TriAssess.Application.UnitTests.TestKit;

namespace TriAssess.Application.UnitTests.Auth;

/// <summary>
/// FR-AUTH-05 · Yêu cầu link đặt lại mật khẩu.
/// </summary>
/// <remarks>
/// Handler KHÔNG BAO GIỜ ném lỗi nghiệp vụ — endpoint luôn trả <c>202</c> để chống dò email.
/// Thứ phân biệt các trường hợp chỉ là email có thực sự được gửi hay không.
/// </remarks>
public sealed class RequestPasswordResetCommandHandlerTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 19, 10);
    private readonly FakeSecureTokenService _tokens = new();
    private readonly FakeEmailSender _email = new();
    private readonly FakePasswordHasher _hasher = new();

    private RequestPasswordResetCommandHandler CreateHandler(int perHourPerEmail = 5) => new(
        _db.Context, _tokens, _email, _clock,
        TestOptions.Auth(o => o.PasswordResetRequestsPerHourPerEmail = perHourPerEmail),
        TestOptions.Frontend(o => o.BaseUrl = "http://localhost:5173"),
        NullLogger<RequestPasswordResetCommandHandler>.Instance);

    [Fact]
    public async Task Tai_khoan_hop_le_thi_gui_link_va_luu_hash_token_han_30_phut()
    {
        var user = _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("matkhau123"));

        await CreateHandler().Handle(new RequestPasswordResetCommand("A@fpt.edu.vn"), default);

        _email.Sent.Should().ContainSingle().Which.Link.Should().Contain("token-0001");

        var stored = await _db.Context.PasswordResetTokens.SingleAsync();
        stored.UserId.Should().Be(user.Id);
        stored.TokenHash.Should().Be(_tokens.HashToken("token-0001"), "chỉ lưu hash, không lưu chuỗi thô");
        stored.ExpiresAt.Should().Be(_clock.UtcNow.AddMinutes(30));
    }

    [Theory]
    [InlineData("khong-ton-tai@fpt.edu.vn", true, true)]
    [InlineData("a@fpt.edu.vn", false, true)]   // bị vô hiệu hoá
    [InlineData("a@fpt.edu.vn", true, false)]   // chỉ dùng Google, chưa có mật khẩu
    public async Task Khong_du_dieu_kien_thi_im_lang_khong_gui_va_khong_nem_loi(
        string requestedEmail, bool isActive, bool hasPassword)
    {
        _db.AddUser("a@fpt.edu.vn", isActive: isActive,
            passwordHash: hasPassword ? _hasher.Hash("matkhau123") : null);

        var act = () => CreateHandler().Handle(new RequestPasswordResetCommand(requestedEmail), default);

        await act.Should().NotThrowAsync();
        _email.Sent.Should().BeEmpty();
        _db.Context.PasswordResetTokens.Should().BeEmpty();
    }

    [Fact]
    public async Task Vuot_han_muc_theo_email_thi_im_lang_khong_gui_chu_khong_tra_429()
    {
        // 429 chỉ xảy ra với email CÓ THẬT thì chính nó là lỗ dò email.
        _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("matkhau123"));
        var handler = CreateHandler(perHourPerEmail: 2);

        await handler.Handle(new RequestPasswordResetCommand("a@fpt.edu.vn"), default);
        await handler.Handle(new RequestPasswordResetCommand("a@fpt.edu.vn"), default);
        var third = () => handler.Handle(new RequestPasswordResetCommand("a@fpt.edu.vn"), default);

        await third.Should().NotThrowAsync();
        _email.Sent.Should().HaveCount(2);
    }

    [Fact]
    public async Task Yeu_cau_moi_vo_hieu_hoa_link_cu_chi_con_mot_link_dung_duoc()
    {
        _db.AddUser("a@fpt.edu.vn", passwordHash: _hasher.Hash("matkhau123"));
        var handler = CreateHandler();

        await handler.Handle(new RequestPasswordResetCommand("a@fpt.edu.vn"), default);
        await handler.Handle(new RequestPasswordResetCommand("a@fpt.edu.vn"), default);

        var usable = await _db.Context.PasswordResetTokens.AsNoTracking().ToListAsync();
        usable.Count(t => t.IsUsable(_clock.UtcNow)).Should().Be(1);
    }

    public void Dispose() => _db.Dispose();
}
