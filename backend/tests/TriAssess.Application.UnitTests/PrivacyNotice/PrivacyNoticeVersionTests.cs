using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.PrivacyNotice.Commands;
using TriAssess.Application.PrivacyNotice.Common;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.PrivacyNotice;

/// <summary>
/// FR-USR-05 (SRS 1.2) · ADM đăng và rút phiên bản thông báo: số tự tăng, tối đa một phiên bản chờ,
/// không rút phiên bản đã hiệu lực, số đã cấp không dùng lại.
/// </summary>
public sealed class PrivacyNoticeVersionTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 21, 9);
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakePrivacyNoticeProvider _provider = new();

    public PrivacyNoticeVersionTests()
    {
        _db.AddPrivacyNoticeVersion(1, _clock.UtcNow.AddDays(-30));
        _currentUser.UserId = _db.AddUser("admin-notice@fpt.edu.vn", roleId: RoleNames.Ids.Admin).Id;
    }

    private PrivacyNoticeVersionReader Reader() => new(_db.Context, _clock);

    private PublishPrivacyNoticeVersionCommandHandler Publish() =>
        new(_db.Context, _currentUser, _clock, _provider, Reader());

    private WithdrawPrivacyNoticeVersionCommandHandler Withdraw() =>
        new(_db.Context, _currentUser, _clock, _provider, Reader());

    private static PublishPrivacyNoticeVersionCommand Command(DateTime? effectiveAt = null) =>
        new("Dữ liệu", "Mục đích", "Một năm", "Gửi cho nhà cung cấp X", "phongdaotao@fpt.edu.vn", effectiveAt);

    [Fact]
    public async Task Dang_hieu_luc_ngay_thi_thanh_phien_ban_hien_hanh_va_phien_ban_cu_bi_thay()
    {
        var result = await Publish().Handle(Command(), default);

        result.Version.Should().Be(2);
        result.Status.Should().Be(PrivacyNoticeStatuses.Current);
        result.PublishedBy!.Id.Should().Be(_currentUser.UserId);
        result.ContentMarkdown.Should().Contain("## Dữ liệu gửi cho nhà cung cấp AI").And.Contain("Gửi cho nhà cung cấp X");

        var all = await Reader().ListAsync(default);
        all.Single(v => v.Version == 1).Status.Should().Be(PrivacyNoticeStatuses.Superseded);
    }

    [Fact]
    public async Task Da_co_phien_ban_cho_thi_khong_dang_them_duoc()
    {
        await Publish().Handle(Command(_clock.UtcNow.AddDays(3)), default);

        var act = () => Publish().Handle(Command(_clock.UtcNow.AddDays(5)), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.PrivacyNoticePendingExists);
    }

    [Fact]
    public async Task Rut_phien_ban_cho_roi_dang_lai_thi_so_phien_ban_khong_dung_lai()
    {
        var pending = await Publish().Handle(Command(_clock.UtcNow.AddDays(3)), default);

        var withdrawn = await Withdraw().Handle(new WithdrawPrivacyNoticeVersionCommand(pending.Version), default);
        var next = await Publish().Handle(Command(), default);

        withdrawn.Status.Should().Be(PrivacyNoticeStatuses.Withdrawn);
        next.Version.Should().Be(3, "số 2 đã cấp cho phiên bản bị rút");
    }

    [Fact]
    public async Task Rut_phien_ban_da_hieu_luc_thi_bi_tu_choi()
    {
        var act = () => Withdraw().Handle(new WithdrawPrivacyNoticeVersionCommand(1), default);

        (await act.Should().ThrowAsync<ConflictException>())
            .Which.Code.Should().Be(ErrorCodes.PrivacyNoticeAlreadyEffective);
        (await _db.Context.PrivacyNoticeVersions.AsNoTracking().SingleAsync(v => v.Version == 1))
            .WithdrawnAt.Should().BeNull();
    }

    [Fact]
    public async Task Phien_ban_cho_toi_gio_hieu_luc_thi_tu_thanh_hien_hanh_ma_khong_ai_ghi_gi()
    {
        await Publish().Handle(Command(_clock.UtcNow.AddHours(2)), default);

        _clock.Advance(TimeSpan.FromHours(3));
        var current = await Reader().GetCurrentVersionNumberAsync(_clock.UtcNow, default);

        current.Should().Be(2);
    }

    [Theory]
    [InlineData("", "dataCollected")]
    [InlineData("   ", "dataCollected")]
    public void Thieu_muc_noi_dung_thi_validator_tu_choi(string dataCollected, string _)
    {
        var command = Command() with { DataCollected = dataCollected };

        new PublishPrivacyNoticeVersionCommandValidator(_clock).Validate(command).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Thoi_diem_hieu_luc_o_qua_khu_thi_validator_tu_choi()
    {
        new PublishPrivacyNoticeVersionCommandValidator(_clock)
            .Validate(Command(_clock.UtcNow.AddHours(-1))).IsValid.Should().BeFalse();
    }

    public void Dispose() => _db.Dispose();
}
