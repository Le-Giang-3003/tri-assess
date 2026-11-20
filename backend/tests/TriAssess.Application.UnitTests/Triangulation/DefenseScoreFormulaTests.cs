using TriAssess.Application.Frameworks.Common;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.UnitTests.Triangulation;

/// <summary>
/// Công thức tổng hợp ma trận điểm của Council 1.2 — FR-TRI-13, SRS §3.12.3.
/// </summary>
/// <remarks>
/// <para>
/// <b>Hai bước KHÔNG đổi chỗ được</b>: trung bình theo từng ô trước (mỗi thành viên một phiếu bằng
/// nhau), rồi mới nhân trọng số. Nhân trọng số trước sẽ làm một thành viên chấm thiếu một thành
/// phần kéo tổng của cả sinh viên xuống, trong khi đặc tả nói mẫu số là <i>các thành phần CÓ
/// điểm</i>.
/// </para>
/// <para>
/// ⚠ Bộ thành phần điểm và ngưỡng đạt thật còn chờ GVHD chốt (Report 3 §5.4 #3), nên test dùng
/// thành phần tự dựng — đúng tinh thần NFR-21: công thức không biết gì về giá trị cụ thể.
/// </para>
/// </remarks>
public sealed class DefenseScoreFormulaTests
{
    private static ComponentScore Component(
        string code,
        decimal weight,
        decimal? average,
        decimal? passFloor = null) =>
        new(code.GetHashCode() & 0x7fffffff, code, weight, passFloor, average);

    // ── Bước 1 · Trung bình theo từng ô ──────────────────────────────────────────

    [Fact]
    public void Trung_binh_mot_o_la_trung_binh_cua_cac_thanh_vien_DA_cham()
    {
        // Mỗi thành viên một phiếu bằng nhau — không có trọng số theo vai.
        Assert.Equal(8m, DefenseScoreFormula.Average([7m, 8m, 9m]));
    }

    [Fact]
    public void Chua_ai_cham_thi_trung_binh_la_0_de_goi_no_khong_phai_bat_null()
    {
        // Hàm trả 0 cho tập rỗng, nhưng người gọi (DefenseScoreAggregator) KHÔNG truyền tập rỗng
        // vào đây — nó để `average = null` để phân biệt "chưa ai chấm" với "trung bình bằng 0".
        Assert.Equal(0m, DefenseScoreFormula.Average([]));
    }

    [Fact]
    public void Lam_tron_2_chu_so_theo_kieu_AwayFromZero()
    {
        // Làm tròn kiểu "banker" của .NET cho 0,125 thành 0,12 — một bảng điểm không được làm
        // người đọc tự kiểm tính lại rồi thấy lệch.
        Assert.Equal(8.13m, DefenseScoreFormula.Average([8.125m]));
        Assert.Equal(7.67m, DefenseScoreFormula.Average([7m, 8m, 8m]));
    }

    // ── Bước 2 · Tổng có trọng số ────────────────────────────────────────────────

    [Fact]
    public void Tong_la_tong_co_trong_so_tren_cac_thanh_phan_da_co_diem()
    {
        var total = DefenseScoreFormula.WeightedTotal(
            [
                Component("PRESENT", 30m, 8m),
                Component("DEMO", 50m, 9m),
                Component("QA", 20m, 7m),
            ]);

        // (30×8 + 50×9 + 20×7) / 100 = 8,3
        Assert.Equal(8.30m, total);
    }

    [Fact]
    public void Thanh_phan_CHUA_co_diem_bi_loai_khoi_ca_tu_so_va_mau_so()
    {
        var total = DefenseScoreFormula.WeightedTotal(
            [
                Component("PRESENT", 30m, 8m),
                Component("DEMO", 50m, 9m),
                Component("QA", 20m, null),
            ]);

        // Chia cho tổng trọng số của riêng các thành phần CÓ điểm (80), không chia cho 100: nhờ
        // vậy một bảng điểm còn thiếu vẫn cho một con số trên cùng thang, và chỗ chặn là lần kiểm
        // "đủ điểm của mọi thành viên chưa" (MSG-TRI-05), không phải một con số tụt xuống.
        Assert.Equal(8.63m, total);
    }

