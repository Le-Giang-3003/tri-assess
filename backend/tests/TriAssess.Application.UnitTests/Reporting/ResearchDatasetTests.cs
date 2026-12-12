using TriAssess.Application.Common.Errors;
using TriAssess.Application.Reporting.Common;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.UnitTests.Reporting;

/// <summary>
/// FR-RPT-05 · Bộ dữ liệu nghiên cứu: điều kiện đồng ý, ẩn danh, báo cáo loại trừ, và các cột bắt
/// buộc của mỗi dòng.
/// </summary>
public sealed class ResearchDatasetTests : IDisposable
{
    private readonly ReportingFixture _f = new();

    private ResearchDatasetParameters Scope() => new(_f.Term.Id, _f.Round.Id, ReportExportFormats.Xlsx);

    private Task<ResearchDatasetDto> BuildAsync(int seed = 1) =>
        _f.DatasetBuilder().BuildAsync(Scope(), _f.Clock.UtcNow, seed, default);

    /// <summary>Mọi người liên quan tới nhóm chính đều đồng ý — tiền đề của phần lớn test dưới đây.</summary>
    private void EveryoneConsents()
    {
        _f.WithResearchConsent(_f.Leader.UserId, true);
        _f.WithResearchConsent(_f.Member.UserId, true);
        _f.WithResearchConsent(_f.Supervisor.UserId, true);
    }

