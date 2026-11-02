using TriAssess.Domain.Academic;

namespace TriAssess.Domain.Scheduling;

/// <summary>
/// Khuôn giờ của MỘT ngày review, dùng để sinh <see cref="TimeSlot"/>. Khoá chính tự nhiên là
/// <see cref="SlotNumber"/> — Database Design §6.1.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-SCH-01, BR-10. Chủ sở hữu: <b>Admin</b> — đây là cấu hình vận hành kỹ thuật
/// (giờ làm việc của trường), không phải cấu hình nghiệp vụ đánh giá.
/// </para>
/// <para>
/// <b>Đổi khuôn KHÔNG ảnh hưởng slot đã sinh</b> (tiêu chí chấp nhận của FR-SCH-01). Đó là lý do
/// <see cref="TimeSlot"/> lưu <c>StartAt</c>/<c>EndAt</c> tuyệt đối chứ không trỏ khoá ngoại về
/// bảng này: một mốc đã mở đăng ký slot thì giờ của nó phải đứng yên, kể cả khi Admin sửa khuôn
/// cho kỳ sau.
/// </para>
/// </remarks>
public class DailySlotTemplate
{
    /// <summary>1–5. Khoá chính tự nhiên (Database Design §0 — ngoại lệ cho lookup được seed).</summary>
    public byte SlotNumber { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    /// <summary>Vô hiệu hoá, không xoá — slot đã sinh vẫn phải tra lại được khuôn gốc.</summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Năm slot của một ngày review theo BR-10 — giá trị SEED của <see cref="DailySlotTemplate"/>.
/// </summary>
/// <remarks>
/// Đây KHÔNG phải giờ hard-code mà NFR-21 cấm: giờ đang có hiệu lực nằm trong bảng
/// <c>DailySlotTemplates</c> và Admin sửa được qua API. Hằng số ở đây chỉ trả lời câu
/// <i>"database mới khởi tạo bằng gì"</i>.
/// </remarks>
public static class SlotTemplateSeed
{
    /// <summary>Số slot mỗi ngày review (BR-10).</summary>
    public const byte SlotsPerDay = 5;

    /// <summary>Năm khuôn giờ của BR-10, theo đúng thứ tự <c>SlotNumber</c> 1…5.</summary>
    public static readonly IReadOnlyList<(byte SlotNumber, TimeOnly Start, TimeOnly End)> Slots =
    [
        (1, new TimeOnly(7, 0), new TimeOnly(9, 15)),
        (2, new TimeOnly(9, 30), new TimeOnly(11, 45)),
        (3, new TimeOnly(12, 30), new TimeOnly(14, 45)),
        (4, new TimeOnly(15, 0), new TimeOnly(17, 15)),
        (5, new TimeOnly(18, 15), new TimeOnly(20, 30)),
    ];
}

/// <summary>
/// Một slot CỤ THỂ của một mốc — khuôn giờ đã được đặt vào một ngày. Khoá nghiệp vụ:
/// <see cref="RoundId"/> + <see cref="StartAt"/> — Database Design §6.2.
/// </summary>
/// <remarks>
/// Phục vụ: FR-SCH-02 (sinh), FR-SCH-03, FR-SCH-04 (đăng ký rảnh), FR-SCH-05 (xếp lịch).
/// <see cref="SlotNumber"/> được lặp lại ở đây để thuật toán biết slot nào LIỀN KỀ trong cùng một
/// ngày — mục tiêu mềm <i>"slot liên tiếp cho một hội đồng"</i> (SRS §3.2.6.1) cần nó.
/// </remarks>
public class TimeSlot
{
    public int Id { get; set; }

    public int RoundId { get; set; }

    /// <summary>Vị trí trong ngày, 1–5.</summary>
    public byte SlotNumber { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public AssessmentRound Round { get; set; } = null!;

    /// <summary>Độ dài slot — dùng để tính giờ bắt đầu của từng lượt trong slot.</summary>
    public TimeSpan Duration => EndAt - StartAt;
}

/// <summary>
/// Phòng review. Khoá nghiệp vụ: <see cref="Code"/> — Database Design §6.3.
/// </summary>
/// <remarks>
/// Phục vụ: FR-SCH-08, BR-16. <b>Chỉ vô hiệu hoá, không xoá</b>: lịch của một mốc đã đóng vẫn phải
/// đọc được tên phòng, nếu không thì biên bản của kỳ cũ mất thông tin địa điểm.
/// </remarks>
public class Room
{
    public int Id { get; set; }

    /// <summary>Ví dụ <c>BE-301</c>.</summary>
    public string Code { get; set; } = null!;

    public string? Building { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
