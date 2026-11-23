using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Framework;

/// <summary>
/// Một khung đánh giá: PHIÊN BẢN BẤT BIẾN của bộ nhận định cho một loại mốc. Khoá nghiệp vụ:
/// <see cref="Code"/> + <see cref="Version"/> — Database Design §5.1.
/// </summary>
/// <remarks>
/// <para>
/// Bảng này được tạo SỚM, cùng migration của module ACD, vì <c>AssessmentRounds.FrameworkId</c>
/// là khoá ngoại trỏ tới nó: không có bảng này thì FR-ACD-04 không ràng buộc được <i>"khung phải
/// <c>Published</c> và cùng <c>MilestoneType</c>"</i>, và FR-ACD-09 không chọn được phiên bản
/// khung cho chuỗi mốc mới. Bốn bảng còn lại của FWK đến cùng module FWK.
/// </para>
/// <para>
/// Phục vụ: FR-FWK-01, 04, 05, 07, BR-21 — khung đã <c>Published</c> là CHỈ ĐỌC, và mốc giữ nguyên
/// phiên bản đã cấu hình. Nhờ BR-21 mà kết quả của kỳ trước vẫn giải thích được sau khi kỳ sau đã
/// đổi ngưỡng.
/// </para>
/// </remarks>
public class AssessmentFramework : IAuditable
{
    public int Id { get; set; }

    /// <summary>Ví dụ <c>SE-COMMITTEE-1.1</c>.</summary>
    public string Code { get; set; } = null!;

    /// <summary>≥ 1. Phiên bản mới = sao chép sâu, <c>Version + 1</c> (FR-FWK-05).</summary>
    public int Version { get; set; }

    /// <summary>
    /// Bốn loại mốc, KHÔNG có <c>SecondDefense</c>: mốc Council 2 kế thừa tiêu chí từ mốc nguồn
    /// (SRS §5.5.1). Xem <c>MilestoneTypes.WithOwnFramework</c>.
    /// </summary>
    public string MilestoneType { get; set; } = null!;

    public string Name { get; set; } = null!;

    /// <summary>Ví dụ <i>Syllabus SEP490 ID 14085, hướng dẫn v1.3</i>.</summary>
    public string? SourceDocument { get; set; }

    /// <summary>Phiên bản mà nó thay thế — chuỗi kế thừa mà FR-FWK-07 hiển thị.</summary>
    public int? SupersedesFrameworkId { get; set; }

    /// <summary>Ngưỡng điểm tổng để <c>Pass</c>; CHỈ khung <c>DefenseCommittee</c>.</summary>
    public decimal? PassScoreThreshold { get; set; }

    /// <summary><see cref="FrameworkStatuses"/>.</summary>
    public string Status { get; set; } = FrameworkStatuses.Draft;

    public DateTime? PublishedAt { get; set; }

    /// <summary>FR-FWK-07 liệt kê người publish của từng phiên bản.</summary>
    public int? PublishedByUserId { get; set; }

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public AssessmentFramework? SupersedesFramework { get; set; }

    /// <summary>Bộ nhận định của khung (FR-FWK-01).</summary>
    public ICollection<ClaimDefinition> Claims { get; set; } = new List<ClaimDefinition>();

    /// <summary>Ma trận điểm — CHỈ khung <c>DefenseCommittee</c> có (FR-FWK-01 [v1.1]).</summary>
    public ICollection<ScoreComponent> ScoreComponents { get; set; } = new List<ScoreComponent>();

    /// <summary>Chỉ khung đã <c>Published</c> mới được gán cho một mốc (FR-ACD-04, BR-21).</summary>
    public bool IsPublished => Status == FrameworkStatuses.Published;

    /// <summary>
    /// Khung còn sửa được không. BR-21 làm <c>Published</c> và <c>Archived</c> thành CHỈ ĐỌC:
    /// kết quả của kỳ trước phải giải thích được bằng đúng bộ ngưỡng đã dùng, nên sửa tại chỗ
    /// là viết lại lịch sử. Muốn đổi thì tạo phiên bản mới (FR-FWK-05).
    /// </summary>
    public bool IsEditable => Status == FrameworkStatuses.Draft;

    /// <summary>
    /// Khung này khai mức trần được không. FR-FWK-04: mức trần CHỈ có ở khung
    /// <c>EligibilityCommittee</c> — mốc Review không ra kết luận (<c>OutcomeMode = None</c>) nên
    /// mức trần ở đó là dữ liệu không ai đọc, và Council 1.2 ra kết quả bằng ma trận điểm.
    /// </summary>
    public bool AllowsClaimCeilings => MilestoneType == MilestoneTypes.EligibilityCommittee;

    /// <summary>
    /// Khung này khai <see cref="ScoreComponent"/> được không — CHỈ <c>DefenseCommittee</c>
    /// (FR-FWK-01 [v1.1]).
    /// </summary>
    public bool AllowsScoreComponents => MilestoneType == MilestoneTypes.DefenseCommittee;
}

/// <summary>Ba trạng thái của một khung — Database Design §5.1.</summary>
public static class FrameworkStatuses
{
    /// <summary>Còn sửa được.</summary>
    public const string Draft = "Draft";

    /// <summary>CHỈ ĐỌC (BR-21). Chỉ trạng thái này được gán cho một mốc.</summary>
    public const string Published = "Published";

    /// <summary>Không dùng cho mốc mới nữa, nhưng quyết định cũ vẫn trỏ về được.</summary>
    public const string Archived = "Archived";

    public static readonly IReadOnlyList<string> All = [Draft, Published, Archived];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
