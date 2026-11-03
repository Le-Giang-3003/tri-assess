using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Scheduling;

/// <summary>
/// Một hội đồng của một mốc. Khoá nghiệp vụ: <see cref="RoundId"/> + <see cref="Code"/> —
/// Database Design §6.7.
/// </summary>
/// <remarks>
/// Phục vụ: FR-SCH-05 (thuật toán lập), FR-SCH-07 (PM lập tay), FR-SCH-13 (thay người).
/// <see cref="ScheduleRunId"/> <c>null</c> nghĩa là hội đồng được lập THỦ CÔNG — giữ lại để truy
/// vết một lần chạy đã sinh ra những hội đồng nào, và để lần áp dụng sau xoá được đúng những hội
/// đồng của lần chạy trước mà không chạm vào hội đồng PM tự lập.
/// </remarks>
public class Council : IAuditable
{
    public int Id { get; set; }

    public int RoundId { get; set; }

    /// <summary>Ví dụ <c>C11-03</c>.</summary>
    public string Code { get; set; } = null!;

    /// <summary><c>null</c> = PM lập thủ công (FR-SCH-07).</summary>
    public int? ScheduleRunId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public AssessmentRound Round { get; set; } = null!;
    public ScheduleRun? ScheduleRun { get; set; }

    public ICollection<CouncilMember> Members { get; set; } = new List<CouncilMember>();
    public ICollection<CouncilSlot> Slots { get; set; } = new List<CouncilSlot>();
}

/// <summary>
/// Một giảng viên trong một hội đồng với một vai — NGUỒN CON NGƯỜI của trụ External. Khoá nghiệp
/// vụ: <see cref="CouncilId"/> + <see cref="LecturerId"/> — Database Design §6.8.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: BR-01 (vai hội đồng là PHÂN CÔNG, không phải account role), BR-02, BR-09, BR-12,
/// FR-SCH-13. Đây là bảng mà <c>IAssignmentGuard</c> đọc để trả lời <i>"người này có ở hội đồng
/// của lượt review này không"</i> — lớp 2 của NFR-05 cho mọi endpoint của OBS và TRI.
/// </para>
/// <para>
/// Khoá nghiệp vụ là (hội đồng, giảng viên) KHÔNG kèm vai: một người không giữ hai vai trong cùng
/// một hội đồng. Số thành viên mỗi vai khớp <c>RoundCouncilRoles</c> là quy tắc <i>(app)</i> —
/// nó trải hai bảng nên SQL không ép được.
/// </para>
/// </remarks>
public class CouncilMember
{
    public int CouncilId { get; set; }

    /// <summary><c>Lecturers.UserId</c>.</summary>
    public int LecturerId { get; set; }

    /// <summary><see cref="CouncilRoles"/> — <c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c>.</summary>
    public string CouncilRole { get; set; } = null!;

    public Council Council { get; set; } = null!;
    public Lecturer Lecturer { get; set; } = null!;
}

/// <summary>
/// Một hội đồng chiếm một slot, tại một phòng. Khoá nghiệp vụ: <see cref="CouncilId"/> +
/// <see cref="TimeSlotId"/> — Database Design §6.9.
/// </summary>
/// <remarks>
/// Phục vụ: FR-SCH-05, FR-SCH-09, BR-11, BR-16. <see cref="RoomId"/> <c>null</c> tới khi pha 2
/// chạy hoặc PM gán tay — và đó là trạng thái HỢP LỆ để công bố lịch: BR-16 cho phép thêm phòng
/// sau khi lịch đã công bố, nên phòng KHÔNG phải điều kiện của FR-SCH-10.
/// </remarks>
public class CouncilSlot : IAuditable
{
    public int Id { get; set; }

    public int CouncilId { get; set; }

    public int TimeSlotId { get; set; }

    /// <summary><c>null</c> tới pha 2 hoặc gán tay (BR-16).</summary>
    public int? RoomId { get; set; }

    /// <summary>Link họp trực tuyến, nếu buổi diễn ra online.</summary>
    public string? MeetingUrl { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Council Council { get; set; } = null!;
    public TimeSlot TimeSlot { get; set; } = null!;
    public Room? Room { get; set; }

    public ICollection<ReviewSession> Sessions { get; set; } = new List<ReviewSession>();
}
