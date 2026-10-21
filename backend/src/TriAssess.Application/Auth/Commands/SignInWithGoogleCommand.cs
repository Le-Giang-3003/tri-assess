using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Models;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Auth.Commands;

/// <summary>
/// FR-AUTH-01 · Đổi authorization code của Google lấy phiên đăng nhập.
/// </summary>
/// <param name="Code">Authorization code Google trả về ở query string của trang callback.</param>
/// <param name="State">Đúng giá trị nhận ở <c>/auth/google/start</c>. Dùng MỘT LẦN.</param>
/// <param name="RedirectUri">Phải trùng giá trị đã gửi ở bước start — Google yêu cầu khớp.</param>
public sealed record SignInWithGoogleCommand(string Code, string State, string RedirectUri)
    : IRequest<AuthSessionDto>;

/// <summary>Kiểm ba field bắt buộc. Tính hợp lệ của <c>state</c> và <c>code</c> thuộc handler.</summary>
public sealed class SignInWithGoogleCommandValidator : AbstractValidator<SignInWithGoogleCommand>
{
    public SignInWithGoogleCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage("code là bắt buộc.");
        RuleFor(x => x.State).NotEmpty().WithMessage("state là bắt buộc.");
        RuleFor(x => x.RedirectUri).NotEmpty().WithMessage("redirectUri là bắt buộc.");
    }
}

