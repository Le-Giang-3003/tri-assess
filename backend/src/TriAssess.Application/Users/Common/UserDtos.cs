using TriAssess.Application.Common.Models;

namespace TriAssess.Application.Users.Common;

/// <summary>Một dòng của <c>GET /users</c> — api doc §4.1.1 <c>UserListItem</c>.</summary>
public sealed record UserListItemDto
{
    public required int Id { get; init; }
    public required string Email { get; init; }
    public required string FullName { get; init; }

    /// <summary>Sắp theo tên.</summary>
    public required IReadOnlyList<string> Roles { get; init; }

    public required bool IsActive { get; init; }
    public required DateTime? LastLoginAt { get; init; }
    public required string? StudentCode { get; init; }
    public required string? LecturerCode { get; init; }

    /// <summary>Chữ thường; <c>null</c> nếu không phải sinh viên hoặc chưa khai.</summary>
    public required string? GitHubUsername { get; init; }
}

/// <summary>Một role của tài khoản kèm ai quản nó — api doc §4.1.1 <c>UserRole</c>.</summary>
public sealed record UserRoleDto
{
    public required string Name { get; init; }
    public required DateTime AssignedAt { get; init; }

    /// <summary><c>Import</c> (Lecturer, Student — frontend khoá nút) · <c>Admin</c> (Admin, ProgramManager).</summary>
    public required string ManagedBy { get; init; }
}

/// <summary>Response của <c>GET /users/{id}</c> — api doc §4.1.1 <c>UserDetail</c>.</summary>
public sealed record UserDetailDto
{
    public required int Id { get; init; }
    public required string Email { get; init; }
    public required string FullName { get; init; }
    public required bool IsActive { get; init; }
    public required DateTime? LastLoginAt { get; init; }
    public required IReadOnlyList<UserRoleDto> Roles { get; init; }
    public required UserStudentProfileDto? Student { get; init; }
    public required UserLecturerProfileDto? Lecturer { get; init; }
    public required bool HasPassword { get; init; }
    public required bool GoogleLinked { get; init; }

    /// <summary>Khác <c>null</c> và ở tương lai = đang bị khoá tạm (NFR-06).</summary>
    public required DateTime? LockoutEndAt { get; init; }

    public required UserPrivacyNoticeSummaryDto PrivacyNotice { get; init; }

    /// <summary>Hiện luôn ba mảng rỗng — module ACD và SCH chưa có dữ liệu phân công.</summary>
    public required AssignmentsDto Assignments { get; init; }

    public required DateTime CreatedAt { get; init; }
}

public sealed record UserStudentProfileDto
{
    public required string StudentCode { get; init; }
    public required string? Major { get; init; }
    public required string? Cohort { get; init; }
    public required string? GitHubUsername { get; init; }
}

public sealed record UserLecturerProfileDto
{
    public required string LecturerCode { get; init; }
    public required string? Department { get; init; }
}

/// <summary>
/// Bản xác nhận gần nhất. KHÔNG có lựa chọn nghiên cứu — đó là việc riêng của người dùng.
/// </summary>
public sealed record UserPrivacyNoticeSummaryDto
{
    public required int? AcknowledgedVersion { get; init; }
    public required DateTime? AcknowledgedAt { get; init; }
}

/// <summary>Response của cấp và thu hồi role — api doc §4.1.4.</summary>
public sealed record UserRolesResponse
{
    public required int UserId { get; init; }

    /// <summary>Tập role SAU thao tác, sắp theo tên.</summary>
    public required IReadOnlyList<UserRoleDto> Roles { get; init; }
}

/// <summary>Bản chiếu tối thiểu của người thực hiện một thao tác — dùng ở audit log và phiên bản thông báo.</summary>
public sealed record UserReferenceDto
{
    public required int Id { get; init; }
    public required string Email { get; init; }
    public required string FullName { get; init; }
}
