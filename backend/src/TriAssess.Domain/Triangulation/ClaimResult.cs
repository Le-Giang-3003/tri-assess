using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Triangulation;

/// <summary>
/// Kết quả ĐÃ GỘP của một nhận định cho một nhóm (hoặc một sinh viên) ở một mốc. Khoá nghiệp vụ:
/// <see cref="TeamId"/> + <see cref="RoundId"/> + <see cref="ClaimDefinitionId"/> +
/// <see cref="StudentId"/> — Report 4 §2.3 bảng 58.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-02, FR-TRI-03, FR-TRI-04, FR-TRI-05 · Quy tắc: BR-32 (nhận định bắt buộc
/// không được <c>Pending</c>/<c>Conflict</c> khi gửi duyệt) · BR-33 · BR-41.
/// </para>
/// <para>
/// <b>Bảng này là KẾT QUẢ, <c>ClaimObservations</c> là ĐẦU VÀO.</b> Mỗi dòng ở đây được tính lại
/// từ các dòng quan sát tương ứng mỗi khi dữ liệu gốc đổi (FR-TRI-02), nên nó là một
/// <i>materialised view</i> có chủ ý — không phải một nguồn dữ liệu thứ hai. Lý do lưu thật chứ
/// không tính lúc đọc: ma trận truy vết của một nhóm có hàng trăm ô và NFR-03 cho nó 2 giây, còn
/// quyết định đã công bố phải giải thích được bằng kết quả tại thời điểm đó — một phép tính lúc
/// đọc sẽ đổi theo dữ liệu hiện tại.
/// </para>
/// <para>
/// <b>Khoá nghiệp vụ KHÔNG có cột <c>Source</c></b>, khác hẳn <c>ClaimObservations</c>: ở đó mỗi
/// trụ một dòng vì cần so sánh chúng; ở đây ba trụ đã gộp thành một.
/// </para>
/// <para>
/// <see cref="ResolvedByLecturerId"/> và <see cref="ResolutionNote"/> chỉ có giá trị ở trạng thái
/// <see cref="ClaimResultStatuses.Resolved"/> — chúng là dấu vết của FR-TRI-04, và cùng với
/// <c>ClaimObservations.InitialValue</c> chúng là dữ liệu của RQ2: hội đồng đã chốt khác thứ công
/// cụ nói ở đâu, và vì lý do gì.
/// </para>
/// </remarks>
public class ClaimResult : IAuditable, IVersioned
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    public int RoundId { get; set; }

    public int ClaimDefinitionId { get; set; }

    /// <summary>
    /// <c>Students.UserId</c>; <c>null</c> = dòng của CẢ NHÓM. Cùng ngữ nghĩa với
    /// <c>ClaimObservations.StudentId</c>.
    /// </summary>
    public int? StudentId { get; set; }

    /// <summary><see cref="ClaimResultStatuses"/>.</summary>
    public string Status { get; set; } = ClaimResultStatuses.Pending;

    /// <summary>Số trụ CÓ số liệu khi tính (BR-34 bỏ qua trụ không có).</summary>
    public int SourceCount { get; set; }

    /// <summary>Khoảng cách giữa giá trị lớn nhất và nhỏ nhất của các trụ.</summary>
    public decimal? Spread { get; set; }

    /// <summary>
    /// Giá trị cuối trên thang chung của <see cref="ClaimValueCoding"/>. <c>null</c> ở
    /// <c>Pending</c> và ở <c>Conflict</c> chưa chốt.
    /// </summary>
    public decimal? FinalValue { get; set; }

    /// <summary>Trụ đã cho <see cref="FinalValue"/> (BR-33); <c>Council</c> khi hội đồng chốt.</summary>
    public string? FinalValueSource { get; set; }

    /// <summary><see cref="ClaimVerdicts"/>; <c>null</c> khi chưa có giá trị cuối.</summary>
    public string? Verdict { get; set; }

    /// <summary><see cref="CeilingOutcomes"/> — mức trần mà nhận định này áp (FR-TRI-05).</summary>
    public string? Ceiling { get; set; }

    /// <summary>
    /// Nhãn <i>Insufficient evidence</i> của BR-34 — <c>Pending</c> vì công cụ không có số liệu,
    /// KHÔNG phải vì chưa ai ghi.
    /// </summary>
    /// <remarks>
    /// Là một cột chứ không suy ra lúc đọc: sau khi quan sát <c>Unavailable</c> bị xoá hoặc ghi
    /// lại thì không còn cách nào biết kết quả đã từng mang nhãn đó, trong khi quyết định đã công
    /// bố dựa trên nó.
    /// </remarks>
    public bool InsufficientEvidence { get; set; }

    /// <summary>BẮT BUỘC khi hội đồng chốt một xung đột (FR-TRI-04).</summary>
    public string? ResolutionNote { get; set; }

    /// <summary><c>Lecturers.UserId</c> của người chốt xung đột.</summary>
    public int? ResolvedByLecturerId { get; set; }

    public DateTime? ResolvedAt { get; set; }

    /// <summary><see cref="TriangulationAlgorithm.Version"/> tại lúc tính (FR-TRI-02).</summary>
    public string AlgorithmVersion { get; set; } = TriangulationAlgorithm.Version;

    public DateTime ComputedAt { get; set; }

    /// <summary>Chốt xung đột kèm <c>If-Match</c> — xem <see cref="IVersioned"/>.</summary>
    public int RowVersion { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public AssessmentRound Round { get; set; } = null!;
    public ClaimDefinition ClaimDefinition { get; set; } = null!;
    public Student? Student { get; set; }
    public Lecturer? ResolvedByLecturer { get; set; }

    /// <summary>Kết quả chưa dùng được cho quyết định — cửa của BR-32.</summary>
    public bool IsBlockingDecision =>
        Status is ClaimResultStatuses.Pending or ClaimResultStatuses.Conflict;

    /// <summary>Hội đồng đã chốt xung đột này.</summary>
    public bool IsResolved => Status == ClaimResultStatuses.Resolved;
}

