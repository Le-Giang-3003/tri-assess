using TriAssess.Domain.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Domain.Triangulation;

/// <summary>
/// Điểm THÔ mà MỘT thành viên hội đồng cho MỘT sinh viên (hoặc cho cả nhóm) trên MỘT thành phần.
/// Khoá nghiệp vụ: <see cref="ReviewSessionId"/> + <see cref="ScoredByUserId"/> +
/// <see cref="StudentId"/> + <see cref="ScoreComponentId"/> — Report 4 §2.3 bảng 49.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-13 · Quy tắc: BR-23 (sinh viên chỉ thấy điểm của chính mình, và không thấy
/// từng người đã cho bao nhiêu) · BR-31 (chấm chỉ mở sau khi khoá đánh giá).
/// </para>
/// <para>
/// <b>Bảng này giữ điểm của TỪNG NGƯỜI, không giữ điểm đã gộp.</b> Hai lý do, và cả hai đều là
/// yêu cầu của đặc tả: trước khi đóng buổi mỗi thành viên chỉ thấy điểm của chính mình (Chair thấy
/// cả ma trận), và RQ2 cần biết các thành viên lệch nhau bao nhiêu. Chỉ lưu điểm đã gộp thì cả
/// hai điều đó không còn làm được.
/// </para>
/// <para>
/// <b>Điểm gộp sống ở bảng khác</b> (<see cref="DefenseScoreAggregate"/>) và được chụp tại lúc
/// công bố — xem ghi chú của lớp đó.
/// </para>
/// <para>
/// <see cref="StudentId"/> là <c>null</c> cho thành phần <see cref="ScoreComponentScopes.Team"/>:
/// cùng quy ước với <c>ClaimObservations.StudentId</c>, nên hai bảng đọc theo cùng một cách.
/// </para>
/// </remarks>
public class DefenseScore : IAuditable, IVersioned
{
    public int Id { get; set; }

    public int ReviewSessionId { get; set; }

    /// <summary><c>Users.Id</c> của thành viên hội đồng đã chấm.</summary>
    public int ScoredByUserId { get; set; }

    /// <summary><c>Students.UserId</c>; <c>null</c> = điểm của CẢ NHÓM.</summary>
    public int? StudentId { get; set; }

    public int ScoreComponentId { get; set; }

    /// <summary>Điểm, trong khoảng 0 … <c>ScoreComponents.MaxScore</c>.</summary>
    public decimal Score { get; set; }

    public string? Note { get; set; }

    public DateTime ScoredAt { get; set; }

    /// <summary>Sửa điểm kèm <c>If-Match</c> — xem <see cref="IVersioned"/>.</summary>
    public int RowVersion { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ReviewSession ReviewSession { get; set; } = null!;
    public User ScoredByUser { get; set; } = null!;
    public Student? Student { get; set; }
    public ScoreComponent ScoreComponent { get; set; } = null!;
}

/// <summary>
/// Điểm ĐÃ GỘP của một sinh viên trên một thành phần, chụp vào quyết định. Khoá nghiệp vụ:
/// <see cref="DecisionId"/> + <see cref="StudentId"/> + <see cref="ScoreComponentId"/> —
/// Report 4 §2.3 bảng 63.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-13 · Quy tắc: BR-23.
/// </para>
/// <para>
/// <b>Vì sao chụp lại thay vì tính lúc đọc.</b> Bảng điểm đã công bố KHÔNG được đổi. Nếu nó được
/// tính lại mỗi lần đọc thì một thành viên hội đồng sửa điểm của mình sau khi công bố — hoặc PM
/// đổi trọng số của khung cho kỳ sau — sẽ làm bảng điểm đã phát cho sinh viên nói khác. Chụp lại
/// là cách duy nhất để con số trên tay sinh viên và con số trong hệ thống là một.
/// </para>
/// <para>
/// <see cref="ScorerCount"/>, <see cref="MinScore"/> và <see cref="MaxScore"/> không phải dữ liệu
/// trang trí: chúng là thứ trả lời <i>"mấy người đã chấm, và họ lệch nhau bao nhiêu"</i> cho RQ2,
/// sau khi điểm thô của từng người đã bị che theo BR-23.
/// </para>
/// </remarks>
public class DefenseScoreAggregate
{
    public int Id { get; set; }

    public int DecisionId { get; set; }

    /// <summary><c>Students.UserId</c>; <c>null</c> = thành phần chấm cho cả nhóm.</summary>
    public int? StudentId { get; set; }

    public int ScoreComponentId { get; set; }

    /// <summary>Trung bình điểm của các thành viên ĐÃ chấm (FR-TRI-13).</summary>
    public decimal AverageScore { get; set; }

    public decimal MinScore { get; set; }

    public decimal MaxScore { get; set; }

    /// <summary>Số thành viên hội đồng đã chấm ô này — mẫu số của trung bình.</summary>
    public int ScorerCount { get; set; }

