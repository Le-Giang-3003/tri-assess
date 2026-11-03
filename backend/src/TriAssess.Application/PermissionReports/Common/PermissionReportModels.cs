namespace TriAssess.Application.PermissionReports.Common;

/// <summary>
/// Bộ lọc của báo cáo phân quyền (FR-USR-06: "lọc được theo kỳ, mốc, nhóm, role"). Mọi field đều
/// tuỳ chọn; nhiều field cùng có thì lấy GIAO.
/// </summary>
/// <param name="Role">
/// Role TÀI KHOẢN (<c>Admin</c>, <c>ProgramManager</c>, <c>Lecturer</c>, <c>Student</c>): chỉ giữ dòng
/// của những người đang giữ role đó.
/// </param>
public sealed record PermissionReportFilter(int? TermId, int? RoundId, int? TeamId, string? Role)
{
    /// <summary>Có giới hạn theo kỳ, mốc hoặc nhóm — tức là không phải báo cáo toàn hệ thống.</summary>
    public bool HasScope => TermId is not null || RoundId is not null || TeamId is not null;
}

/// <summary>Loại của một dòng báo cáo — giá trị cho <see cref="PermissionReportRowDto.Kind"/>.</summary>
public static class PermissionAssignmentKinds
{
    /// <summary>Role tài khoản (<c>UserRoles</c>).</summary>
    public const string AccountRole = "AccountRole";

    /// <summary>Thành viên nhóm (<c>TeamMembers</c>); <c>Role</c> là <c>Leader</c> hoặc <c>Member</c>.</summary>
    public const string TeamMember = "TeamMember";

    /// <summary>GVHD (<c>TeamSupervisors</c>); <c>Role</c> là <c>Primary</c> hoặc <c>Secondary</c>.</summary>
    public const string TeamSupervisor = "TeamSupervisor";

    /// <summary>Thành viên hội đồng (<c>CouncilMembers</c>); <c>Role</c> là vai hội đồng.</summary>
    public const string CouncilMember = "CouncilMember";
}

/// <summary>Loại của một xung đột — giá trị cho <see cref="PermissionConflictDto.Type"/>.</summary>
public static class PermissionConflictTypes
{
    /// <summary>BR-02 · GVHD ngồi hội đồng chấm chính nhóm mình.</summary>
    public const string SupervisorOnOwnCouncil = "SupervisorOnOwnCouncil";

    /// <summary>Số thành viên của một vai trong hội đồng khác <c>RoundCouncilRoles</c>.</summary>
    public const string CouncilRoleCountMismatch = "CouncilRoleCountMismatch";

    /// <summary>Nhóm không có đúng một leader.</summary>
    public const string TeamLeaderCountInvalid = "TeamLeaderCountInvalid";

    /// <summary>Tài khoản đã vô hiệu hoá vẫn còn phân công đang hiệu lực.</summary>
    public const string InactiveUserWithAssignment = "InactiveUserWithAssignment";
}

/// <summary>
/// Một dòng báo cáo: một cặp <i>người × (role hoặc phân công)</i> (FR-USR-06). Field không áp dụng
/// cho loại dòng đó là <c>null</c> — ví dụ dòng role tài khoản không có nhóm hay mốc.
/// </summary>
public sealed record PermissionReportRowDto
{
    public required int UserId { get; init; }
    public required string Email { get; init; }
    public required string FullName { get; init; }

    /// <summary>Mã sinh viên hoặc mã giảng viên; <c>null</c> với tài khoản không có hồ sơ.</summary>
    public string? PersonCode { get; init; }

    public required bool IsActive { get; init; }

    /// <summary>Một giá trị của <see cref="PermissionAssignmentKinds"/>.</summary>
    public required string Kind { get; init; }

    public required string Role { get; init; }

    public string? TermCode { get; init; }
    public int? TeamId { get; init; }
    public string? ProjectCode { get; init; }
    public int? RoundId { get; init; }
    public string? RoundName { get; init; }
    public int? CouncilId { get; init; }
    public string? CouncilCode { get; init; }

    /// <summary>
    /// Ngày cấp: <c>UserRoles.AssignedAt</c> hoặc <c>TeamMembers.JoinedAt</c>. <c>null</c> với GVHD
    /// và thành viên hội đồng — hai bảng đó không lưu thời điểm phân công.
    /// </summary>
    public DateTime? GrantedAt { get; init; }
}

/// <summary>
/// Một xung đột mà mục kiểm tra phát hiện (FR-USR-06). Field nào không liên quan tới loại xung đột
/// đó là <c>null</c>; <see cref="Detail"/> là câu tiếng Việt đọc được ngay.
/// </summary>
public sealed record PermissionConflictDto
{
    /// <summary>Một giá trị của <see cref="PermissionConflictTypes"/>.</summary>
    public required string Type { get; init; }

    public required string Detail { get; init; }

    public int? UserId { get; init; }
    public string? Email { get; init; }
    public string? FullName { get; init; }
    public int? TeamId { get; init; }
    public string? ProjectCode { get; init; }
    public int? RoundId { get; init; }
    public string? RoundName { get; init; }
    public int? CouncilId { get; init; }
    public string? CouncilCode { get; init; }
    public string? CouncilRole { get; init; }
    public int? ExpectedCount { get; init; }
    public int? ActualCount { get; init; }
}

/// <summary>Toàn bộ nội dung của một lần xuất — thứ mà exporter ghi ra file.</summary>
public sealed record PermissionReportDto(
    PermissionReportFilter Filter,
    DateTime GeneratedAt,
    IReadOnlyList<PermissionReportRowDto> Rows,
    IReadOnlyList<PermissionConflictDto> Conflicts);

/// <summary>Định dạng file của báo cáo phân quyền (FR-USR-06: "Xuất Excel và CSV").</summary>
public static class PermissionReportFormats
{
    public const string Xlsx = "Xlsx";
    public const string Csv = "Csv";

    public static readonly IReadOnlyList<string> All = [Xlsx, Csv];
}
