using MediatR;
using TriAssess.Application.PrivacyNotice.Common;

namespace TriAssess.Application.PrivacyNotice.Queries;

/// <summary>FR-USR-05 · Lịch sử mọi phiên bản thông báo, mới nhất trước — api doc §4.1.10.</summary>
public sealed record ListPrivacyNoticeVersionsQuery : IRequest<IReadOnlyList<PrivacyNoticeVersionSummaryDto>>;

/// <summary>
/// FR-USR-05 · Liệt kê phiên bản kèm trạng thái, người đăng và số người đã xác nhận. Không phân trang —
/// mỗi kỳ chỉ vài phiên bản.
/// </summary>
public sealed class ListPrivacyNoticeVersionsQueryHandler(PrivacyNoticeVersionReader reader)
    : IRequestHandler<ListPrivacyNoticeVersionsQuery, IReadOnlyList<PrivacyNoticeVersionSummaryDto>>
{
    public Task<IReadOnlyList<PrivacyNoticeVersionSummaryDto>> Handle(
        ListPrivacyNoticeVersionsQuery request,
        CancellationToken cancellationToken) =>
        reader.ListAsync(cancellationToken);
}