    [Fact]
    public void Chua_thanh_phan_nao_co_diem_thi_tong_la_null()
    {
        Assert.Null(DefenseScoreFormula.WeightedTotal([Component("DEMO", 50m, null)]));
        Assert.Null(DefenseScoreFormula.WeightedTotal([]));
    }

    [Fact]
    public void Tong_trong_so_bang_0_thi_tra_null_chu_khong_chia_cho_0()
    {
        Assert.Null(DefenseScoreFormula.WeightedTotal([Component("DEMO", 0m, 9m)]));
    }

    // ── Điểm sàn ─────────────────────────────────────────────────────────────────

    [Fact]
    public void Thanh_phan_duoi_san_duoc_liet_ke()
    {
        var below = DefenseScoreFormula.ComponentsBelowFloor(
            [
                Component("PRESENT", 30m, 8m, passFloor: 5m),
                Component("DEMO", 50m, 4m, passFloor: 5m),
                Component("QA", 20m, 7m, passFloor: null),
            ]);

        Assert.Equal(["DEMO"], below);
    }

    [Fact]
    public void Thanh_phan_chua_co_diem_KHONG_bi_coi_la_duoi_san()
    {
        // "Chưa chấm" khác "chấm dưới sàn": nếu gộp thì một ma trận còn thiếu điểm sẽ cho mọi sinh
        // viên trượt, trong khi lần chặn đúng là MSG-TRI-05.
        var below = DefenseScoreFormula.ComponentsBelowFloor(
            [Component("DEMO", 50m, null, passFloor: 5m)]);

        Assert.Empty(below);
    }

    // ── Kết quả cuối ─────────────────────────────────────────────────────────────

    [Fact]
    public void Dat_nguong_va_khong_thanh_phan_nao_duoi_san_thi_Pass()
    {
        Assert.Equal(
            MilestoneOutcomes.Pass,
            DefenseScoreFormula.FinalResult(total: 8.3m, passThreshold: 5m, componentsBelowFloor: []));
    }

    [Fact]
    public void Duoi_nguong_thi_RetakeDefense2()
    {
        Assert.Equal(
            MilestoneOutcomes.RetakeDefense2,
            DefenseScoreFormula.FinalResult(4.9m, 5m, []));
    }

    [Fact]
    public void Tong_cao_nhung_mot_thanh_phan_duoi_san_thi_van_RetakeDefense2()
    {
        // FR-TRI-13: một thành phần dưới sàn là không đạt DÙ điểm tổng cao.
        Assert.Equal(
            MilestoneOutcomes.RetakeDefense2,
            DefenseScoreFormula.FinalResult(9.5m, 5m, ["DEMO"]));
    }

    [Fact]
    public void Thieu_du_lieu_thi_tra_null_chu_KHONG_doan_truot()
    {
        // Khung chưa khai ngưỡng đạt là lỗi cấu hình (⚠ Report 3 §5.4 #3), và đoán ở đây sẽ cho cả
        // nhóm một kết quả trượt mà không ai thấy nguyên nhân. Handler biến null thành
        // PASS_THRESHOLD_NOT_CONFIGURED.
        Assert.Null(DefenseScoreFormula.FinalResult(8.3m, passThreshold: null, []));
        Assert.Null(DefenseScoreFormula.FinalResult(total: null, passThreshold: 5m, []));
    }

    [Fact]
    public void Phien_ban_cong_thuc_duoc_khai_tuong_minh()
    {
        // Một bảng điểm phải giải thích được bằng công thức đã dùng, kể cả sau khi công thức đổi.
        Assert.False(string.IsNullOrWhiteSpace(DefenseScoreFormula.Version));
    }

    // ── Đếm ô còn thiếu · MSG-TRI-05 ─────────────────────────────────────────────

    private static ScoreComponentDto Dto(int id, string code, string scope) => new()
    {
        Id = id,
        Code = code,
        Name = code,
        Description = null,
        MaxScore = 10m,
        WeightPercent = 50m,
        ScoreScope = scope,
        PassFloor = null,
        DisplayOrder = id,
    };

