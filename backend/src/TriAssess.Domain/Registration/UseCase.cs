using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;

namespace TriAssess.Domain.Registration;

/// <summary>
/// Một use case trong sổ use case của nhóm (Report 3), cùng BA NGUỒN của trạng thái hoàn thành.
/// Khoá nghiệp vụ: <see cref="TeamId"/> + <see cref="Code"/> — Database Design §4.4.
/// </summary>
/// <remarks>
/// Phục vụ: FR-REG-06, FR-REG-07, FR-REG-10 · Quy tắc: BR-05, BR-33.
/// <para>
/// Ba cột trạng thái ứng với BA TRỤ của mô hình đánh giá và đừng gộp chúng lại:
/// <see cref="TeamStatus"/> là trụ <b>Internal</b> (nhóm khai, GVHD xác nhận),
/// <see cref="DemoResult"/> là trụ <b>External</b> (hội đồng quan sát tại buổi demo), và
/// <see cref="AiCodeEvidence"/> là trụ <b>Industry</b> (công cụ đọc code). Khi chúng nói khác
/// nhau thì <see cref="UseCaseCompletion"/> quyết định, không phải handler.
/// </para>
/// </remarks>
public class UseCase : IAuditable
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    /// <summary>Ví dụ <c>UC-12</c>. Duy nhất trong một nhóm.</summary>
    public string Code { get; set; } = null!;

    /// <summary>Động từ + tân ngữ.</summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// Tính năng mà use case này hiện thực. <c>null</c> = nhóm chưa gắn.
    /// </summary>
    /// <remarks>
    /// Khi nhóm ĐÃ có baseline thì tính năng phải thuộc chính bản baseline (FR-REG-06) — gắn vào
    /// tính năng của một bản nháp sẽ làm ma trận truy vết trỏ tới phạm vi không ai duyệt.
    /// </remarks>
    public int? FeatureId { get; set; }

    /// <summary>Có đăng ký ở Report 3 — tính vào mẫu số của <c>B1</c> (SRS §5.5.5).</summary>
    public bool RegisteredInReport3 { get; set; } = true;

    /// <summary>Nhóm khai; <c>B2</c> đếm use case 3–7 transaction. Ràng buộc database: ≥ 1.</summary>
    public int TransactionCount { get; set; } = 1;

    /// <summary><see cref="UseCaseTeamStatuses"/> — nguồn <b>Internal</b>.</summary>
    public string TeamStatus { get; set; } = UseCaseTeamStatuses.NotStarted;

    /// <summary>Bắt buộc khi <c>Dropped</c> hoặc khi đổi so với Report 3 (FR-REG-06).</summary>
    public string? ChangeNote { get; set; }

    /// <summary>
    /// GVHD xác nhận trạng thái nhóm khai (FR-REG-07). BỊ XOÁ khi <see cref="TeamStatus"/> đổi —
    /// một lần xác nhận chỉ nói về đúng trạng thái lúc đó.
    /// </summary>
    public DateTime? SupervisorConfirmedAt { get; set; }

    /// <summary><see cref="UseCaseDemoResults"/> — nguồn <b>External</b>.</summary>
    public string DemoResult { get; set; } = UseCaseDemoResults.NotDemoed;

    /// <summary>Hội đồng đã kiểm số transaction đã khai (3 use case ngẫu nhiên). <c>null</c> = chưa kiểm.</summary>
    public bool? DemoTransactionsVerified { get; set; }

    /// <summary><see cref="AiCodeEvidenceStates"/> — nguồn <b>Industry</b>.</summary>
    public string AiCodeEvidence { get; set; } = AiCodeEvidenceStates.Unknown;

    /// <summary>
    /// Lần chạy AI đã sinh <see cref="AiCodeEvidence"/>.
    /// </summary>
    /// <remarks>
    /// Chưa có khoá ngoại: <c>AiAssessmentRuns</c> thuộc module AI và chưa hiện thực — cùng lý do
    /// với <see cref="RegistrationFormChange.ReasonActionItemId"/>.
    /// </remarks>
    public int? AiRunId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public RegisteredFeature? Feature { get; set; }

    public ICollection<DemoWorkflowUseCase> WorkflowLinks { get; set; } = new List<DemoWorkflowUseCase>();
}

