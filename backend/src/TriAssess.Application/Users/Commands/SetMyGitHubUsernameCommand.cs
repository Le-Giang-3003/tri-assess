using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Application.Users.Commands;

/// <summary>FR-USR-04 · Sinh viên tự khai hoặc đổi GitHub username — api doc §4.1.8.</summary>
public sealed record SetMyGitHubUsernameCommand(string GitHubUsername) : IRequest<MyGitHubUsernameResponse>;

/// <summary>Response của <see cref="SetMyGitHubUsernameCommand"/> — giá trị ĐÃ LƯU (chữ thường).</summary>
public sealed record MyGitHubUsernameResponse
{
    public required string GitHubUsername { get; init; }
}

public sealed partial class SetMyGitHubUsernameCommandValidator : AbstractValidator<SetMyGitHubUsernameCommand>
{
    public SetMyGitHubUsernameCommandValidator()
    {
        RuleFor(x => x.GitHubUsername)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("gitHubUsername là bắt buộc.")
            .MaximumLength(39).WithMessage("GitHub username dài tối đa 39 ký tự.")
            .Must(BeAGitHubUsername)
            .WithMessage("GitHub username chỉ gồm chữ, số và gạch nối; không bắt đầu hay kết thúc bằng gạch nối; không có hai gạch nối liền nhau.");
    }

    /// <summary>Luật đặt tên của GitHub (SRS 1.2 FR-USR-04).</summary>
    public static bool BeAGitHubUsername(string value) => GitHubUsernamePattern().IsMatch(value);

    [GeneratedRegex("^[A-Za-z0-9](?:[A-Za-z0-9]|-(?=[A-Za-z0-9])){0,38}$")]
    private static partial Regex GitHubUsernamePattern();
}

/// <summary>
/// FR-USR-04 · Lưu GitHub username của sinh viên đang gọi. Đổi được bất cứ lúc nào; gửi lại đúng
/// username đang giữ thì không ghi gì.
/// </summary>
/// <remarks>
/// <para>
/// Lưu CHỮ THƯỜNG: GitHub không phân biệt hoa thường, và nhờ vậy unique index ép trùng đúng trên cả
/// SQL Server lẫn SQLite. Không khoá sau niêm phong — số đo đã niêm phong được lưu ở
/// <c>MetricValues</c>, đổi username chỉ có hiệu lực cho lần đo sau (SRS 1.2).
/// </para>
/// <para>
/// Hai sinh viên khai cùng username cùng lúc: cả hai qua bước kiểm, unique index chặn người sau —
/// bắt lỗi đó và trả <c>GITHUB_USERNAME_TAKEN</c> như khi kiểm thấy trước (CLAUDE.md §2.5).
/// Response KHÔNG nói ai đang giữ username; chỉ ADM tra được (api doc §4.1.6).
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · GITHUB_USERNAME_TAKEN · NOT_FOUND (tài khoản không có hồ sơ sinh viên).</para>
/// </remarks>
public sealed class SetMyGitHubUsernameCommandHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<SetMyGitHubUsernameCommand, MyGitHubUsernameResponse>
{
    public async Task<MyGitHubUsernameResponse> Handle(
        SetMyGitHubUsernameCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var username = request.GitHubUsername.Trim().ToLowerInvariant();

        var student = await db.Students.FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("hồ sơ sinh viên", userId);

        if (student.GitHubUsername == username)
        {
            return new MyGitHubUsernameResponse { GitHubUsername = username };
        }

        if (await IsTakenByAnotherStudentAsync(username, userId, cancellationToken))
        {
            throw UserErrors.GitHubUsernameTaken();
        }

        student.GitHubUsername = username;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            if (await IsTakenByAnotherStudentAsync(username, userId, cancellationToken))
            {
                throw UserErrors.GitHubUsernameTaken();
            }

            throw;
        }

        return new MyGitHubUsernameResponse { GitHubUsername = username };
    }

    private Task<bool> IsTakenByAnotherStudentAsync(string username, int userId, CancellationToken cancellationToken) =>
        db.Students.AnyAsync(s => s.GitHubUsername == username && s.UserId != userId, cancellationToken);
}
