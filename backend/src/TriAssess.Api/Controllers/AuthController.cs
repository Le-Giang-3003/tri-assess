using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TriAssess.Api.Authorization;
using TriAssess.Api.Contracts;
using TriAssess.Api.Startup;
using TriAssess.Application.Auth.Commands;
using TriAssess.Application.Auth.Queries;
using TriAssess.Application.Common.Models;

namespace TriAssess.Api.Controllers;

/// <summary>
/// Module AUTH — 9 endpoint của FR-AUTH-01…06. Hợp đồng đầy đủ ở
/// <c>docs/api/auth.md</c>.
/// </summary>
/// <remarks>
/// Controller chỉ nhận request, gọi <c>IMediator</c> và trả kết quả. KHÔNG có <c>if</c> nghiệp vụ
/// nào ở đây (CLAUDE.md §2.4) — mọi quy tắc nằm trong handler, mọi lỗi đi qua
/// <c>AppExceptionHandler</c>.
/// <para>
/// Cả controller được miễn trừ khỏi màn chặn BR-38: người chưa có phiên thì chưa xác nhận được,
/// và <c>/auth/me</c> là nơi frontend biết mình cần xác nhận gì.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/auth")]
[SkipPrivacyNoticeGate]
[Produces("application/json")]
public sealed class AuthController(ISender sender) : ApiControllerBase
{
    /// <summary>
    /// FR-AUTH-03, FR-AUTH-05 · Chính sách mật khẩu đang hiệu lực (<c>minLength</c>, NFR-06) — công khai
    /// vì trang đặt lại mật khẩu chạy khi chưa có phiên.
    /// </summary>
    /// <remarks>
    /// Lỗi: không có lỗi nghiệp vụ riêng — chỉ INTERNAL_ERROR khi cấu hình hỏng.
    /// </remarks>
    [HttpGet("password-policy")]
    [AllowAnonymous]
    [ProducesResponseType<ApiResponse<PasswordPolicyDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<PasswordPolicyDto>>> GetPasswordPolicy(
        CancellationToken cancellationToken) =>
        Payload(await sender.Send(new GetPasswordPolicyQuery(), cancellationToken));

    /// <summary>
    /// FR-AUTH-01 · Bắt đầu đăng nhập Google: trả URL authorize và <c>state</c>.
    /// </summary>
    /// <remarks>Lỗi: VALIDATION_FAILED · REDIRECT_URI_NOT_ALLOWED.</remarks>
    [HttpGet("google/start")]
    [AllowAnonymous]
    [ProducesResponseType<ApiResponse<StartGoogleSignInResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<StartGoogleSignInResponse>>> StartGoogleSignIn(
        [FromQuery] string redirectUri,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new StartGoogleSignInCommand(redirectUri), cancellationToken);
        return Payload(result);
    }

    /// <summary>
    /// FR-AUTH-01, FR-AUTH-02 · Đổi authorization code của Google lấy phiên đăng nhập.
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · INVALID_STATE · GOOGLE_EXCHANGE_FAILED ·
    /// ACCOUNT_NOT_PROVISIONED · ACCOUNT_INACTIVE.
    /// </remarks>
    [HttpPost("google/callback")]
    [AllowAnonymous]
    [ProducesResponseType<ApiResponse<AuthSessionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<AuthSessionDto>>> GoogleCallback(
        [FromBody] GoogleCallbackRequest request,
        CancellationToken cancellationToken)
    {
        var command = new SignInWithGoogleCommand(request.Code, request.State, request.RedirectUri);
        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>
    /// FR-AUTH-02 · Xoay vòng refresh token và phát access token mới.
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · REFRESH_TOKEN_INVALID · REFRESH_TOKEN_REUSED · ACCOUNT_INACTIVE.
    /// <para>
    /// Frontend KHÔNG gọi endpoint này song song nhiều lần — lần thứ hai sẽ nhận
    /// REFRESH_TOKEN_REUSED và toàn bộ phiên bị thu hồi. Dùng một hàng đợi cho refresh.
    /// </para>
    /// </remarks>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<ApiResponse<AuthSessionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<AuthSessionDto>>> Refresh(
        [FromBody] RefreshSessionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RefreshSessionCommand(request.RefreshToken);
        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>
    /// FR-AUTH-04 · Đăng nhập bằng email và mật khẩu dự phòng. Độ ưu tiên <c>Should</c>.
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · INVALID_CREDENTIALS · ACCOUNT_LOCKED · RATE_LIMITED (theo IP).
    /// <para>
    /// INVALID_CREDENTIALS gộp bốn nguyên nhân CÓ CHỦ Ý theo FR-AUTH-04 — frontend không được
    /// tự diễn giải thêm.
    /// </para>
    /// </remarks>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingSetup.LoginPolicy)]
    [ProducesResponseType<ApiResponse<AuthSessionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ApiResponse<AuthSessionDto>>> Login(
        [FromBody] PasswordLoginRequest request,
        CancellationToken cancellationToken)
    {
        var command = new SignInWithPasswordCommand(request.Email, request.Password);
        return Payload(await sender.Send(command, cancellationToken));
    }

    /// <summary>
    /// FR-AUTH-03 · Đặt hoặc đổi mật khẩu dự phòng của chính người gọi. Độ ưu tiên <c>Should</c>.
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · CURRENT_PASSWORD_REQUIRED · INVALID_CREDENTIALS · ACCOUNT_INACTIVE.
    /// <para>Thành công thì thu hồi mọi phiên KHÁC, giữ lại phiên đang gọi.</para>
    /// </remarks>
    [HttpPost("password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SetPassword(
        [FromBody] SetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var command = new SetPasswordCommand(request.CurrentPassword, request.NewPassword);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// FR-AUTH-05 · Yêu cầu link đặt lại mật khẩu. Độ ưu tiên <c>Should</c>.
    /// </summary>
    /// <remarks>
    /// LUÔN trả 202 bất kể email có tồn tại hay không — chống dò email, cùng lý do với
    /// FR-AUTH-04. Vượt hạn mức theo email cũng vẫn 202 (im lặng không gửi).
    /// Lỗi: VALIDATION_FAILED · RATE_LIMITED (chỉ hạn mức theo IP).
    /// </remarks>
    [HttpPost("password/forgot")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingSetup.PasswordResetPolicy)]
    [ProducesResponseType<ApiResponse<MessageResponse>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ApiResponse<MessageResponse>>> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await sender.Send(new RequestPasswordResetCommand(request.Email), cancellationToken);

        return AcceptedPayload(new MessageResponse(
            "Nếu email tồn tại và đã có mật khẩu, một liên kết đặt lại đã được gửi."));
    }

    /// <summary>
    /// FR-AUTH-05 · Đặt lại mật khẩu bằng token trong email. Độ ưu tiên <c>Should</c>.
    /// </summary>
    /// <remarks>
    /// Lỗi: VALIDATION_FAILED · RESET_TOKEN_INVALID.
    /// <para>Thành công thì thu hồi TOÀN BỘ phiên — không giữ lại phiên nào.</para>
    /// </remarks>
    [HttpPost("password/reset")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ResetPasswordCommand(request.Token, request.NewPassword);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// FR-AUTH-06 · Đăng xuất: thu hồi refresh token của phiên hiện tại, hoặc của mọi phiên.
    /// </summary>
    /// <remarks>
    /// IDEMPOTENT — gọi lại khi token đã bị thu hồi vẫn trả 204. Tài khoản vừa bị vô hiệu hoá
    /// vẫn đăng xuất được, để thu hồi refresh token của chính mình.
    /// Lỗi: UNAUTHENTICATED · TOKEN_EXPIRED.
    /// </remarks>
    [HttpPost("logout")]
    [Authorize]
    [AllowInactiveAccount]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest? request,
        [FromQuery] bool allSessions = false,
        CancellationToken cancellationToken = default)
    {
        var command = new SignOutCommand(request?.RefreshToken, allSessions);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// FR-AUTH-01 · Principal hiện tại: account role, phân công, trạng thái privacy notice.
    /// </summary>
    /// <remarks>
    /// Đây là DỮ LIỆU ĐỂ VẼ GIAO DIỆN, không phải để phân quyền — backend vẫn kiểm đủ ba lớp ở
    /// mọi endpoint (NFR-05). Lỗi: UNAUTHENTICATED · TOKEN_EXPIRED · ACCOUNT_INACTIVE.
    /// </remarks>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<ApiResponse<CurrentUserDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<CurrentUserDto>>> Me(CancellationToken cancellationToken)
    {
        return Payload(await sender.Send(new GetCurrentUserQuery(), cancellationToken));
    }
}
