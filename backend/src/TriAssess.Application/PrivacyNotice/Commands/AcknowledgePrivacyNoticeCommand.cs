using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.PrivacyNotice.Commands;

/// <summary>FR-USR-05 · Xác nhận đã đọc thông báo xử lý dữ liệu.</summary>
/// <param name="Version">
/// Phiên bản HIỆN HÀNH hoặc phiên bản CHỜ. Nullable để thiếu field thì ra <c>VALIDATION_FAILED</c>
/// thay vì âm thầm thành 0.
/// </param>
/// <param name="ResearchConsent">
/// Đồng ý tham gia nghiên cứu — tuỳ chọn, mặc định <c>false</c>, không ảnh hưởng màn chặn.
/// </param>
public sealed record AcknowledgePrivacyNoticeCommand(int? Version, bool ResearchConsent = false)
    : IRequest<AcknowledgePrivacyNoticeResponse>;

/// <summary>Response của <see cref="AcknowledgePrivacyNoticeCommand"/> — api doc §4.1.9.</summary>
public sealed record AcknowledgePrivacyNoticeResponse
{
    public required int Version { get; init; }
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
            .NotNull().WithMessage("version là bắt buộc.")
            .GreaterThanOrEqualTo(1).WithMessage("version phải ≥ 1.");
    }
}

/// <summary>
/// FR-USR-05 · Ghi nhận một người dùng đã xác nhận MỘT PHIÊN BẢN của thông báo xử lý dữ liệu.
/// Các bước: đọc phiên bản hiện hành và phiên bản chờ · từ chối nếu client gửi phiên bản khác cả
/// hai · ghi bản xác nhận kèm IP · trả về thời điểm xác nhận.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-38 — xác nhận phiên bản HIỆN HÀNH mở màn chặn. Xác nhận phiên bản CHỜ thì chưa mở
/// gì, nhưng tới giờ hiệu lực người dùng không bị chặn (SRS 1.2): đó là cách đăng phiên bản mới
/// giữa tuần review mà không làm gián đoạn hội đồng đang ngồi buổi.
/// </para>
/// <para>
/// Kiểm <c>version</c> là CÓ CHỦ Ý: client cũ còn mở trong tab khác không được xác nhận một phiên
/// bản đã lỗi thời — người dùng sẽ coi như chưa được thông báo về nội dung mới.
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
        var version = request.Version!.Value;

        var current = await privacyNoticeProvider.GetCurrentAsync(cancellationToken);
        var upcoming = await privacyNoticeProvider.GetUpcomingAsync(cancellationToken);

        if (version != current.Version && version != upcoming?.Version)
        {
            throw AuthErrors.NoticeVersionMismatch(version, current.Version);
        }

        var existing = await db.PrivacyNoticeAcknowledgements
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.UserId == userId && a.NoticeVersion == version, cancellationToken);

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
            NoticeVersion = version,
            AcknowledgedAt = acknowledgedAt,
            IpAddress = currentUser.IpAddress,
            ResearchConsent = request.ResearchConsent,
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Bấm hai lần song song: cả hai cùng thấy "chưa có", khoá chính chặn lần sau. Giữ đúng
            // nghĩa idempotent — trả bản ghi đã được lưu thay vì để lỗi ra thành 500.
            db.ChangeTracker.Clear();
            var saved = await db.PrivacyNoticeAcknowledgements
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.UserId == userId && a.NoticeVersion == version, cancellationToken);

            if (saved is null) throw;

            return new AcknowledgePrivacyNoticeResponse
            {
                Version = saved.NoticeVersion,
                AcknowledgedAt = saved.AcknowledgedAt,
                ResearchConsent = saved.ResearchConsent,
            };
        }

        return new AcknowledgePrivacyNoticeResponse
        {
            Version = version,
            AcknowledgedAt = acknowledgedAt,
            ResearchConsent = request.ResearchConsent,
        };
    }
}
