using TriAssess.Domain.Common;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Domain.Observations;

/// <summary>
/// Một lỗi hội đồng quan sát được trong buổi demo. Khoá nghiệp vụ:
/// <see cref="ReviewSessionId"/> + <see cref="Sequence"/> — Database Design §8.3.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-OBS-06 · Nuôi nhận định <c>B3</c> (≤ 3 lỗi logic) và <c>B4</c> (≤ 1 show-stopper).
/// </para>
/// <para>
/// <b>Vì sao lỗi là từng DÒNG chứ không phải hai con số đếm.</b> <c>B3</c> và <c>B4</c> chỉ cần
/// số đếm, nhưng quyết định của mốc phải giải thích được từng lỗi cho nhóm (NFR-14): một con số
/// <i>"4 lỗi logic"</i> không nói nhóm phải sửa gì. <see cref="StepsToReproduce"/> và
/// <see cref="ScreenshotStorageKey"/> là chỗ nhóm đọc để sửa.
/// </para>
/// </remarks>
public class DemoIssue : IAuditable
{
    public int Id { get; set; }

    public int ReviewSessionId { get; set; }

    /// <summary>Thứ tự trong buổi; gán <c>max + 1</c> dưới khoá.</summary>
    public int Sequence { get; set; }

    /// <summary><see cref="DemoIssueSeverities"/>.</summary>
    public string Severity { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string? StepsToReproduce { get; set; }

    /// <summary>Ảnh chụp màn hình trong kho file của hệ thống; <c>null</c> = chưa đính.</summary>
    public string? ScreenshotStorageKey { get; set; }

    /// <summary>Workflow mà lỗi xuất hiện; <c>null</c> = không gắn với workflow nào.</summary>
    public int? WorkflowId { get; set; }

    /// <summary><c>Lecturers.UserId</c> — thư ký hoặc phản biện đã ghi.</summary>
    public int RecordedByLecturerId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ReviewSession ReviewSession { get; set; } = null!;
    public DemoWorkflow? Workflow { get; set; }
    public Lecturer RecordedByLecturer { get; set; } = null!;
}

/// <summary>
/// Ba mức độ lỗi demo — Database Design §8.3, SRS <c>FR-OBS-06</c>.
/// </summary>
/// <remarks>
/// Ba mức chứ không phải một thang số, vì hai nhận định đọc chúng theo hai cách khác nhau:
/// <c>B3</c> đếm <see cref="LogicError"/>, <c>B4</c> đếm <see cref="ShowStopper"/>, và
/// <see cref="Minor"/> không nuôi nhận định nào — nó tồn tại để hội đồng ghi lại thứ nhóm nên sửa
/// mà không làm nhóm trượt điều kiện.
/// </remarks>
public static class DemoIssueSeverities
{
    /// <summary>Lỗi nhỏ, không chặn use case nào. KHÔNG nuôi nhận định nào.</summary>
    public const string Minor = "Minor";

    /// <summary>Lỗi logic lập trình nghiêm trọng — mẫu số của <c>B3</c>.</summary>
    public const string LogicError = "LogicError";

    /// <summary>Lỗi ngăn người dùng hoàn thành use case của họ — mẫu số của <c>B4</c>.</summary>
    public const string ShowStopper = "ShowStopper";

    public static readonly IReadOnlyList<string> All = [Minor, LogicError, ShowStopper];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Điểm danh một sinh viên tại một buổi review. Khoá chính GHÉP
/// <see cref="ReviewSessionId"/> + <see cref="StudentId"/> — Database Design §8.6.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-OBS-07 · Nuôi nhận định <c>C5</c> · Điều kiện đóng buổi của FR-OBS-10.
/// </para>
/// <para>
/// Khoá chính ghép CHÍNH LÀ khoá nghiệp vụ nên bảng không có cột <c>Id</c> riêng: một sinh viên
/// không bao giờ có hai dòng điểm danh ở cùng một buổi.
/// </para>
/// <para>
/// <b>Đừng nhầm với nhận định <c>S2</c></b>: bảng này là điểm danh BUỔI REVIEW (dữ liệu của
/// <c>C5</c>, trụ External). Tỉ lệ dự họp với GVHD của <c>S2</c> là một con số GVHD nhập tay qua
/// FR-OBS-01, thuộc trụ Internal, và không bao giờ được suy ra từ bảng này.
/// </para>
/// </remarks>
public class AttendanceRecord
{
    public int ReviewSessionId { get; set; }

    /// <summary><c>Students.UserId</c>.</summary>
    public int StudentId { get; set; }

    public bool IsPresent { get; set; }

    /// <summary>TUỲ CHỌN — vắng không có lý do vẫn ghi nhận được (FR-OBS-07).</summary>
    public string? AbsenceReason { get; set; }

    /// <summary><c>Lecturers.UserId</c> — thư ký hoặc thành viên hội đồng đã điểm danh.</summary>
    public int RecordedByLecturerId { get; set; }

    public DateTime RecordedAt { get; set; }

    public ReviewSession ReviewSession { get; set; } = null!;
    public Student Student { get; set; } = null!;
    public Lecturer RecordedByLecturer { get; set; } = null!;
}
