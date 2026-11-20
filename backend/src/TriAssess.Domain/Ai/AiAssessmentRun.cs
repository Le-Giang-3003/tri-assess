using TriAssess.Domain.Common;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Ai;

/// <summary>
/// MỘT lần chạy AI trên MỘT bộ minh chứng đã niêm phong. Khoá nghiệp vụ:
/// <see cref="SubmissionId"/> + <see cref="StartedAt"/> — Report 4 §2.3 bảng 50.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-AI-01, FR-AI-02, FR-AI-03 · Quy tắc: BR-14 (chỉ chạy trên bộ đã niêm phong) ·
/// BR-22 (AI đánh giá SẢN PHẨM, không đánh giá người) · BR-31 (hội đồng chỉ thấy
/// <see cref="Status"/> trước khi khoá) · BR-34 (AI tắt hoặc lỗi là <i>Unavailable</i>, không phải
/// lỗi hệ thống) · NFR-22 (đo độ chính xác) · NFR-26 (không gửi email và mã sinh viên) ·
/// NFR-27 (hạn mức token theo mốc).
/// </para>
/// <para>
/// <b>Khoá nghiệp vụ là <see cref="SubmissionId"/> + <see cref="StartedAt"/>, không phải
/// <see cref="SubmissionId"/> + model + prompt version.</b> Một bộ minh chứng được chạy lại nhiều
/// lần có chủ ý: FR-AI-01 cho phép <i>force rerun</i>, và NFR-22 cần so độ chính xác giữa các
/// phiên bản prompt. Việc <i>dùng lại</i> một run cũ là một phép TRA (xem
/// <see cref="IsReusableFor"/>), không phải một ràng buộc của bảng — nếu nó là ràng buộc thì
/// chạy lại lần thứ hai với cùng model sẽ bị database từ chối.
/// </para>
/// <para>
/// <b><see cref="CommitSha"/> được chép lại từ bộ minh chứng</b> dù suy ra được qua
/// <see cref="SubmissionId"/>. Chép có chủ ý: nó là thứ trả lời <i>"lần chạy này đã đọc code nào"</i>
/// nhiều năm sau, và nó phải còn đúng kể cả khi ai đó sửa dữ liệu bộ minh chứng.
/// </para>
/// </remarks>
public class AiAssessmentRun : IAuditable
{
    public int Id { get; set; }

    /// <summary>Bộ minh chứng đã <c>Sealed</c> mà lần chạy này đọc (BR-14).</summary>
    public int SubmissionId { get; set; }

    /// <summary>
    /// Commit mà bộ minh chứng đã niêm phong, chép lại tại lúc tạo run — xem ghi chú của lớp.
    /// <c>null</c> khi nhóm chưa khai repository.
    /// </summary>
    public string? CommitSha { get; set; }

    /// <summary>Tên model của nhà cung cấp, ví dụ <c>claude-sonnet-5-5</c>.</summary>
    public string Model { get; set; } = null!;

    /// <summary>
    /// Phiên bản bộ prompt. Cùng <see cref="Model"/> quyết định một run có dùng lại được không.
    /// </summary>
    public string PromptVersion { get; set; } = null!;

    /// <summary><see cref="AiRunStatuses"/>.</summary>
    public string Status { get; set; } = AiRunStatuses.Queued;

