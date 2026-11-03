using MediatR;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Frameworks.Common;

namespace TriAssess.Application.Frameworks.Queries;

/// <summary>FR-FWK-01 [v1.1] · Ma trận điểm của một khung — <c>docs/api/fwk.md</c>.</summary>
public sealed record GetScoreComponentsQuery(int FrameworkId) : IRequest<ScoreComponentSetDto>;

/// <summary>
/// FR-FWK-01 [v1.1] · Thành phần điểm của khung, kèm tổng trọng số và trạng thái khoá. Trả về bộ
/// RỖNG ở khung không phải <c>DefenseCommittee</c> chứ không trả lỗi — frontend đọc
/// <c>allowsScoreComponents</c> của khung để biết có hiện tab này không.
/// </summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class GetScoreComponentsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetScoreComponentsQuery, ScoreComponentSetDto>
{
    public Task<ScoreComponentSetDto> Handle(
        GetScoreComponentsQuery request,
        CancellationToken cancellationToken) =>
        db.ReadScoreComponentsAsync(request.FrameworkId, cancellationToken);
}
