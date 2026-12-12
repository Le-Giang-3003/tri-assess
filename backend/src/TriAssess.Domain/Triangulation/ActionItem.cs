using TriAssess.Domain.Common;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Triangulation;

/// <summary>
/// Một mục nhóm phải xử lý sau một quyết định. Khoá nghiệp vụ: <see cref="DecisionId"/> +
/// <see cref="Code"/> — Report 4 §2.3 bảng 62.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-07, FR-TRI-10, FR-TRI-11, FR-TRI-12 · Quy tắc: BR-30 (mục bắt buộc chưa xác
/// minh tới hạn → kết luận hiệu lực thành <c>Redo</c>).
/// </para>
/// <para>
/// <b><see cref="Priority"/> không phải một nhãn trang trí — nó là thứ job FR-TRI-10 đọc.</b> Chỉ
/// mục <see cref="ActionItemPriorities.Mandatory"/> quyết định kết quả theo dõi; mục
/// <c>Recommended</c> không bao giờ làm nhóm trượt. Đặt sai mức ưu tiên là đổi kết luận của cả
/// nhóm mà không ai thấy mình đã đổi nó.
/// </para>
/// <para>
/// <b>Vòng đời <c>Open → Submitted → Verified | Rejected</c> đi qua hai vai khác nhau</b>: nhóm
/// trả lời (FR-TRI-11, chỉ leader), người chấm xác minh (FR-TRI-12). Một mục
/// <see cref="ActionItemStatuses.Rejected"/> quay lại được <see cref="ActionItemStatuses.Submitted"/>
/// khi nhóm gửi lại trước hạn — nếu không thì một lần từ chối là bản án, và ghi chú bắt buộc của
/// người từ chối trở nên vô nghĩa.
/// </para>
/// <para>
/// <see cref="ResponseArtifactId"/> trỏ sang <c>SubmissionArtifacts</c> chứ không phải một kho
/// file riêng: minh chứng của một lần sửa là một tài liệu của nhóm, và nó phải nằm cùng chỗ với
/// mọi tài liệu khác để hồ sơ minh chứng (FR-OBS-08) thấy được nó.
/// </para>
/// </remarks>
public class ActionItem : IAuditable
{
    public int Id { get; set; }

    public int DecisionId { get; set; }

    /// <summary>Mã ngắn trong quyết định, ví dụ <c>AI-01</c>. Duy nhất trong một quyết định.</summary>
    public string Code { get; set; } = null!;

    /// <summary><see cref="ActionItemPriorities"/>.</summary>
    public string Priority { get; set; } = null!;

    /// <summary>Nhận định mà mục này gắn vào; <c>null</c> khi nó không thuộc nhận định nào.</summary>
    public int? ClaimDefinitionId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    /// <summary>
    /// Hạn của chính mục này; <c>null</c> = theo <c>MilestoneDecisions.RevisionDueAt</c>.
    /// </summary>
    /// <remarks>
    /// Cho <c>null</c> có chủ ý: phần lớn mục dùng chung hạn của quyết định, và lặp lại giá trị ở
    /// từng dòng nghĩa là gia hạn quyết định sẽ bỏ sót những dòng đã ghi hạn riêng.
    /// </remarks>
    public DateTime? DueAt { get; set; }

    /// <summary><see cref="ActionItemStatuses"/>.</summary>
    public string Status { get; set; } = ActionItemStatuses.Open;

    /// <summary>Nhóm giải trình đã làm gì (FR-TRI-11).</summary>
    public string? Response { get; set; }

    /// <summary>Tài liệu minh chứng của lần sửa — xem ghi chú của lớp.</summary>
    public int? ResponseArtifactId { get; set; }

    /// <summary><c>Users.Id</c> của leader đã gửi trả lời.</summary>
    public int? RespondedByUserId { get; set; }

    public DateTime? RespondedAt { get; set; }

    /// <summary><c>Lecturers.UserId</c> của người xác minh hoặc từ chối (FR-TRI-12).</summary>
    public int? VerifiedByLecturerId { get; set; }

    public DateTime? VerifiedAt { get; set; }

    /// <summary>BẮT BUỘC khi từ chối (FR-TRI-12) ⚠ SRS §5.4 #10.</summary>
    public string? VerificationNote { get; set; }

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public MilestoneDecision Decision { get; set; } = null!;
    public ClaimDefinition? ClaimDefinition { get; set; }
    public SubmissionArtifact? ResponseArtifact { get; set; }
    public User? RespondedByUser { get; set; }
    public Lecturer? VerifiedByLecturer { get; set; }

    /// <summary>Mục mà job FR-TRI-10 đọc để quyết định kết quả theo dõi (BR-30).</summary>
    public bool IsMandatory => Priority == ActionItemPriorities.Mandatory;

    /// <summary>Đã được người chấm xác minh.</summary>
    public bool IsVerified => Status == ActionItemStatuses.Verified;

    /// <summary>Nhóm còn gửi hoặc gửi lại trả lời được (FR-TRI-11).</summary>
    public bool AcceptsResponse =>
        Status is ActionItemStatuses.Open or ActionItemStatuses.Rejected;

    /// <summary>
    /// Hạn thực tế của mục: hạn riêng nếu có, nếu không thì hạn của quyết định.
    /// </summary>
    /// <remarks>
    /// Ở Domain vì ba nơi hỏi cùng một câu: lúc nhóm gửi trả lời (phải trước hạn), lúc job
    /// FR-TRI-10 chạy, và lúc giao diện hiện còn bao nhiêu ngày. Ba phép tính chép tay là ba chỗ
    /// lệch, và lệch ở đây nghĩa là nhóm bị chặn gửi khi vẫn còn hạn.
    /// </remarks>
    public DateTime? EffectiveDueAt(DateTime? decisionRevisionDueAt) => DueAt ?? decisionRevisionDueAt;
}

/// <summary>Hai mức ưu tiên của một mục cần xử lý — Report 4 §2.3 bảng 62, FR-TRI-07.</summary>
public static class ActionItemPriorities
{
    /// <summary>Bắt buộc — chưa xác minh tới hạn thì kết luận hiệu lực thành <c>Redo</c> (BR-30).</summary>
    public const string Mandatory = "Mandatory";

    /// <summary>Khuyến nghị — KHÔNG ảnh hưởng tới kết quả theo dõi.</summary>
    public const string Recommended = "Recommended";

    public static readonly IReadOnlyList<string> All = [Mandatory, Recommended];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Bốn trạng thái của một mục cần xử lý — Report 4 §2.3 bảng 62, SRS §3.12.4.
/// </summary>
/// <remarks>
/// Chủ sở hữu chuyển trạng thái: <b>FR-TRI-07</b> tạo ở <see cref="Open"/>, <b>FR-TRI-11</b> đặt
/// <see cref="Submitted"/>, <b>FR-TRI-12</b> đặt <see cref="Verified"/> hoặc
/// <see cref="Rejected"/>. Không FR nào khác được đổi cột này (SRS §3.1.5).
/// </remarks>
public static class ActionItemStatuses
{
    /// <summary>Chưa ai trả lời.</summary>
    public const string Open = "Open";

    /// <summary>Nhóm đã trả lời, chờ xác minh.</summary>
    public const string Submitted = "Submitted";

    /// <summary>Đã xác minh — mục này không chặn kết quả theo dõi nữa.</summary>
    public const string Verified = "Verified";

    /// <summary>Bị từ chối kèm ghi chú; nhóm gửi lại được nếu còn hạn.</summary>
    public const string Rejected = "Rejected";

    public static readonly IReadOnlyList<string> All = [Open, Submitted, Verified, Rejected];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
