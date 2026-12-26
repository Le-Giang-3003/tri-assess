using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.UnitTests.Triangulation;

/// <summary>
/// Dẫn xuất quan sát từ dữ liệu có cấu trúc và từ đầu ra của công cụ — FR-TRI-01.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="DerivedObservationEngine.Evaluate"/> là hàm THUẦN trên
/// <see cref="DerivationFacts"/>, nên mỗi ca là vài dòng và không phải dựng cả một kỳ.
/// </para>
/// <para>
/// <b>Điều được test kỹ nhất là ranh giới <c>null</c> ↔ 0</b>: trả <c>null</c> nghĩa là
/// <i>Unavailable</i> (BR-34 — nguồn chưa có số liệu, nhóm không bị phạt), còn trả 0 nghĩa là
/// <i>đã đo và kết quả bằng 0</i>. Nhầm hai thứ đó là cách chắc chắn nhất để một nhóm trượt vì
/// một công cụ chưa chạy.
/// </para>
/// </remarks>
public sealed class DerivedObservationTests
{
    private static DerivedSource Source(
        string checkKey,
        string scope = ClaimScopes.Team,
        string claimCode = "X1") =>
        new(1, claimCode, scope, ClaimSourcePillars.Industry, checkKey, AiRunId: null, SnapshotId: null);

    // ── Rule key · tag tài liệu ──────────────────────────────────────────────────

