using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Evidence;

/// <summary>
/// Bộ minh chứng của một nhóm cho một mốc — ĐÚNG MỘT mỗi nhóm mỗi mốc. Khoá nghiệp vụ:
/// <see cref="TeamId"/> + <see cref="RoundId"/> — Database Design §7.2.
/// </summary>
/// <remarks>
/// <para>
/// <b>Bảng này thuộc module EVD và được tạo cùng SCH</b>, vì <see cref="LockAt"/> là tiêu chí chấp
/// nhận của FR-SCH-06 (<i>"áp dụng thì tính LockAt"</i>), FR-SCH-07 và FR-SCH-12 (<i>"chuyển nhóm
/// thì tính lại LockAt"</i>). Không có bảng này thì ba tiêu chí đó không hiện thực được và cũng
/// không test được. Các endpoint tải tài liệu, finalize và niêm phong đến cùng module EVD
/// (FR-EVD-01…08).
/// </para>
/// <para>
/// Phục vụ: FR-EVD-01, 04, 05, 08, FR-SCH-06, 07, 12, BR-18, BR-19.
/// </para>
/// <para>
/// <b>BR-19 là bất biến quan trọng nhất của bảng này</b>: bản đã <see cref="SubmissionStatuses.Sealed"/>
/// KHÔNG BAO GIỜ đổi, kể cả khi lượt review bị xếp lại sang slot muộn hơn và <see cref="LockAt"/>
/// mới lẽ ra muộn hơn. Nhóm vẫn được chấm trên bản đã niêm phong — nếu không, hội đồng và công cụ
/// sẽ nhìn hai bộ tài liệu khác nhau.
/// </para>
/// </remarks>
public class Submission : IAuditable, IVersioned
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    public int RoundId { get; set; }

    /// <summary><see cref="SubmissionStatuses"/>.</summary>
    public string Status { get; set; } = SubmissionStatuses.Draft;

    /// <summary>Niêm phong từ <c>Draft</c> bởi job vì leader chưa finalize (FR-EVD-05).</summary>
    public bool IsAutoFinalized { get; set; }

    /// <summary>
    /// Niêm phong khi thiếu tag bắt buộc hoặc chưa nộp gì (FR-EVD-05 [v1.1]). <b>Không phải một
    /// trạng thái</b>: nhóm VẪN giữ lượt review, chỉ các nhận định về nộp tài liệu nhận quan sát
    /// Industry không đạt.
    /// </summary>
    public bool IsIncomplete { get; set; }

    /// <summary>
    /// 00:00 giờ địa phương ngày review trừ <c>FinalizeCutoffHours</c> (BR-18). Tính khi lịch được
    /// áp dụng (FR-SCH-06) và tính lại khi lượt bị xếp lại (FR-SCH-07, FR-SCH-12).
    /// </summary>
    public DateTime? LockAt { get; set; }

    /// <summary>Lần finalize còn hiệu lực; xoá khi huỷ finalize (FR-EVD-08).</summary>
    public DateTime? FinalizedAt { get; set; }

    /// <summary><c>Students.UserId</c> của leader đã finalize.</summary>
    public int? FinalizedByStudentId { get; set; }

    public DateTime? SealedAt { get; set; }

    /// <summary>
    /// HEAD của nhánh mặc định, chụp TẠI LÚC NIÊM PHONG (BR-18). <c>null</c> nếu GitHub lỗi — lỗi
    /// GitHub KHÔNG chặn niêm phong (NFR-10, FR-EVD-05).
    /// </summary>
    public string? CommitSha { get; set; }

    public string? Note { get; set; }

    /// <summary>
    /// Concurrency token. Chặn tranh chấp giữa ba đường cùng ghi vào một dòng: tải tài liệu, huỷ
    /// finalize, và job niêm phong.
    /// </summary>
    public int RowVersion { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public AssessmentRound Round { get; set; } = null!;
    public Student? FinalizedByStudent { get; set; }

    /// <summary>Các phiên bản tài liệu đã tải lên; chỉ THÊM, không sửa (FR-EVD-01).</summary>
    public ICollection<SubmissionArtifact> Artifacts { get; set; } = new List<SubmissionArtifact>();

    /// <summary>Đã niêm phong — CHỈ ĐỌC với mọi đường ghi (BR-19).</summary>
    public bool IsSealed => Status == SubmissionStatuses.Sealed;

    /// <summary>Còn tải tài liệu lên được không: đang <c>Draft</c> và chưa tới <see cref="LockAt"/>.</summary>
    public bool AcceptsUploadsAt(DateTime utcNow) =>
        Status == SubmissionStatuses.Draft && (LockAt is null || utcNow < LockAt);
}

/// <summary>Ba trạng thái của một bộ minh chứng — Database Design §7.2, SRS §3.1.5.</summary>
/// <remarks>
/// Chủ sở hữu chuyển trạng thái: FR-EVD-04 (<c>Draft → Finalized</c>), FR-EVD-08 (quay lui),
/// FR-EVD-05 (<c>→ Sealed</c>, job nền).
/// </remarks>
public static class SubmissionStatuses
{
    /// <summary>Nhóm còn tải tài liệu lên được.</summary>
    public const string Draft = "Draft";

    /// <summary>Leader đã chốt danh sách tài liệu; commit CHƯA được lấy (BR-18).</summary>
    public const string Finalized = "Finalized";

    /// <summary>Job đã niêm phong tại <c>LockAt</c>. KHÔNG BAO GIỜ đổi nữa (BR-19).</summary>
    public const string Sealed = "Sealed";

    public static readonly IReadOnlyList<string> All = [Draft, Finalized, Sealed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
