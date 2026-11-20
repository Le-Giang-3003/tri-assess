using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Triangulation;

/// <summary>
/// Một hạng mục trượt được mang sang Council 2. Khoá nghiệp vụ: <see cref="TargetRoundId"/> +
/// <see cref="TeamId"/> + <see cref="StudentId"/> + <see cref="ItemCode"/> — Report 4 §2.3
/// bảng 64.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-14 · Quy tắc: BR-19 (bộ minh chứng đã niêm phong KHÔNG mở lại) · BR-23.
/// </para>
/// <para>
/// <b>Council 2 không có tiêu chí riêng.</b> Nó đánh giá lại ĐÚNG các hạng mục đã trượt, theo khung
/// của mốc nguồn — đọc qua <see cref="SourceDecisionId"/> → <c>MilestoneDecisions.FrameworkId</c>.
/// Vì vậy bảng này lưu <see cref="ItemCode"/> (mã nhận định hoặc mã thành phần điểm) chứ không lưu
/// khoá ngoại: khung nguồn có thể đã <c>Archived</c>, và một mã là thứ còn đọc được khi khung đã
/// đóng.
/// </para>
/// <para>
/// <b>Chuỗi minh chứng được giữ nguyên, không chép.</b> Hồ sơ Council 2 đọc lại bộ minh chứng đã
/// niêm phong của mốc nguồn qua <see cref="SourceDecisionId"/>; niêm phong cũ không bao giờ được
/// mở (BR-19). Chép tài liệu sang một bộ mới nghĩa là có hai bản cho cùng một thứ, và không ai
/// biết hội đồng đã đọc bản nào.
/// </para>
/// <para>
/// <see cref="StudentId"/> là <c>null</c> cho hạng mục của CẢ NHÓM — cùng quy ước với
/// <c>ClaimObservations</c> và <see cref="DefenseScore"/>.
/// </para>
/// </remarks>
public class MilestoneCarryOver : IAuditable
{
    public int Id { get; set; }

    /// <summary>Mốc Council 2 nhận hạng mục này.</summary>
    public int TargetRoundId { get; set; }

    public int TeamId { get; set; }

    /// <summary><c>Students.UserId</c>; <c>null</c> = hạng mục của CẢ NHÓM.</summary>
    public int? StudentId { get; set; }

    /// <summary><see cref="CarryOverItemKinds"/>.</summary>
    public string ItemKind { get; set; } = null!;

    /// <summary>Mã nhận định (<c>TC3</c>) hoặc mã thành phần điểm (<c>DEMO</c>) — xem ghi chú của lớp.</summary>
    public string ItemCode { get; set; } = null!;

    /// <summary>Vì sao hạng mục này phải làm lại, viết cho người đọc.</summary>
    public string Reason { get; set; } = null!;

    /// <summary><see cref="CarryOverStatuses"/>.</summary>
    public string Status { get; set; } = CarryOverStatuses.Pending;

    /// <summary>
    /// Quyết định ĐÃ CÔNG BỐ làm nguồn (FR-TRI-14): Council 1.1 kết luận <c>RetakeDefense2</c>,
    /// hoặc Council 1.2 cho kết quả <c>RetakeDefense2</c>.
    /// </summary>
    public int SourceDecisionId { get; set; }

    /// <summary>Quyết định của Council 2 đã xử lý hạng mục này; <c>null</c> khi chưa xử lý.</summary>
    public int? ResolvedByDecisionId { get; set; }

    /// <summary><c>Users.Id</c> của Program Manager đã chuyển (FR-TRI-14).</summary>
    public int CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public AssessmentRound TargetRound { get; set; } = null!;
    public Team Team { get; set; } = null!;
    public Student? Student { get; set; }
    public MilestoneDecision SourceDecision { get; set; } = null!;
    public MilestoneDecision? ResolvedByDecision { get; set; }
    public User CreatedByUser { get; set; } = null!;

