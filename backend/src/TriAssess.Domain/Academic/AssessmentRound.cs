using TriAssess.Domain.Common;
using TriAssess.Domain.Framework;

namespace TriAssess.Domain.Academic;

/// <summary>
/// Một mốc đánh giá của một kỳ. Khoá nghiệp vụ: <see cref="TermId"/> + <see cref="Sequence"/> —
/// Database Design §3.6.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="MilestoneType"/> nói mốc <b>đánh giá cái gì</b>; <see cref="OutcomeMode"/> nói mốc
/// <b>ra kết quả bằng cách nào</b> (SRS §5.5.1). Handler đọc <see cref="OutcomeMode"/> và
/// <b>không</b> rẽ nhánh theo <see cref="MilestoneType"/> — nhờ vậy thêm một loại mốc mới là thêm
/// dữ liệu, không phải sửa code (NFR-21).
/// </para>
/// <para>
/// Phục vụ: FR-ACD-04 (cấu hình), FR-ACD-08 (vòng đời), FR-ACD-09 (clone), BR-04, BR-12, BR-27.
/// </para>
/// </remarks>
public class AssessmentRound : IAuditable
{
    public int Id { get; set; }

    public int TermId { get; set; }

    /// <summary><see cref="MilestoneTypes"/> — 5 giá trị.</summary>
    public string MilestoneType { get; set; } = null!;

    /// <summary><see cref="OutcomeModes"/>.</summary>
    public string OutcomeMode { get; set; } = null!;

    public string Name { get; set; } = null!;

    /// <summary>Thứ tự trong chuỗi mốc của kỳ. Khoá nghiệp vụ cùng <see cref="TermId"/>.</summary>
    public int Sequence { get; set; }

    /// <summary>
    /// Khung đánh giá đã <c>Published</c>, cùng <see cref="MilestoneType"/>. <c>null</c> KHI VÀ
    /// CHỈ KHI mốc là <see cref="MilestoneTypes.SecondDefense"/> — mốc đó không khai tiêu chí
    /// riêng mà kế thừa từ <see cref="SourceRoundId"/> (SRS §5.5.1, FR-ACD-08).
    /// </summary>
    public int? FrameworkId { get; set; }

    /// <summary>
    /// Chỉ mốc <see cref="MilestoneTypes.SecondDefense"/>: mốc nguồn mặc định, phải CÙNG KỲ.
    /// Clone kỳ thì giá trị này được ánh xạ lại sang mốc tương ứng của kỳ đích (FR-ACD-09).
    /// </summary>
    public int? SourceRoundId { get; set; }

    /// <summary>
    /// Hạn chung đăng ký slot (BR-04). <c>null</c> được vì clone kỳ để trống mọi cột thời gian
    /// (FR-ACD-09); nhưng BẮT BUỘC có trước khi chuyển <c>Draft → SlotRegistration</c> (FR-ACD-08).
    /// </summary>
    public DateTime? SlotRegistrationDeadline { get; set; }

    /// <summary><c>LockAt</c> = 00:00 (UTC+7) ngày review trừ giá trị này (BR-18).</summary>
    public int FinalizeCutoffHours { get; set; }

    /// <summary>Số slot ĐÚNG BẰNG mà mỗi nhóm phải chọn (BR-04).</summary>
    public int RequiredTeamSlots { get; set; } = AcademicDefaults.RequiredTeamSlots;

    /// <summary>Số nhóm một hội đồng chấm trong một slot (BR-11).</summary>
    public int TeamsPerCouncilSlot { get; set; } = AcademicDefaults.TeamsPerCouncilSlot;

    /// <summary>Trần khối lượng khi xếp lịch (ràng buộc H8). <c>null</c> = không giới hạn.</summary>
    public int? MaxSessionsPerLecturer { get; set; }

    /// <summary><see cref="ReviewerPolicies"/> — chỉ áp cho vai <c>Reviewer</c> (BR-12).</summary>
    public string ReviewerPolicy { get; set; } = ReviewerPolicies.Free;

    /// <summary>Hạn công bố quyết định sau buổi (BR-29).</summary>
    public int DecisionPublishHours { get; set; } = AcademicDefaults.DecisionPublishHours;

