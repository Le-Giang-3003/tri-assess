using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Application.Users.Commands;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Users;

/// <summary>FR-USR-01 · Admin cấp lại mật khẩu cho người dùng quên mật khẩu.</summary>
public sealed class ResetUserPasswordTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 12, 26, 9);
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly User _admin;

    public ResetUserPasswordTests()
    {
        _admin = _db.AddUser("admin@fpt.edu.vn", roleId: RoleNames.Ids.Admin);
        _currentUser.UserId = _admin.Id;
    }

    private ResetUserPasswordCommandHandler Handler(int minLength = 10) => new(
        _db.Context, _currentUser, _hasher, _clock, Options.Create(new AuthOptions { PasswordMinLength = minLength }));

    [Fact]
    public async Task Cap_mat_khau_moi_mo_khoa_tam_thu_hoi_phien_va_huy_link_cu()
    {
        var user = _db.AddUser("quen@fpt.edu.vn");
        user.PasswordHash = _hasher.Hash("cu");
        user.LockoutEndAt = _clock.UtcNow.AddMinutes(10);
        _db.Context.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id, TokenHash = "rt", CreatedAt = _clock.UtcNow, ExpiresAt = _clock.UtcNow.AddDays(1),
        });
        _db.Context.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id, TokenHash = "pr", CreatedAt = _clock.UtcNow, ExpiresAt = _clock.UtcNow.AddHours(1),
        });
        _db.Context.SaveChanges();

        var result = await Handler().Handle(new ResetUserPasswordCommand(user.Id), default);

        result.RevokedSessionCount.Should().Be(1);
        var saved = await _db.Context.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        _hasher.Verify(saved.PasswordHash!, result.TemporaryPassword).Should().BeTrue();
        saved.LockoutEndAt.Should().BeNull();
        saved.PasswordSetAt.Should().Be(_clock.UtcNow);
        (await _db.Context.RefreshTokens.AsNoTracking().SingleAsync()).RevokedAt.Should().NotBeNull();
        (await _db.Context.PasswordResetTokens.AsNoTracking().SingleAsync()).UsedAt.Should().NotBeNull();
    }

    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    public async Task Mat_khau_sinh_ra_luon_dat_chinh_sach_va_khac_nhau_moi_lan(int minLength)
    {
        var user = _db.AddUser("chi-google@fpt.edu.vn");
        var policy = new InlineValidator<string>();
        policy.RuleFor(x => x).MustMeetPasswordPolicy(minLength);

        var first = await Handler(minLength).Handle(new ResetUserPasswordCommand(user.Id), default);
        var second = await Handler(minLength).Handle(new ResetUserPasswordCommand(user.Id), default);

        policy.Validate(first.TemporaryPassword).IsValid.Should().BeTrue();
        second.TemporaryPassword.Should().NotBe(first.TemporaryPassword);
    }

    [Fact]
    public async Task Admin_khong_cap_lai_mat_khau_cho_chinh_minh()
    {
        var act = () => Handler().Handle(new ResetUserPasswordCommand(_admin.Id), default);

        (await act.Should().ThrowAsync<BusinessRuleException>())
            .Which.Code.Should().Be(ErrorCodes.OwnPasswordResetNotAllowed);
    }

    [Fact]
    public async Task Tai_khoan_khong_ton_tai_thi_NOT_FOUND()
    {
        var act = () => Handler().Handle(new ResetUserPasswordCommand(9999), default);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    public void Dispose() => _db.Dispose();
}
