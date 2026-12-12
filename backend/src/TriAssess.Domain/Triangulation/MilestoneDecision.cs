using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Triangulation;

/// <summary>
/// Quyết định của MỘT mốc cho MỘT nhóm. Khoá nghiệp vụ: <see cref="TeamId"/> +
/// <see cref="RoundId"/> — Report 4 §2.3 bảng 59.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-06, FR-TRI-08, FR-TRI-09, FR-TRI-10, FR-TRI-13, FR-TRI-14 · Quy tắc: BR-09
/// (duyệt khi MỌI thành viên ký) · BR-23 (sinh viên không thấy gì trước <c>Published</c>) · BR-28
/// (không tốt hơn gợi ý) · BR-29 (hạn công bố) · BR-30 (quá hạn sửa → <c>Redo</c>) · BR-32 ·
/// BR-35.
/// </para>
/// <para>
/// <b>Ba cột kết luận, không phải một</b>, và trộn chúng là làm sai cả ba quy tắc:
/// </para>
/// <list type="table">
/// <item>
/// <term><see cref="SuggestedOutcome"/></term>
/// <description>Hệ thống tính từ mức trần của các nhận định (FR-TRI-05). Người KHÔNG sửa được —
/// nó là mốc so của BR-28.</description>
/// </item>
/// <item>
/// <term><see cref="FinalOutcome"/></term>
/// <description>Hội đồng chọn, không được tốt hơn <see cref="SuggestedOutcome"/> (BR-28); chọn
/// xấu hơn thì phải có <see cref="OutcomeNote"/>.</description>
/// </item>
/// <item>
/// <term><see cref="EffectiveOutcome"/></term>
/// <description>Kết luận ĐANG CÓ HIỆU LỰC. Bằng <see cref="FinalOutcome"/> lúc công bố, nhưng job
/// theo dõi của FR-TRI-10 hạ nó xuống <c>Redo</c> khi nhóm quá hạn sửa (BR-30) —
/// <b>không</b> sửa <see cref="FinalOutcome"/>, vì quyết định của hội đồng đã công bố là bản ghi
/// không được đổi.</description>
/// </item>
/// </list>
/// <para>
/// <b>Ở mốc không ra kết luận (Review 1, Review 2) cả ba cột đều <c>null</c></b> và BR-28 không
/// áp — FR-TRI-06 nói rõ bản ghi quyết định vẫn được tạo, với biên bản và mục cần xử lý, nhưng
/// không có kết luận nào. Vì vậy chúng là cột cho <c>null</c> chứ không có giá trị mặc định.
/// </para>
/// <para>
/// <see cref="FrameworkId"/> và <see cref="FrameworkVersion"/> được chép lại tại lúc tạo nháp
/// (FR-FWK-07). Chép có chủ ý: một quyết định phải giải thích được bằng ĐÚNG bộ ngưỡng đã dùng,
/// kể cả khi khung về sau được <c>Archived</c> hoặc kỳ sau publish một phiên bản mới.
/// </para>
/// </remarks>
public class MilestoneDecision : IAuditable, IVersioned
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    public int RoundId { get; set; }

    /// <summary>Khung đã dùng, chép tại lúc tạo nháp — xem ghi chú của lớp.</summary>
    public int FrameworkId { get; set; }

    /// <summary>Phiên bản của khung tại lúc tạo nháp.</summary>
    public int FrameworkVersion { get; set; }

    /// <summary><see cref="DecisionStatuses"/>.</summary>
    public string Status { get; set; } = DecisionStatuses.Draft;

    /// <summary>
    /// Biên bản đã chốt — bản ghép của các dòng <c>SessionMinuteEntries</c> kèm tên tác giả
    /// (FR-OBS-11), đóng băng tại lúc gửi duyệt.
    /// </summary>
    /// <remarks>
    /// Chép thay vì đọc lại từ <c>SessionMinuteEntries</c>: dòng biên bản có xoá mềm và sửa được,
    /// nên một biên bản đọc lúc in sẽ khác biên bản mà hội đồng đã ký.
    /// </remarks>
    public string? Minutes { get; set; }

    /// <summary>Hệ thống tính (FR-TRI-05); <c>null</c> ở mốc <c>OutcomeMode = None</c>.</summary>
    public string? SuggestedOutcome { get; set; }

    /// <summary>JSON mảng mã nhận định gây ra <see cref="SuggestedOutcome"/> (FR-TRI-05).</summary>
    public string? SuggestedOutcomeClaimCodes { get; set; }

    /// <summary>Hội đồng chọn — không tốt hơn <see cref="SuggestedOutcome"/> (BR-28).</summary>
    public string? FinalOutcome { get; set; }

    /// <summary>Kết luận đang có hiệu lực — xem ghi chú của lớp (BR-30).</summary>
    public string? EffectiveOutcome { get; set; }

    /// <summary>BẮT BUỘC khi <see cref="FinalOutcome"/> xấu hơn <see cref="SuggestedOutcome"/>.</summary>
    public string? OutcomeNote { get; set; }

    /// <summary>
    /// Hạn nhóm phải hoàn thành các mục bắt buộc. BẮT BUỘC khi kết luận là
    /// <c>PassWithRevisions</c>; là thời điểm job FR-TRI-10 chạy.
    /// </summary>
    public DateTime? RevisionDueAt { get; set; }

    /// <summary><see cref="RevisionFollowUpResults"/>; <c>null</c> khi job chưa chạy.</summary>
    public string? FollowUpResult { get; set; }

    public DateTime? FollowUpAt { get; set; }

    /// <summary><c>Lecturers.UserId</c> của người tạo nháp.</summary>
    public int PreparedByLecturerId { get; set; }

    /// <summary>Lần gửi duyệt gần nhất — mốc tính hạn công bố của BR-29.</summary>
    public DateTime? SubmittedForApprovalAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    /// <summary><c>Lecturers.UserId</c> của người công bố.</summary>
    public int? PublishedByLecturerId { get; set; }

    public DateTime? PublishedAt { get; set; }

    /// <summary>
    /// <c>true</c> khi công bố muộn hơn <c>DecisionPublishHours</c> của mốc (BR-29).
    /// </summary>
    /// <remarks>
    /// Là một cột chứ không tính lúc đọc: hạn của mốc là cấu hình và PM sửa được, nên một phép
    /// tính lúc đọc sẽ đổi kết luận "có muộn hay không" của một quyết định đã công bố.
    /// </remarks>
    public bool PublishedLate { get; set; }

    /// <summary>Sửa quyết định kèm <c>If-Match</c> — xem <see cref="IVersioned"/>.</summary>
    public int RowVersion { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public AssessmentRound Round { get; set; } = null!;
    public AssessmentFramework Framework { get; set; } = null!;
    public Lecturer PreparedByLecturer { get; set; } = null!;
    public Lecturer? PublishedByLecturer { get; set; }

    public ICollection<DecisionApproval> Approvals { get; set; } = new List<DecisionApproval>();

    public ICollection<DecisionStudentOutcome> StudentOutcomes { get; set; } =
        new List<DecisionStudentOutcome>();

    public ICollection<ActionItem> ActionItems { get; set; } = new List<ActionItem>();

    public ICollection<DefenseScoreAggregate> ScoreAggregates { get; set; } =
        new List<DefenseScoreAggregate>();

    /// <summary>Quyết định còn sửa được — cửa duy nhất của mọi command ghi (FR-TRI-06, FR-TRI-07).</summary>
    public bool IsEditable => Status == DecisionStatuses.Draft;

    /// <summary>Đã công bố: sinh viên thấy được (BR-23), và nội dung KHÔNG đổi nữa.</summary>
    public bool IsPublished => Status == DecisionStatuses.Published;
}