    private static DefenseScoreCellDto Cell(int scorerId, int? studentId, int componentId) => new()
    {
        Id = 0,
        ScoredByUserId = scorerId,
        ScoredByName = $"Giảng viên {scorerId}",
        StudentId = studentId,
        ScoreComponentId = componentId,
        Score = 8m,
        Note = null,
        ScoredAt = TestKit.TestDatabase.Now,
        RowVersion = 1,
    };

    [Fact]
    public void Thanh_phan_cap_CA_NHAN_can_mot_o_cho_moi_nguoi_cham_moi_sinh_vien()
    {
        var components = new[] { Dto(1, "DEMO", ScoreComponentScopes.Individual) };
        var students = new[]
        {
            new DefenseScoreStudentDto { StudentId = 10, FullName = "A", StudentCode = "SE170001" },
            new DefenseScoreStudentDto { StudentId = 11, FullName = "B", StudentCode = "SE170002" },
        };

        // 2 người chấm × 2 sinh viên = 4 ô; đã có 1 ô.
        var missing = DefenseScoreAggregator.CountMissingCells(
            components, students, [Cell(100, 10, 1)], councilMemberIds: [100, 101]);

        Assert.Equal(3, missing);
    }

    [Fact]
    public void Thanh_phan_cap_NHOM_chi_can_mot_o_cho_moi_nguoi_cham()
    {
        var components = new[] { Dto(1, "TEAMWORK", ScoreComponentScopes.Team) };
        var students = new[]
        {
            new DefenseScoreStudentDto { StudentId = 10, FullName = "A", StudentCode = "SE170001" },
            new DefenseScoreStudentDto { StudentId = 11, FullName = "B", StudentCode = "SE170002" },
        };

        // 2 người chấm × 1 ô cấp nhóm = 2 ô, KHÔNG nhân theo số sinh viên.
        var missing = DefenseScoreAggregator.CountMissingCells(
            components, students, [Cell(100, null, 1)], councilMemberIds: [100, 101]);

        Assert.Equal(1, missing);
    }

    [Fact]
    public void Chua_co_thanh_phan_hoac_chua_co_thanh_vien_hoi_dong_thi_khong_thieu_o_nao()
    {
        // Không có ma trận để thiếu; chỗ chặn khi đó là PASS_THRESHOLD_NOT_CONFIGURED hoặc chính
        // việc không ai ký được quyết định (BR-09).
        Assert.Equal(0, DefenseScoreAggregator.CountMissingCells([], [], [], [100]));

        Assert.Equal(
            0,
            DefenseScoreAggregator.CountMissingCells(
                [Dto(1, "DEMO", ScoreComponentScopes.Team)], [], [], councilMemberIds: []));
    }

    // ── Tổng hợp cả ma trận ──────────────────────────────────────────────────────

    [Fact]
    public void Diem_cap_NHOM_duoc_cong_vao_tong_cua_MOI_sinh_vien()
    {
        var facts = new DefenseScoreFacts
        {
            FrameworkId = 1,
            PassScoreThreshold = 5m,
            Components =
            [
                Dto(1, "TEAMWORK", ScoreComponentScopes.Team),
                Dto(2, "QA", ScoreComponentScopes.Individual),
            ],
            Students =
            [
                new DefenseScoreStudentDto { StudentId = 10, FullName = "A", StudentCode = "SE170001" },
                new DefenseScoreStudentDto { StudentId = 11, FullName = "B", StudentCode = "SE170002" },
            ],
            Cells =
            [
                Cell(100, null, 1),
                Cell(100, 10, 2),
            ],
            CouncilMemberIds = [100],
        };

        var aggregates = DefenseScoreAggregator.Aggregate(facts);

        var ten = aggregates.Single(s => s.StudentId == 10);
        var eleven = aggregates.Single(s => s.StudentId == 11);

        // Sinh viên 10 có cả hai thành phần → tổng trên cả hai.
        Assert.Equal(8m, ten.TotalScore);
        Assert.Equal(2, ten.Components.Count(c => c.AverageScore is not null));

        // Sinh viên 11 chỉ có thành phần cấp nhóm — đúng ngữ nghĩa của ScoreComponentScopes.Team.
        Assert.Equal(8m, eleven.TotalScore);
        Assert.Equal(1, eleven.Components.Count(c => c.AverageScore is not null));
    }
}
