using TriAssess.Domain.Framework;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Triangulation;

/// <summary>
/// Thuật toán đồng thuận <b>TRI-2</b> — lõi của cả đề tài (FR-TRI-02, SRS §3.12.1).
/// </summary>
/// <remarks>
/// <para>
/// Thuật toán là hàm THUẦN nên test gọi nó trực tiếp, không dựng database. Nhờ vậy mỗi ca là một
/// dòng, và tám bước của SRS §3.12.1 được nghiệm thu từng bước một.
/// </para>
/// <para>
/// <b>Ba điều được test kỹ nhất, vì cả ba đều phá mô hình ba trụ nếu sai:</b> không bình quân ba
/// trụ · <i>Unavailable</i> không phải 0 (BR-34) · giá trị External thắng khi đồng thuận (BR-33).
/// </para>
/// </remarks>
public sealed class TriangulationAlgorithmTests
{
    /// <summary>Nhận định theo MỨC, không dung sai.</summary>
    private static TriangulatedClaim LevelClaim(params string[] requiredSources) =>
        new(
            1,
            "TC3",
            ClaimValueTypes.Level,
            Comparator: null,
            Threshold: null,
            Tolerance: 0m,
            CeilingOnNotMet: null,
            CeilingOnNeedsRevision: CeilingOutcomes.PassWithRevisions,
            CeilingOnFail: CeilingOutcomes.RetakeDefense2,
            requiredSources);

    /// <summary>Nhận định SỐ với toán tử, ngưỡng và dung sai.</summary>
    private static TriangulatedClaim NumberClaim(
        decimal threshold = 0.75m,
        decimal tolerance = 0m,
        string comparator = ClaimComparators.Gte) =>
        new(
            2,
            "B1",
            ClaimValueTypes.Number,
            comparator,
            threshold,
            tolerance,
            CeilingOnNotMet: CeilingOutcomes.RetakeDefense2,
            CeilingOnNeedsRevision: null,
            CeilingOnFail: null,
            []);

    private static ClaimObservationFact Internal(decimal? value) =>
        new(ClaimSourcePillars.Internal, value);

    private static ClaimObservationFact External(decimal? value) =>
        new(ClaimSourcePillars.External, value);

    private static ClaimObservationFact Industry(decimal? value) =>
        new(ClaimSourcePillars.Industry, value);

    // ── Bước 2 · Chưa có nguồn nào, hoặc thiếu nguồn bắt buộc ────────────────────

    [Fact]
    public void Khong_co_quan_sat_nao_thi_ket_qua_la_Pending()
    {
        var outcome = TriangulationAlgorithm.Compute(LevelClaim(), []);

        Assert.Equal(ClaimResultStatuses.Pending, outcome.Status);
        Assert.Null(outcome.FinalValue);
        Assert.Null(outcome.Verdict);
        Assert.Equal(0, outcome.SourceCount);

        // Chưa ai ghi KHÁC với "công cụ không có số liệu": nhãn Insufficient evidence của BR-34
        // chỉ đúng ở trường hợp sau.
        Assert.False(outcome.InsufficientEvidence);
    }

    [Fact]
    public void Thieu_nguon_BAT_BUOC_thi_Pending_du_cac_tru_khac_da_dong_thuan()
    {
        var claim = LevelClaim(ClaimSourcePillars.Industry);

        var outcome = TriangulationAlgorithm.Compute(
            claim,
            [Internal(ClaimValueCoding.LevelPass), External(ClaimValueCoding.LevelPass)]);

        // Bước 2 phải chạy TRƯỚC bước 3 và 5: nếu không thì nhận định này ra Consistent và đi vào
        // quyết định như một kết quả đầy đủ (FR-TRI-02).
        Assert.Equal(ClaimResultStatuses.Pending, outcome.Status);
        Assert.Contains(ClaimSourcePillars.Industry, outcome.MissingRequiredSources);
        Assert.Null(outcome.FinalValue);
    }

    [Fact]
    public void Nguon_da_chay_ma_khong_co_so_lieu_thi_mang_nhan_Insufficient_evidence()
    {
        var claim = LevelClaim(ClaimSourcePillars.Industry);

        var outcome = TriangulationAlgorithm.Compute(
            claim,
            [External(ClaimValueCoding.LevelPass), Industry(null)]);

        // BR-34 · Công cụ lỗi hoặc AI tắt là "thiếu bằng chứng", không phải một giá trị — và nhóm
        // KHÔNG bị phạt vì điều đó.
        Assert.Equal(ClaimResultStatuses.Pending, outcome.Status);
        Assert.True(outcome.InsufficientEvidence);
        Assert.Contains(ClaimSourcePillars.Industry, outcome.UnavailableSources);
    }