    [Fact]
    public void Du_tag_bat_buoc_thi_Yes()
    {
        var facts = new DerivationFacts
        {
            RequiredArtifactTypeCodes = ["Report1", "Report2"],
            PresentArtifactTypeCodes = ["Report1", "Report2", "Slide"],
        };

        var value = DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.ArtifactTagsPresentReview1), studentId: null, facts);

        Assert.Equal(ClaimValueCoding.Yes, value);
    }

    [Fact]
    public void Thieu_mot_tag_bat_buoc_thi_No()
    {
        var facts = new DerivationFacts
        {
            RequiredArtifactTypeCodes = ["Report1", "Report2"],
            PresentArtifactTypeCodes = ["Report1"],
        };

        var value = DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.ArtifactTagsPresentReview1), null, facts);

        Assert.Equal(ClaimValueCoding.No, value);
    }

    [Fact]
    public void Moc_chua_khai_tag_bat_buoc_nao_thi_KHONG_ket_luan()
    {
        // ⚠ Report 3 §5.4 #6 còn mở: bộ tag bắt buộc của từng mốc do PM khai. Nói "đủ tag" khi
        // chưa biết phải đủ gì là một lời xác nhận không có căn cứ.
        var facts = new DerivationFacts
        {
            RequiredArtifactTypeCodes = [],
            PresentArtifactTypeCodes = ["Report1"],
        };

        Assert.Null(DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.ArtifactTagsPresentReview1), null, facts));
    }

    // ── Rule key · baseline ──────────────────────────────────────────────────────

    [Fact]
    public void Baseline_truoc_han_thi_Yes_va_sau_han_thi_No()
    {
        var deadline = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

        var onTime = new DerivationFacts
        {
            BaselineAt = deadline.AddDays(-1),
            BaselineDeadline = deadline,
        };

        var late = new DerivationFacts
        {
            BaselineAt = deadline.AddDays(1),
            BaselineDeadline = deadline,
        };

        var key = FrameworkCheckKeys.RegistrationBaselineBeforeDeadline;

        Assert.Equal(ClaimValueCoding.Yes, DerivedObservationEngine.Evaluate(Source(key), null, onTime));
        Assert.Equal(ClaimValueCoding.No, DerivedObservationEngine.Evaluate(Source(key), null, late));
    }

    [Fact]
    public void Chua_co_baseline_thi_qua_han_moi_ket_luan_No()
    {
        var deadline = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var source = Source(FrameworkCheckKeys.RegistrationBaselineBeforeDeadline);

        // Đúng hạn vẫn còn chốt được (SetRegistrationBaselineCommand chỉ chặn khi ĐÃ QUA hạn).
        Assert.Null(DerivedObservationEngine.Evaluate(
            source, null, new DerivationFacts { BaselineDeadline = deadline, Now = deadline }));

        Assert.Equal(
            ClaimValueCoding.No,
            DerivedObservationEngine.Evaluate(
                source,
                null,
                new DerivationFacts { BaselineDeadline = deadline, Now = deadline.AddSeconds(1) }));
    }

    [Fact]
    public void Ky_chua_khai_han_baseline_thi_KHONG_ket_luan()
    {
        var facts = new DerivationFacts { BaselineAt = null, BaselineDeadline = null };

        Assert.Null(DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.RegistrationBaselineBeforeDeadline), null, facts));
    }

    // ── Rule key · repository ────────────────────────────────────────────────────

    [Fact]
    public void Repository_phai_vua_duoc_khai_vua_du_GitHub_username()
    {
        var key = FrameworkCheckKeys.RepositoryDeclaredWithUsernames;

        var complete = new DerivationFacts
        {
            HasActiveRepository = true,
            StudentsWithoutGitHubUsername = 0,
        };

        var missingUsername = new DerivationFacts
        {
            HasActiveRepository = true,
            StudentsWithoutGitHubUsername = 1,
        };

        var noRepository = new DerivationFacts { HasActiveRepository = false };

        Assert.Equal(ClaimValueCoding.Yes, DerivedObservationEngine.Evaluate(Source(key), null, complete));
        Assert.Equal(ClaimValueCoding.No, DerivedObservationEngine.Evaluate(Source(key), null, missingUsername));
        Assert.Equal(ClaimValueCoding.No, DerivedObservationEngine.Evaluate(Source(key), null, noRepository));
    }

    // ── Rule key · use case ──────────────────────────────────────────────────────

    [Fact]
    public void Ti_le_hoan_thanh_use_case_duoc_lam_tron_4_chu_so()
    {
        var facts = new DerivationFacts
        {
            RegisteredUseCaseCount = 3,
            CompletedUseCaseCount = 2,
        };

        Assert.Equal(
            0.6667m,
            DerivedObservationEngine.Evaluate(
                Source(FrameworkCheckKeys.UseCaseCompletionRate), null, facts));
    }

    [Fact]
    public void Chua_dang_ky_use_case_nao_thi_ti_le_KHONG_ket_luan_duoc()
    {
        // Trả 0 ở đây nghĩa là "đã hoàn thành 0%", một kết luận khác hẳn "chưa có gì để đo".
        var facts = new DerivationFacts { RegisteredUseCaseCount = 0, CompletedUseCaseCount = 0 };

        Assert.Null(DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.UseCaseCompletionRate), null, facts));
    }

    [Fact]
    public void Dem_use_case_co_trung_hoan_thanh_tra_ve_so_that_ke_ca_0()
    {
        // Khác với tỉ lệ: một phép ĐẾM bằng 0 là một con số đã đo được.
        var facts = new DerivationFacts { MediumCompletedUseCaseCount = 0 };

        Assert.Equal(
            0m,
            DerivedObservationEngine.Evaluate(
                Source(FrameworkCheckKeys.UseCaseMediumCompletedCount), null, facts));
    }

    // ── Rule key · buổi demo và điểm danh ────────────────────────────────────────

    [Fact]
    public void Chua_co_buoi_review_thi_so_loi_demo_KHONG_ket_luan_duoc()
    {
        // "0 lỗi" vì chưa demo khác hẳn "0 lỗi" sau khi đã demo, và B3/B4 là nhận định về buổi
        // demo — không phải về việc chưa có buổi nào.
        var facts = new DerivationFacts { HasReviewSession = false, DemoLogicErrorCount = 0 };

        Assert.Null(DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.DemoLogicErrorCount), null, facts));

        Assert.Null(DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.DemoShowStopperCount), null, facts));
    }

    [Fact]
    public void Da_co_buoi_review_thi_so_loi_demo_la_mot_con_so_that()
    {
        var facts = new DerivationFacts
        {
            HasReviewSession = true,
            DemoLogicErrorCount = 2,
            DemoShowStopperCount = 0,
        };

        Assert.Equal(
            2m,
            DerivedObservationEngine.Evaluate(
                Source(FrameworkCheckKeys.DemoLogicErrorCount), null, facts));

        Assert.Equal(
            0m,
            DerivedObservationEngine.Evaluate(
                Source(FrameworkCheckKeys.DemoShowStopperCount), null, facts));
    }

    [Fact]
    public void Vang_CO_ly_do_van_tinh_la_du_diem_danh()
    {
        var facts = new DerivationFacts
        {
            StudentIds = [10, 11],
            AttendanceRecordedCount = 2,
            AttendanceUnexcusedAbsentCount = 0,
        };

        Assert.Equal(
            ClaimValueCoding.Yes,
            DerivedObservationEngine.Evaluate(
                Source(FrameworkCheckKeys.AttendanceAllPresent), null, facts));
    }

    [Fact]
    public void Vang_KHONG_co_ly_do_thi_khong_du_diem_danh()
    {
        var facts = new DerivationFacts
        {
            StudentIds = [10, 11],
            AttendanceRecordedCount = 2,
            AttendanceUnexcusedAbsentCount = 1,
        };

        Assert.Equal(
            ClaimValueCoding.No,
            DerivedObservationEngine.Evaluate(
                Source(FrameworkCheckKeys.AttendanceAllPresent), null, facts));
    }

    [Fact]
    public void Chua_diem_danh_ai_thi_KHONG_ket_luan_duoc()
    {
        var facts = new DerivationFacts { StudentIds = [10, 11], AttendanceRecordedCount = 0 };

        Assert.Null(DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.AttendanceAllPresent), null, facts));
    }

    // ── Rule key · OGA (cấp cá nhân) ─────────────────────────────────────────────

    [Fact]
    public void OGA_hien_tai_duoc_tra_theo_tung_sinh_vien()
    {
        var facts = new DerivationFacts
        {
            StudentIds = [10, 11],
            OgaCurrentAverage = new Dictionary<int, decimal?> { [10] = 8.5m, [11] = null },
        };

        var source = Source(FrameworkCheckKeys.OgaCurrentAverage, ClaimScopes.Individual);

        Assert.Equal(8.5m, DerivedObservationEngine.Evaluate(source, studentId: 10, facts));

        // Sinh viên chưa được chấm phần OGA nào → chưa đo được (BR-36 trả null, không trả 0).
        Assert.Null(DerivedObservationEngine.Evaluate(source, studentId: 11, facts));
    }

    [Fact]
    public void Nhan_dinh_cap_NHOM_lay_OGA_cao_nhat_trong_nhom()
    {
        var facts = new DerivationFacts
        {
            OgaCurrentAverage = new Dictionary<int, decimal?> { [10] = 4m, [11] = 6.5m, [12] = null },
        };

        Assert.Equal(6.5m, DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.OgaCurrentAverage, ClaimScopes.Team), null, facts));

        // Chưa ai có điểm OGA → chưa đo được, không phải 0.
        Assert.Null(DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.OgaCurrentAverage, ClaimScopes.Team), null, new DerivationFacts()));
    }

    [Fact]
    public void Nhan_dinh_cap_CA_NHAN_khong_tinh_duoc_khi_khong_co_sinh_vien()
    {
        var facts = new DerivationFacts
        {
            OgaCurrentAverage = new Dictionary<int, decimal?> { [10] = 8.5m },
        };

        // Nhận định Individual bị gọi với studentId = null là lỗi cấu hình khung; không đoán.
        Assert.Null(DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.OgaCurrentAverage, ClaimScopes.Individual), null, facts));
    }

    [Fact]
    public void Khong_phan_OGA_nao_duoi_san_thi_Yes()
    {
        var facts = new DerivationFacts
        {
            StudentIds = [10, 11],
            OgaPartsBelowFloor = new Dictionary<int, int> { [10] = 0, [11] = 2 },
        };

        var source = Source(FrameworkCheckKeys.OgaMinPartScoreMet, ClaimScopes.Individual);

        Assert.Equal(ClaimValueCoding.Yes, DerivedObservationEngine.Evaluate(source, 10, facts));
        Assert.Equal(ClaimValueCoding.No, DerivedObservationEngine.Evaluate(source, 11, facts));

        // Sinh viên chưa có điểm OGA nào không xuất hiện trong dictionary → chưa đo được.
        Assert.Null(DerivedObservationEngine.Evaluate(source, 12, facts));
    }

    // ── Metric key và AI check key ───────────────────────────────────────────────

    [Fact]
    public void Metric_key_doc_tu_snapshot_theo_khoa_va_sinh_vien()
    {
        var facts = new DerivationFacts
        {
            StudentIds = [10],
            MetricValues = new Dictionary<(string, int?), decimal?>
            {
                [(FrameworkCheckKeys.MetricCommitShare, 10)] = 0.35m,
                [(FrameworkCheckKeys.MetricCommitWeekConcentration, null)] = 0.20m,
            },
        };

        Assert.Equal(
            0.35m,
            DerivedObservationEngine.Evaluate(
                Source(FrameworkCheckKeys.MetricCommitShare, ClaimScopes.Individual), 10, facts));

        Assert.Equal(
            0.20m,
            DerivedObservationEngine.Evaluate(
                Source(FrameworkCheckKeys.MetricCommitWeekConcentration), null, facts));

        // Chưa đồng bộ repository → metric không có trong snapshot → Unavailable (BR-34).
        Assert.Null(DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.MetricLineCoverage), null, facts));
    }

    [Fact]
    public void AI_check_key_doc_theo_MA_NHAN_DINH_cua_lan_chay_gan_nhat()
    {
        var facts = new DerivationFacts
        {
            AiValues = new Dictionary<string, decimal?> { ["B1"] = 0.80m },
        };

        Assert.Equal(
            0.80m,
            DerivedObservationEngine.Evaluate(
                Source(FrameworkCheckKeys.AiUseCaseCodeFound, claimCode: "B1"), null, facts));

        // Không có lần chạy AI nào thành công, hoặc AI đang tắt → Unavailable (BR-34), chứ không
        // phải một con số 0.
        Assert.Null(DerivedObservationEngine.Evaluate(
            Source(FrameworkCheckKeys.AiSrsProductMatch, claimCode: "TC1"), null, facts));
    }

    [Fact]
    public void Khoa_la_khong_duoc_doan_gia_tri()
    {
        // FR-FWK-02 đã chặn việc lưu một CheckKey ngoài danh mục, nên tới đây là dữ liệu của một
        // phiên bản danh mục khác — và một giá trị đoán ra sẽ đi vào quyết định của hội đồng mà
        // không ai biết nó dựa trên gì.
        Assert.Null(DerivedObservationEngine.Evaluate(
            Source("khong.ton.tai"), null, new DerivationFacts()));
    }

    [Fact]
    public void Nhan_dang_khoa_AI_theo_TIEN_TO_chu_khong_theo_danh_sach_cung()
    {
        // Một khoá `ai.*` mới thêm vào khung phải tự được gửi cho AI thay vì âm thầm không bao giờ
        // sinh quan sát nào.
        var source = Source("ai.khoa_moi_chua_co_trong_danh_muc", claimCode: "Z9");

        Assert.True(source.IsAiCheck);
        Assert.False(source.IsMetric);
    }
}
