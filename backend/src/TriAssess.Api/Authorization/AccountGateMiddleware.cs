using Microsoft.AspNetCore.Authorization;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Api.Authorization;

/// <summary>
/// Đánh dấu endpoint được MIỄN TRỪ khỏi màn chặn của BR-38.
/// </summary>
/// <remarks>
/// Chỉ hai nhóm được miễn: <c>/auth/*</c> (gồm <c>/auth/me</c> — nếu chặn thì frontend không
/// biết cần xác nhận gì) và chính <c>/privacy-notice/*</c> (nếu chặn thì người dùng không đọc
/// được thứ phải xác nhận).
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class SkipPrivacyNoticeGateAttribute : Attribute;

/// <summary>
/// Đánh dấu endpoint mà tài khoản ĐÃ BỊ VÔ HIỆU HOÁ vẫn gọi được.
/// </summary>
/// <remarks>
/// Chỉ dành cho đăng xuất: FR-AUTH-06 là thao tác luôn thành công, và một tài khoản vừa bị vô
/// hiệu hoá vẫn cần thu hồi được refresh token của mình.
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AllowInactiveAccountAttribute : Attribute;

/// <summary>
/// Lớp [2] của mô hình phân quyền trên HTTP (api doc §2.1): sau khi access token hợp lệ, TRƯỚC
/// khi kiểm account role. Kiểm tài khoản còn hoạt động (BR-20) và đã xác nhận thông báo xử lý
/// dữ liệu hiện hành (BR-38).
/// </summary>
/// <remarks>
/// <para>
/// Là middleware đứng giữa <c>UseAuthentication</c> và <c>UseAuthorization</c> chứ không phải
/// MVC filter: <c>[Authorize(Roles = ...)]</c> được kiểm ở <c>UseAuthorization</c>, nên filter MVC
/// nào cũng chạy SAU nó. Khi đó người vừa thiếu role vừa chưa xác nhận notice sẽ nhận
/// <c>FORBIDDEN_ROLE</c> thay vì <c>PRIVACY_NOTICE_REQUIRED</c> — sai thứ tự mà frontend dựa vào
/// để đưa người dùng tới màn chặn.
/// </para>
/// <para>
/// Request chưa xác thực đi thẳng qua: việc trả 401 thuộc <c>UseAuthorization</c>, không phải
/// việc của lớp này. Endpoint <c>[AllowAnonymous]</c> cũng đi thẳng, kể cả khi client gửi kèm
/// một Bearer token cũ.
/// </para>
/// <para>
/// Lỗi được NÉM ra chứ không tự viết response, để đi qua đúng một đường ra lỗi
/// (<c>AppExceptionHandler</c>) và có cùng envelope với mọi lỗi khác.
/// </para>
/// </remarks>
public sealed class AccountGateMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ICurrentUser currentUser, AccountGate accountGate)
    {
        var metadata = context.GetEndpoint()?.Metadata;

        if (metadata is null
            || metadata.GetMetadata<IAllowAnonymous>() is not null
            || currentUser.UserId is not { } userId)
        {
            await next(context);
            return;
        }

        await accountGate.EnsureAllowedAsync(
            userId,
            requireActive: metadata.GetMetadata<AllowInactiveAccountAttribute>() is null,
            requirePrivacyNotice: metadata.GetMetadata<SkipPrivacyNoticeGateAttribute>() is null,
            context.RequestAborted);

        await next(context);
    }
}
