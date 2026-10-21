using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Application.Auth.Common;

/// <summary>
/// Hai phép kiểm chạy ở MỌI request đã xác thực, sau khi access token hợp lệ và TRƯỚC khi kiểm
/// account role: tài khoản còn hoạt động không (BR-20), và đã xác nhận thông báo xử lý dữ liệu
/// hiện hành chưa (BR-38).
/// </summary>
/// <remarks>
/// <para>
/// Vì sao kiểm <c>IsActive</c> ở mỗi request chứ không chỉ lúc đăng nhập: access token là JWT tự
/// chứa, sống 15 phút. Chỉ kiểm lúc đăng nhập thì tài khoản bị vô hiệu hoá vẫn dùng hệ thống
/// được tới khi token hết hạn.
/// </para>
/// <para>
/// KHÔNG tin vào claim trong access token cho cả hai việc. Nhét trạng thái vào token thì phải
/// chờ refresh mới có hiệu lực — vừa khó hiểu vừa dễ sai. Cái giá là hai lần tra khoá chính mỗi
/// request; phiên bản notice hiện hành đã được cache bởi <see cref="IPrivacyNoticeProvider"/>.
/// </para>
/// <para>Lỗi: UNAUTHENTICATED · ACCOUNT_INACTIVE · PRIVACY_NOTICE_REQUIRED.</para>
/// </remarks>
public sealed class AccountGate(IApplicationDbContext db, IPrivacyNoticeProvider privacyNoticeProvider)
{
    /// <param name="userId">Người gọi, lấy từ claim <c>sub</c> của access token.</param>
    /// <param name="requireActive">
    /// <c>false</c> chỉ cho đăng xuất — đăng xuất phải luôn thành công (FR-AUTH-06).
    /// </param>
    /// <param name="requirePrivacyNotice">
    /// <c>false</c> cho nhóm <c>/auth/*</c> và <c>/privacy-notice/*</c> — chặn ở đó thì người dùng
    /// không bao giờ biết hay xác nhận được thứ mình cần xác nhận.
    /// </param>
    /// <param name="cancellationToken">Token huỷ của request.</param>
    public async Task EnsureAllowedAsync(
        int userId,
        bool requireActive,
        bool requirePrivacyNotice,
        CancellationToken cancellationToken)
    {
        if (requireActive)
        {
            var isActive = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => (bool?)u.IsActive)
                .FirstOrDefaultAsync(cancellationToken);

            if (isActive is null)
            {
                // Token ký đúng nhưng trỏ tới tài khoản không tồn tại — không có xoá cứng
                // (FR-USR-01) nên chỉ xảy ra khi database bị dựng lại. Coi như chưa đăng nhập.
                throw new UnauthenticatedException(
                    ErrorCodes.Unauthenticated,
                    "Chưa đăng nhập",
                    "Endpoint này yêu cầu access token hợp lệ.",
                    internalReason: $"TokenSubjectNotFound; UserId={userId}");
            }

            if (isActive == false) throw AuthErrors.AccountInactive(userId);
        }

        if (requirePrivacyNotice)
        {
            var notice = await privacyNoticeProvider.GetCurrentAsync(cancellationToken);

            if (await privacyNoticeProvider.HasAcknowledgedAsync(userId, notice.Version, cancellationToken))
            {
                return;
            }

            var lastAcknowledged = await privacyNoticeProvider
                .GetLastAcknowledgementAsync(userId, cancellationToken);

            throw AuthErrors.PrivacyNoticeRequired(notice.Version, lastAcknowledged?.Version);
        }
    }
}
