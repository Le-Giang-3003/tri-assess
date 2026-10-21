using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.PrivacyNotice.Common;

namespace TriAssess.Application.PrivacyNotice.Commands;

/// <summary>FR-USR-05 · Rút một phiên bản thông báo CHƯA hiệu lực — api doc §4.1.10.</summary>
public sealed record WithdrawPrivacyNoticeVersionCommand(int Version) : IRequest<PrivacyNoticeVersionDetailDto>;

/// <summary>
/// FR-USR-05 · Đánh dấu rút một phiên bản chờ. IDEMPOTENT — rút lại phiên bản đã rút không ghi gì.
/// </summary>
/// <remarks>
/// <para>
/// Không xoá dòng: số phiên bản đã cấp không bao giờ dùng lại, và bản xác nhận sớm của phiên bản này
/// (nếu có) vẫn là bằng chứng người dùng đã đọc nội dung đó. Phiên bản đã hiệu lực thì không rút —
/// thay nó bằng một phiên bản mới.
/// </para>
/// <para>
/// Không cần transaction tường minh: chỉ ghi một dòng, và <c>CHECK WithdrawnAt &lt; EffectiveAt</c> ở
/// database chặn trường hợp phiên bản vừa tới giờ hiệu lực giữa lúc kiểm và lúc ghi.
/// </para>
/// <para>Lỗi: PRIVACY_NOTICE_ALREADY_EFFECTIVE · NOT_FOUND.</para>
/// </remarks>
public sealed class WithdrawPrivacyNoticeVersionCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    IPrivacyNoticeProvider privacyNoticeProvider,
    PrivacyNoticeVersionReader reader)
    : IRequestHandler<WithdrawPrivacyNoticeVersionCommand, PrivacyNoticeVersionDetailDto>
{
    public async Task<PrivacyNoticeVersionDetailDto> Handle(
        WithdrawPrivacyNoticeVersionCommand request,
        CancellationToken cancellationToken)
    {
        var version = await db.PrivacyNoticeVersions
            .FirstOrDefaultAsync(v => v.Version == request.Version, cancellationToken)
            ?? throw new NotFoundException("phiên bản thông báo", request.Version);

        if (!version.IsWithdrawn)
        {
            var now = clock.UtcNow;
            if (version.HasTakenEffect(now)) throw UserErrors.PrivacyNoticeAlreadyEffective(version.Version);

            version.WithdrawnAt = now;
            version.WithdrawnByUserId = currentUser.UserId;
            await db.SaveChangesAsync(cancellationToken);

            privacyNoticeProvider.InvalidateCache();
        }

        return (await reader.GetAsync(version.Version, cancellationToken))!;
    }
}