/// <summary>
/// Năm trạng thái của một kết quả nhận định — Report 4 §2.3 bảng 58, SRS §3.12.1.
/// </summary>
/// <remarks>
/// <para>
/// Chủ sở hữu chuyển trạng thái: <b>FR-TRI-02</b> đặt bốn trạng thái đầu (tính lại từ quan sát),
/// <b>FR-TRI-04</b> đặt <see cref="Resolved"/>. Không FR nào khác được đổi cột này (SRS §3.1.5).
/// </para>
/// <para>
/// <see cref="Resolved"/> KHÔNG bị lần tính lại kế tiếp ghi đè về <see cref="Conflict"/>: quyết
/// định của hội đồng là dữ liệu của người, không phải kết quả của một phép tính. Nhưng nếu quan
/// sát gốc đổi sau khi chốt thì lần tính lại ghi nhận việc đó — xem <see cref="ClaimResult"/>.
/// </para>
/// </remarks>
public static class ClaimResultStatuses
{
    /// <summary>Chưa có nguồn nào, hoặc còn thiếu một nguồn BẮT BUỘC (FR-TRI-02 bước 2).</summary>
    public const string Pending = "Pending";

    /// <summary>Chỉ một trụ có số liệu — dùng được, nhưng không có gì để đối chiếu.</summary>
    public const string SingleSource = "SingleSource";

    /// <summary>Nhiều trụ và chúng khớp nhau trong dung sai (FR-TRI-02 bước 5).</summary>
    public const string Consistent = "Consistent";

    /// <summary>Nhiều trụ và chúng nói khác nhau — chờ hội đồng chốt (FR-TRI-04).</summary>
    public const string Conflict = "Conflict";

    /// <summary>Hội đồng đã chốt giá trị cuối kèm ghi chú (FR-TRI-04).</summary>
    public const string Resolved = "Resolved";

    public static readonly IReadOnlyList<string> All =
        [Pending, SingleSource, Consistent, Conflict, Resolved];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);

    /// <summary>
    /// Kết quả đã có giá trị cuối dùng được cho FR-TRI-05 và FR-TRI-06.
    /// </summary>
    /// <remarks>
    /// Ở Domain vì ba nơi phải cho cùng câu trả lời: mức trần gợi ý (FR-TRI-05), lần kiểm BR-32
    /// trước khi gửi duyệt (FR-TRI-06), và ma trận truy vết (FR-TRI-03). Một kết quả
    /// <see cref="Conflict"/> bị tính như đã chốt nghĩa là quyết định dựa trên một giá trị không
    /// ai chọn.
    /// </remarks>
    public static bool IsSettled(string? status) => status is SingleSource or Consistent or Resolved;
}

/// <summary>Ba phán định của một nhận định sau khi áp toán tử và ngưỡng — SRS §3.12.1 bước 7.</summary>
/// <remarks>
/// <see cref="NeedsRevision"/> chỉ xuất hiện với nhận định <see cref="ClaimValueTypes.Level"/>;
/// nhận định <c>YesNo</c> và <c>Number</c> chỉ có đạt hoặc không đạt. Thứ tự trong
/// <see cref="All"/> là từ TỐT xuống XẤU, giống <see cref="CeilingOutcomes"/>.
/// </remarks>
public static class ClaimVerdicts
{
    /// <summary>Đạt.</summary>
    public const string Met = "Met";

    /// <summary>Cần sửa — chỉ nhận định theo mức.</summary>
    public const string NeedsRevision = "NeedsRevision";

    /// <summary>Không đạt.</summary>
    public const string NotMet = "NotMet";

    /// <summary>Từ TỐT xuống XẤU.</summary>
    public static readonly IReadOnlyList<string> All = [Met, NeedsRevision, NotMet];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Giá trị đặc biệt của <see cref="ClaimResult.FinalValueSource"/> khi giá trị cuối do NGƯỜI chốt,
/// không do một trụ nào cho.
/// </summary>
/// <remarks>
/// Không nằm trong <see cref="ClaimSourcePillars"/> có chủ ý: hội đồng KHÔNG phải một trụ thứ tư.
/// Họ không đưa thêm bằng chứng, họ chọn giữa các bằng chứng đã có (FR-TRI-04, BR-41). Đưa
/// <c>Council</c> vào danh sách ba trụ sẽ làm TRI-2 đối chiếu nó như một nguồn, và quyết định của
/// hội đồng lại thành một đầu vào của chính phép tính mà nó vừa chốt.
/// </remarks>
public static class ClaimFinalValueSources
{
    /// <summary>Hội đồng chốt khi hai trụ nói khác nhau (FR-TRI-04).</summary>
    public const string Council = "Council";
}