/// <summary>
/// Bốn trạng thái của một quyết định — Report 4 §2.3 bảng 59, SRS §3.12.2.
/// </summary>
/// <remarks>
/// Chủ sở hữu chuyển trạng thái: <b>FR-TRI-06</b> tạo <see cref="Draft"/> và gửi sang
/// <see cref="PendingApproval"/>, <b>FR-TRI-08</b> đặt <see cref="Approved"/> (hoặc trả về
/// <see cref="Draft"/> khi từ chối), <b>FR-TRI-09</b> đặt <see cref="Published"/>.
/// <para>
/// Không có đường nào đi ngược từ <see cref="Published"/>: một quyết định đã công bố là bản ghi
/// cuối. Kết luận đổi được về sau chỉ qua <c>EffectiveOutcome</c> (BR-30) hoặc qua một mốc Council
/// 2 riêng (FR-TRI-14).
/// </para>
/// </remarks>
public static class DecisionStatuses
{
    /// <summary>Đang soạn, hội đồng sửa được.</summary>
    public const string Draft = "Draft";

    /// <summary>Đang chờ chữ ký của các thành viên hội đồng (BR-09).</summary>
    public const string PendingApproval = "PendingApproval";

    /// <summary>Mọi thành viên đã duyệt, chưa công bố.</summary>
    public const string Approved = "Approved";

    /// <summary>Đã công bố — sinh viên thấy được (BR-23).</summary>
    public const string Published = "Published";

    public static readonly IReadOnlyList<string> All = [Draft, PendingApproval, Approved, Published];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Hai kết quả của job theo dõi hạn sửa — Report 4 §2.3 bảng 59, FR-TRI-10.</summary>
public static class RevisionFollowUpResults
{
    /// <summary>Mọi mục bắt buộc đã <c>Verified</c> trước hạn.</summary>
    public const string Completed = "Completed";

    /// <summary>Còn mục bắt buộc chưa xác minh — kết luận hiệu lực thành <c>Redo</c> (BR-30).</summary>
    public const string Failed = "Failed";

