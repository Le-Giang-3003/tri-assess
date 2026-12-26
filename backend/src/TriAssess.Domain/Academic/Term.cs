using TriAssess.Domain.Common;
using TriAssess.Domain.Observations;

namespace TriAssess.Domain.Academic;

/// <summary>
/// Một kỳ đồ án. Khoá nghiệp vụ: <see cref="Code"/> — Database Design §3.1.
/// </summary>
/// <remarks>
/// Phục vụ: FR-ACD-01 (quản lý kỳ), FR-REG-05 (<see cref="BaselineDeadline"/> chặn chốt baseline),
/// FR-AI-05 (<see cref="AiEnabled"/> là công tắc AI theo kỳ).
/// <para>
/// Hai cột có CHỦ SỞ HỮU KHÁC NHAU và đừng trộn: <see cref="BaselineDeadline"/> do
/// <b>Program Manager</b> đặt và gia hạn (SRS 1.1 chốt việc còn mở #7), còn
/// <see cref="AiEnabled"/> do <b>Admin</b> bật tắt (FR-AI-05, BR-34).
/// </para>
/// </remarks>
public class Term : IAuditable
{
    public int Id { get; set; }

    /// <summary>Khoá nghiệp vụ, ví dụ <c>FA26</c>.</summary>
    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    /// <summary>
    /// Tuỳ chọn: kỳ đồ án kéo tới Hội đồng 2 ở học kỳ kế tiếp nên không khớp ngày của một học kỳ.
    /// </summary>
    public DateOnly? StartDate { get; set; }

    /// <summary>
    /// Tuỳ chọn. Ràng buộc database: có đủ hai ngày thì phải <c>&gt; StartDate</c> (FR-ACD-01).
    /// </summary>
    public DateOnly? EndDate { get; set; }

    /// <summary>
    /// Hạn chốt baseline phiếu đăng ký (BR-25). <c>null</c> = PM chưa đặt, và khi
    /// chưa đặt thì FR-REG-05 không có mốc nào để so — nó phải tự từ chối chốt baseline.
    /// </summary>
    public DateTime? BaselineDeadline { get; set; }

    /// <summary>Khởi tạo từ setting <c>ai.enabled</c> khi tạo kỳ; sau đó chỉ Admin sửa.</summary>
    public bool AiEnabled { get; set; } = true;

    /// <summary><see cref="TermStatuses"/>.</summary>
    public string Status { get; set; } = TermStatuses.Upcoming;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<AssessmentRound> Rounds { get; set; } = new List<AssessmentRound>();
    public ICollection<Team> Teams { get; set; } = new List<Team>();
    public ICollection<OgaComponent> OgaComponents { get; set; } = new List<OgaComponent>();
}

/// <summary>Ba trạng thái của một kỳ — Database Design §3.1.</summary>
public static class TermStatuses
{
    public const string Upcoming = "Upcoming";
    public const string Active = "Active";
    public const string Closed = "Closed";

    public static readonly IReadOnlyList<string> All = [Upcoming, Active, Closed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
