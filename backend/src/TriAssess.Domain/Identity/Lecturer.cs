using TriAssess.Domain.Common;

namespace TriAssess.Domain.Identity;

/// <summary>
/// Hồ sơ giảng viên, 1–1 với <see cref="User"/> qua khoá chính dùng chung.
/// Khoá nghiệp vụ: <see cref="LecturerCode"/>.
/// </summary>
/// <remarks>
/// Phục vụ: FR-ACD-06 (import), FR-SCH-03 (đăng ký lịch rảnh).
/// <para>
/// Supervisor, reviewer, chair và secretary là PHÂN CÔNG theo nhóm và theo mốc (BR-01),
/// không phải thuộc tính của hồ sơ này — chúng sống ở TeamSupervisors và CouncilMembers.
/// </para>
/// </remarks>
public class Lecturer : IAuditable
{
    /// <summary>Khoá chính dùng chung với <see cref="User"/>.</summary>
    public int UserId { get; set; }

    public string LecturerCode { get; set; } = null!;
    public string? Department { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;
}