    /// <summary><c>Users.Id</c> của người bấm chạy (GVHD hoặc thành viên hội đồng).</summary>
    public int TriggeredByUserId { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    /// <summary>Token đã dùng — nuôi hạn mức theo mốc của NFR-27.</summary>
    public int? PromptTokens { get; set; }

    public int? CompletionTokens { get; set; }

    /// <summary>Chi phí ước tính, USD. Ước tính vì giá do nhà cung cấp quyết định.</summary>
    public decimal? EstimatedCostUsd { get; set; }

    /// <summary>
    /// JSON: những gì ĐÃ gửi cho nhà cung cấp, sau khi đã bỏ email và mã sinh viên (NFR-26).
    /// </summary>
    /// <remarks>
    /// Lưu thứ ĐÃ gửi chứ không lưu thứ sắp gửi: FR-AI-05 yêu cầu hiện cho người dùng <i>"dữ liệu
    /// nào được gửi tới nhà cung cấp"</i>, và chỉ bản ghi sau khi lọc trả lời được câu đó.
    /// </remarks>
    public string? RequestLog { get; set; }

    /// <summary>
    /// Lý do <see cref="AiRunStatuses.Failed"/>, viết cho người đọc. BẮT BUỘC khi
    /// <see cref="Status"/> là <c>Failed</c>.
    /// </summary>
    public string? Error { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Submission Submission { get; set; } = null!;
    public User TriggeredByUser { get; set; } = null!;

    public ICollection<AiClaimResult> ClaimResults { get; set; } = new List<AiClaimResult>();

    public ICollection<AiFinding> Findings { get; set; } = new List<AiFinding>();

    /// <summary>Lần chạy đã xong và có kết quả dùng được.</summary>
    public bool IsSucceeded => Status == AiRunStatuses.Succeeded;

    /// <summary>Lần chạy còn đang chờ hoặc đang chạy — FR-AI-01 không xếp thêm run song song.</summary>
    public bool IsInFlight => Status is AiRunStatuses.Queued or AiRunStatuses.Running;

    /// <summary>
    /// FR-AI-01 · Lần chạy này dùng lại được cho một yêu cầu với <paramref name="model"/> và
    /// <paramref name="promptVersion"/> đó hay không.
    /// </summary>
    /// <remarks>
    /// Ở Domain vì đây là ĐỊNH NGHĨA của <i>"cùng một lần chạy"</i> theo FR-AI-01, và hai chỗ phải
    /// cho cùng câu trả lời: command tạo run (để trả về run cũ) và query đọc kết quả. Khác model
    /// hoặc khác phiên bản prompt là một lần chạy KHÁC — kết quả của hai bộ prompt khác nhau
    /// không so sánh được, nên dùng lại sẽ làm số đo của NFR-22 lẫn vào nhau.
    /// </remarks>
    public bool IsReusableFor(string model, string promptVersion) =>
        IsSucceeded
        && string.Equals(Model, model, StringComparison.Ordinal)
        && string.Equals(PromptVersion, promptVersion, StringComparison.Ordinal);
}

/// <summary>
/// Bốn trạng thái của một lần chạy AI — Report 4 §2.3 bảng 50, SRS §3.10.1.
/// </summary>
/// <remarks>
/// Chủ sở hữu chuyển trạng thái: <b>FR-AI-01</b> tạo ở <see cref="Queued"/>, <b>FR-AI-02</b> chuyển
/// <see cref="Running"/> → <see cref="Succeeded"/> hoặc <see cref="Failed"/>. Không FR nào khác
/// được đổi cột này (SRS §3.1.5).
/// </remarks>
public static class AiRunStatuses
{
    /// <summary>Đã nhận yêu cầu, chưa gọi nhà cung cấp.</summary>
    public const string Queued = "Queued";

    /// <summary>Đang gọi nhà cung cấp hoặc đang xử lý kết quả.</summary>
    public const string Running = "Running";

    /// <summary>Xong và kết quả khớp JSON schema.</summary>
    public const string Succeeded = "Succeeded";

    /// <summary>
    /// Nhà cung cấp lỗi, timeout, hoặc kết quả KHÔNG khớp JSON schema (FR-AI-02).
    /// </summary>
    /// <remarks>
    /// Một run <see cref="Failed"/> KHÔNG phải lỗi hệ thống với người dùng: quan sát Industry của
    /// nó là <i>Unavailable</i> và nhận định được đối chiếu bằng các nguồn còn lại (BR-34).
    /// </remarks>
    public const string Failed = "Failed";

    public static readonly IReadOnlyList<string> All = [Queued, Running, Succeeded, Failed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Hằng số của bộ prompt — thứ KHÔNG phải ngưỡng cấu hình.
/// </summary>
/// <remarks>
/// Ở Domain vì nó là phần của <i>dữ liệu</i> mỗi run lưu lại để giải thích kết quả về sau; đổi nó
/// là một thay đổi code (bộ prompt đổi), không phải một giá trị người vận hành điều chỉnh. Tên
/// model và hạn mức token là cấu hình, nằm ở <c>AiOptions</c> (NFR-21).
/// </remarks>
public static class AiRunDefaults
{
    /// <summary>
    /// Phiên bản bộ prompt hiện hành. <b>Tăng khi nội dung prompt đổi</b> — nếu không thì run cũ
    /// sẽ được dùng lại cho một bộ prompt khác, và số đo độ chính xác của NFR-22 lẫn vào nhau.
    /// </summary>
    public const string CurrentPromptVersion = "v1";
}