    /// <summary><see cref="RoundStatuses"/>. Chủ sở hữu chuyển trạng thái: FR-ACD-08.</summary>
    public string Status { get; set; } = RoundStatuses.Draft;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Term Term { get; set; } = null!;
    public AssessmentFramework? Framework { get; set; }
    public AssessmentRound? SourceRound { get; set; }

    public ICollection<RoundCouncilRole> CouncilRoles { get; set; } = new List<RoundCouncilRole>();

    public ICollection<RoundRequiredArtifactType> RequiredArtifactTypes { get; set; } =
        new List<RoundRequiredArtifactType>();

    /// <summary>
    /// Mốc <c>Closed</c> là CHỈ ĐỌC (FR-ACD-08); cấu hình chỉ sửa được khi còn <c>Draft</c> hoặc
    /// <c>SlotRegistration</c> (FR-ACD-04).
    /// </summary>
    public bool IsConfigurable => Status is RoundStatuses.Draft or RoundStatuses.SlotRegistration;

    /// <summary>Mốc <see cref="MilestoneTypes.SecondDefense"/> dùng khung của mốc nguồn.</summary>
    public bool InheritsFrameworkFromSourceRound => MilestoneType == MilestoneTypes.SecondDefense;
}

/// <summary>
/// Năm loại mốc — Database Design §3.6, SRS §5.5.1. <b>Không</b> rẽ nhánh nghiệp vụ theo giá trị ở
/// đây: thứ quyết định cách ra kết quả là <see cref="OutcomeModes"/>.
/// </summary>
public static class MilestoneTypes
{
    /// <summary>Review 1.</summary>
    public const string ScopeReview = "ScopeReview";

    /// <summary>Review 2.</summary>
    public const string DesignReview = "DesignReview";

    /// <summary>Council 1.1.</summary>
    public const string EligibilityCommittee = "EligibilityCommittee";

    /// <summary>Council 1.2.</summary>
    public const string DefenseCommittee = "DefenseCommittee";

    /// <summary>Council 2 — không có khung riêng, kế thừa từ mốc nguồn.</summary>
    public const string SecondDefense = "SecondDefense";

    public static readonly IReadOnlyList<string> All =
        [ScopeReview, DesignReview, EligibilityCommittee, DefenseCommittee, SecondDefense];

    /// <summary>Bốn loại mốc mà một khung đánh giá được khai cho (Database Design §5.1).</summary>
    public static readonly IReadOnlyList<string> WithOwnFramework =
        [ScopeReview, DesignReview, EligibilityCommittee, DefenseCommittee];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Cách một mốc ra kết quả — Database Design §3.6.</summary>
public static class OutcomeModes
{
    /// <summary>Không ra kết luận đạt/không đạt (Review 1, Review 2).</summary>
    public const string None = "None";

    /// <summary>Mức trần theo nhận định (Council 1.1).</summary>
    public const string ClaimCeiling = "ClaimCeiling";

    /// <summary>Ma trận điểm (Council 1.2, Council 2).</summary>
    public const string ScoreMatrix = "ScoreMatrix";

    public static readonly IReadOnlyList<string> All = [None, ClaimCeiling, ScoreMatrix];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Tính liên tục của phản biện giữa các mốc (BR-12). Chỉ áp cho vai <c>Reviewer</c>.</summary>
public static class ReviewerPolicies
{
    /// <summary>Ai cũng được.</summary>
    public const string Free = "Free";

    /// <summary>Giữ ít nhất một phản biện của mốc trước.</summary>
    public const string KeepAtLeastOne = "KeepAtLeastOne";

    /// <summary>Phải là người mới hoàn toàn.</summary>
    public const string AllNew = "AllNew";

    public static readonly IReadOnlyList<string> All = [Free, KeepAtLeastOne, AllNew];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Ba vai trong hội đồng của một mốc — Database Design §3.7.</summary>
public static class CouncilRoles
{
    public const string Chair = "Chair";
    public const string Reviewer = "Reviewer";
    public const string Secretary = "Secretary";

    public static readonly IReadOnlyList<string> All = [Chair, Reviewer, Secretary];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
