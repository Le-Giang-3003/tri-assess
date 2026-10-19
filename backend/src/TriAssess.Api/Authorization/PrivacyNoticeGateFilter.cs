using Microsoft.AspNetCore.Mvc.Filters;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Api.Authorization;

/// <summary>
/// Đánh dấu endpoint được MIỄN TRỪ khỏi màn chặn của BR-38.
/// </summary>
/// <remarks>
/// Chỉ ba nhóm được miễn: nhóm <c>/auth/*</c> (chưa có phiên thì chưa xác nhận được), chính
/// nhóm <c>/privacy-notice/*</c> (nếu chặn thì người dùng không đọc được thứ phải xác nhận),
/// và <c>/auth/me</c> (nếu chặn thì frontend không biết cần xác nhận gì).
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class SkipPrivacyNoticeGateAttribute : Attribute;

/// <summary>
/// BR-38 · Chặn mọi request của người dùng chưa xác nhận phiên bản thông báo xử lý dữ liệu
/// hiện hành.
/// </summary>
/// <remarks>
/// <para>
/// Đây là LỚP 2 của mô hình phân quyền trên HTTP (api doc §2.1), chạy sau xác thực và trước khi
/// kiểm account role.
/// </para>
/// <para>
/// Filter chạy ở mọi request đã xác thực nên phải nhẹ: phiên bản hiện hành lấy từ
/// <see cref="IPrivacyNoticeProvider"/> vốn có cache, còn việc kiểm đã xác nhận chưa là một lần
/// tra khoá chính.
/// </para>
/// <para>
/// KHÔNG tin vào claim trong access token cho việc này. Nếu nhét phiên bản đã xác nhận vào token
/// thì người dùng phải refresh token mới thoát được màn chặn — vừa khó hiểu vừa dễ sai.
/// </para>
/// </remarks>
public sealed class PrivacyNoticeGateFilter(
    ICurrentUser currentUser,
    IPrivacyNoticeProvider privacyNoticeProvider)
    : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor.EndpointMetadata.OfType<SkipPrivacyNoticeGateAttribute>().Any())
        {
            return;
        }

        // Chưa xác thực: để [Authorize] hoặc [AllowAnonymous] quyết định, không phải việc của
        // filter này.
        if (currentUser.UserId is not { } userId) return;

        var cancellationToken = context.HttpContext.RequestAborted;
        var notice = await privacyNoticeProvider.GetCurrentAsync(cancellationToken);

        if (await privacyNoticeProvider.HasAcknowledgedAsync(userId, notice.Version, cancellationToken))
        {
            return;
        }

        var lastAcknowledged = await privacyNoticeProvider
            .GetLastAcknowledgedVersionAsync(userId, cancellationToken);

        // Ném exception thay vì gán context.Result: nhờ vậy response đi qua đúng một đường ra
        // lỗi (AppExceptionHandler) và có cùng envelope với mọi lỗi khác.
        throw AuthErrors.PrivacyNoticeRequired(notice.Version, lastAcknowledged);
    }
}
