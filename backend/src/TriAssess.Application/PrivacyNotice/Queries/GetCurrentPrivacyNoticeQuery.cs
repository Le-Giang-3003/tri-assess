using MediatR;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Application.PrivacyNotice.Queries;

/// <summary>
/// FR-USR-05 · Lấy thông báo xử lý dữ liệu đang hiệu lực, kèm trạng thái xác nhận của người gọi.
/// </summary>
public sealed record GetCurrentPrivacyNoticeQuery : IRequest<CurrentPrivacyNoticeDto>;

/// <summary>
/// FR-USR-05 · Đọc nội dung thông báo hiện hành và cho biết người gọi có cần xác nhận lại không.
/// </summary>
/// <remarks>
/// <para>
/// Endpoint này được MIỄN TRỪ khỏi màn chặn của BR-38 — nếu bị chặn thì người dùng không bao giờ
/// đọc được thứ mà họ phải xác nhận.
/// </para>
/// <para>
/// Nội dung phải nêu đủ: lưu gì · để làm gì · bao lâu · TÀI LIỆU VÀ MÃ NGUỒN ĐƯỢC GỬI CHO NHÀ
/// CUNG CẤP LLM NÀO · liên hệ ai (FR-USR-05). Việc kiểm đủ các mục đó thuộc endpoint soạn thông
/// báo của Admin, không thuộc query này.
/// </para>
/// <para>Lỗi: UNAUTHENTICATED · PRIVACY_NOTICE_NOT_CONFIGURED.</para>
/// </remarks>
public sealed class GetCurrentPrivacyNoticeQueryHandler(
    ICurrentUser currentUser,
    IPrivacyNoticeProvider privacyNoticeProvider,
    SessionIssuer sessionIssuer)
    : IRequestHandler<GetCurrentPrivacyNoticeQuery, CurrentPrivacyNoticeDto>
{
    public async Task<CurrentPrivacyNoticeDto> Handle(
        GetCurrentPrivacyNoticeQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var notice = await privacyNoticeProvider.GetCurrentAsync(cancellationToken);
        var state = await sessionIssuer.BuildPrivacyNoticeStateAsync(userId, cancellationToken);

        return new CurrentPrivacyNoticeDto
        {
            Version = notice.Version,
            EffectiveAt = notice.EffectiveAtUtc,
            ContentMarkdown = notice.ContentMarkdown,
            AcknowledgedVersion = state.AcknowledgedVersion,
            AcknowledgementRequired = state.AcknowledgementRequired,
            ResearchConsent = state.ResearchConsent,
        };
    }
}

/// <summary>Response của <see cref="GetCurrentPrivacyNoticeQuery"/>.</summary>
public sealed record CurrentPrivacyNoticeDto
{
    public required string Version { get; init; }

    /// <summary><c>null</c> nếu Admin không khai thời điểm hiệu lực.</summary>
    public required DateTime? EffectiveAt { get; init; }

    /// <summary>Nội dung Markdown. Frontend render, không tự thêm nội dung.</summary>
    public required string ContentMarkdown { get; init; }

    /// <summary>Phiên bản người gọi đã xác nhận; <c>null</c> nếu chưa bao giờ.</summary>
    public required string? AcknowledgedVersion { get; init; }

    public required bool AcknowledgementRequired { get; init; }

    /// <summary>Lựa chọn đồng ý nghiên cứu hiện tại — để màn chặn và <c>SCR-04</c> điền sẵn.</summary>
    public required bool ResearchConsent { get; init; }
}