/// <summary>Bốn trạng thái nhóm khai cho một use case — Database Design §4.4.</summary>
public static class UseCaseTeamStatuses
{
    public const string NotStarted = "NotStarted";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";

    /// <summary>
    /// Bị bỏ. Use case KHÔNG BAO GIỜ bị xoá cứng — nó đã nằm trong Report 3 mà hội đồng đọc,
    /// nên biến mất khỏi sổ là làm mất dấu một lời hứa (FR-REG-06).
    /// </summary>
    public const string Dropped = "Dropped";

    public static readonly IReadOnlyList<string> All = [NotStarted, InProgress, Completed, Dropped];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);

    /// <summary>Trạng thái BẮT BUỘC có ghi chú thay đổi (FR-REG-06).</summary>
    public static bool RequiresChangeNote(string? value) => value == Dropped;
}

/// <summary>Kết quả demo của một use case — nguồn External, Database Design §4.4.</summary>
public static class UseCaseDemoResults
{
    public const string NotDemoed = "NotDemoed";
    public const string Passed = "Passed";
    public const string Failed = "Failed";

    public static readonly IReadOnlyList<string> All = [NotDemoed, Passed, Failed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Bằng chứng code do công cụ AI tìm được — nguồn Industry, Database Design §4.4.</summary>
public static class AiCodeEvidenceStates
{
    public const string Unknown = "Unknown";
    public const string Found = "Found";
    public const string NotFound = "NotFound";

    public static readonly IReadOnlyList<string> All = [Unknown, Found, NotFound];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// BR-33 · Một use case chỉ tính là HOÀN THÀNH khi demo đạt; khi các trụ nói khác nhau thì
/// <b>External thắng</b>.
/// </summary>
/// <remarks>
/// <para>
/// Ở Domain vì đây là một quy tắc thuần, không cần truy vấn gì (SRS §5.1 cột Tầng ghi
/// <c>Domain</c> cho BR-33), và vì nó được đọc ở ba nơi khác nhau: ma trận truy vết
/// (FR-REG-10), các số dẫn xuất <c>B1</c>/<c>B2</c> của Hội đồng 1.1 (FR-OBS-05), và thuật toán
/// đồng thuận TRI-2 (FR-TRI-02). Ba nơi đó phải cho cùng một câu trả lời.
/// </para>
/// <para>
/// <b>Vì sao External thắng.</b> Nhóm khai <c>Completed</c> là một lời hứa; buổi demo là lần duy
/// nhất có người ngoài nhóm nhìn thấy nó chạy. Nếu lời khai thắng thì cả chuỗi truy vết chỉ còn
/// là lời tự khai, và đó đúng là thứ mô hình ba trụ được dựng ra để tránh.
/// </para>
/// </remarks>
public static class UseCaseCompletion
{
    /// <summary>Use case này đã hoàn thành chưa — chỉ khi demo ĐẠT (BR-33).</summary>
    public static bool IsCompleted(UseCase useCase) =>
        useCase.DemoResult == UseCaseDemoResults.Passed;

    /// <summary>
    /// Nhóm khai xong nhưng demo chưa xác nhận — thứ mà FR-REG-10 phải nêu riêng, vì nó là
    /// khoảng cách giữa lời hứa và thứ đã chứng minh được.
    /// </summary>
    public static bool IsClaimedButNotVerified(UseCase useCase) =>
        useCase.TeamStatus == UseCaseTeamStatuses.Completed
        && useCase.DemoResult != UseCaseDemoResults.Passed;

    /// <summary>
    /// Demo PHỦ ĐỊNH lời khai của nhóm: nhóm khai hoàn thành, hội đồng thấy không chạy. Đây là
    /// dòng mà GVHD và hội đồng cần nhìn thấy trước tiên.
    /// </summary>
    public static bool IsContradictedByDemo(UseCase useCase) =>
        useCase.TeamStatus == UseCaseTeamStatuses.Completed
        && useCase.DemoResult == UseCaseDemoResults.Failed;
}
