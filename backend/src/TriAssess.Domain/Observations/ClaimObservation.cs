using TriAssess.Domain.Academic;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Observations;

/// <summary>
/// MỘT nguồn nói gì về MỘT nhận định cho một nhóm (hoặc một sinh viên) ở một mốc. Khoá nghiệp vụ:
/// <see cref="TeamId"/> + <see cref="RoundId"/> + <see cref="ClaimDefinitionId"/> +
/// <see cref="StudentId"/> + <see cref="Source"/> — Database Design §8.1.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-OBS-01, FR-OBS-04, FR-TRI-01 · Quy tắc: BR-07, BR-31, BR-34, BR-40.
/// </para>
/// <para>
/// <b>Đây là bảng mà cả mô hình ba trụ đứng trên.</b> Ba dòng của cùng một nhận định — một
/// <c>Internal</c>, một <c>External</c>, một <c>Industry</c> — là đầu vào của thuật toán đồng
/// thuận TRI-2 (FR-TRI-02). Vì vậy <see cref="Source"/> nằm trong khoá nghiệp vụ: gộp hai trụ vào
/// một dòng là xoá mất chính thứ cần so sánh.
/// </para>
/// <para>
/// <b>Hai khoá ngược chiều cùng bảo vệ một điều</b> (SRS §5.1): dòng <c>Internal</c> +
/// <c>Manual</c> thành chỉ đọc khi bộ minh chứng của nhóm được niêm phong (BR-40), còn dòng
/// <c>Industry</c> KHÔNG được trả cho thành viên hội đồng khi <c>JudgmentLockedAt</c> còn
/// <c>null</c> (BR-31). Không ai được sửa trụ của mình sau khi nhìn thấy trụ khác.
/// </para>
/// <para>
/// <see cref="InitialValue"/> là dữ liệu NGHIÊN CỨU, không phải dữ liệu nghiệp vụ: RQ2 của phiếu
/// v1.1 đo mức đổi ý của hội đồng trước và sau khi lộ bằng chứng, nên giá trị tại
/// <c>JudgmentLockedAt</c> phải còn nguyên kể cả khi <see cref="Value"/> đã bị sửa.
/// </para>
/// </remarks>
public class ClaimObservation : IAuditable, IVersioned
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    public int RoundId { get; set; }

    public int ClaimDefinitionId { get; set; }

    /// <summary>
    /// <c>Students.UserId</c>. BẮT BUỘC với nhận định <see cref="ClaimScopes.Individual"/>, phải
    /// <c>null</c> với <see cref="ClaimScopes.Team"/>.
    /// </summary>
    /// <remarks>
    /// Nằm trong khoá nghiệp vụ nên <c>null</c> có nghĩa riêng: dòng của CẢ NHÓM. Vì <c>NULL</c>
    /// trong unique index của SQL Server được coi là MỘT giá trị, khoá nghiệp vụ vẫn chặn được hai
    /// dòng cấp nhóm của cùng một nhận định.
    /// </remarks>
    public int? StudentId { get; set; }

    /// <summary><see cref="ClaimSourcePillars"/> — trụ nào nói.</summary>
    public string Source { get; set; } = null!;

    /// <summary><see cref="ClaimSourceOrigins"/> — người ghi tay hay hệ thống tính ra.</summary>
    public string Origin { get; set; } = ClaimSourceOrigins.Manual;

    /// <summary><see cref="ClaimObservationStatuses"/>.</summary>
    public string Status { get; set; } = ClaimObservationStatuses.Recorded;

    /// <summary>
    /// Giá trị đã mã hoá theo <see cref="ClaimValueCoding"/>. <c>null</c> KHI VÀ CHỈ KHI
    /// <see cref="Status"/> là <see cref="ClaimObservationStatuses.Unavailable"/>.
    /// </summary>
    public decimal? Value { get; set; }

    /// <summary>
    /// CHỈ trụ <c>External</c>: giá trị tại <c>JudgmentLockedAt</c>, giữ nguyên dù
    /// <see cref="Value"/> bị sửa sau khi lộ bằng chứng Industry — dữ liệu của RQ2.
    /// </summary>
    public decimal? InitialValue { get; set; }

    /// <summary>BẮT BUỘC khi sửa một dòng <c>External</c> sau khi đã khoá (FR-OBS-04).</summary>
    public string? Note { get; set; }

    /// <summary>JSON: file, dòng, mục tài liệu, commit SHA mà người ghi dựa vào.</summary>
    public string? EvidenceRefs { get; set; }

    /// <summary><c>Users.Id</c> của người ghi; <c>null</c> với dòng dẫn xuất.</summary>
    public int? RecordedByUserId { get; set; }

    public DateTime RecordedAt { get; set; }

    /// <summary><c>Lecturers.UserId</c> — GVHD xác nhận khai báo của nhóm (trụ Internal).</summary>
    public int? ConfirmedByLecturerId { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    /// <summary>
    /// Lần chạy AI đã sinh dòng <c>Industry</c> này.
    /// </summary>
    /// <remarks>
    /// Khoá ngoại tới <c>AiAssessmentRuns</c> với <c>OnDelete(Restrict)</c> — cùng lựa chọn với
    /// <see cref="Registration.UseCase.AiRunId"/> và với mọi khoá ngoại khác của bảng này. Hai cột
    /// xuất xứ này là thứ trả lời <i>"con số Industry này ở đâu ra"</i>; để chúng không ràng buộc
    /// thì một dòng <c>Derived</c> có thể trỏ vào một lần chạy không còn tồn tại, và trụ Industry
    /// mất khả năng giải thích chính nó (NFR-13, BR-31).
    /// </remarks>
    public int? AiRunId { get; set; }

    /// <summary>Snapshot Analytics đã sinh dòng <c>Industry</c> này.</summary>
    /// <remarks>
    /// Khoá ngoại tới <c>AnalyticsSnapshots</c>, <c>OnDelete(Restrict)</c> — cùng lý do với
    /// <see cref="AiRunId"/>.
    /// </remarks>
    public int? SnapshotId { get; set; }

    /// <summary>Sửa quan sát kèm <c>If-Match</c> — xem <see cref="IVersioned"/>.</summary>
    public int RowVersion { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public AssessmentRound Round { get; set; } = null!;
    public ClaimDefinition ClaimDefinition { get; set; } = null!;
    public Student? Student { get; set; }
    public User? RecordedByUser { get; set; }
    public Lecturer? ConfirmedByLecturer { get; set; }

    /// <summary>Lần chạy AI đã sinh dòng <c>Industry</c> này, khi có.</summary>
    public AiAssessmentRun? AiRun { get; set; }

    /// <summary>Snapshot Analytics đã sinh dòng <c>Industry</c> này, khi có.</summary>
    public AnalyticsSnapshot? Snapshot { get; set; }

    /// <summary>Nguồn chưa có số liệu — nhãn Insufficient evidence của phiếu v1.1 (BR-34).</summary>
    public bool IsUnavailable => Status == ClaimObservationStatuses.Unavailable;

    /// <summary>Dòng do người ghi tay, không phải hệ thống tính ra.</summary>
    public bool IsManual => Origin == ClaimSourceOrigins.Manual;

    /// <summary>
    /// Dòng này đã được chụp <see cref="InitialValue"/> chưa — cửa quyết định một lần sửa
    /// <c>External</c> có bắt buộc ghi chú hay không (FR-OBS-04).
    /// </summary>
    public bool IsJudgmentSnapshotTaken => InitialValue is not null;
}

/// <summary>
/// Bốn trạng thái của một quan sát — Database Design §8.1, SRS §3.1.5.
/// </summary>
/// <remarks>
/// <para>
/// Chủ sở hữu chuyển trạng thái: FR-OBS-01…07 và FR-TRI-01. Mỗi trụ đi một đường khác nhau và
/// <b>đừng dùng chung</b>:
/// </para>
/// <list type="bullet">
/// <item>
/// <c>Internal</c>: nhóm khai thành <see cref="Declared"/>, GVHD xác nhận thành
/// <see cref="Confirmed"/>; GVHD ghi thẳng thì vào <see cref="Recorded"/> luôn.
/// </item>
/// <item><c>External</c>: hội đồng ghi — luôn <see cref="Recorded"/>.</item>
/// <item>
/// <c>Industry</c>: <see cref="Recorded"/> khi công cụ chạy xong, hoặc <see cref="Unavailable"/>
/// khi AI tắt hoặc công cụ lỗi (BR-34 — <b>không phải lỗi hệ thống</b>).
/// </item>
/// </list>
/// </remarks>
public static class ClaimObservationStatuses
{
    /// <summary>Nhóm đã khai, GVHD chưa xác nhận (trụ Internal).</summary>
    public const string Declared = "Declared";

    /// <summary>GVHD đã xác nhận khai báo của nhóm (trụ Internal).</summary>
    public const string Confirmed = "Confirmed";

    /// <summary>Đã ghi nhận — giá trị dùng được cho TRI-2.</summary>
    public const string Recorded = "Recorded";

    /// <summary>
    /// Nguồn này không có số liệu. Giao diện hiện nhãn Insufficient evidence kèm lý do, KHÔNG
    /// hiện như lỗi (BR-34, SRS §3.12.1 bước 2).
    /// </summary>
    public const string Unavailable = "Unavailable";

    public static readonly IReadOnlyList<string> All = [Declared, Confirmed, Recorded, Unavailable];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);

    /// <summary>
    /// Giá trị đã CHỐT, dùng được cho TRI-2: cả <see cref="Confirmed"/> và <see cref="Recorded"/>
    /// đều tính, nhưng <see cref="Declared"/> thì chưa — nó còn chờ GVHD.
    /// </summary>
    /// <remarks>
    /// Ở Domain vì ba nơi phải cho cùng câu trả lời: hồ sơ minh chứng (FR-OBS-08), ma trận truy
    /// vết (FR-TRI-03) và thuật toán đồng thuận (FR-TRI-02). Một dòng <see cref="Declared"/> bị
    /// tính như đã chốt nghĩa là lời tự khai của nhóm đi thẳng vào kết quả mà không qua GVHD.
    /// </remarks>
    public static bool IsSettled(string? status) => status is Confirmed or Recorded;
}