    [Fact]
    public void Quan_sat_Unavailable_bi_BO_QUA_chu_khong_quy_thanh_0()
    {
        var outcome = TriangulationAlgorithm.Compute(
            LevelClaim(),
            [External(ClaimValueCoding.LevelPass), Industry(null)]);

        // Quy Unavailable thành 0 sẽ cho spread = 2 và kết quả là Conflict — tức là phạt nhóm vì
        // một công cụ chưa đồng bộ (BR-34).
        Assert.Equal(ClaimResultStatuses.SingleSource, outcome.Status);
        Assert.Equal(1, outcome.SourceCount);
        Assert.Equal(ClaimValueCoding.LevelPass, outcome.FinalValue);
        Assert.Equal(ClaimVerdicts.Met, outcome.Verdict);
    }

    // ── Bước 3 · Một nguồn duy nhất ──────────────────────────────────────────────

    [Fact]
    public void Mot_nguon_duy_nhat_ra_SingleSource_va_van_co_verdict()
    {
        var outcome = TriangulationAlgorithm.Compute(
            LevelClaim(), [Internal(ClaimValueCoding.LevelNeedsRevision)]);

        Assert.Equal(ClaimResultStatuses.SingleSource, outcome.Status);
        Assert.Equal(ClaimVerdicts.NeedsRevision, outcome.Verdict);
        Assert.Equal(CeilingOutcomes.PassWithRevisions, outcome.Ceiling);
        Assert.Equal(0m, outcome.Spread);
        Assert.Equal(ClaimSourcePillars.Internal, outcome.FinalValueSource);
    }

    // ── Bước 4, 6 · Các trụ nói khác nhau ────────────────────────────────────────

    [Fact]
    public void Hai_tru_noi_khac_nhau_ra_Conflict_voi_gia_tri_cuoi_TRONG()
    {
        var outcome = TriangulationAlgorithm.Compute(
            LevelClaim(),
            [Internal(ClaimValueCoding.LevelPass), External(ClaimValueCoding.LevelFail)]);

        Assert.Equal(ClaimResultStatuses.Conflict, outcome.Status);

        // Giá trị cuối để TRỐNG tới khi hội đồng chốt (FR-TRI-04): chọn sẵn một trụ ở đây là tự
        // quyết định thay hội đồng đúng thứ họ phải quyết định.
        Assert.Null(outcome.FinalValue);
        Assert.Null(outcome.Verdict);
        Assert.Null(outcome.Ceiling);
        Assert.Equal(2m, outcome.Spread);
    }

    [Fact]
    public void Hai_tru_Pass_va_mot_tru_Fail_KHONG_thanh_NeedsRevision()
    {
        var outcome = TriangulationAlgorithm.Compute(
            LevelClaim(),
            [
                Internal(ClaimValueCoding.LevelPass),
                External(ClaimValueCoding.LevelPass),
                Industry(ClaimValueCoding.LevelFail),
            ]);

        // SRS §3.12.1 nói rõ KHÔNG bình quân ba trụ. Bình quân sẽ cho (2+2+0)/3 ≈ 1,33 → một mức
        // trung gian mà không trụ nào nói, và nó làm mất chính thứ đề tài muốn đo.
        Assert.Equal(ClaimResultStatuses.Conflict, outcome.Status);
        Assert.Null(outcome.FinalValue);
    }

    [Fact]
    public void Nhan_dinh_MUC_khong_dung_dung_sai_du_khung_co_khai()
    {
        // Dung sai 1 đơn vị trên thang mức — nếu áp thì Pass và NeedsRevision thành "đồng thuận".
        var claim = new TriangulatedClaim(
            1,
            "TC3",
            ClaimValueTypes.Level,
            Comparator: null,
            Threshold: null,
            Tolerance: 1m,
            CeilingOnNotMet: null,
            CeilingOutcomes.PassWithRevisions,
            CeilingOutcomes.RetakeDefense2,
            []);

        var outcome = TriangulationAlgorithm.Compute(
            claim,
            [
                Internal(ClaimValueCoding.LevelPass),
                External(ClaimValueCoding.LevelNeedsRevision),
            ]);

        // "Gần bằng" không có nghĩa với mức: NeedsRevision KHÔNG phải một Pass lệch 1 đơn vị.
        Assert.Equal(ClaimResultStatuses.Conflict, outcome.Status);
    }

