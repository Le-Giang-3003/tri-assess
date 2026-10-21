using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Users.Commands;

/// <summary>
/// FR-USR-04 · ADM gỡ GitHub username của một sinh viên khi nó bị chiếm — api doc §4.1.6.
/// </summary>
/// <param name="Reason">Bắt buộc, 1–500 ký tự.</param>
public sealed record ReleaseGitHubUsernameCommand(int UserId, string Reason) : IRequest<GitHubUsernameReleaseResponse>;

/// <summary>Response của <see cref="ReleaseGitHubUsernameCommand"/>.</summary>
public sealed record GitHubUsernameReleaseResponse
{
    public required int UserId { get; init; }
    public required string ReleasedGitHubUsername { get; init; }
}

public sealed class ReleaseGitHubUsernameCommandValidator : AbstractValidator<ReleaseGitHubUsernameCommand>
{
    public ReleaseGitHubUsernameCommandValidator()
    {
        RuleFor(x => x.Reason)
            .Cascade(CascadeMode.Stop)
            .Must(r => !string.IsNullOrWhiteSpace(r)).WithMessage("reason là bắt buộc.")
            .MaximumLength(500).WithMessage("reason dài tối đa 500 ký tự.");
    }
}

/// <summary>
/// FR-USR-04 · Đặt GitHub username của sinh viên về trống, để người bị chiếm khai được, và ghi lý do
/// vào <c>AuditLogs</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ghi HAI dòng audit trong CÙNG một lần lưu: dòng <c>Update</c> của interceptor cho bảng
/// <c>Students</c>, và dòng <c>GitHubUsernameReleased</c> chứa lý do — interceptor chỉ giữ giá trị
/// cũ/mới, không có chỗ cho lý do. Một lần lưu nên không thể có cái này mà thiếu cái kia.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · GITHUB_USERNAME_NOT_SET · NOT_FOUND.</para>
/// </remarks>
public sealed class ReleaseGitHubUsernameCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<ReleaseGitHubUsernameCommand, GitHubUsernameReleaseResponse>
{
    public async Task<GitHubUsernameReleaseResponse> Handle(
        ReleaseGitHubUsernameCommand request,
        CancellationToken cancellationToken)
    {
        var student = await db.Students.FirstOrDefaultAsync(s => s.UserId == request.UserId, cancellationToken)
            ?? throw new NotFoundException("sinh viên", request.UserId);

        var released = student.GitHubUsername ?? throw UserErrors.GitHubUsernameNotSet();

        student.GitHubUsername = null;

        db.AuditLogs.Add(new AuditLog
        {
            UserId = currentUser.UserId,
            Action = AuditActions.GitHubUsernameReleased,
            EntityType = nameof(Student),
            EntityId = student.UserId.ToString(),
            NewValues = JsonSerializer.Serialize(new { gitHubUsername = released, reason = request.Reason.Trim() }),
            IpAddress = currentUser.IpAddress,
            CreatedAt = clock.UtcNow,
        });

        await db.SaveChangesAsync(cancellationToken);

        return new GitHubUsernameReleaseResponse { UserId = student.UserId, ReleasedGitHubUsername = released };
    }
}