    public static readonly IReadOnlyList<string> All = [Completed, Failed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Chữ ký của MỘT thành viên hội đồng trên MỘT quyết định. Khoá chính GHÉP
/// <see cref="DecisionId"/> + <see cref="LecturerId"/> — Report 4 §2.3 bảng 60.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-08 · Quy tắc: BR-09.
/// </para>
/// <para>
/// <b>Một lần từ chối, hoặc một lần sửa quyết định, XOÁ SẠCH mọi chữ ký.</b> Lý do: một chữ ký là
/// chữ ký trên MỘT nội dung cụ thể. Giữ lại chữ ký cũ sau khi nội dung đổi nghĩa là hệ thống nói
/// một người đã duyệt thứ họ chưa từng đọc — nên xoá là cách duy nhất trung thực, và nó được
/// hiện thực bằng cách xoá dòng chứ không bằng một cột <c>IsStale</c>.
/// </para>
/// <para>
/// Khoá chính ghép CHÍNH LÀ khoá nghiệp vụ: một thành viên không bao giờ có hai chữ ký trên cùng
/// một quyết định, nên không cần cột <c>Id</c> riêng.
/// </para>
/// </remarks>
public class DecisionApproval
{
    public int DecisionId { get; set; }

    /// <summary><c>Lecturers.UserId</c>.</summary>
    public int LecturerId { get; set; }

    /// <summary><see cref="DecisionApprovalDecisions"/>.</summary>
    public string Decision { get; set; } = null!;

    /// <summary>BẮT BUỘC khi <see cref="Decision"/> là <c>Rejected</c> (FR-TRI-08).</summary>
    public string? Comment { get; set; }

    /// <summary>Vai của người ký tại lúc ký, chép từ <c>CouncilMembers</c>.</summary>
    /// <remarks>
    /// Chép vì thành viên hội đồng thay được (FR-SCH-13): biên bản phải nói ai ký ở vai nào lúc
    /// đó, không phải ai đang ở vai đó hôm nay.
    /// </remarks>
    public string CouncilRole { get; set; } = null!;

    public DateTime SignedAt { get; set; }

    public MilestoneDecision DecisionRecord { get; set; } = null!;
    public Lecturer Lecturer { get; set; } = null!;
}

/// <summary>Hai hướng của một chữ ký — Report 4 §2.3 bảng 60.</summary>
public static class DecisionApprovalDecisions
{
    public const string Approved = "Approved";

    /// <summary>Từ chối kèm nhận xét; xoá sạch chữ ký và trả quyết định về <c>Draft</c>.</summary>
    public const string Rejected = "Rejected";

    public static readonly IReadOnlyList<string> All = [Approved, Rejected];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Kết luận của MỘT sinh viên trong MỘT quyết định. Khoá chính GHÉP <see cref="DecisionId"/> +
/// <see cref="StudentId"/> — Report 4 §2.3 bảng 61.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-TRI-06, FR-TRI-13 · Quy tắc: BR-23 (sinh viên chỉ thấy của chính mình) · BR-35
/// (không tốt hơn kết luận của nhóm).
/// </para>
/// <para>
/// Ba cột kết luận có cùng ngữ nghĩa với ba cột của <see cref="MilestoneDecision"/>, và
/// <see cref="SuggestedOutcome"/> của sinh viên đã là kết quả của BR-35: nó là cái XẤU HƠN giữa
/// kết luận nhóm và mức trần riêng của chính sinh viên đó (FR-TRI-05).
/// </para>
/// <para>
/// <see cref="TotalScore"/> và <see cref="ScoreFormulaVersion"/> CHỈ có giá trị ở mốc
/// <c>OutcomeMode = ScoreMatrix</c> (FR-TRI-13); ở mốc mức trần chúng là <c>null</c>. Hai cột ở
/// đây chứ không ở một bảng riêng vì chúng là <i>kết luận</i> của sinh viên ở mốc đó, và một bảng
/// riêng sẽ cho phép tồn tại một tổng điểm không gắn với kết luận nào.
/// </para>
/// </remarks>
public class DecisionStudentOutcome
{
    public int DecisionId { get; set; }

    /// <summary><c>Students.UserId</c>.</summary>
    public int StudentId { get; set; }

    /// <summary>Hệ thống tính, đã áp BR-35 (FR-TRI-05).</summary>
    public string? SuggestedOutcome { get; set; }

    /// <summary>Hội đồng chọn — không tốt hơn gợi ý (BR-28) và không tốt hơn kết luận nhóm (BR-35).</summary>
    public string? FinalOutcome { get; set; }

    /// <summary>Kết luận đang có hiệu lực (BR-30 hạ xuống <c>Redo</c> khi quá hạn sửa).</summary>
    public string? EffectiveOutcome { get; set; }

    /// <summary>BẮT BUỘC khi kết luận xấu hơn gợi ý.</summary>
    public string? OutcomeNote { get; set; }

    /// <summary>JSON mảng mã nhận định gây ra mức trần của chính sinh viên này.</summary>
    public string? ReasonClaimCodes { get; set; }

    /// <summary>CHỈ mốc ma trận điểm: tổng điểm có trọng số (FR-TRI-13).</summary>
    public decimal? TotalScore { get; set; }

    /// <summary>Phiên bản công thức tổng hợp tại lúc tính (FR-TRI-13).</summary>
    public string? ScoreFormulaVersion { get; set; }

    public MilestoneDecision Decision { get; set; } = null!;
    public Student Student { get; set; } = null!;
}
