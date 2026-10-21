using MediatR;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.PrivacyNotice.Common;

namespace TriAssess.Application.PrivacyNotice.Queries;

/// <summary>FR-USR-05 · Một phiên bản thông báo kèm năm mục nội dung — api doc §4.1.10.</summary>
public sealed record GetPrivacyNoticeVersionQuery(int Version) : IRequest<PrivacyNoticeVersionDetailDto>;

/// <summary>FR-USR-05 · Đọc một phiên bản, kể cả phiên bản đã bị thay hoặc đã rút. Lỗi: NOT_FOUND.</summary>
public sealed class GetPrivacyNoticeVersionQueryHandler(PrivacyNoticeVersionReader reader)
    : IRequestHandler<GetPrivacyNoticeVersionQuery, PrivacyNoticeVersionDetailDto>
{
    public async Task<PrivacyNoticeVersionDetailDto> Handle(
        GetPrivacyNoticeVersionQuery request,
        CancellationToken cancellationToken) =>
        await reader.GetAsync(request.Version, cancellationToken)
        ?? throw new NotFoundException("phiên bản thông báo", request.Version);
}