    [Fact]
    public void Nhan_dinh_SO_trong_dung_sai_thi_dong_thuan()
    {
        var claim = NumberClaim(threshold: 0.75m, tolerance: 0.05m);

        var outcome = TriangulationAlgorithm.Compute(claim, [Internal(0.80m), External(0.83m)]);

        Assert.Equal(ClaimResultStatuses.Consistent, outcome.Status);
        Assert.Equal(ClaimVerdicts.Met, outcome.Verdict);
    }

    [Fact]
    public void Nhan_dinh_SO_vuot_dung_sai_thi_Conflict()
    {
        var claim = NumberClaim(threshold: 0.75m, tolerance: 0.05m);

        var outcome = TriangulationAlgorithm.Compute(claim, [Internal(0.80m), External(0.90m)]);

        Assert.Equal(ClaimResultStatuses.Conflict, outcome.Status);
        Assert.Equal(0.10m, outcome.Spread);
    }

    // ── Bước 5 · BR-33 · Giá trị External thắng khi đồng thuận ───────────────────

    [Fact]
    public void Dong_thuan_thi_gia_tri_cua_tru_External_la_gia_tri_cuoi()
    {
        var claim = NumberClaim(threshold: 0.75m, tolerance: 0.10m);

        var outcome = TriangulationAlgorithm.Compute(
            claim,
            [Internal(0.80m), External(0.85m), Industry(0.82m)]);

        Assert.Equal(ClaimResultStatuses.Consistent, outcome.Status);

        // BR-33 · External là phán định của người đọc hồ sơ lần đầu, và nó phải là giá trị đi vào
        // quyết định — kể cả khi ba trụ chỉ "bằng nhau theo dung sai".
        Assert.Equal(0.85m, outcome.FinalValue);
        Assert.Equal(ClaimSourcePillars.External, outcome.FinalValueSource);
    }

    [Fact]
    public void Khong_co_tru_External_thi_lay_Internal_theo_thu_tu_tien_dinh()
    {
        var claim = NumberClaim(threshold: 0.75m, tolerance: 0.10m);

        var outcome = TriangulationAlgorithm.Compute(claim, [Industry(0.82m), Internal(0.80m)]);

        // Thứ tự phải TIỀN ĐỊNH để hai lần tính trên cùng dữ liệu cho cùng một con số, bất kể
        // database trả về theo thứ tự nào.
        Assert.Equal(0.80m, outcome.FinalValue);
        Assert.Equal(ClaimSourcePillars.Internal, outcome.FinalValueSource);
    }

    // ── Bước 7 · Verdict và mức trần ─────────────────────────────────────────────

    [Theory]
    [InlineData(2, ClaimVerdicts.Met, null)]
    [InlineData(1, ClaimVerdicts.NeedsRevision, CeilingOutcomes.PassWithRevisions)]
    [InlineData(0, ClaimVerdicts.NotMet, CeilingOutcomes.RetakeDefense2)]
    public void Nhan_dinh_MUC_cho_ba_verdict_va_ba_muc_tran_tuong_ung(
        int codedValue,
        string expectedVerdict,
        string? expectedCeiling)
    {
        var outcome = TriangulationAlgorithm.Compute(LevelClaim(), [External(codedValue)]);

        Assert.Equal(expectedVerdict, outcome.Verdict);
        Assert.Equal(expectedCeiling, outcome.Ceiling);
    }

    [Theory]
    [InlineData(ClaimComparators.Gte, 0.75, 0.80, ClaimVerdicts.Met)]
    [InlineData(ClaimComparators.Gte, 0.75, 0.70, ClaimVerdicts.NotMet)]
    [InlineData(ClaimComparators.Lte, 3, 2, ClaimVerdicts.Met)]
    [InlineData(ClaimComparators.Lte, 3, 4, ClaimVerdicts.NotMet)]
    public void Nhan_dinh_SO_ap_dung_toan_tu_cua_khung(
        string comparator,
        double threshold,
        double value,
        string expectedVerdict)
    {
        var claim = NumberClaim((decimal)threshold, tolerance: 0m, comparator);

        var outcome = TriangulationAlgorithm.Compute(claim, [External((decimal)value)]);

        Assert.Equal(expectedVerdict, outcome.Verdict);
    }

