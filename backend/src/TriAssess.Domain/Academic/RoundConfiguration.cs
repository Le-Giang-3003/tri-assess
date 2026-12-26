using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Academic;

/// <summary>
/// Thành phần hội đồng của một mốc — hiện thực <i>"hội đồng động"</i> mà Review 1 yêu cầu.
/// Khoá nghiệp vụ: <see cref="RoundId"/> + <see cref="CouncilRole"/> — Database Design §3.7.
/// </summary>
/// <remarks>
/// Phục vụ: FR-ACD-04, FR-SCH-05, FR-SCH-13, BR-09. Chính bảng này làm cho "3 phản biện ở Council 1.1"
/// và "1 Chair + 1 Secretary + 3 Reviewer ở Council 1.2" là DỮ LIỆU, không phải hai nhánh <c>if</c>
/// trong code (NFR-21).
/// </remarks>
public class RoundCouncilRole
{
    public int RoundId { get; set; }

    /// <summary><see cref="CouncilRoles"/>.</summary>
    public string CouncilRole { get; set; } = null!;

    /// <summary>Số thành viên của vai này, ≥ 1. Ví dụ 2 phản biện.</summary>
    public int MemberCount { get; set; }

    public AssessmentRound Round { get; set; } = null!;
}

/// <summary>
/// Tài liệu BẮT BUỘC của một mốc. Khoá nghiệp vụ: <see cref="RoundId"/> +
/// <see cref="ArtifactTypeCode"/> — Database Design §3.8.
/// </summary>
/// <remarks>
/// Phiếu v1.1: <i>"each milestone declares its type, order, required documents, council roles,
/// deadlines and one version of the assessment framework"</i>.
/// <para>
/// Phục vụ: FR-ACD-04, FR-ACD-09, FR-EVD-04, FR-EVD-05. Thiếu tag nào ở <c>LockAt</c> thì
/// <c>Submissions.IsIncomplete = 1</c> — niêm phong KHÔNG bị chặn vì thiếu tài liệu (NFR-10).
/// </para>
/// </remarks>
public class RoundRequiredArtifactType
{
    public int RoundId { get; set; }

    /// <summary>Tag tài liệu; chỉ chọn được tag đang <c>IsActive = 1</c> lúc cấu hình.</summary>
    public string ArtifactTypeCode { get; set; } = null!;

    public AssessmentRound Round { get; set; } = null!;
    public ArtifactType ArtifactType { get; set; } = null!;
}

/// <summary>
/// Một lần clone chuỗi mốc từ kỳ trước. Khoá nghiệp vụ: <see cref="TargetTermId"/> —
/// Database Design §3.9.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-ACD-09, NFR-21. Kỳ đích phải CHƯA CÓ MỐC NÀO, nên mỗi kỳ được clone vào tối đa một
/// lần — đó là lý do <see cref="TargetTermId"/> là unique, và là cách rẻ nhất để ràng buộc
/// database tự chặn hai lần clone song song thay vì phải kiểm trong code (CLAUDE.md §2.5).
/// </para>
/// <para>
/// FR-ACD-09 là điều kiện tiên quyết của mục tiêu thứ hai của đề tài: dựng chuỗi mốc kỳ sau mà
/// KHÔNG sửa code, không redeploy.
/// </para>
/// </remarks>
public class TermClone
{
    public int Id { get; set; }

    public int SourceTermId { get; set; }

    /// <summary>UNIQUE — kỳ đích chỉ được clone vào một lần.</summary>
    public int TargetTermId { get; set; }

    /// <summary><see cref="FrameworkStrategies"/>.</summary>
    public string FrameworkStrategy { get; set; } = null!;

    /// <summary>JSON: danh sách id mốc đã tạo, để truy lại một lần clone đã sinh ra những gì.</summary>
    public string CreatedRoundIds { get; set; } = null!;

    public int ClonedByUserId { get; set; }
    public DateTime ClonedAt { get; set; }

    public Term SourceTerm { get; set; } = null!;
    public Term TargetTerm { get; set; } = null!;
    public User ClonedByUser { get; set; } = null!;
}

/// <summary>PM chọn khung nào cho chuỗi mốc mới — FR-ACD-09, Database Design §3.9.</summary>
public static class FrameworkStrategies
{
    /// <summary>Giữ ĐÚNG phiên bản khung mà kỳ nguồn đang trỏ tới.</summary>
    public const string KeepVersion = "KeepVersion";

    /// <summary>
    /// Trỏ sang phiên bản MỚI NHẤT đã <c>Published</c> cùng <c>MilestoneType</c>. Không bao giờ
    /// trỏ sang khung còn <c>Draft</c>.
    /// </summary>
    public const string LatestPublished = "LatestPublished";

    public static readonly IReadOnlyList<string> All = [KeepVersion, LatestPublished];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
