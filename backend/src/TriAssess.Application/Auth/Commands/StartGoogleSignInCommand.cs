using System.Security.Cryptography;
using FluentValidation;
using MediatR;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Application.Auth.Commands;

/// <summary>
/// FR-AUTH-01 · Bắt đầu luồng đăng nhập Google: dựng URL authorize kèm PKCE và sinh
/// <c>state</c> chống CSRF.
/// </summary>
/// <param name="RedirectUri">
/// Route callback của frontend. Phải khớp CHÍNH XÁC một giá trị trong
/// <c>Google:AllowedRedirectUris</c> — không cho client tự chọn nơi Google chuyển hướng về.
/// </param>
public sealed record StartGoogleSignInCommand(string RedirectUri)
    : IRequest<StartGoogleSignInResponse>;

/// <summary>Response của <see cref="StartGoogleSignInCommand"/>.</summary>
public sealed record StartGoogleSignInResponse
{
    /// <summary>Frontend chuyển hướng CẢ TRANG tới đây, không mở trong iframe.</summary>
    public required string AuthorizationUrl { get; init; }

    /// <summary>Frontend lưu lại để gửi kèm ở bước callback.</summary>
    public required string State { get; init; }

    /// <summary>Thời điểm <c>state</c> hết hiệu lực.</summary>
    public required DateTime ExpiresAt { get; init; }
}

/// <summary>Kiểm hình dạng <c>redirectUri</c>. Việc nó có được phép hay không thuộc handler.</summary>
public sealed class StartGoogleSignInCommandValidator : AbstractValidator<StartGoogleSignInCommand>
{
    public StartGoogleSignInCommandValidator()
    {
        RuleFor(x => x.RedirectUri)
            .NotEmpty().WithMessage("redirectUri là bắt buộc.")
            .Must(BeAnAbsoluteHttpUri).WithMessage("redirectUri phải là URL tuyệt đối dùng http hoặc https.");
    }

    private static bool BeAnAbsoluteHttpUri(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}

/// <summary>
/// FR-AUTH-01 · Dựng URL authorize của Google.
/// Các bước: kiểm <c>redirectUri</c> có nằm trong danh sách cho phép · sinh <c>state</c> và
/// <c>code_verifier</c> · lưu cả hai vào kho tạm 10 phút · trả URL kèm <c>code_challenge</c>.
/// </summary>
/// <remarks>
/// <c>code_verifier</c> KHÔNG BAO GIỜ ra client — chỉ <c>code_challenge</c> (bản băm S256) đi
/// vào URL, và server giữ bản gốc để đối chiếu ở bước callback.
/// Lỗi: VALIDATION_FAILED · REDIRECT_URI_NOT_ALLOWED.
/// </remarks>
public sealed class StartGoogleSignInCommandHandler(
    IGoogleOAuthClient googleClient,
    IOAuthStateStore stateStore)
    : IRequestHandler<StartGoogleSignInCommand, StartGoogleSignInResponse>
{
    public Task<StartGoogleSignInResponse> Handle(
        StartGoogleSignInCommand request,
        CancellationToken cancellationToken)
    {
        if (!googleClient.IsRedirectUriAllowed(request.RedirectUri))
        {
            throw AuthErrors.RedirectUriNotAllowed(request.RedirectUri);
        }

        var state = GenerateUrlSafeToken(16);
        var codeVerifier = GenerateUrlSafeToken(32);
        var codeChallenge = ComputeS256Challenge(codeVerifier);

        var expiresAt = stateStore.Save(state, new OAuthStateEntry(codeVerifier, request.RedirectUri));

        return Task.FromResult(new StartGoogleSignInResponse
        {
            AuthorizationUrl = googleClient.BuildAuthorizationUrl(request.RedirectUri, state, codeChallenge),
            State = state,
            ExpiresAt = expiresAt,
        });
    }

    private static string GenerateUrlSafeToken(int byteCount) =>
        Base64UrlEncode(RandomNumberGenerator.GetBytes(byteCount));

    /// <summary>PKCE S256: <c>code_challenge = BASE64URL(SHA256(code_verifier))</c>, theo RFC 7636.</summary>
    private static string ComputeS256Challenge(string codeVerifier) =>
        Base64UrlEncode(SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(codeVerifier)));

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
