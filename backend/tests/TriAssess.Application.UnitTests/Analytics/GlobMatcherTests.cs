using TriAssess.Domain.Analytics;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.UnitTests.Analytics;

/// <summary>
/// FR-ANL-03 · Khớp đường dẫn commit với mẫu glob mà sinh viên khai (nền của nhận định
/// <c>A1</c>), và tính nhất quán giữa danh mục metric và danh mục <c>CheckKey</c> của khung.
/// </summary>
/// <remarks>
/// Hai nhóm test ở cùng một file vì chúng bảo vệ cùng một thứ: <b>một con số của trụ Industry chỉ
/// có nghĩa khi nó đo đúng điều mà khung đánh giá nói nó đo</b>. Khớp glob sai thì gán công của
/// người này cho người khác; danh mục lệch thì PM khai được một nguồn dẫn xuất mà không phép tính
/// nào chạy phía sau.
/// </remarks>
public sealed class GlobMatcherTests
{
    // ── Mẫu không có ký tự đặc biệt ──────────────────────────────────────────────

    [Theory]
    [InlineData("backend/src/Scheduling/Phase1.cs", true)]
    [InlineData("backend/src/Scheduling", true)]
    [InlineData("backend/src/SchedulingOther/X.cs", false)]
    [InlineData("frontend/src/App.tsx", false)]
    public void Mau_khong_co_ky_tu_dac_biet_duoc_coi_la_tien_to_thu_muc(string path, bool expected)
    {
        // Người khai "backend/src/Scheduling" rõ ràng muốn nói cả thư mục. Bắt họ nhớ viết `/**`
        // là cách chắc chắn để A1 không có bằng chứng chỉ vì một lỗi cú pháp không ai báo.
        GlobMatcher.Matches(path, "backend/src/Scheduling").Should().Be(expected);
    }

    // ── `*` không vượt qua dấu `/` ───────────────────────────────────────────────

    [Theory]
    [InlineData("src/A.cs", true)]
    [InlineData("src/B.cs", true)]
    [InlineData("src/nested/C.cs", false)]
    public void Mot_dau_sao_chi_khop_trong_mot_doan_duong_dan(string path, bool expected)
    {
        GlobMatcher.Matches(path, "src/*.cs").Should().Be(expected);
    }

    // ── `**` vượt qua dấu `/` ────────────────────────────────────────────────────

    [Theory]
    [InlineData("a/b.cs", true)]
    [InlineData("a/b/c/d.cs", true)]
    [InlineData("a", true)]
    [InlineData("ab/c.cs", false)]
    public void Hai_dau_sao_khop_moi_doan_va_khop_ca_chinh_thu_muc_do(string path, bool expected)
    {
        // `a/**` khớp cả chính `a`: người phụ trách một thư mục thì phụ trách mọi thứ bên dưới nó,
        // kể cả khi commit chỉ chạm vào chính thư mục.
        GlobMatcher.Matches(path, "a/**").Should().Be(expected);
    }

    [Fact]
    public void Hai_dau_sao_o_giua_khop_moi_cap_thu_muc()
    {
        GlobMatcher.Matches("backend/src/Scheduling/Deep/X.cs", "backend/**/X.cs").Should().BeTrue();
        GlobMatcher.Matches("backend/X.cs", "backend/**/X.cs").Should().BeTrue();
    }

    [Fact]
    public void Dau_hoi_khop_dung_mot_ky_tu_va_khong_vuot_qua_dau_gach()
    {
        GlobMatcher.Matches("src/a.cs", "src/?.cs").Should().BeTrue();
        GlobMatcher.Matches("src/ab.cs", "src/?.cs").Should().BeFalse();
        GlobMatcher.Matches("src/x/.cs", "src/?.cs").Should().BeFalse();
    }

    // ── Chuẩn hoá ────────────────────────────────────────────────────────────────

