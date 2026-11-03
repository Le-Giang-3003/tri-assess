using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;

namespace TriAssess.Application.Auth.Queries;

/// <summary>
/// FR-AUTH-01 · Lấy principal hiện tại: account role, PHÂN CÔNG, và trạng thái privacy notice.
/// Frontend gọi ngay sau khi đăng nhập để dựng menu và routing.
/// </summary>
public sealed record GetCurrentUserQuery : IRequest<CurrentUserDto>;

/// <summary>
/// FR-AUTH-01 · Đọc principal của người gọi.
/// Các bước: tra tài khoản kèm hồ sơ sinh viên hoặc giảng viên · lấy danh sách role ·
/// lấy phân công · dựng trạng thái privacy notice.
/// </summary>
/// <remarks>
/// <para>
/// ĐÂY LÀ DỮ LIỆU ĐỂ VẼ GIAO DIỆN, KHÔNG PHẢI ĐỂ PHÂN QUYỀN. Frontend ẩn một nút dựa vào
/// <c>assignments</c> là tiện lợi cho người dùng; backend vẫn phải kiểm đủ ba lớp ở mọi endpoint
/// (NFR-05). Một client sửa response này không giành được quyền gì.
/// </para>
/// <para>
/// Endpoint này được MIỄN TRỪ khỏi màn chặn của BR-38 — nếu bị chặn thì người dùng không bao giờ
/// biết mình cần xác nhận gì.
/// </para>
/// <para>
/// Lỗi: UNAUTHENTICATED · TOKEN_EXPIRED · ACCOUNT_INACTIVE (do <c>AccountGateMiddleware</c> trả
/// trước khi vào handler — api doc §3.10).
/// </para>
/// </remarks>
public sealed class GetCurrentUserQueryHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    SessionIssuer sessionIssuer,
    IAssignmentGuard assignmentGuard)
    : IRequestHandler<GetCurrentUserQuery, CurrentUserDto>
{
    public async Task<CurrentUserDto> Handle(
        GetCurrentUserQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.Student)
            .Include(u => u.Lecturer)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("tài khoản", userId);

        var roles = await db.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.Role.Name)
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);

        var privacyNotice = await sessionIssuer.BuildPrivacyNoticeStateAsync(userId, cancellationToken);

        return new CurrentUserDto
        {
            User = new CurrentUserAccountDto
            {
                Id = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                IsActive = user.IsActive,
                LastLoginAt = user.LastLoginAt,
                HasPassword = user.HasPassword,
                GoogleLinked = user.IsGoogleLinked,
            },
            Roles = roles,
            Student = user.Student is null
                ? null
                : new CurrentUserStudentDto
                {
                    StudentCode = user.Student.StudentCode,
                    GitHubUsername = user.Student.GitHubUsername,
                    Major = user.Student.Major,
                    Cohort = user.Student.Cohort,
                },
            Lecturer = user.Lecturer is null
                ? null
                : new CurrentUserLecturerDto
                {
                    LecturerCode = user.Lecturer.LecturerCode,
                    Department = user.Lecturer.Department,
                },

            // Ba danh sách phân công đi qua IAssignmentGuard — CÙNG service với lớp 2 của NFR-05,
            // nên thứ frontend thấy ở đây và thứ backend dùng để chặn không bao giờ lệch nhau.
            // `councilMemberships` vẫn rỗng cho tới khi module SCH có CouncilMembers; hợp đồng API
            // không đổi khi nó lên (api doc §3.10).
            Assignments = await assignmentGuard.GetAssignmentsAsync(userId, cancellationToken),

            PrivacyNotice = privacyNotice,
        };
    }
}

/// <summary>Response của <see cref="GetCurrentUserQuery"/>. Khớp <c>MeResponse</c> ở api doc §3.10.</summary>
public sealed record CurrentUserDto
{
    public required CurrentUserAccountDto User { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }

    /// <summary><c>null</c> nếu không phải sinh viên.</summary>
    public required CurrentUserStudentDto? Student { get; init; }

    /// <summary><c>null</c> nếu không phải giảng viên.</summary>
    public required CurrentUserLecturerDto? Lecturer { get; init; }

    public required AssignmentsDto Assignments { get; init; }
    public required PrivacyNoticeStateDto PrivacyNotice { get; init; }
}

public sealed record CurrentUserAccountDto
{
    public required int Id { get; init; }
    public required string Email { get; init; }
    public required string FullName { get; init; }

    /// <summary>Luôn <c>true</c> ở đây — tài khoản không hoạt động thì không đăng nhập được.</summary>
    public required bool IsActive { get; init; }

    public required DateTime? LastLoginAt { get; init; }

    /// <summary>Quyết định màn hình tài khoản hiện "Đặt mật khẩu" hay "Đổi mật khẩu".</summary>
    public required bool HasPassword { get; init; }

    public required bool GoogleLinked { get; init; }
}

public sealed record CurrentUserStudentDto
{
    public required string StudentCode { get; init; }

    /// <summary><c>null</c> nghĩa là CHƯA khai — frontend nhắc khai (FR-USR-04).</summary>
    public required string? GitHubUsername { get; init; }

    public required string? Major { get; init; }
    public required string? Cohort { get; init; }
}

public sealed record CurrentUserLecturerDto
{
    public required string LecturerCode { get; init; }
    public required string? Department { get; init; }
}
