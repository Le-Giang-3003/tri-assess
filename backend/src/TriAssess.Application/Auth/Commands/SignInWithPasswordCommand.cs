using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Auth.Commands;

/// <summary>FR-AUTH-04 · Đăng nhập bằng email và mật khẩu dự phòng. Độ ưu tiên <c>Should</c>.</summary>
public sealed record SignInWithPasswordCommand(string Email, string Password) : IRequest<AuthSessionDto>;

public sealed class SignInWithPasswordCommandValidator : AbstractValidator<SignInWithPasswordCommand>
{
    public SignInWithPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("email là bắt buộc.")
            .EmailAddress().WithMessage("email không đúng định dạng.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("password là bắt buộc.");
    }
}

/// <summary>
/// FR-AUTH-04 · Xác thực bằng mật khẩu rồi phát phiên.
/// Các bước: tra tài khoản theo email · kiểm khoá tạm · kiểm mật khẩu · tăng bộ đếm sai và khoá
/// tạm khi vượt ngưỡng · phát phiên và đặt lại bộ đếm khi đúng.
/// </summary>
/// <remarks>
/// <para>
/// ĐÂY LÀ MỘT TRONG HAI CHỖ MÀ THÔNG ĐIỆP LỖI PHẢI MƠ HỒ CÓ CHỦ Ý. Bốn nguyên nhân —
/// email không tồn tại, chưa đặt mật khẩu, mật khẩu sai, tài khoản bị vô hiệu hoá — đều trả
/// <c>401 INVALID_CREDENTIALS</c> với cùng một <c>title</c>, vì FR-AUTH-04 yêu cầu
/// "thông báo lỗi không tiết lộ email có tồn tại hay không". Đừng "sửa" thành bốn mã riêng.
/// Lý do chính xác vẫn debug được: nó đi vào <c>InternalReason</c> và chỉ ra log.
/// </para>
/// <para>
/// Khi email không tồn tại, handler VẪN chạy một phép verify hash giả để thời gian xử lý của
/// mọi nhánh gần như bằng nhau — nếu không, kẻ dò có thể phân biệt email tồn tại qua độ trễ.
/// </para>
/// <para>
/// Quy tắc: NFR-06 (sai <c>MaxFailedLoginAttempts</c> lần → khoá <c>LockoutMinutes</c>) ·
/// BR-20 (tài khoản vô hiệu hoá không đăng nhập được).
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · INVALID_CREDENTIALS · ACCOUNT_LOCKED.</para>
/// </remarks>
public sealed class SignInWithPasswordCommandHandler(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher,
    SessionIssuer sessionIssuer,
    IDateTimeProvider clock,
    IOptions<AuthOptions> authOptions,
    ILogger<SignInWithPasswordCommandHandler> logger)
    : IRequestHandler<SignInWithPasswordCommand, AuthSessionDto>
{
    /// <summary>
    /// Hash của một mật khẩu không bao giờ khớp, dùng để verify giả khi email không tồn tại.
    /// Giữ thời gian xử lý của nhánh "không có email" gần bằng nhánh "có email".
    /// </summary>
    private const string DummyHashForTimingEqualisation =
        "AQAAAAIAAYagAAAAEJmQ8VQ0xQ0Ff3l2nQ1nQ1nQ1nQ1nQ1nQ1nQ1nQ1nQ1nQ1nQ1nQ1nQ1nQ1nQ1nQ==";

    private readonly AuthOptions _auth = authOptions.Value;

    public async Task<AuthSessionDto> Handle(
        SignInWithPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var now = clock.UtcNow;

        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

        if (user is null)
        {
            passwordHasher.Verify(DummyHashForTimingEqualisation, request.Password);
            throw AuthErrors.InvalidCredentials("EmailNotFound");
        }

        // Khoá tạm được kiểm TRƯỚC khi verify mật khẩu: đang bị khoá thì không cho thử tiếp,
        // và người dùng cần biết còn bao lâu nữa.
        if (user.IsLockedOut(now))
        {
            throw AuthErrors.AccountLocked(user.LockoutEndAt!.Value, now);
        }

        if (!user.HasPassword)
        {
            passwordHasher.Verify(DummyHashForTimingEqualisation, request.Password);
            throw AuthErrors.InvalidCredentials("NoPasswordSet");
        }

        if (!passwordHasher.Verify(user.PasswordHash!, request.Password))
        {
            user = await RecordFailedAttemptAsync(user, now, cancellationToken);

            logger.LogInformation(
                "FR-AUTH-04 đăng nhập mật khẩu sai cho UserId={UserId}; FailedLoginCount={Count}, LockoutEndAt={LockoutEndAt}",
                user.Id, user.FailedLoginCount, user.LockoutEndAt);

            if (user.IsLockedOut(now))
            {
                throw AuthErrors.AccountLocked(user.LockoutEndAt!.Value, now);
            }

            throw AuthErrors.InvalidCredentials("PasswordMismatch");
        }

        // BR-20 kiểm SAU khi mật khẩu đúng: nếu kiểm trước, kẻ dò phân biệt được tài khoản
        // tồn tại nhưng bị vô hiệu hoá với tài khoản không tồn tại.
        if (!user.IsActive)
        {
            throw AuthErrors.InvalidCredentials("AccountInactive");
        }

        return await sessionIssuer.IssueAsync(user, isFirstSignIn: false, rotatedFrom: null, cancellationToken);
    }

    /// <summary>
    /// Ghi một lần sai vào bộ đếm. Xung đột với một lần sai song song thì đọc lại và đếm tiếp,
    /// để MỌI lần sai đều được tính và khoá tạm bật đúng ở lần thứ <c>MaxFailedLoginAttempts</c>
    /// (NFR-06). Trả về bản đọc mới nhất của tài khoản.
    /// </summary>
    /// <remarks>
    /// Hết số lần thử thì vẫn trả <c>INVALID_CREDENTIALS</c>, KHÔNG để lỗi ra thành <c>409</c>:
    /// email không tồn tại không bao giờ xung đột, nên một mã khác sẽ cho kẻ dò biết email này có
    /// thật — đúng thứ FR-AUTH-04 cấm.
    /// </remarks>
    private async Task<User> RecordFailedAttemptAsync(User user, DateTime now, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxConcurrencyAttempts; attempt++)
        {
            // Một lần sai song song vừa bật khoá tạm: lần này không cần đếm thêm.
            if (user.IsLockedOut(now)) return user;

            user.RegisterFailedLogin(now, _auth.MaxFailedLoginAttempts, TimeSpan.FromMinutes(_auth.LockoutMinutes));

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return user;
            }
            catch (DbUpdateConcurrencyException)
            {
                // Clear chứ không chỉ reload: audit interceptor đã thêm dòng log cho lần lưu hỏng,
                // giữ lại thì lần lưu sau ghi audit trùng với giá trị cũ đã sai.
                db.ChangeTracker.Clear();
                user = await db.Users.FirstAsync(u => u.Id == user.Id, cancellationToken);
            }
        }

        throw AuthErrors.InvalidCredentials("PasswordMismatch; FailedAttemptNotRecordedAfterConcurrencyRetries");
    }

    /// <summary>Đủ cho mọi tranh chấp thực tế; vượt nữa là dấu hiệu tấn công, đã có rate limit theo IP.</summary>
    private const int MaxConcurrencyAttempts = 10;
}