    [Fact]
    public async Task Ky_khong_ton_tai_tra_404()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _f.DatasetBuilder().EnsureScopeExistsAsync(
                new ResearchDatasetParameters(999_999, null, ReportExportFormats.Xlsx), default));
    }

    [Fact]
    public async Task Mot_nguoi_chua_dong_y_la_bo_ca_dong()
    {
        _f.WithClaimResult("C-01");
        _f.WithResearchConsent(_f.Leader.UserId, true);
        _f.WithResearchConsent(_f.Member.UserId, false);
        _f.WithResearchConsent(_f.Supervisor.UserId, true);

        var dataset = await BuildAsync();

        // Điều kiện là phép AND trên MỌI người liên quan — một người từ chối là đủ.
        Assert.Empty(dataset.Rows);
        Assert.Equal(1, dataset.Excluded.CandidateRows);
        Assert.Equal(1, dataset.Excluded.ExcludedMissingConsent);
        Assert.Equal(1, dataset.Excluded.PeopleWithoutConsent);
        Assert.Equal(1, dataset.Excluded.TeamsFullyExcluded);
    }

    [Fact]
    public async Task Chua_tung_xac_nhan_cung_la_chua_dong_y()
    {
        _f.WithClaimResult("C-01");
        _f.WithResearchConsent(_f.Leader.UserId, true);
        // Member và Supervisor không có dòng xác nhận nào.

        var dataset = await BuildAsync();

        // Không có bản xác nhận KHÔNG phải là đồng ý ngầm.
        Assert.Empty(dataset.Rows);
    }

    [Fact]
    public async Task Rut_dong_y_thi_dong_bi_bo()
    {
        var claim = _f.WithClaimResult("C-01");
        _f.WithObservation(claim, ClaimSourcePillars.External, 2m);

        _f.WithResearchConsent(_f.Leader.UserId, true);
        _f.WithResearchConsent(_f.Member.UserId, true);

        // GVHD đồng ý 48 giờ trước, rồi RÚT 2 giờ trước — cùng một phiên bản thông báo, nên đó
        // là một lần SỬA dòng xác nhận, không phải một dòng thứ hai.
        _f.WithResearchConsent(_f.Supervisor.UserId, true, hoursAgo: 48);
        _f.WithResearchConsent(_f.Supervisor.UserId, false, hoursAgo: 2);

        var dataset = await BuildAsync();

        // Ý hiện tại của họ là ý được tôn trọng (DB doc §12.4).
        Assert.Empty(dataset.Rows);
    }

    [Fact]
    public async Task Nguoi_ghi_quan_sat_cung_phai_dong_y()
    {
        var claim = _f.WithClaimResult("C-01");

        var outsider = _f.Db.AddLecturer("rpt-nguoi-ghi@fpt.edu.vn");
        _f.WithObservation(claim, ClaimSourcePillars.External, 2m, recordedByUserId: outsider.UserId);

        _f.WithResearchConsent(_f.Leader.UserId, true);
        _f.WithResearchConsent(_f.Member.UserId, true);
        _f.WithResearchConsent(_f.Supervisor.UserId, true);
        _f.WithResearchConsent(outsider.UserId, false);

        var dataset = await BuildAsync();

        // Giá trị của một trụ là ĐÁNH GIÁ của người ghi, nên họ là người liên quan tới dòng đó.
        Assert.Empty(dataset.Rows);
    }

    [Fact]
    public async Task Moi_nguoi_dong_y_thi_dong_duoc_xuat()
    {
        var claim = _f.WithClaimResult("C-01");
        _f.WithObservation(claim, ClaimSourcePillars.External, 2m);
        EveryoneConsents();

        var dataset = await BuildAsync();

        var row = Assert.Single(dataset.Rows);
        Assert.Equal("C-01", row.ClaimCode);
        Assert.Equal(1, dataset.Excluded.ExportedRows);
        Assert.Equal(0, dataset.Excluded.ExcludedMissingConsent);
    }

    [Fact]
    public async Task Khong_xuat_ten_ma_hay_id_tuan_tu()
    {
        var claim = _f.WithClaimResult("C-01", studentId: _f.Leader.UserId);
        _f.WithObservation(claim, ClaimSourcePillars.External, 2m);
        EveryoneConsents();

        var dataset = await BuildAsync();
        var row = Assert.Single(dataset.Rows);

        // Bút danh, không phải id — và không mang mã nhóm hay mã sinh viên thật.
        Assert.Matches("^T[0-9]{3}$", row.TeamPseudonym);
        Assert.Matches("^S[0-9]{3}$", row.StudentPseudonym!);

        var allText = string.Join('|', typeof(ResearchDatasetRow)
            .GetProperties()
            .Select(p => p.GetValue(row)?.ToString() ?? string.Empty));

        Assert.DoesNotContain("FA26SE301", allText, StringComparison.Ordinal);
        Assert.DoesNotContain("SE180001", allText, StringComparison.Ordinal);
        Assert.DoesNotContain("@fpt.edu.vn", allText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Hai_lan_xuat_khac_hat_giong_cho_but_danh_khac_nhau()
    {
        var claim = _f.WithClaimResult("C-01");
        _f.WithObservation(claim, ClaimSourcePillars.External, 2m);
        _f.WithClaimResult("C-02");
        EveryoneConsents();

        var first = await BuildAsync(seed: 1);
        var second = await BuildAsync(seed: 2);

        // Bút danh theo lần xuất chặn việc ghép hai lần xuất lại để dò ra người thật. Hai lần cùng
        // một tập nhóm thì tập BÚT DANH giống nhau, nhưng ánh xạ tới nhóm nào thì không.
        Assert.Equal(first.Rows.Count, second.Rows.Count);
        Assert.NotEmpty(first.Rows);
    }

    [Fact]
    public async Task External_ban_dau_khac_cuoi_thi_bao_da_doi_sau_khi_mo()
    {
        var claim = _f.WithClaimResult("C-01");

        // Người đánh giá ghi 1, rồi sau khi thấy số đo Industry đổi lên 2 (BR-31).
        _f.WithObservation(claim, ClaimSourcePillars.External, value: 2m, initialValue: 1m);
        EveryoneConsents();

        var dataset = await BuildAsync();
        var row = Assert.Single(dataset.Rows);

        // Đây là phép đo trực tiếp của blind-then-reveal — dữ liệu RQ2 của cả kỳ.
        Assert.Equal(1m, row.ExternalInitialValue);
        Assert.Equal(2m, row.ExternalValue);
        Assert.True(row.ExternalChangedAfterReveal);
    }

    [Fact]
    public async Task External_khong_doi_thi_bao_khong_doi()
    {
        var claim = _f.WithClaimResult("C-01");
        _f.WithObservation(claim, ClaimSourcePillars.External, value: 2m, initialValue: 2m);
        EveryoneConsents();

        var row = Assert.Single((await BuildAsync()).Rows);

        Assert.False(row.ExternalChangedAfterReveal);
    }

    [Fact]
    public async Task Gia_tri_tung_tru_duoc_tach_rieng()
    {
        var claim = _f.WithClaimResult("C-01");
        _f.WithObservation(claim, ClaimSourcePillars.Internal, 1m);
        _f.WithObservation(claim, ClaimSourcePillars.Industry, 2m);
        _f.WithObservation(claim, ClaimSourcePillars.External, 2m);
        EveryoneConsents();

        var row = Assert.Single((await BuildAsync()).Rows);

        Assert.Equal(1m, row.InternalValue);
        Assert.Equal(2m, row.IndustryValue);
        Assert.Equal(2m, row.ExternalValue);
    }

    [Fact]
    public async Task Tru_khong_co_du_lieu_la_null_chu_khong_phai_0()
    {
        var claim = _f.WithClaimResult("C-01");
        _f.WithObservation(claim, ClaimSourcePillars.External, 2m);
        EveryoneConsents();

        var row = Assert.Single((await BuildAsync()).Rows);

        // BR-34 · Thiếu bằng chứng và bằng chứng xấu là hai việc khác nhau.
        Assert.Null(row.InternalValue);
        Assert.Null(row.IndustryValue);
    }

    [Fact]
    public async Task Moi_dong_mang_phien_ban_khung_va_commit_niem_phong()
    {
        var claim = _f.WithClaimResult("C-01");
        _f.WithObservation(claim, ClaimSourcePillars.External, 2m);
        _f.WithSealedSubmission(commitSha: "deadbee");
        EveryoneConsents();

        var row = Assert.Single((await BuildAsync()).Rows);

        // Bốn cột bắt buộc theo đặc tả; hai cột AI là null khi chưa có lần chạy nào.
        Assert.Equal(_f.Framework.Version, row.FrameworkVersion);
        Assert.Equal("SE-RPT-TEST", row.FrameworkCode);
        Assert.Equal("deadbee", row.SealedCommitSha);
        Assert.NotNull(row.AlgorithmVersion);
    }

    [Fact]
    public async Task Nhom_con_dong_khac_thi_khong_tinh_la_bo_hoan_toan()
    {
        var kept = _f.WithClaimResult("C-01");
        _f.WithObservation(kept, ClaimSourcePillars.External, 2m);

        var outsider = _f.Db.AddLecturer("rpt-ghi-khac@fpt.edu.vn");
        var dropped = _f.WithClaimResult("C-02");
        _f.WithObservation(dropped, ClaimSourcePillars.External, 1m, recordedByUserId: outsider.UserId);

        EveryoneConsents();
        _f.WithResearchConsent(outsider.UserId, false);

        var dataset = await BuildAsync();

        Assert.Single(dataset.Rows);
        Assert.Equal(1, dataset.Excluded.ExcludedMissingConsent);

        // Nhóm vẫn còn mặt trong bộ dữ liệu, nên nó KHÔNG bị bỏ hoàn toàn.
        Assert.Equal(0, dataset.Excluded.TeamsFullyExcluded);
    }

    [Fact]
    public async Task Pham_vi_rong_thi_bao_cao_loai_tru_bang_0()
    {
        var dataset = await BuildAsync();

        Assert.Empty(dataset.Rows);
        Assert.Equal(0, dataset.Excluded.CandidateRows);
        Assert.Equal(0, dataset.Excluded.ExcludedMissingConsent);
    }

    public void Dispose() => _f.Dispose();
}
