using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.PrivacyNotice.Commands;

/// <summary>FR-USR-05 · Xác nhận đã đọc thông báo xử lý dữ liệu.</summary>
/// <param name="Version">Phải là phiên bản ĐANG HIỆU LỰC.</param>
/// <param name="ResearchConsent">
/// Đồng ý tham gia nghiên cứu — tuỳ chọn, mặc định <c>false</c>, không ảnh hưởng màn chặn.
/// </param>
public sealed record AcknowledgePrivacyNoticeCommand(string Version, bool ResearchConsent = false)
    : IRequest<AcknowledgePrivacyNoticeResponse>;

/// <summary>Response của <see cref="AcknowledgePrivacyNoticeCommand"/>.</summary>
public sealed record AcknowledgePrivacyNoticeResponse
{
    public required string Version { get; init; }
    public required DateTime AcknowledgedAt { get; init; }

    /// <summary>Lựa chọn nghiên cứu ĐANG LƯU — có thể khác giá trị vừa gửi nếu là lần xác nhận lại.</summary>
    public required bool ResearchConsent { get; init; }
}

public sealed class AcknowledgePrivacyNoticeCommandValidator
    : AbstractValidator<AcknowledgePrivacyNoticeCommand>
{
    public AcknowledgePrivacyNoticeCommandValidator()
    {
        RuleFor(x => x.Version)
            .NotEmpty().WithMessage("version là bắt buộc.")
            .MaximumLength(20).WithMessage("version dài tối đa 20 ký tự.");
    }
}

/// <summary>
/// FR-USR-05 · Ghi nhận một người dùng đã xác nhận MỘT PHIÊN BẢN của thông báo xử lý dữ liệu.
/// Các bước: đọc phiên bản hiện hành · từ chối nếu client gửi phiên bản khác · ghi bản ghi
/// xác nhận kèm IP · trả về thời điểm xác nhận.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-38 — đây là thứ mở màn chặn. Sau khi gọi thành công, các endpoint khác thôi trả
/// <c>403 PRIVACY_NOTICE_REQUIRED</c>.
/// </para>
/// <para>
/// Kiểm <c>version</c> phải khớp phiên bản hiện hành là CÓ CHỦ Ý: nếu không, client cũ còn mở
/// trong tab khác sẽ xác nhận một phiên bản đã lỗi thời và người dùng coi như chưa được thông báo
/// về nội dung mới — làm mất đúng thứ bằng chứng mà BR-38 cần.
/// </para>
/// <para>
/// IDEMPOTENT: xác nhận lại phiên bản đã xác nhận không báo lỗi, chỉ trả về bản ghi cũ — kể cả
/// <c>ResearchConsent</c>. Bản ghi xác nhận KHÔNG xoá và KHÔNG sửa ở đây — nó là bằng chứng;
/// đổi ý về nghiên cứu đi qua <c>SetResearchConsentCommand</c> để lần đổi được audit riêng.
/// </para>
/// <para>
/// Phiên bản mới thì lựa chọn nghiên cứu được hỏi LẠI chứ không chép từ bản cũ: thông báo mới có
/// thể đổi chính phần nói về nghiên cứu, nên sự đồng ý cũ không mặc nhiên còn giá trị.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · UNAUTHENTICATED · NOTICE_VERSION_MISMATCH.</para>
/// </remarks>
public sealed class AcknowledgePrivacyNoticeCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IPrivacyNoticeProvider privacyNoticeProvider,
    IDateTimeProvider clock)
    : IRequestHandler<AcknowledgePrivacyNoticeCommand, AcknowledgePrivacyNoticeResponse>
{
    public async Task<AcknowledgePrivacyNoticeResponse> Handle(
        AcknowledgePrivacyNoticeCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var notice = await privacyNoticeProvider.GetCurrentAsync(cancellationToken);

        if (!string.Equals(request.Version, notice.Version, StringComparison.Ordinal))
        {
            throw AuthErrors.NoticeVersionMismatch(request.Version, notice.Version);
        }

        var existing = await db.PrivacyNoticeAcknowledgements
            .FirstOrDefaultAsync(
                a => a.UserId == userId && a.NoticeVersion == notice.Version,
                cancellationToken);

        if (existing is not null)
        {
            return new AcknowledgePrivacyNoticeResponse
            {
                Version = existing.NoticeVersion,
                AcknowledgedAt = existing.AcknowledgedAt,
                ResearchConsent = existing.ResearchConsent,
            };
        }

        var acknowledgedAt = clock.UtcNow;

        db.PrivacyNoticeAcknowledgements.Add(new PrivacyNoticeAcknowledgement
        {
            UserId = userId,
            NoticeVersion = notice.Version,
            AcknowledgedAt = acknowledgedAt,
            IpAddress = currentUser.IpAddress,
            ResearchConsent = request.ResearchConsent,
        });

        await db.SaveChangesAsync(cancellationToken);

        return new AcknowledgePrivacyNoticeResponse
        {
            Version = notice.Version,
            AcknowledgedAt = acknowledgedAt,
            ResearchConsent = request.ResearchConsent,
        };
    }
}
