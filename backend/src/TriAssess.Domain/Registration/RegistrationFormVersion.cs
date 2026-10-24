using TriAssess.Domain.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Registration;

/// <summary>
/// Một phiên bản phiếu đăng ký của một nhóm (v1.0 gốc, v1.1, v1.2 … baseline). Khoá nghiệp vụ:
/// <see cref="TeamId"/> + <see cref="VersionLabel"/> — Database Design §4.1.
/// </summary>
/// <remarks>
/// Phục vụ: FR-REG-01…05 · Quy tắc: BR-25.
/// <para>
/// Phiếu đăng ký là GỐC của chuỗi truy vết mà hội đồng kiểm: tính năng → use case → demo
/// workflow → kết quả demo (hướng dẫn v1.3 §01). Tính năng của bản <b>baseline</b> là phạm vi
/// chính thức — mọi thứ sau đó đối chiếu với nó, nên bản baseline không bao giờ được sửa.
/// </para>
/// </remarks>
public class RegistrationFormVersion : IAuditable
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    /// <summary><c>1.0</c>, <c>1.1</c>, <c>1.2</c> … — xem <see cref="RegistrationVersionLabels"/>.</summary>
    public string VersionLabel { get; set; } = null!;

    /// <summary>Thứ tự trong chuỗi phiên bản của nhóm; v1.0 là 1.</summary>
    public int Sequence { get; set; }

    /// <summary><see cref="RegistrationVersionStatuses"/>.</summary>
    public string Status { get; set; } = RegistrationVersionStatuses.Draft;

    /// <summary>File đã tải (.docx hoặc .pdf). <c>null</c> tới khi leader gửi (FR-REG-03).</summary>
    public string? FileName { get; set; }

    public string? StorageKey { get; set; }

    /// <summary>
    /// SHA-256 của file đã gửi, chữ thường, 64 ký tự hex (NFR-12). Đây là thứ trả lời được câu
    /// <i>"bản GVHD duyệt có đúng là bản nhóm gửi không"</i> sau nhiều tháng.
    /// </summary>
    public string? Sha256 { get; set; }

    /// <summary>Leader gửi cho GVHD (FR-REG-03).</summary>
    public DateTime? SubmittedAt { get; set; }

    /// <summary><c>Lecturers.UserId</c> của GVHD đã duyệt (FR-REG-04).</summary>
    public int? ApprovedByLecturerId { get; set; }

    public DateTime? ApprovedAt { get; set; }

    /// <summary>
    /// Nhận xét BẮT BUỘC khi GVHD trả lại (FR-REG-04). Cột riêng chứ không chỉ dựa vào audit
    /// log: audit log giữ giá trị cũ/mới, không giữ lời giải thích mà nhóm cần đọc để sửa.
    /// </summary>
    public string? ReturnComment { get; set; }

    /// <summary>Đặt khi GVHD chốt baseline (FR-REG-05). Mỗi nhóm nhiều nhất một bản có cột này.</summary>
    public DateTime? BaselineAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public Lecturer? ApprovedByLecturer { get; set; }

    public ICollection<RegistrationFormChange> Changes { get; set; } = new List<RegistrationFormChange>();
    public ICollection<RegisteredFeature> Features { get; set; } = new List<RegisteredFeature>();

    /// <summary>
    /// v1.0 KHÔNG BAO GIỜ sửa được, kể cả khi nó đang ở <c>Approved</c> (BR-25): nó là bản gốc
    /// mà Record of Changes của mọi bản sau đối chiếu với.
    /// </summary>
    public bool IsInitialVersion => Sequence == RegistrationVersionLabels.InitialSequence;

    /// <summary>Chỉ bản <c>Draft</c> sửa được nội dung và tính năng (FR-REG-02).</summary>
    public bool IsEditable => !IsInitialVersion && Status == RegistrationVersionStatuses.Draft;
}

/// <summary>Bốn trạng thái của một phiên bản phiếu — Database Design §4.1, SRS §3.1.6.</summary>
/// <remarks>
/// Đường đi: <c>Draft → Submitted → Approved → Baseline</c>, và <c>Submitted → Draft</c> khi
/// GVHD trả lại (FR-REG-04). v1.0 vào thẳng <c>Approved</c> (FR-REG-01).
/// </remarks>
public static class RegistrationVersionStatuses
{
    /// <summary>Leader đang soạn; sửa được tính năng và Record of Changes.</summary>
    public const string Draft = "Draft";

    /// <summary>Đã gửi GVHD kèm file; chờ duyệt hoặc trả lại.</summary>
    public const string Submitted = "Submitted";

    /// <summary>GVHD đã duyệt. Chỉ đọc.</summary>
    public const string Approved = "Approved";

    /// <summary>Phạm vi CHÍNH THỨC của nhóm. Chỉ đọc, và mỗi nhóm nhiều nhất một bản.</summary>
    public const string Baseline = "Baseline";

    public static readonly IReadOnlyList<string> All = [Draft, Submitted, Approved, Baseline];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Quy ước đặt nhãn phiên bản: thứ tự 1 là <c>1.0</c>, thứ tự 2 là <c>1.1</c>, …
/// </summary>
/// <remarks>
/// Ở Domain vì đó là quy ước của Nhà trường trên chính tờ phiếu, không phải một ngưỡng cấu hình
/// (NFR-21 nói về ngưỡng, trọng số và thành phần hội đồng). Để nó ở một chỗ duy nhất nhờ vậy
/// nhãn và <c>Sequence</c> không bao giờ lệch nhau.
/// </remarks>
public static class RegistrationVersionLabels
{
    /// <summary>Thứ tự của bản v1.0 — bản gốc do PM hoặc GVHD nạp (FR-REG-01).</summary>
    public const int InitialSequence = 1;

    /// <summary>Nhãn của bản v1.0.</summary>
    public const string InitialLabel = "1.0";

    /// <summary>Nhãn ứng với một thứ tự trong chuỗi phiên bản.</summary>
    public static string ForSequence(int sequence) => $"1.{sequence - 1}";
}
