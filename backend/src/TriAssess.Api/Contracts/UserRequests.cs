using TriAssess.Application.Common.Models;

namespace TriAssess.Api.Contracts;

// Contract HTTP của module USR — api doc §4.1. Mọi field nullable để thiếu field thì validator trả
// VALIDATION_FAILED có tên field, thay vì model binding im lặng gán giá trị mặc định.

/// <summary>Query của <c>GET /users</c> — api doc §4.1.2.</summary>
public sealed class ListUsersRequest
{
    public string? Q { get; init; }
    public string? Role { get; init; }
    public bool? IsActive { get; init; }
    public string? GitHubUsername { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Paging.DefaultPageSize;
    public string? Sort { get; init; }
}

/// <summary>Body của <c>POST /users</c> — <c>docs/api/usr.md</c>.</summary>
/// <param name="Password">Để trống thì tài khoản chỉ đăng nhập bằng Google.</param>
/// <param name="Role"><c>Admin</c> hoặc <c>ProgramManager</c>; để trống thì chưa cấp role nào.</param>
/// <param name="LecturerCode">Khai thì tạo kèm hồ sơ giảng viên; bắt buộc khi <paramref name="Role"/> là <c>ProgramManager</c>.</param>
public sealed record CreateUserRequest(
    string Email,
    string FullName,
    string? Password,
    string? Role,
    string? LecturerCode,
    string? Department);

/// <summary>Body của <c>PUT /users/{id}</c> — <c>docs/api/usr.md</c>. Field tuỳ chọn để trống là xoá giá trị cũ.</summary>
public sealed record UpdateUserRequest(
    string? Email,
    string? FullName,
    string? StudentCode,
    string? Major,
    string? Cohort,
    string? GitHubUsername,
    string? LecturerCode,
    string? Department);

/// <summary>Body của <c>POST /users/{id}/github-username/release</c> — api doc §4.1.6.</summary>
public sealed record ReleaseGitHubUsernameRequest(string? Reason);

/// <summary>Body của <c>PUT /me/github-username</c> — api doc §4.1.8.</summary>
public sealed record SetGitHubUsernameRequest(string? GitHubUsername);

/// <summary>Query của <c>GET /audit-logs</c> — api doc §4.1.7.</summary>
/// <remarks>
/// Thời gian nhận <c>DateTimeOffset</c> rồi đổi sang UTC: model binding của <c>DateTime</c> đổi chuỗi
/// có hậu tố <c>Z</c> sang giờ máy chủ, làm lệch khoảng lọc.
/// </remarks>
public sealed class ListAuditLogsRequest
{
    public DateTimeOffset? FromAt { get; init; }
    public DateTimeOffset? ToAt { get; init; }
    public int? UserId { get; init; }
    public string? EntityType { get; init; }
    public string? EntityId { get; init; }
    public string? Action { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

/// <summary>Body của <c>POST /privacy-notice/versions</c> — api doc §4.1.10.</summary>
public sealed record PublishPrivacyNoticeRequest(
    string? DataCollected,
    string? Purposes,
    string? Retention,
    string? LlmDisclosure,
    string? Contact,
    DateTimeOffset? EffectiveAt);

/// <summary>Query của <c>GET /privacy-notice/acknowledgements</c> — api doc §4.1.10.</summary>
public sealed class ListPrivacyNoticeAcknowledgementsRequest
{
    public int? Version { get; init; }
    public bool Acknowledged { get; init; }
    public string? Role { get; init; }
    public string? Q { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

/// <summary>Body của <c>POST /reports/permission</c> — <c>docs/api/usr.md</c> (FR-USR-06).</summary>
public sealed record StartPermissionReportRequest(
    int? TermId,
    int? RoundId,
    int? TeamId,
    string? Role,
    string? Format);

/// <summary>Query của <c>GET /reports/permission/conflicts</c> — <c>docs/api/usr.md</c> (FR-USR-06).</summary>
public sealed class PermissionConflictsRequest
{
    public int? TermId { get; init; }
    public int? RoundId { get; init; }
    public int? TeamId { get; init; }
}

/// <summary>Query của <c>GET /reports/permission</c> — <c>docs/api/usr.md</c> (FR-USR-06).</summary>
public sealed class ListPermissionReportsRequest
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Paging.DefaultPageSize;
}
