using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.SystemConfig;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Application.UnitTests.Users;

/// <summary>
/// FR-USR-05 · Seeder ghi thông báo xử lý dữ liệu chính thức, và chỉ NÂNG bản nháp cũ khi người
/// triển khai bật <c>Seed:UpgradePrivacyNotice</c> — vì phiên bản mới buộc mọi người dùng xác nhận lại (BR-38).
/// </summary>
public sealed class PrivacyNoticeSeederTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 12, 9);

    private DatabaseSeeder Seeder(bool upgrade = false) => new(
        _db.Context,
        new FakePasswordHasher(),
        _clock,
        Options.Create(new SeedOptions { FirstAdminEmail = "admin@fpt.edu.vn", UpgradePrivacyNotice = upgrade }),
        NullLogger<DatabaseSeeder>.Instance);

    private async Task<List<PrivacyNoticeVersion>> Versions() =>
        await _db.Context.PrivacyNoticeVersions.AsNoTracking().OrderBy(v => v.Version).ToListAsync();

    private async Task AddVersion(int version, string content)
    {
        _db.Context.PrivacyNoticeVersions.Add(new PrivacyNoticeVersion
        {
            Version = version, DataCollected = "d", Purposes = "p", Retention = "r", LlmDisclosure = "l", Contact = "c",
            ContentMarkdown = content, EffectiveAt = _clock.UtcNow, PublishedAt = _clock.UtcNow,
        });
        await _db.Context.SaveChangesAsync();
    }

    [Fact]
    public async Task Database_trong_nhan_thang_ban_chinh_thuc_khong_can_co()
    {
        await Seeder().SeedAsync();

        var v = (await Versions()).Should().ContainSingle().Subject;
        v.Version.Should().Be(1);
        v.ContentMarkdown.Should().NotContain("BẢN NHÁP");
        v.LlmDisclosure.Should().Contain("Anthropic", "FR-USR-05 bắt nêu đúng nhà cung cấp LLM");
        new[] { v.DataCollected, v.Purposes, v.Retention, v.LlmDisclosure, v.Contact }
            .Should().OnlyContain(f => f.Length > 0 && f.Length <= 2000, "cột PrivacyNoticeVersions giới hạn 2000 ký tự");
    }

    [Fact]
    public async Task Ban_nhap_cu_khong_bi_dong_toi_khi_chua_bat_co()
    {
        await AddVersion(1, "[BẢN NHÁP do hệ thống seed — Admin phải thay trước pilot] x");

        await Seeder(upgrade: false).SeedAsync();

        (await Versions()).Should().ContainSingle();
    }

    [Fact]
    public async Task Bat_co_thi_dang_phien_ban_moi_va_chay_lai_khong_dang_them()
    {
        await AddVersion(1, "[BẢN NHÁP do hệ thống seed — Admin phải thay trước pilot] x");

        await Seeder(upgrade: true).SeedAsync();
        await Seeder(upgrade: true).SeedAsync();

        var all = await Versions();
        all.Select(v => v.Version).Should().Equal(1, 2);
        all[0].ContentMarkdown.Should().Contain("BẢN NHÁP", "phiên bản cũ giữ nguyên vẹn (BR-38)");
        all[1].ContentMarkdown.Should().NotContain("BẢN NHÁP");
    }

    [Fact]
    public async Task Ban_do_Admin_tu_dang_khong_bao_gio_bi_ghi_de_du_bat_co()
    {
        await AddVersion(1, "Bản do Admin viết.");

        await Seeder(upgrade: true).SeedAsync();

        (await Versions()).Should().ContainSingle().Which.ContentMarkdown.Should().Be("Bản do Admin viết.");
    }

    public void Dispose() => _db.Dispose();
}
