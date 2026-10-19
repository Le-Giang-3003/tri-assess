using FluentValidation;

namespace TriAssess.Application.Auth.Common;

/// <summary>
/// Chính sách mật khẩu của NFR-06, viết một lần và dùng ở mọi chỗ nhận mật khẩu mới.
/// </summary>
/// <remarks>
/// NFR-06: tối thiểu 10 ký tự, phải có cả chữ và số. Dùng ở <c>SetPasswordCommand</c> và
/// <c>ResetPasswordCommand</c> — viết hai lần là bảo đảm hai nơi sẽ lệch nhau khi chính sách đổi.
/// <para>
/// Độ dài tối thiểu KHÔNG hard-code ở đây mà nhận từ <c>AuthOptions.PasswordMinLength</c>,
/// theo NFR-21.
/// </para>
/// </remarks>
public static class PasswordRules
{
    /// <summary>Áp chính sách mật khẩu của NFR-06 lên một field.</summary>
    public static IRuleBuilderOptions<T, string> MustMeetPasswordPolicy<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        int minLength)
    {
        return ruleBuilder
            .NotEmpty().WithMessage("Mật khẩu là bắt buộc.")
            .MinimumLength(minLength).WithMessage($"Mật khẩu phải có ít nhất {minLength} ký tự.")
            .Must(HasLetterAndDigit).WithMessage("Mật khẩu phải có cả chữ và số.");
    }

    private static bool HasLetterAndDigit(string password) =>
        !string.IsNullOrEmpty(password)
        && password.Any(char.IsLetter)
        && password.Any(char.IsDigit);
}
