using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Scheduling;

/// <summary>
/// Một slot mà một giảng viên khai là rảnh. Khoá nghiệp vụ: <see cref="LecturerId"/> +
/// <see cref="TimeSlotId"/> — Database Design §6.4.
/// </summary>
/// <remarks>
/// Phục vụ: FR-SCH-03, BR-03. <b>Không có trần số slot</b> (BR-03): giảng viên khai càng nhiều thì
/// pha 1 càng dễ có nghiệm, nên hạn chế ở đây chỉ làm hại chính bài toán xếp lịch. Trần khối lượng
/// được áp ở chỗ khác — <c>MaxSessionsPerLecturer</c>, ràng buộc cứng H8.
/// </remarks>
public class LecturerAvailability
{
    /// <summary><c>Lecturers.UserId</c>.</summary>
    public int LecturerId { get; set; }

    public int TimeSlotId { get; set; }

    public DateTime CreatedAt { get; set; }

    public Lecturer Lecturer { get; set; } = null!;
    public TimeSlot TimeSlot { get; set; } = null!;
}

/// <summary>
/// Một slot mà một nhóm khai là rảnh. Khoá nghiệp vụ: <see cref="TeamId"/> +
/// <see cref="TimeSlotId"/> — Database Design §6.5.
/// </summary>
/// <remarks>
/// Phục vụ: FR-SCH-04, BR-04. Khác <see cref="LecturerAvailability"/> ở hai điểm, và cả hai đều là
/// yêu cầu của BR-04: nhóm phải khai ĐÚNG <c>RequiredTeamSlots</c> dòng, và cả tập được lưu trong
/// MỘT transaction — nửa tập là trạng thái vô nghĩa với thuật toán xếp lịch.
/// <see cref="RegisteredByStudentId"/> giữ lại <i>ai</i> đã khai, vì chỉ leader được khai (BR-05).
/// </remarks>
public class TeamAvailability
{
    public int TeamId { get; set; }

    public int TimeSlotId { get; set; }

    /// <summary><c>Students.UserId</c> của leader đã khai (BR-05).</summary>
    public int RegisteredByStudentId { get; set; }

    public DateTime CreatedAt { get; set; }

    public Academic.Team Team { get; set; } = null!;
    public TimeSlot TimeSlot { get; set; } = null!;
    public Student RegisteredByStudent { get; set; } = null!;
}
