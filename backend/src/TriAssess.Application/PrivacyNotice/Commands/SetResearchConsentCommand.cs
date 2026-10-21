using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Application.PrivacyNotice.Commands;

/// <summary>FR-USR-05 [v1.1] · Đổi ý về việc cho dữ liệu của mình dùng trong nghiên cứu.</summary>
/// <param name="ResearchConsent">
/// Nullable để thiếu field thì ra <c>VALIDATION_FAILED</c>, không âm thầm thành <c>false</c> —
/// rút lại sự đồng ý phải là một lựa chọn có chủ ý.
/// </param>
public sealed record SetResearchConsentCommand(bool? ResearchConsent)
    : IRequest<ResearchConsentResponse>;

/// <summary>Response của <see cref="SetResearchConsentCommand"/>.</summary>
public sealed record ResearchConsentResponse
{
    /// <summary>Phiên bản thông báo của bản xác nhận vừa được cập nhật.</summary>
    public required string Version { get; init; }

    public required bool ResearchConsent { get; init; }
}

public sealed class SetResearchConsentCommandValidator : AbstractValidator<SetResearchConsentCommand>
{
    public SetResearchConsentCommandValidator()
    {
        RuleFor(x => x.ResearchConsent)
            .NotNull().WithMessage("researchConsent là bắt buộc.");
    }
}

/// <summary>
/// FR-USR-05 [v1.1] · Cập nhật lựa chọn đồng ý nghiên cứu trên bản xác nhận của phiên bản thông
/// báo HIỆN HÀNH. Các bước: đọc phiên bản hiện hành · tìm bản xác nhận của người gọi cho phiên
/// bản đó · đặt <c>ResearchConsent</c> · lưu.
/// </summary>
/// <remarks>
/// <para>
/// Phiếu đăng ký v1.1 §3.3c: dữ liệu nghiên cứu chỉ lấy từ người tham gia ĐÃ ĐỒNG Ý, nên người
/// dùng phải rút lại được bất cứ lúc nào (<c>SCR-04</c>). Lựa chọn này KHÔNG ảnh hưởng màn chặn
/// của BR-38.
/// </para>
/// <para>
/// Chỉ cập nhật bản của phiên bản HIỆN HÀNH: đó là bản mới nhất mà bộ dữ liệu nghiên cứu
/// (FR-RPT-05) đọc. Không sửa <c>NoticeVersion</c> hay <c>AcknowledgedAt</c> — phần đó là bằng
/// chứng. Lần đổi được audit interceptor ghi vào <c>AuditLogs</c> (NFR-13).
/// </para>
/// <para>
/// Endpoint KHÔNG được miễn trừ khỏi màn chặn, nên bình thường người gọi luôn có bản xác nhận
/// hiện hành; nhánh không có chỉ xảy ra khi thông báo vừa lên phiên bản giữa hai lần kiểm.
/// </para>
/// <para>Lỗi: VALIDATION_FAILED · UNAUTHENTICATED · PRIVACY_NOTICE_REQUIRED.</para>
/// </remarks>
public sealed class SetResearchConsentCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IPrivacyNoticeProvider privacyNoticeProvider)
    : IRequestHandler<SetResearchConsentCommand, ResearchConsentResponse>
{
    public async Task<ResearchConsentResponse> Handle(
        SetResearchConsentCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var notice = await privacyNoticeProvider.GetCurrentAsync(cancellationToken);

        var acknowledgement = await db.PrivacyNoticeAcknowledgements
            .FirstOrDefaultAsync(
                a => a.UserId == userId && a.NoticeVersion == notice.Version,
                cancellationToken);

        if (acknowledgement is null)
        {
            var last = await privacyNoticeProvider.GetLastAcknowledgementAsync(userId, cancellationToken);
            throw AuthErrors.PrivacyNoticeRequired(notice.Version, last?.Version);
        }

        var consent = request.ResearchConsent!.Value;

        if (acknowledgement.ResearchConsent != consent)
        {
            acknowledgement.ResearchConsent = consent;
            await db.SaveChangesAsync(cancellationToken);
        }

        return new ResearchConsentResponse
        {
            Version = acknowledgement.NoticeVersion,
            ResearchConsent = acknowledgement.ResearchConsent,
        };
    }
}
