using TriAssess.Domain.Common;

namespace TriAssess.Domain.Identity;

/// <summary>
/// Hồ sơ sinh viên, 1–1 với <see cref="User"/> qua khoá chính dùng chung.
/// Khoá nghiệp vụ: <see cref="StudentCode"/>.
/// </summary>
/// <remarks>
/// Phục vụ: FR-ACD-02 (import), FR-USR-04 (tự khai GitHub username), FR-ANL-01 (quy commit cho sinh viên).
/// <para>
/// <see cref="GitHubUsername"/> phải DUY NHẤT trong toàn bộ sinh viên, không chỉ trong một nhóm:
/// Analytics Engine quy commit và pull request cho sinh viên qua cột này, hai người khai trùng
/// thì nhận định A1 (code có đúng chủ) mất căn cứ.
/// </para>
/// </remarks>
public class Student : IAuditable
{
    /// <summary>Khoá chính dùng chung với <see cref="User"/>.</summary>
    public int UserId { get; set; }

    public string StudentCode { get; set; } = null!;
    public string? Major { get; set; }
    public string? Cohort { get; set; }
    public string? GitHubUsername { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;
}
