using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Observations;

/// <summary>
/// Bảy phần OGA và trọng số của MỘT KỲ, chép từ syllabus hành dụng. Khoá nghiệp vụ:
/// <see cref="TermId"/> + <see cref="ReportNo"/> — Database Design §8.4.
/// </summary>
/// <remarks>
/// <para>
/// Chủ sở hữu: <b>Program Manager</b> (SRS 1.1 — phiếu v1.1 §3.2c giao Admin chỉ phần vận hành kỹ
/// thuật). Phục vụ: FR-ACD-07, BR-36.
/// </para>
/// <para>
/// Trọng số nằm Ở ĐÂY, theo từng kỳ, chứ không trong code: syllabus đổi thì PM sửa dữ liệu của kỳ
/// mới và kỳ cũ giữ nguyên con số đã dùng để chấm (NFR-21). <see cref="OgaSyllabus"/> chỉ là giá
/// trị SEED lúc tạo kỳ.
/// </para>
/// </remarks>
public class OgaComponent : IAuditable
{
    public int Id { get; set; }

    public int TermId { get; set; }

    /// <summary>1–7.</summary>
    public byte ReportNo { get; set; }

    /// <summary>Ví dụ <i>Software Design (Report 4)</i>.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Tổng theo kỳ phải bằng 100 (FR-ACD-07).</summary>
    public decimal WeightPercent { get; set; }

    /// <summary>Syllabus: <i>"require grade ≥ 2 for each part"</i>.</summary>
    public decimal MinPartScore { get; set; } = OgaSyllabus.DefaultMinPartScore;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Term Term { get; set; } = null!;
}

/// <summary>
/// Điểm quá trình (OGA) của từng sinh viên cho từng báo cáo, GVHD nhập. Khoá nghiệp vụ:
/// <see cref="TeamId"/> + <see cref="StudentId"/> + <see cref="ReportNo"/> — Database Design §8.5.
/// </summary>
/// <remarks>
/// <b>Bảng này thuộc module OBS và ở đây chỉ có phần thân, không có endpoint nào.</b> Nó được tạo
/// cùng ACD vì FR-ACD-07 yêu cầu <i>"khoá lại khi kỳ đã có điểm OGA đầu tiên"</i> — không có bảng
/// này thì tiêu chí chấp nhận đó không hiện thực được và cũng không test được. FR-OBS-03 (nhập
/// điểm) đến cùng module OBS.
/// </remarks>
public class OgaScore : IAuditable
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    /// <summary><c>Students.UserId</c>.</summary>
    public int StudentId { get; set; }

    /// <summary>1–7.</summary>
    public byte ReportNo { get; set; }

    /// <summary>Thang 0–10.</summary>
    public decimal Score { get; set; }

    /// <summary><c>Lecturers.UserId</c> — phải là một GVHD của nhóm (FR-OBS-03).</summary>
    public int EnteredByLecturerId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public Student Student { get; set; } = null!;
    public Lecturer EnteredByLecturer { get; set; } = null!;
}

/// <summary>
/// Bộ phần OGA của syllabus SEP490 (ID 14085) — giá trị SEED khi tạo một kỳ (FR-ACD-07) và cách
/// tính OGA hiện tại (BR-36).
/// </summary>
/// <remarks>
/// <para>
/// Đây KHÔNG phải ngưỡng hard-code mà NFR-21 cấm: giá trị sống của một kỳ nằm ở
/// <see cref="OgaComponent"/> và PM sửa được qua API. Hằng số ở đây chỉ trả lời câu
/// <i>"kỳ mới khởi tạo bằng gì"</i>, đúng như tiêu chí <i>"Seed từ syllabus"</i>.
/// </para>
/// <para>
/// Bảng trọng số trong file syllabus có LỖI ĐÁNH MÁY: hai dòng cùng ghi <i>"Report 6"</i>
/// (Testing 18% và User Guides 4%). Dòng 18% là <b>Report 5</b> — Database Design §8.4 đã chốt
/// cách đọc này và tổng vẫn đúng 100.
/// </para>
/// </remarks>
public static class OgaSyllabus
{
    /// <summary>Syllabus: điểm mỗi phần phải ≥ 2.</summary>
    public const decimal DefaultMinPartScore = 2m;

    /// <summary>Tổng trọng số của một kỳ phải bằng đúng con số này (FR-ACD-07).</summary>
    public const decimal TotalWeightPercent = 100m;

    /// <summary>Số báo cáo nhỏ nhất và lớn nhất.</summary>
    public const byte MinReportNo = 1;

    public const byte MaxReportNo = 7;

    /// <summary>Bảy phần theo syllabus ID 14085, tổng trọng số 100.</summary>
    public static readonly IReadOnlyList<OgaComponentSeed> Seed =
    [
        new(1, "Project Introduction (Report 1)", 4m),
        new(2, "Project Management Plan (Report 2)", 8m),
        new(3, "Software Requirement (Report 3)", 16m),
        new(4, "Software Design (Report 4)", 18m),
        new(5, "Testing (Report 5)", 18m),
        new(6, "User Guides (Report 6)", 4m),
        new(7, "Implementation (Report 7)", 32m),
    ];

    /// <summary>
    /// OGA hiện tại của một sinh viên: trung bình CÓ TRỌNG SỐ trên các phần ĐÃ CHẤM (BR-36) —
    /// Σ(trọng số × điểm) / Σ(trọng số). Chưa chấm phần nào thì <c>null</c>, chứ không phải 0:
    /// "chưa có điểm" và "điểm 0" là hai việc khác nhau.
    /// </summary>
    /// <param name="scoredParts">Các cặp (trọng số, điểm) của những phần đã có điểm.</param>
    public static decimal? WeightedAverage(IEnumerable<(decimal WeightPercent, decimal Score)> scoredParts)
    {
        decimal weightSum = 0;
        decimal weighted = 0;

        foreach (var (weight, score) in scoredParts)
        {
            weightSum += weight;
            weighted += weight * score;
        }

        return weightSum == 0 ? null : weighted / weightSum;
    }

    /// <summary>
    /// Các phần ĐÃ CHẤM mà điểm dưới điểm sàn của chính phần đó, theo thứ tự báo cáo.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Một hàm cho hai chỗ: cảnh báo <i>"phần dưới điểm sàn"</i> khi GVHD nhập điểm (FR-OBS-03)
    /// và nhận định <c>A3</c> <c>oga.min_part_score_met</c> (FR-OBS-09). Hai chỗ đó phải trả lời
    /// giống nhau, nếu không thì GVHD thấy xanh trong khi job xét điều kiện thấy đỏ.
    /// </para>
    /// <para>
    /// Điểm sàn đi theo TỪNG PHẦN chứ không phải một con số chung, vì
    /// <see cref="OgaComponent.MinPartScore"/> là dữ liệu PM cấu hình cho kỳ (NFR-21) và không có
    /// gì bảo đảm bảy phần dùng cùng một mức.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<byte> PartsBelowMinimum(
        IEnumerable<(byte ReportNo, decimal Score, decimal MinPartScore)> scoredParts) =>
        scoredParts
            .Where(p => p.Score < p.MinPartScore)
            .Select(p => p.ReportNo)
            .Distinct()
            .Order()
            .ToList();
}

/// <summary>Một phần OGA trong bộ seed của syllabus.</summary>
/// <param name="ReportNo">1–7.</param>
/// <param name="Name">Tên phần theo syllabus.</param>
/// <param name="WeightPercent">Trọng số, tổng bảy phần bằng 100.</param>
public sealed record OgaComponentSeed(byte ReportNo, string Name, decimal WeightPercent);
