using MediatR;
using TriAssess.Application.Auth.Common;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Application.PrivacyNotice.Queries;

/// <summary>
/// FR-USR-05 · Lấy thông báo xử lý dữ liệu đang hiệu lực, phiên bản chờ (nếu có), và trạng thái
/// xác nhận của người gọi.
/// </summary>
public sealed record GetCurrentPrivacyNoticeQuery : IRequest<CurrentPrivacyNoticeDto>;

/// <summary>
/// FR-USR-05 · Đọc nội dung phiên bản hiện hành và phiên bản chờ, cho biết người gọi có cần xác
/// nhận không.
/// </summary>
/// <remarks>
/// <para>
/// Endpoint này được MIỄN TRỪ khỏi màn chặn của BR-38 — nếu bị chặn thì người dùng không bao giờ
/// đọc được thứ mà họ phải xác nhận.
/// </para>
/// <para>
/// Trả cả nội dung phiên bản chờ để người dùng đọc và xác nhận TRƯỚC giờ hiệu lực (SRS 1.2), nhờ
/// vậy không ai bị chặn giữa chừng khi phiên bản đổi.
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
        var upcoming = await privacyNoticeProvider.GetUpcomingAsync(cancellationToken);
        var state = await sessionIssuer.BuildPrivacyNoticeStateAsync(userId, cancellationToken);

        return new CurrentPrivacyNoticeDto
        {
            Version = notice.Version,
            EffectiveAt = notice.EffectiveAtUtc,
            ContentMarkdown = notice.ContentMarkdown,
            AcknowledgedVersion = state.AcknowledgedVersion,
            AcknowledgementRequired = state.AcknowledgementRequired,
            ResearchConsent = state.ResearchConsent,
            Upcoming = upcoming is null
                ? null
                : new UpcomingPrivacyNoticeDto
                {
                    Version = upcoming.Version,
                    EffectiveAt = upcoming.EffectiveAtUtc,
                    ContentMarkdown = upcoming.ContentMarkdown,
                    Acknowledged = state.Upcoming?.Acknowledged ?? false,
                },
        };
    }
}

/// <summary>Response của <see cref="GetCurrentPrivacyNoticeQuery"/> — api doc §4.1.9.</summary>
public sealed record CurrentPrivacyNoticeDto
{
    public required int Version { get; init; }
    public required DateTime EffectiveAt { get; init; }

    /// <summary>Nội dung Markdown. Frontend render, không tự thêm nội dung.</summary>
    public required string ContentMarkdown { get; init; }

    /// <summary>Phiên bản của bản xác nhận gần nhất; <c>null</c> nếu chưa bao giờ.</summary>
    public required int? AcknowledgedVersion { get; init; }

    public required bool AcknowledgementRequired { get; init; }

    /// <summary>Lựa chọn đồng ý nghiên cứu hiện tại — để màn chặn và <c>SCR-04</c> điền sẵn.</summary>
    public required bool ResearchConsent { get; init; }

    /// <summary>Phiên bản chờ hiệu lực, kèm nội dung; <c>null</c> nếu không có.</summary>
    public required UpcomingPrivacyNoticeDto? Upcoming { get; init; }
}

/// <summary>Phiên bản thông báo chờ hiệu lực, kèm nội dung để đọc và xác nhận trước.</summary>
public sealed record UpcomingPrivacyNoticeDto
{
    public required int Version { get; init; }
    public required DateTime EffectiveAt { get; init; }
    public required string ContentMarkdown { get; init; }
    public required bool Acknowledged { get; init; }
}