    [Fact]
    public void Nhan_dinh_SO_khong_dat_dung_cot_CeilingOnNotMet_chu_khong_CeilingOnFail()
    {
        var claim = new TriangulatedClaim(
            2,
            "B1",
            ClaimValueTypes.Number,
            ClaimComparators.Gte,
            Threshold: 0.75m,
            Tolerance: 0m,
            CeilingOnNotMet: CeilingOutcomes.Redo,
            CeilingOnNeedsRevision: CeilingOutcomes.PassWithRevisions,
            CeilingOnFail: CeilingOutcomes.RetakeDefense2,
            []);

        var outcome = TriangulationAlgorithm.Compute(claim, [External(0.50m)]);

        // Hai cột riêng vì cùng một mức "không đạt" có thể kéo theo hai hệ quả khác nhau tuỳ cách
        // đo; nhận định SỐ dùng CeilingOnNotMet.
        Assert.Equal(CeilingOutcomes.Redo, outcome.Ceiling);
    }

    [Fact]
    public void Thieu_toan_tu_hoac_nguong_thi_KHONG_doan_verdict()
    {
        var claim = new TriangulatedClaim(
            2,
            "B1",
            ClaimValueTypes.Number,
            Comparator: null,
            Threshold: null,
            Tolerance: 0m,
            CeilingOnNotMet: CeilingOutcomes.RetakeDefense2,
            CeilingOnNeedsRevision: null,
            CeilingOnFail: null,
            []);

        var outcome = TriangulationAlgorithm.Compute(claim, [External(0.50m)]);

        // FR-FWK-04 đã chặn việc publish một khung như vậy, nên tới đây là dữ liệu hỏng — và một
        // verdict đoán ra sẽ đi vào quyết định của hội đồng mà không ai biết nó dựa trên gì.
        Assert.Null(outcome.Verdict);
        Assert.Null(outcome.Ceiling);
        Assert.Equal(0.50m, outcome.FinalValue);
    }

    // ── Bước 8 · Phiên bản thuật toán ────────────────────────────────────────────

    [Fact]
    public void Phien_ban_thuat_toan_duoc_khai_tuong_minh()
    {
        // FR-TRI-02 yêu cầu lưu phiên bản thuật toán cùng từng kết quả: một kết quả không nói nó
        // được tính bằng luật nào thì về sau không ai giải thích được vì sao hai kỳ cho hai kết
        // quả khác nhau trên cùng dữ liệu.
        Assert.False(string.IsNullOrWhiteSpace(TriangulationAlgorithm.Version));
        Assert.StartsWith("TRI-2/", TriangulationAlgorithm.Version);
    }

    // ── FR-TRI-04 · Verdict được tính LẠI cho giá trị hội đồng chốt ──────────────

    [Fact]
    public void Verdict_tinh_lai_duoc_cho_gia_tri_hoi_dong_chot()
    {
        var resolved = TriangulationAlgorithm.Verdict(
            LevelClaim(),
            new TriangulationOutcome
            {
                Status = ClaimResultStatuses.Resolved,
                SourceCount = 2,
                Spread = 2m,
                FinalValue = ClaimValueCoding.LevelNeedsRevision,
                FinalValueSource = ClaimFinalValueSources.Council,
            });

        // FR-TRI-04 dùng lại ĐÚNG phép tính này: nếu chép tay thì một lần đổi ngưỡng ở khung sẽ áp
        // cho kết quả tự động mà không áp cho kết quả hội đồng chốt.
        Assert.Equal(ClaimVerdicts.NeedsRevision, resolved.Verdict);
        Assert.Equal(CeilingOutcomes.PassWithRevisions, resolved.Ceiling);
        Assert.Equal(ClaimResultStatuses.Resolved, resolved.Status);
        Assert.Equal(ClaimFinalValueSources.Council, resolved.FinalValueSource);
    }

    [Fact]
    public void Council_KHONG_nam_trong_danh_sach_ba_tru()
    {
        // Hội đồng không phải một trụ thứ tư: họ không đưa thêm bằng chứng, họ chọn giữa các bằng
        // chứng đã có (BR-41). Đưa Council vào ba trụ sẽ làm TRI-2 đối chiếu nó như một nguồn.
        Assert.DoesNotContain(ClaimFinalValueSources.Council, ClaimSourcePillars.All);
    }
}
