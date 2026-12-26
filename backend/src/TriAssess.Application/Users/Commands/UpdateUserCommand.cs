using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Users.Commands;

/// <summary>
/// FR-USR-01 · Admin sửa thông tin của một tài khoản bất kỳ — <c>docs/api/usr.md</c> <c>PUT /users/{id}</c>.
/// </summary>
/// <remarks>
/// Thay TOÀN BỘ: field tuỳ chọn để trống là xoá giá trị cũ. Các field sinh viên chỉ khai cho tài khoản có
/// hồ sơ sinh viên, field giảng viên tương tự; role và trạng thái có endpoint riêng.
/// </remarks>
public sealed record UpdateUserCommand(
    int UserId,
    string Email,
    string FullName,
    string? StudentCode,
    string? Major,
    string? Cohort,
    string? GitHubUsername,
    string? LecturerCode,
    string? Department) : IRequest<UserDetailDto>;

public sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email là bắt buộc.")
            .MaximumLength(256)
            .EmailAddress().WithMessage("Email không đúng định dạng.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Họ tên là bắt buộc.")
            .MaximumLength(150);

        RuleFor(x => x.StudentCode).MaximumLength(20);
        RuleFor(x => x.Major).MaximumLength(50);
        RuleFor(x => x.Cohort).MaximumLength(10);
        RuleFor(x => x.LecturerCode).MaximumLength(20);
        RuleFor(x => x.Department).MaximumLength(100);

        RuleFor(x => x.GitHubUsername!)
            .Must(value => SetMyGitHubUsernameCommandValidator.BeAGitHubUsername(value.Trim()))
            .WithMessage("GitHub username chỉ gồm chữ, số và gạch nối, tối đa 39 ký tự; không bắt đầu hay kết thúc bằng gạch nối; không có hai gạch nối liền nhau.")
            .When(x => !string.IsNullOrWhiteSpace(x.GitHubUsername));
    }
}

