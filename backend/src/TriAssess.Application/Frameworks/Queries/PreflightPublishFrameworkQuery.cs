using MediatR;
using TriAssess.Application.Frameworks.Common;

namespace TriAssess.Application.Frameworks.Queries;

/// <summary>
/// FR-FWK-04 · Kiểm trước điều kiện publish — <c>docs/api/fwk.md</c>. CHỈ ĐỌC, không đổi gì.
/// </summary>
public sealed record PreflightPublishFrameworkQuery(int FrameworkId)
    : IRequest<FrameworkPublishPreflightDto>;

/// <summary>
/// FR-FWK-04 · Liệt kê mọi lý do khung chưa publish được. Dùng cùng bộ luật mà command publish
/// dùng, nên preflight xanh thì publish chắc chắn xanh.
/// </summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class PreflightPublishFrameworkQueryHandler(FrameworkPublishPreflight preflight)
    : IRequestHandler<PreflightPublishFrameworkQuery, FrameworkPublishPreflightDto>
{
    public Task<FrameworkPublishPreflightDto> Handle(
        PreflightPublishFrameworkQuery request,
        CancellationToken cancellationToken) =>
        preflight.RunAsync(request.FrameworkId, cancellationToken);
}
