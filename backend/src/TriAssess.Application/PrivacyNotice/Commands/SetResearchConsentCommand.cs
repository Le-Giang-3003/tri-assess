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
    public required int Version { get; init; }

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
/// FR-USR-05 [v1.1] · Cập nhật lựa chọn đồng ý nghiên cứu trên bản xác nhận GẦN NHẤT của người
/// gọi. Các bước: tìm bản xác nhận mới nhất · đặt <c>ResearchConsent</c> · lưu.
/// </summary>
/// <remarks>
/// <para>
/// Phiếu đăng ký v1.1 §3.3c: dữ liệu nghiên cứu chỉ lấy từ người tham gia ĐÃ ĐỒNG Ý, nên người
/// dùng phải rút lại được bất cứ lúc nào (<c>SCR-04</c>). Lựa chọn này KHÔNG ảnh hưởng màn chặn
/// của BR-38.
/// </para>
/// <para>
/// Cập nhật bản MỚI NHẤT — có thể là bản xác nhận trước của phiên bản chờ — vì đó đúng là bản mà
/// bộ dữ liệu nghiên cứu (FR-RPT-05) đọc. Không sửa <c>NoticeVersion</c> hay <c>AcknowledgedAt</c>
/// — phần đó là bằng chứng. Lần đổi được audit interceptor ghi vào <c>AuditLogs</c> (NFR-13).
/// </para>
/// <para>
/// Endpoint KHÔNG được miễn trừ khỏi màn chặn, nên người gọi luôn có ít nhất một bản xác nhận;
/// nhánh không có chỉ là phòng thủ.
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

        var acknowledgement = await db.PrivacyNoticeAcknowledgements
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.AcknowledgedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (acknowledgement is null)
        {
            var notice = await privacyNoticeProvider.GetCurrentAsync(cancellationToken);
            throw AuthErrors.PrivacyNoticeRequired(notice.Version, acknowledgedVersion: null);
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
