using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Registration;

/// <summary>
/// Một demo workflow nhóm đăng ký ở Review 2 và demo ở các mốc binding. Khoá nghiệp vụ:
/// <see cref="TeamId"/> + <see cref="Code"/> — Database Design §4.5.
/// </summary>
/// <remarks>
/// Phục vụ: FR-REG-08, FR-REG-09, FR-REG-10 · Quy tắc: BR-05, BR-26.
/// <para>
/// Danh sách workflow được CHỐT khi quyết định Review 2 công bố (<see cref="FrozenAt"/>), và từ
/// lúc đó nó là hợp đồng demo: tính năng bắt buộc của Hội đồng 1.1 chính là tính năng của các
/// use case thuộc workflow đã chốt (SRS §4.2.1). Vì vậy chốt rồi mà danh sách còn đổi tự do thì
/// phạm vi demo trôi đi và hội đồng không còn gì để đối chiếu.
/// </para>
/// </remarks>
public class DemoWorkflow : IAuditable
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    /// <summary><c>WF01</c> … Duy nhất trong một nhóm.</summary>
    public string Code { get; set; } = null!;

    public string Title { get; set; } = null!;

    /// <summary>Các actor tham gia, phân cách bằng dấu phẩy. Dùng để kiểm phủ main actor (BR-26).</summary>
    public string Actors { get; set; } = null!;

    /// <summary>Tài khoản và dữ liệu mẫu đã chuẩn bị.</summary>
    public string? Preconditions { get; set; }

    /// <summary>Kết quả QUAN SÁT ĐƯỢC — không phải "hệ thống hoạt động đúng".</summary>
    public string ExpectedResult { get; set; } = null!;

    /// <summary>Mỗi nhóm phải có ÍT NHẤT MỘT workflow đi nhánh ngoại lệ (BR-26).</summary>
    public bool HasExceptionBranch { get; set; }

    public int DurationMinutes { get; set; }

    /// <summary><c>Students.UserId</c> của người demo; <c>null</c> = nhóm chưa phân.</summary>
    public int? PresenterStudentId { get; set; }

    public int SortOrder { get; set; }

    /// <summary>
    /// Đặt khi quyết định Review 2 được công bố (FR-REG-09, BR-26). <c>null</c> = chưa chốt.
    /// </summary>
    public DateTime? FrozenAt { get; set; }

    /// <summary><see cref="UseCaseDemoResults"/> — kết quả demo của cả workflow.</summary>
    public string DemoResult { get; set; } = UseCaseDemoResults.NotDemoed;

    public string? DemoNote { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public Student? PresenterStudent { get; set; }

    public ICollection<DemoWorkflowUseCase> UseCaseLinks { get; set; } = new List<DemoWorkflowUseCase>();

    public bool IsFrozen => FrozenAt is not null;
}

/// <summary>
/// Use case mà một workflow bao phủ. Khoá chính phức hợp — Database Design §4.6.
/// </summary>
/// <remarks>Phục vụ: FR-REG-08, FR-REG-10.</remarks>
public class DemoWorkflowUseCase
{
    public int WorkflowId { get; set; }

    /// <summary>Phải CÙNG NHÓM với workflow — kiểm ở Application vì cần đọc cả hai bảng.</summary>
    public int UseCaseId { get; set; }

    public DemoWorkflow Workflow { get; set; } = null!;
    public UseCase UseCase { get; set; } = null!;
}

/// <summary>
/// BR-26 · Hình dạng mà danh sách demo workflow của một nhóm phải thoả khi được CHỐT.
/// </summary>
/// <remarks>
/// <para>
/// Ở Domain vì ba con số dưới đây đến từ hướng dẫn chuẩn bị Review và Hội đồng v1.3, không phải
/// từ cấu hình của một kỳ: chúng mô tả một buổi demo dài bao nhiêu thì còn kiểm được, nên đổi
/// chúng là đổi nghiệp vụ, không phải đổi tham số. NFR-21 yêu cầu ngưỡng điểm, mức trần, giờ
/// slot và trọng số là dữ liệu — không yêu cầu bất biến nghiệp vụ là dữ liệu.
/// </para>
/// <para>
/// Luật chỉ được áp LÚC CHỐT, không áp lúc nhóm đang soạn: nhóm phải tạo được workflow thứ nhất
/// trước khi có workflow thứ tư.
/// </para>
/// </remarks>
public static class DemoWorkflowRules
{
    /// <summary>Số workflow tối thiểu khi chốt (BR-26).</summary>
    public const int MinWorkflows = 4;

    /// <summary>Số workflow tối đa khi chốt (BR-26).</summary>
    public const int MaxWorkflows = 7;

    /// <summary>Thời lượng tối đa của một workflow, tính bằng phút.</summary>
    public const int MaxDurationMinutes = 60;

    /// <summary>Số lượng workflow có nằm trong khoảng cho phép không.</summary>
    public static bool IsCountInRange(int count) => count is >= MinWorkflows and <= MaxWorkflows;

    /// <summary>
    /// Tách chuỗi <see cref="DemoWorkflow.Actors"/> thành các tên actor đã chuẩn hoá. Dùng để so
    /// với tập main actor của phiếu đăng ký (BR-26: cảnh báo nếu thiếu).
    /// </summary>
    public static IReadOnlyList<string> ParseActors(string? actors) =>
        string.IsNullOrWhiteSpace(actors)
            ? []
            : actors
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(a => a.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
}
