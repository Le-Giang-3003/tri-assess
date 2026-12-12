using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;
using TriAssess.Application.Users.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Users.Commands;

/// <summary>
/// FR-USR-01 · Tạo TAY một tài khoản vận hành — <c>docs/api/usr.md</c> <c>POST /users</c>.
/// </summary>
/// <param name="Role">
/// <c>null</c> = không cấp role nào (tài khoản chưa dùng được, cấp sau ở SCR-11). Chỉ nhận
/// <c>Admin</c> hoặc <c>ProgramManager</c> — <c>Lecturer</c> và <c>Student</c> vẫn chỉ do import gán.
/// </param>
/// <param name="LecturerCode">Khai thì tạo kèm hồ sơ giảng viên. BẮT BUỘC khi <paramref name="Role"/> là <c>ProgramManager</c>.</param>
public sealed record CreateUserCommand(
    string Email,
    string FullName,
    string? Password,
    string? Role,
    string? LecturerCode,
    string? Department) : IRequest<UserDetailDto>;

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator(IOptions<AuthOptions> authOptions)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email là bắt buộc.")
            .MaximumLength(256)
            .EmailAddress().WithMessage("Email không đúng định dạng.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Họ tên là bắt buộc.")
            .MaximumLength(150);

        // Mật khẩu là TUỲ CHỌN: để trống thì tài khoản đăng nhập bằng Google như mọi người (BR-15).
        // Khai thì phải đạt đúng chính sách của NFR-06, không có ngoại lệ cho tài khoản do ADM tạo.
        RuleFor(x => x.Password!)
            .MustMeetPasswordPolicy(authOptions.Value.PasswordMinLength)
            .When(x => !string.IsNullOrEmpty(x.Password));

        RuleFor(x => x.Role!)
            .Must(UserRoleRules.GrantableRoles.Contains)
            .WithMessage("role phải là Admin hoặc ProgramManager.")
            .When(x => x.Role is not null);

        RuleFor(x => x.LecturerCode!).NotEmpty().MaximumLength(20).When(x => x.LecturerCode is not null);
        RuleFor(x => x.Department!).MaximumLength(100).When(x => x.Department is not null);
    }
}

/// <summary>
/// FR-USR-01 · Tạo một tài khoản vận hành: dòng <c>Users</c>, kèm hồ sơ <c>Lecturers</c> và một role
/// nếu được khai — tất cả trong MỘT lần lưu.
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là ngoại lệ có chủ ý của <c>BR-06</c></b> (*"tài khoản chỉ sinh ra từ import"*). Lý do:
/// import cần một kỳ, tạo kỳ cần <c>ProgramManager</c>, cấp <c>ProgramManager</c> cần hồ sơ giảng
/// viên, và hồ sơ giảng viên chỉ do import tạo — một vòng lặp chết mà database trống không thoát ra
/// được nếu không có đường này. Phạm vi vì vậy hẹp đúng bằng chỗ vòng lặp đi qua: role cấp được chỉ
/// là hai role vận hành, <c>Lecturer</c>/<c>Student</c> vẫn do import. Sinh viên và nhóm KHÔNG tạo
/// tay được ở đây, nên <c>BR-06</c> vẫn giữ nguyên hiệu lực cho dữ liệu đánh giá.
/// </para>
/// <para>
/// Hai khoá nghiệp vụ (<c>Users.Email</c>, <c>Lecturers.LecturerCode</c>) kiểm trước để trả mã lỗi
/// đúng, NHƯNG phép kiểm đó không chặn được hai request song song; unique index mới là thứ chặn, nên
/// nhánh <c>DbUpdateException</c> đọc lại để biết khoá nào vỡ (CLAUDE.md §2.5).
/// </para>
/// <para>
/// Lỗi: VALIDATION_FAILED · USER_EMAIL_TAKEN · LECTURER_CODE_TAKEN ·
/// PROGRAM_MANAGER_REQUIRES_LECTURER · FORBIDDEN_ROLE.
/// </para>
/// </remarks>
public sealed class CreateUserCommandHandler(
    IApplicationDbContext db,
    UserDetailReader reader,
    IPasswordHasher passwordHasher,
    IDateTimeProvider clock)
    : IRequestHandler<CreateUserCommand, UserDetailDto>
{
    public async Task<UserDetailDto> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var lecturerCode = string.IsNullOrWhiteSpace(request.LecturerCode) ? null : request.LecturerCode.Trim();

        // `ProgramManager` cần hồ sơ giảng viên — cùng luật mà GrantRoleCommand ép (FR-USR-01). Ở đây
        // hồ sơ đó phải đến trong CÙNG request, vì tài khoản chưa tồn tại để cấp sau.
        if (request.Role == RoleNames.ProgramManager && lecturerCode is null)
        {
            throw UserErrors.ProgramManagerRequiresLecturer();
        }

        await EnsureKeysFreeAsync(email, lecturerCode, cancellationToken);

        var now = clock.UtcNow;
        var user = new User { Email = email, FullName = request.FullName.Trim() };

        if (!string.IsNullOrEmpty(request.Password))
        {
            user.SetPassword(passwordHasher.Hash(request.Password), now);
        }

        if (lecturerCode is not null)
        {
            // Gán NAVIGATION chứ không gán UserId: khoá chính dùng chung chưa có giá trị trước
            // SaveChanges, nên EF phải tự sắp thứ tự insert (CLAUDE.md §4.2 bẫy #12).
            user.Lecturer = new Lecturer
            {
                LecturerCode = lecturerCode,
                Department = string.IsNullOrWhiteSpace(request.Department) ? null : request.Department.Trim(),
            };
        }

        if (request.Role is not null)
        {
            user.UserRoles.Add(new UserRole { RoleId = UserRoleRules.RoleIdOf(request.Role), AssignedAt = now });
        }

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            await EnsureKeysFreeAsync(email, lecturerCode, cancellationToken);
            throw;
        }

        return await reader.ReadAsync(user.Id, cancellationToken)
            ?? throw new InvalidOperationException($"Vừa tạo tài khoản {user.Id} mà đọc lại không thấy.");
    }

    private async Task EnsureKeysFreeAsync(string email, string? lecturerCode, CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            throw UserErrors.UserEmailTaken(email);
        }

        if (lecturerCode is not null
            && await db.Lecturers.AnyAsync(l => l.LecturerCode == lecturerCode, cancellationToken))
        {
            throw UserErrors.LecturerCodeTaken(lecturerCode);
        }
    }
}
