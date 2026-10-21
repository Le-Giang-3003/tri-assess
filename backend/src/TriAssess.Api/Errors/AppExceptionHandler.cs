using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Api.Errors;

/// <summary>
/// Biến mọi exception thành RFC 9457 Problem Details. Đây là nơi DUY NHẤT sinh response lỗi.
/// </summary>
/// <remarks>
/// <para>
/// Hai nhánh: <see cref="AppException"/> là lỗi CÓ CHỦ Ý, có mã và status riêng; mọi exception
/// khác là lỗi không lường trước và ra <c>500 INTERNAL_ERROR</c> với thông điệp trung tính.
/// </para>
/// <para>
/// Đây cũng là nơi <c>InternalReason</c> được ghi ra log. Nhờ nó mà hai chỗ buộc phải trả thông
/// điệp mơ hồ — <c>INVALID_CREDENTIALS</c> và <c>RESET_TOKEN_INVALID</c> (CLAUDE.md §3.3) — vẫn
/// debug được: response mơ hồ với người gọi, log chính xác với người vận hành.
/// </para>
/// </remarks>
internal sealed class AppExceptionHandler(ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Xung đột đồng thời mà handler không tự xử lý (ví dụ hai request cùng thu hồi một token,
        // hoặc rowVersion lệch ở các module sau) là lỗi CÓ NGHĨA — người gọi thử lại là được —
        // nên ra `409 CONFLICT` theo api doc §1.5, không phải 500.
        if (exception is DbUpdateConcurrencyException)
        {
            exception = new ConflictException(
                "Dữ liệu vừa bị thay đổi bởi một thao tác khác. Hãy tải lại rồi thử lại.");
        }

        if (exception is AppException appException)
        {
            LogAppException(httpContext, appException);

            var problem = ApiProblemFactory.FromAppException(appException, httpContext);
            httpContext.Response.StatusCode = appException.StatusCode;

            if (appException is RateLimitedException rateLimited)
            {
                httpContext.Response.Headers.RetryAfter =
                    ((int)rateLimited.RetryAfter.TotalSeconds).ToString();
            }

            await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            return true;
        }

        logger.LogError(
            exception,
            "Lỗi không lường trước ở {Method} {Path}",
            httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(
            ApiProblemFactory.FromUnexpected(httpContext), cancellationToken);

        return true;
    }

    /// <summary>
    /// Ghi log theo mức tương ứng với ý nghĩa của lỗi, kèm <c>InternalReason</c>.
    /// </summary>
    private void LogAppException(HttpContext httpContext, AppException exception)
    {
        // 4xx là người gọi làm sai — Information là đủ, và tránh làm ngập log cảnh báo.
        // 401 và 403 nâng lên Warning vì chúng có thể là dấu hiệu dò quét.
        // 5xx là hệ thống làm sai.
        var level = exception.StatusCode switch
        {
            >= 500 => LogLevel.Error,
            401 or 403 or 423 or 429 => LogLevel.Warning,
            _ => LogLevel.Information,
        };

        logger.Log(
            level,
            exception.InnerException,
            "{Code} ({Source}) ở {Method} {Path} · status {Status} · lý do nội bộ: {InternalReason}",
            exception.Code,
            exception.ErrorSource,
            httpContext.Request.Method,
            httpContext.Request.Path,
            exception.StatusCode,
            exception.InternalReason ?? "(không có)");
    }
}