/// <summary>
/// FR-AUTH-01 · Xác thực với Google rồi phát phiên.
/// Các bước: lấy và xoá <c>state</c> khỏi kho tạm · đối chiếu <c>redirectUri</c> · đổi code lấy
/// <c>id_token</c> · kiểm tên miền nếu cấu hình yêu cầu · tra tài khoản theo <c>GoogleSubjectId</c>
/// (lần đầu theo email rồi lưu <c>sub</c>) · từ chối nếu chưa import hoặc đã vô hiệu hoá ·
/// phát access + refresh token.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-15 (Google là đường đăng nhập chính) · BR-20 (chỉ tài khoản ĐÃ IMPORT và ĐANG
/// HOẠT ĐỘNG mới đăng nhập được, kể cả khi Google xác thực thành công).
/// </para>
/// <para>
/// Khớp theo <c>GoogleSubjectId</c> chứ không theo email là CÓ CHỦ Ý: email Google Workspace có
/// thể bị đổi hoặc cấp lại cho người khác, còn <c>sub</c> là bất biến. Khớp theo email thì một
/// email được cấp lại sẽ thừa hưởng tài khoản cũ.
/// </para>
/// <para>
/// Lỗi: VALIDATION_FAILED · INVALID_STATE · GOOGLE_EXCHANGE_FAILED · ACCOUNT_NOT_PROVISIONED ·
/// ACCOUNT_INACTIVE.
/// </para>
/// </remarks>
public sealed class SignInWithGoogleCommandHandler(
    IApplicationDbContext db,
    IGoogleOAuthClient googleClient,
    IOAuthStateStore stateStore,
    SessionIssuer sessionIssuer,
    IOptions<GoogleSignInPolicy> policy,
    ILogger<SignInWithGoogleCommandHandler> logger)
    : IRequestHandler<SignInWithGoogleCommand, AuthSessionDto>
{
    public async Task<AuthSessionDto> Handle(
        SignInWithGoogleCommand request,
        CancellationToken cancellationToken)
    {
        // `state` dùng một lần: Consume xoá luôn, nên gửi lại cùng state sẽ ra INVALID_STATE.
        var stateEntry = stateStore.Consume(request.State)
            ?? throw AuthErrors.InvalidState("StateNotFoundOrExpiredOrAlreadyUsed");

        // `redirectUri` ở hai bước phải khớp — nếu không, client có thể đã bị thay đổi giữa đường.
        if (!string.Equals(stateEntry.RedirectUri, request.RedirectUri, StringComparison.Ordinal))
        {
            throw AuthErrors.InvalidState("RedirectUriMismatchBetweenStartAndCallback");
        }

        var identity = await googleClient.ExchangeCodeAsync(
            request.Code, request.RedirectUri, stateEntry.CodeVerifier, cancellationToken);

        if (!identity.EmailVerified)
        {
            throw AuthErrors.GoogleExchangeFailed($"EmailNotVerifiedByGoogle; Email={identity.Email}");
        }

        var allowedDomain = policy.Value.AllowedHostedDomain;
        if (!string.IsNullOrWhiteSpace(allowedDomain)
            && !string.Equals(identity.HostedDomain, allowedDomain, StringComparison.OrdinalIgnoreCase))
        {
            throw AuthErrors.HostedDomainNotAllowed(identity.HostedDomain, allowedDomain);
        }

        var (user, isFirstSignIn) = await ResolveAccountAsync(identity, cancellationToken);

        logger.LogInformation(
            "FR-AUTH-01 đăng nhập Google thành công cho UserId={UserId}, isFirstSignIn={IsFirstSignIn}",
            user.Id, isFirstSignIn);

        return await sessionIssuer.IssueAsync(user, isFirstSignIn, rotatedFrom: null, cancellationToken);
    }

    /// <summary>
    /// Tra tài khoản ứng với danh tính Google, áp BR-20.
    /// Trả về tài khoản và cờ cho biết đây có phải lần gắn <c>GoogleSubjectId</c> đầu tiên.
    /// </summary>
    private async Task<(User User, bool IsFirstSignIn)> ResolveAccountAsync(
        GoogleIdentity identity,
        CancellationToken cancellationToken)
    {
        // Lần thứ hai trở đi: khớp theo `sub`.
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.GoogleSubjectId == identity.Subject, cancellationToken);

        if (user is not null)
        {
            EnsureActive(user);
            return (user, false);
        }

        // Lần đầu: khớp theo email của bản import, rồi lưu `sub` lại.
        var normalizedEmail = identity.Email.Trim().ToLowerInvariant();
        user = await db.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

        if (user is null)
        {
            // BR-20: Google xác thực thành công mà email không có trong hệ thống thì VẪN từ chối.
            throw AuthErrors.AccountNotProvisioned(identity.Email);
        }

        // Email khớp nhưng tài khoản đã gắn với MỘT `sub` KHÁC: đây đúng là trường hợp email được
        // cấp lại cho người khác. Trả tài khoản cũ cho họ là để người mới thừa hưởng tài khoản cũ —
        // thứ FR-AUTH-01 cấm. Coi như email này chưa được cấp quyền cho danh tính Google này.
        if (user.IsGoogleLinked)
        {
            throw AuthErrors.AccountNotProvisioned(
                identity.Email,
                internalReason: $"EmailLinkedToDifferentGoogleSubject; UserId={user.Id}");
        }

        EnsureActive(user);

        var isFirstSignIn = user.LinkGoogleSubject(identity.Subject);
        await db.SaveChangesAsync(cancellationToken);

        return (user, isFirstSignIn);
    }

    private static void EnsureActive(User user)
    {
        if (!user.IsActive) throw AuthErrors.AccountInactive(user.Id);
    }
}

/// <summary>
/// Ràng buộc riêng của đường đăng nhập Google, bind từ section <c>Google</c>.
/// </summary>
public sealed class GoogleSignInPolicy
{
    public const string SectionName = "Google";

    /// <summary>
    /// Chỉ nhận tài khoản thuộc tên miền Google Workspace này (claim <c>hd</c>).
    /// Để TRỐNG thì không kiểm tên miền — khi đó BR-20 vẫn là rào chắn duy nhất và đủ,
    /// vì tài khoản phải có trong bản import mới đăng nhập được.
    /// </summary>
    public string? AllowedHostedDomain { get; set; }
}
