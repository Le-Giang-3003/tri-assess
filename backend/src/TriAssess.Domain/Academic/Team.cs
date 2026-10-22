using TriAssess.Domain.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Academic;

/// <summary>
/// Một đề tài đã đăng ký và nhóm của nó (1–1 trong một kỳ). Khoá nghiệp vụ:
/// <see cref="TermId"/> + <see cref="ProjectCode"/> — Database Design §3.3.
/// </summary>
/// <remarks>Phục vụ: FR-ACD-02 (import), FR-ACD-03 (tạo tay), FR-ACD-05 (leader sửa mô tả).</remarks>
public class Team : IAuditable
{
    public int Id { get; set; }

    public int TermId { get; set; }

    /// <summary>Ví dụ <c>FA26SE121</c>. Khoá để import khớp dòng — không bao giờ đổi (FR-ACD-02).</summary>
    public string ProjectCode { get; set; } = null!;

    public string NameEn { get; set; } = null!;
    public string? NameVi { get; set; }

    /// <summary>Chỉ leader của nhóm sửa được (FR-ACD-05, BR-05).</summary>
    public string? Description { get; set; }

    /// <summary><see cref="TeamStatuses"/>. Nhóm <c>Suspended</c> KHÔNG được xếp lịch.</summary>
    public string Status { get; set; } = TeamStatuses.Active;

    /// <summary>Lần import đã tạo nhóm; <c>null</c> với nhóm PM tạo tay (FR-ACD-03).</summary>
    public int? ImportBatchId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Term Term { get; set; } = null!;
    public ImportBatch? ImportBatch { get; set; }

    public ICollection<TeamMember> Members { get; set; } = new List<TeamMember>();
    public ICollection<TeamSupervisor> Supervisors { get; set; } = new List<TeamSupervisor>();
}

/// <summary>Ba trạng thái của một nhóm — Database Design §3.3.</summary>
public static class TeamStatuses
{
    public const string Active = "Active";

    /// <summary>Tạm dừng — KHÔNG được xếp lịch.</summary>
    public const string Suspended = "Suspended";

    public const string Completed = "Completed";

    public static readonly IReadOnlyList<string> All = [Active, Suspended, Completed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Thành viên nhóm và leader — NGUỒN của phân công Student Leader / Member. Khoá nghiệp vụ:
/// <see cref="TeamId"/> + <see cref="StudentId"/> — Database Design §3.4.
/// </summary>
/// <remarks>
/// Phục vụ: FR-ACD-02, BR-05. <see cref="IsLeader"/> là thứ mở mọi thao tác ghi của nhóm (BR-05),
/// nên nó được ép bằng unique index CÓ ĐIỀU KIỆN: mỗi nhóm ĐÚNG MỘT leader.
/// </remarks>
public class TeamMember
{
    public int TeamId { get; set; }

    /// <summary><c>Students.UserId</c> — khoá chính dùng chung với <c>Users</c>.</summary>
    public int StudentId { get; set; }

    /// <summary>Mỗi nhóm đúng một leader (unique index có điều kiện).</summary>
    public bool IsLeader { get; set; }

    public DateTime JoinedAt { get; set; }

    public Team Team { get; set; } = null!;
    public Student Student { get; set; } = null!;
}

/// <summary>
/// Phân công GVHD — NGUỒN CON NGƯỜI của trụ Internal. Khoá nghiệp vụ:
/// <see cref="TeamId"/> + <see cref="LecturerId"/> — Database Design §3.5.
/// </summary>
/// <remarks>
/// Phục vụ: BR-01 (GVHD là phân công, không phải role), BR-02 (GVHD không ngồi hội đồng của nhóm
/// mình), BR-13 (tối đa <see cref="AcademicDefaults.MaxSupervisorsPerTeam"/> GVHD, một người là chính).
/// </remarks>
public class TeamSupervisor
{
    public int TeamId { get; set; }

    /// <summary><c>Lecturers.UserId</c>.</summary>
    public int LecturerId { get; set; }

    /// <summary>GVHD chính; mỗi nhóm tối đa một (unique index có điều kiện).</summary>
    public bool IsPrimary { get; set; }

    public Team Team { get; set; } = null!;
    public Lecturer Lecturer { get; set; } = null!;
}