    [Fact]
    public void Dau_gach_nguoc_cua_Windows_duoc_chuan_hoa_thanh_dau_gach_xuoi()
    {
        // Người khai gõ tay trên Windows thường dùng `\`, còn GitHub luôn trả `/`. Không chuẩn hoá
        // thì mẫu của họ không khớp gì và A1 mất bằng chứng.
        GlobMatcher.Matches("backend/src/A.cs", @"backend\src\**").Should().BeTrue();
    }

    [Fact]
    public void Dau_gach_o_dau_va_cuoi_khong_lam_doi_ket_qua()
    {
        GlobMatcher.Matches("/backend/src/A.cs", "backend/**").Should().BeTrue();
        GlobMatcher.Matches("backend/src/A.cs", "/backend/**/").Should().BeTrue();
    }

    [Fact]
    public void Khop_khong_phan_biet_chu_hoa_chu_thuong()
    {
        GlobMatcher.Matches("Backend/Src/A.cs", "backend/**").Should().BeTrue();
    }

    // ── Trường hợp rỗng và quá dài ───────────────────────────────────────────────

    [Fact]
    public void Chua_khai_mau_nao_thi_khong_khop_gi_chu_khong_khop_tat_ca()
    {
        // "Chưa khai" KHÔNG phải "khai tất cả": hiểu ngược sẽ cho mọi người 100% ở metric A1.
        GlobMatcher.MatchesAny("backend/src/A.cs", []).Should().BeFalse();
    }

    [Fact]
    public void Duong_dan_hoac_mau_rong_thi_khong_khop()
    {
        GlobMatcher.Matches(null, "backend/**").Should().BeFalse();
        GlobMatcher.Matches("backend/A.cs", null).Should().BeFalse();
        GlobMatcher.Matches("backend/A.cs", "   ").Should().BeFalse();
    }

    [Fact]
    public void Mau_dai_bat_thuong_bi_bo_qua_chu_khong_nem()
    {
        var tooLong = new string('a', GlobMatcher.MaxPatternLength + 1) + "/**";

        GlobMatcher.Matches("a/b.cs", tooLong).Should().BeFalse();
    }

    [Fact]
    public void Khop_voi_bat_ky_mau_nao_trong_danh_sach_la_du()
    {
        IReadOnlyList<string> patterns = ["frontend/**", "backend/src/**", "*.sql"];

        GlobMatcher.MatchesAny("backend/src/A.cs", patterns).Should().BeTrue();
        GlobMatcher.MatchesAny("schema.sql", patterns).Should().BeTrue();
        GlobMatcher.MatchesAny("docs/readme.md", patterns).Should().BeFalse();
    }

    // ── Danh mục metric phải khớp danh mục CheckKey của khung ────────────────────

    [Fact]
    public void Danh_muc_metric_khop_dung_mot_mot_voi_MetricKeys_cua_khung()
    {
        // FR-FWK-02 cho PM khai một nguồn dẫn xuất khi `CheckKey` nằm trong danh mục. Một key có
        // trong danh mục khung mà KHÔNG có phép tính phía sau sẽ làm nhận định đứng ở `Pending`
        // mãi mà không ai biết tại sao — đó là lý do hai danh sách phải khớp tuyệt đối.
        MetricCatalog.Seed.Select(m => m.Key).Should()
            .BeEquivalentTo(FrameworkCheckKeys.MetricKeys);
    }

    [Fact]
    public void Moi_metric_trong_danh_muc_co_provider_va_pham_vi_hop_le()
    {
        MetricCatalog.Seed.Should().OnlyContain(m =>
            MetricProviders.IsValid(m.Provider) && MetricScopes.IsValid(m.Scope));
    }

    [Fact]
    public void Moi_metric_trong_danh_muc_co_cong_thuc_viet_ra()
    {
        // FR-ANL-03 đòi "mỗi metric có một định nghĩa công bố". Một metric không có công thức thì
        // con số của nó không phản biện được, và trụ Industry mất tính kiểm chứng.
        MetricCatalog.Seed.Should().OnlyContain(m => !string.IsNullOrWhiteSpace(m.Description));
    }
}