    public MilestoneDecision Decision { get; set; } = null!;
    public Student? Student { get; set; }
    public ScoreComponent ScoreComponent { get; set; } = null!;
}

/// <summary>
/// Công thức tổng hợp ma trận điểm của Council 1.2 — FR-TRI-13, SRS §3.12.3.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-13 · Quy tắc: BR-35.
/// </para>
/// <para>
/// <b>Hai bước, và chúng KHÔNG đổi chỗ được.</b> Trước tiên trung bình theo từng ô (mỗi thành
/// viên một phiếu bằng nhau), rồi mới nhân trọng số. Nhân trọng số trước nghĩa là một thành viên
/// chấm thiếu một thành phần sẽ kéo tổng của cả sinh viên xuống, trong khi đặc tả nói rõ mẫu số là
/// <i>"các thành phần CÓ điểm"</i>.
/// </para>
/// <para>
/// <b>Không có hằng số ngưỡng nào ở đây</b> (NFR-21): điểm tối đa, trọng số và điểm sàn là dữ liệu
/// của <see cref="ScoreComponent"/>, ngưỡng đạt là <c>AssessmentFrameworks.PassScoreThreshold</c>.
/// Lớp này chỉ biết cách GHÉP chúng.
/// </para>
/// </remarks>
public static class DefenseScoreFormula
{
    /// <summary>
    /// Phiên bản công thức, lưu vào <see cref="DecisionStudentOutcome.ScoreFormulaVersion"/>.
    /// </summary>
    /// <remarks>
    /// Cùng lý do với <see cref="TriangulationAlgorithm.Version"/>: một bảng điểm phải giải thích
    /// được bằng công thức đã dùng, kể cả sau khi công thức đổi.
    /// </remarks>
    public const string Version = "DEF-AGG/v1";

    /// <summary>
    /// Trung bình của một ô: trung bình điểm của các thành viên đã chấm.
    /// </summary>
    /// <remarks>
    /// Làm tròn 2 chữ số với <see cref="MidpointRounding.AwayFromZero"/> — làm tròn kiểu "banker"
    /// của .NET cho 0,125 thành 0,12, và một bảng điểm không được phép làm người đọc tự kiểm tính
    /// lại rồi thấy lệch.
    /// </remarks>
    public static decimal Average(IReadOnlyCollection<decimal> scores) =>
        scores.Count == 0 ? 0m : Math.Round(scores.Sum() / scores.Count, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Tổng điểm có trọng số: <c>Σ(trọng số × điểm) / Σ(trọng số)</c> trên các thành phần CÓ điểm.
    /// </summary>
    /// <remarks>
    /// Chia cho tổng trọng số của riêng các thành phần có điểm, không chia cho 100: nhờ vậy một
    /// bảng điểm còn thiếu thành phần vẫn cho một con số đọc được trên cùng thang, và lần kiểm
    /// <i>"đủ điểm của mọi thành viên chưa"</i> trước khi gửi duyệt mới là chỗ chặn (FR-TRI-13),
    /// chứ không phải một con số tụt xuống không giải thích được.
    /// </remarks>
    public static decimal? WeightedTotal(IReadOnlyCollection<ComponentScore> components)
    {
        var scored = components.Where(c => c.Average is not null).ToList();
        if (scored.Count == 0) return null;

        var totalWeight = scored.Sum(c => c.WeightPercent);
        if (totalWeight <= 0m) return null;

        var weighted = scored.Sum(c => c.WeightPercent * c.Average!.Value);

        return Math.Round(weighted / totalWeight, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Thành phần nào ĐANG DƯỚI điểm sàn của nó — một thành phần dưới sàn là không đạt dù tổng cao
    /// (FR-TRI-13).
    /// </summary>
    public static IReadOnlyList<string> ComponentsBelowFloor(
        IReadOnlyCollection<ComponentScore> components) =>
        components
            .Where(c => c.Average is { } average && c.PassFloor is { } floor && average < floor)
            .Select(c => c.Code)
            .ToList();

    /// <summary>
    /// Kết quả cuối của một sinh viên: <c>Pass</c> khi tổng đạt ngưỡng VÀ không thành phần nào
    /// dưới sàn; nếu không thì <c>RetakeDefense2</c> (FR-TRI-13).
    /// </summary>
    /// <param name="total">Tổng điểm có trọng số; <c>null</c> khi chưa có điểm nào.</param>
    /// <param name="passThreshold">
    /// <c>AssessmentFrameworks.PassScoreThreshold</c>. <c>null</c> nghĩa là khung chưa khai ngưỡng
    /// — khi đó KHÔNG kết luận được, và hàm trả <c>null</c> thay vì đoán.
    /// </param>
    /// <param name="componentsBelowFloor">Kết quả của <see cref="ComponentsBelowFloor"/>.</param>
    /// <remarks>
    /// Trả <c>null</c> khi thiếu dữ liệu chứ không trả <c>RetakeDefense2</c>: một khung chưa khai
    /// ngưỡng đạt là lỗi cấu hình (FR-FWK-04 chặn publish), và đoán ở đây sẽ cho cả nhóm một kết
    /// quả trượt mà không ai thấy nguyên nhân.
    /// </remarks>
    public static string? FinalResult(
        decimal? total,
        decimal? passThreshold,
        IReadOnlyCollection<string> componentsBelowFloor)
    {
        if (total is null || passThreshold is null) return null;

        return total >= passThreshold && componentsBelowFloor.Count == 0
            ? MilestoneOutcomes.Pass
            : MilestoneOutcomes.RetakeDefense2;
    }
}

/// <summary>Một thành phần điểm cùng trung bình của nó — đầu vào của <see cref="DefenseScoreFormula"/>.</summary>
/// <param name="ScoreComponentId">Khoá của thành phần.</param>
/// <param name="Code">Mã thành phần.</param>
/// <param name="WeightPercent">Trọng số.</param>
/// <param name="PassFloor">Điểm sàn; <c>null</c> khi thành phần không có sàn.</param>
/// <param name="Average">Trung bình của các thành viên đã chấm; <c>null</c> khi chưa ai chấm.</param>
public sealed record ComponentScore(
    int ScoreComponentId,
    string Code,
    decimal WeightPercent,
    decimal? PassFloor,
    decimal? Average);
