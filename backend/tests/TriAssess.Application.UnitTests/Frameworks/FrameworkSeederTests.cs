using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Framework;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Application.UnitTests.Frameworks;

/// <summary>
/// FR-FWK-06 · Seeder nạp bộ khung của Fall 2026 vào database.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="FrameworkCatalogTests"/> kiểm bộ seed có tự nhất quán hay không; file này kiểm nó
/// GHI ĐƯỢC. Hai việc khác nhau: một mức trần lọt vào khung Review sẽ qua được lần kiểm dữ liệu
/// nhưng bị CHECK constraint của database từ chối, và ngược lại một giá trị <c>decimal</c> sai
/// kiểu chỉ lộ ra khi INSERT thật.
/// </para>
/// <para>
/// Hai tính chất quan trọng nhất ở đây: seeder <b>idempotent</b> (chạy lại không tạo trùng, và
/// không ghi đè những gì PM đã sửa), và bộ seed ra <b>Draft</b> chứ không <c>Published</c> — vì
/// publish là cửa một chiều và bốn việc còn mở của SRS §5.3 chưa chốt.
/// </para>
/// </remarks>
public sealed class FrameworkSeederTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 26);

    private DatabaseSeeder Seeder() => new(
        _db.Context,
        new FakePasswordHasher(),
        _clock,
        Options.Create(new SeedOptions { FirstAdminEmail = "admin@fpt.edu.vn" }),
        NullLogger<DatabaseSeeder>.Instance);

    private FrameworkPublishPreflight Preflight() => new(_db.Context);

    [Fact]
    public async Task Seed_nap_dung_ba_khung_voi_du_nhan_dinh()
    {
        await Seeder().SeedAsync();

        var frameworks = await _db.Context.AssessmentFrameworks
            .Include(f => f.Claims).ThenInclude(c => c.Sources)
            .Include(f => f.Claims).ThenInclude(c => c.StandardRefs)
            .ToListAsync();

        frameworks.Select(f => f.Code).Should().BeEquivalentTo(
            "SE-REVIEW-1", "SE-REVIEW-2", "SE-COMMITTEE-1.1");

        frameworks.Single(f => f.Code == "SE-REVIEW-1").Claims.Should().HaveCount(12);
        frameworks.Single(f => f.Code == "SE-REVIEW-2").Claims.Should().HaveCount(13);
        frameworks.Single(f => f.Code == "SE-COMMITTEE-1.1").Claims.Should().HaveCount(25);

        frameworks.SelectMany(f => f.Claims).SelectMany(c => c.Sources)
            .Should().NotBeEmpty("mọi nhận định phải có nguồn");

        frameworks.SelectMany(f => f.Claims).SelectMany(c => c.StandardRefs)
            .Should().NotBeEmpty("standards reference register của phiếu v1.1 §3.2f");
    }

    [Fact]
    public async Task Khung_duoc_seed_o_trang_thai_Draft()
    {
        await Seeder().SeedAsync();

        _db.Context.AssessmentFrameworks.Should().OnlyContain(
            f => f.Status == FrameworkStatuses.Draft,
            "publish là cửa một chiều (BR-21) nên seed ra Published sẽ khoá cứng những con số "
            + "chưa ai chốt — SRS §5.3 #2, #4, #5");

        _db.Context.AssessmentFrameworks.Should().OnlyContain(f => f.PublishedAt == null);
    }

    [Fact]
    public async Task Khung_duoc_seed_o_phien_ban_1()
    {
        await Seeder().SeedAsync();

        _db.Context.AssessmentFrameworks.Should().OnlyContain(f => f.Version == 1);
    }

    [Fact]
    public async Task Nhan_dinh_duoc_seed_theo_dung_thu_tu_cua_SRS()
    {
        await Seeder().SeedAsync();

        var committeeId = _db.Context.AssessmentFrameworks
            .Single(f => f.Code == "SE-COMMITTEE-1.1").Id;

        var codes = await _db.Context.ClaimDefinitions
            .Where(c => c.FrameworkId == committeeId)
            .OrderBy(c => c.SortOrder)
            .Select(c => c.Code)
            .ToListAsync();

        codes.Take(5).Should().Equal("A1", "A2", "A3", "B1", "B2");
        codes.Last().Should().Be("TC9");
    }

    [Fact]
    public async Task Chay_seed_hai_lan_khong_tao_trung()
    {
        await Seeder().SeedAsync();
        await Seeder().SeedAsync();

        _db.Context.AssessmentFrameworks.Should().HaveCount(3);
        (await _db.Context.ClaimDefinitions.CountAsync()).Should().Be(12 + 13 + 25);
    }

    [Fact]
    public async Task Chay_lai_seed_KHONG_ghi_de_thu_PM_da_sua()
    {
        // Ghi đè sẽ xoá công của PM, và với khung đã publish thì nó còn vi phạm BR-21.
        await Seeder().SeedAsync();

        var framework = _db.Context.AssessmentFrameworks.Single(f => f.Code == "SE-REVIEW-1");
        framework.Name = "Review 1 — PM đã đổi tên";
        await _db.Context.SaveChangesAsync();

        await Seeder().SeedAsync();

        _db.Context.AssessmentFrameworks
            .Single(f => f.Code == "SE-REVIEW-1")
            .Name.Should().Be("Review 1 — PM đã đổi tên");
    }

    [Fact]
    public async Task Khung_Review_1_seed_xong_la_publish_duoc_ngay()
    {
        // Khung Review 1 không có nhận định Number nào nên không vướng việc còn mở #4.
        await Seeder().SeedAsync();

        var frameworkId = _db.Context.AssessmentFrameworks.Single(f => f.Code == "SE-REVIEW-1").Id;

        var preflight = await Preflight().RunAsync(frameworkId, default);

        preflight.CanPublish.Should().BeTrue(
            "mọi nhận định của Review 1 đều có nguồn, và nhận định YesNo đều có toán tử + ngưỡng");
    }

    [Fact]
    public async Task Hai_khung_con_nguong_chua_chot_thi_preflight_chi_ra_dung_hai_o_do()
    {
        // SRS §5.3 #4. Đây là tình trạng ĐÚNG NHƯ MONG ĐỢI: seeder không đoán một con số, và
        // preflight nói cho PM biết phải điền ô nào.
        await Seeder().SeedAsync();

        var review2 = _db.Context.AssessmentFrameworks.Single(f => f.Code == "SE-REVIEW-2").Id;
        var committee = _db.Context.AssessmentFrameworks.Single(f => f.Code == "SE-COMMITTEE-1.1").Id;

        var review2Preflight = await Preflight().RunAsync(review2, default);
        var committeePreflight = await Preflight().RunAsync(committee, default);

        review2Preflight.CanPublish.Should().BeFalse();
        review2Preflight.Blockers.Should().ContainSingle()
            .Which.Should().Match<FrameworkBlockerDto>(b =>
                b.Key == FrameworkPublishPreflight.BlockerKeys.ClaimMissingThreshold
                && b.ClaimCode == "R2-05");

        committeePreflight.CanPublish.Should().BeFalse();
        committeePreflight.Blockers.Should().ContainSingle()
            .Which.Should().Match<FrameworkBlockerDto>(b =>
                b.Key == FrameworkPublishPreflight.BlockerKeys.ClaimMissingThreshold
                && b.ClaimCode == "C4");
    }

    [Fact]
    public async Task Khong_co_tai_khoan_nao_thi_bo_qua_seed_khung_chu_khong_no()
    {
        // CreatedByUserId là khoá ngoại NOT NULL. Nếu Seed:FirstAdminEmail chưa cấu hình thì chưa
        // có user nào, và seeder phải bỏ qua phần khung thay vì làm cả lần khởi động thất bại.
        var seeder = new DatabaseSeeder(
            _db.Context,
            new FakePasswordHasher(),
            _clock,
            Options.Create(new SeedOptions()),
            NullLogger<DatabaseSeeder>.Instance);

        var act = () => seeder.SeedAsync();

        await act.Should().NotThrowAsync();
        _db.Context.AssessmentFrameworks.Should().BeEmpty();
    }

    public void Dispose() => _db.Dispose();
}
