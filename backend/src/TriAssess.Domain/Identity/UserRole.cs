namespace TriAssess.Domain.Identity;

/// <summary>
/// Gán account role cho tài khoản. Quan hệ NHIỀU–NHIỀU vì một Program Manager
/// thường đồng thời là Lecturer (BR-01). Khoá nghiệp vụ: (<see cref="UserId"/>, <see cref="RoleId"/>).
/// </summary>
/// <remarks>Phục vụ: FR-USR-01.</remarks>
public class UserRole
{
    public int UserId { get; set; }
    public int RoleId { get; set; }
    public DateTime AssignedAt { get; set; }

    public User User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}
