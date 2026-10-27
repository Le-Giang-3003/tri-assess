using TriAssess.Domain.Common;

namespace TriAssess.Domain.Framework;

/// <summary>
/// Một thành phần của ma trận điểm bảo vệ (Council 1.2). Khoá nghiệp vụ:
/// <see cref="FrameworkId"/> + <see cref="Code"/> — Database Design §5.5.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-FWK-01 [v1.1], FR-FWK-04, FR-TRI-13. CHỈ khung
/// <c>DefenseCommittee</c> khai thành phần điểm — khung <c>EligibilityCommittee</c> ra kết luận
/// bằng mức trần của nhận định, hai cơ chế không bao giờ trộn vào một khung.
/// </para>
/// <para>
/// ⚠ Bộ thành phần cụ thể CHƯA có văn bản nào quy định (SRS §5.3 #3), nên ở đây không có hằng số
/// seed nào: PM khai qua API và đổi được mà không cần deploy (NFR-21).
/// </para>
/// </remarks>
public class ScoreComponent : IAuditable
{
    public int Id { get; set; }

    public int FrameworkId { get; set; }

    public string Code { get; set; } = null!;

    /// <summary>Ví dụ <i>trình bày</i>, <i>demo</i>, <i>hỏi đáp</i>, <i>chất lượng tài liệu</i>.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Hướng dẫn chấm — hiện trên màn hình nhập điểm (FR-TRI-13).</summary>
    public string? Description { get; set; }

    /// <summary>Điểm tối đa của thành phần. &gt; 0.</summary>
    public decimal MaxScore { get; set; }

    /// <summary>Trọng số. Tổng các thành phần của MỘT khung phải bằng 100 (FR-FWK-01 [v1.1]).</summary>
    public decimal WeightPercent { get; set; }

    /// <summary><see cref="ScoreComponentScopes"/>.</summary>
    public string ScoreScope { get; set; } = null!;

    /// <summary>Điểm sàn; dưới sàn là không đạt dù điểm tổng cao. ≤ <see cref="MaxScore"/>.</summary>
    public decimal? PassFloor { get; set; }

    public int DisplayOrder { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public AssessmentFramework Framework { get; set; } = null!;
}

/// <summary>Một thành phần điểm được chấm ở cấp nào — Database Design §5.5.</summary>
public static class ScoreComponentScopes
{
    /// <summary>Một điểm cho cả nhóm.</summary>
    public const string Team = "Team";

    /// <summary>Điểm riêng từng sinh viên.</summary>
    public const string Individual = "Individual";

    public static readonly IReadOnlyList<string> All = [Team, Individual];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Luật của ma trận điểm — dùng chung bởi command thay bộ thành phần và lần kiểm trước publish.
/// </summary>
public static class ScoreComponentRules
{
    /// <summary>Tổng trọng số của một khung phải bằng đúng con số này (FR-FWK-01 [v1.1]).</summary>
    public const decimal TotalWeightPercent = 100m;

    /// <summary>Tổng trọng số của một tập thành phần.</summary>
    public static decimal TotalWeightOf(IEnumerable<decimal> weights) => weights.Sum();

    /// <summary>Tổng đã bằng 100 chưa — điều kiện publish của khung <c>DefenseCommittee</c>.</summary>
    public static bool IsWeightSumValid(decimal totalWeight) => totalWeight == TotalWeightPercent;
}