/// <summary>
/// FR-USR-01 · Ghi thông tin mới của tài khoản và hồ sơ sinh viên / giảng viên đi kèm trong MỘT lần lưu;
/// đổi email thì gỡ liên kết Google, thu hồi phiên và huỷ link đặt lại mật khẩu cũ.
/// </summary>
/// <remarks>
/// <para>
/// <b>Rộng hơn <c>FR-USR-01</c> bản 29/10/2026</b> (*"hồ sơ chỉ đổi qua import; email và mã số không bao giờ
/// đổi"*) — nhóm yêu cầu thêm ngày 2026-12-26, chờ GVHD chốt. Hệ quả: import nhận người cũ bằng email và mã
/// số, nên file import còn giá trị cũ sẽ báo <c>IDENTITY_MISMATCH</c>, hoặc tạo người thứ hai nếu cả hai đã đổi.
/// </para>
/// <para>
/// Đổi email phải gỡ <c>GoogleSubjectId</c>: đăng nhập Google khớp theo <c>sub</c> trước, nên giữ lại thì
/// Google cũ vẫn vào được còn email mới bị từ chối. Admin đổi email của CHÍNH MÌNH thì không bị thu hồi
/// phiên — gõ sai mà bị đăng xuất ngay thì Admin duy nhất tự khoá mình ngoài hệ thống.
/// </para>
/// <para>
/// Bốn khoá duy nhất kiểm trước để trả đúng mã lỗi; hai request song song thì unique index chặn và nhánh
/// <c>DbUpdateException</c> đọc lại để biết khoá nào vỡ (CLAUDE.md §2.5).
/// </para>
/// <para>
/// Lỗi: VALIDATION_FAILED · USER_EMAIL_TAKEN · STUDENT_CODE_TAKEN · LECTURER_CODE_TAKEN ·
/// GITHUB_USERNAME_TAKEN · CONFLICT · NOT_FOUND.
/// </para>
/// </remarks>
public sealed class UpdateUserCommandHandler(
    IApplicationDbContext db,
    UserDetailReader reader,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<UpdateUserCommand, UserDetailDto>
{
    public async Task<UserDetailDto> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await db.Users
            .Include(u => u.Student)
            .Include(u => u.Lecturer)
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new NotFoundException("tài khoản", request.UserId);

        var keys = new Keys(
            user.Id,
            request.Email.Trim(),
            Clean(request.StudentCode),
            Clean(request.LecturerCode),
            Clean(request.GitHubUsername)?.ToLowerInvariant());

        EnsureProfileFieldsMatch(user, request, keys);
        await EnsureKeysFreeAsync(keys, cancellationToken);

        if (!string.Equals(user.Email, keys.Email, StringComparison.OrdinalIgnoreCase))
        {
            await ResetSignInAsync(user, cancellationToken);
        }

        user.Email = keys.Email;
        user.FullName = request.FullName.Trim();

        if (user.Student is not null)
        {
            user.Student.StudentCode = keys.StudentCode!;
            user.Student.Major = Clean(request.Major);
            user.Student.Cohort = Clean(request.Cohort);
            user.Student.GitHubUsername = keys.GitHubUsername;
        }

        if (user.Lecturer is not null)
        {
            user.Lecturer.LecturerCode = keys.LecturerCode!;
            user.Lecturer.Department = Clean(request.Department);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            await EnsureKeysFreeAsync(keys, cancellationToken);
            throw;
        }

        return await reader.ReadAsync(user.Id, cancellationToken)
            ?? throw new NotFoundException("tài khoản", user.Id);
    }

    /// <summary>Hồ sơ chỉ do import tạo: có hồ sơ thì mã bắt buộc, không có thì không nhận field của nó.</summary>
    private static void EnsureProfileFieldsMatch(User user, UpdateUserCommand request, Keys keys)
    {
        var errors = new Dictionary<string, string[]>();

        if (user.Student is null)
        {
            if (keys.StudentCode is not null || Clean(request.Major) is not null
                || Clean(request.Cohort) is not null || keys.GitHubUsername is not null)
            {
                errors["studentCode"] = ["Tài khoản này không có hồ sơ sinh viên nên không nhận thông tin sinh viên."];
            }
        }
        else
        {
            if (keys.StudentCode is null) errors["studentCode"] = ["Mã sinh viên là bắt buộc."];

            // FR-USR-04: gỡ username phải kèm lý do, nên không có đường gỡ thứ hai không lý do ở đây.
            if (keys.GitHubUsername is null && user.Student.GitHubUsername is not null)
            {
                errors["gitHubUsername"] = ["Muốn gỡ GitHub username thì dùng chức năng gỡ, có ghi lý do."];
            }
        }

        if (user.Lecturer is null)
        {
            if (keys.LecturerCode is not null || Clean(request.Department) is not null)
            {
                errors["lecturerCode"] = ["Tài khoản này không có hồ sơ giảng viên nên không nhận thông tin giảng viên."];
            }
        }
        else if (keys.LecturerCode is null)
        {
            errors["lecturerCode"] = ["Mã giảng viên là bắt buộc."];
        }

        if (errors.Count > 0) throw new AppValidationException(errors);
    }

    private async Task ResetSignInAsync(User user, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        user.GoogleSubjectId = null;

        // Link đã gửi tới hộp thư CŨ không được đặt mật khẩu cho tài khoản mang email mới.
        await SignInRevoker.CancelPasswordResetLinksAsync(db, user.Id, now, cancellationToken);

        if (user.Id != currentUser.UserId)
        {
            await SignInRevoker.RevokeSessionsAsync(db, user.Id, now, cancellationToken);
        }
    }

    private async Task EnsureKeysFreeAsync(Keys keys, CancellationToken cancellationToken)
    {
        var email = keys.Email.ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Id != keys.UserId && u.Email.ToLower() == email, cancellationToken))
        {
            throw UserErrors.UserEmailTaken(keys.Email);
        }

        if (keys.StudentCode is not null
            && await db.Students.AnyAsync(
                s => s.UserId != keys.UserId && s.StudentCode == keys.StudentCode, cancellationToken))
        {
            throw UserErrors.StudentCodeTaken(keys.StudentCode);
        }

        if (keys.LecturerCode is not null
            && await db.Lecturers.AnyAsync(
                l => l.UserId != keys.UserId && l.LecturerCode == keys.LecturerCode, cancellationToken))
        {
            throw UserErrors.LecturerCodeTaken(keys.LecturerCode);
        }

        if (keys.GitHubUsername is not null
            && await db.Students.AnyAsync(
                s => s.UserId != keys.UserId && s.GitHubUsername == keys.GitHubUsername, cancellationToken))
        {
            throw UserErrors.GitHubUsernameTaken();
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Bốn giá trị phải duy nhất, đã cắt khoảng trắng.</summary>
    private sealed record Keys(
        int UserId, string Email, string? StudentCode, string? LecturerCode, string? GitHubUsername);
}