    /// <summary>Hạng mục chưa được xếp lịch ở Council 2.</summary>
    public bool IsPending => Status == CarryOverStatuses.Pending;

    /// <summary>Hạng mục đã khép — không xếp lịch lại và không chuyển lần nữa.</summary>
    public bool IsClosed => Status is CarryOverStatuses.Resolved or CarryOverStatuses.Failed;
}

/// <summary>Hai loại hạng mục mang sang — Report 4 §2.3 bảng 64, FR-TRI-14.</summary>
/// <remarks>
/// Hai loại vì hai mốc nguồn ra kết quả bằng hai cơ chế khác nhau: Council 1.1 bằng mức trần của
/// <i>nhận định</i>, Council 1.2 bằng <i>thành phần điểm</i>. Gộp chúng vào một loại nghĩa là mã
/// hạng mục không còn tra được về đâu.
/// </remarks>
public static class CarryOverItemKinds
{
    /// <summary>Một nhận định đã trượt ở Council 1.1.</summary>
    public const string Claim = "Claim";

    /// <summary>Một thành phần điểm dưới sàn ở Council 1.2.</summary>
    public const string ScoreComponent = "ScoreComponent";

    public static readonly IReadOnlyList<string> All = [Claim, ScoreComponent];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Bốn trạng thái của một hạng mục mang sang — Report 4 §2.3 bảng 64, SRS §3.12.4.
/// </summary>
/// <remarks>
/// Chủ sở hữu chuyển trạng thái: <b>FR-TRI-14</b> tạo ở <see cref="Pending"/> và đặt
/// <see cref="Scheduled"/> khi nhóm đã có lượt ở mốc đích; <b>FR-TRI-09</b> đặt
/// <see cref="Resolved"/> hoặc <see cref="Failed"/> khi quyết định của Council 2 được công bố.
/// </remarks>
public static class CarryOverStatuses
{
    /// <summary>Đã chuyển, nhóm chưa có lượt ở mốc đích.</summary>
    public const string Pending = "Pending";

    /// <summary>Nhóm đã có lượt review ở mốc Council 2.</summary>
    public const string Scheduled = "Scheduled";

    /// <summary>Council 2 đã kết luận đạt cho hạng mục này.</summary>
    public const string Resolved = "Resolved";

    /// <summary>Council 2 vẫn kết luận không đạt.</summary>
    public const string Failed = "Failed";

    public static readonly IReadOnlyList<string> All = [Pending, Scheduled, Resolved, Failed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Lý do một nhóm hoặc một sinh viên thành ứng viên của Council 2 — bộ lọc của
/// <c>GET /rounds/{id}/carry-over-candidates</c> (FR-TRI-14).
/// </summary>
/// <remarks>
/// Là một danh mục đóng chứ không phải chuỗi tự do, vì FR-TRI-14 yêu cầu PM <i>lọc theo lý do</i>.
/// ⚠ Nguồn thứ ba — <i>theo dõi hạn sửa thất bại</i> (FR-TRI-10 cho <c>Failed</c>) — còn chờ GVHD
/// chốt (Report 3 §5.4 #7), nên nó có mã riêng ở đây để khi chốt thì chỉ phần đọc dữ liệu đổi.
/// </remarks>
public static class CarryOverReasons
{
    /// <summary>Council 1.1 công bố kết luận <c>RetakeDefense2</c>.</summary>
    public const string EligibilityRetake = "EligibilityRetake";

    /// <summary>Council 1.2 cho kết quả <c>RetakeDefense2</c> theo ma trận điểm.</summary>
    public const string DefenseRetake = "DefenseRetake";

    /// <summary>⚠ Theo dõi hạn sửa thất bại (BR-30) — chờ GVHD chốt, Report 3 §5.4 #7.</summary>
    public const string FailedRevisionFollowUp = "FailedRevisionFollowUp";

    public static readonly IReadOnlyList<string> All =
        [EligibilityRetake, DefenseRetake, FailedRevisionFollowUp];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
