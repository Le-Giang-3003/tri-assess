using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;

namespace TriAssess.Application.Frameworks.Queries;

/// <summary>
/// FR-FWK-01 · Bộ nhận định của một khung — <c>docs/api/fwk.md</c>. Tách khỏi
/// <see cref="GetFrameworkQuery"/> để màn hình soạn nhận định tải lại riêng phần nó vừa sửa.
/// </summary>
public sealed record ListClaimsQuery(int FrameworkId) : IRequest<IReadOnlyList<ClaimDto>>;

/// <summary>
/// FR-FWK-01 · Mọi nhận định của khung, kèm nguồn và neo tiêu chuẩn, theo đúng thứ tự hiển thị.
/// </summary>
/// <remarks>
/// KHÔNG phân trang: một khung có nhiều nhất vài chục nhận định (khung lớn nhất là Hội đồng 1.1
/// với 25), và màn hình soạn khung cần cả bộ một lúc để kiểm tổng quan. Phân trang ở đây chỉ làm
/// frontend phải ghép lại.
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
/// </remarks>
public sealed class ListClaimsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListClaimsQuery, IReadOnlyList<ClaimDto>>
{
    public async Task<IReadOnlyList<ClaimDto>> Handle(
        ListClaimsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.AssessmentFrameworks.AnyAsync(f => f.Id == request.FrameworkId, cancellationToken))
        {
            throw new NotFoundException("khung đánh giá", request.FrameworkId);
        }

        return await db.ClaimDefinitions
            .AsNoTracking()
            .Where(c => c.FrameworkId == request.FrameworkId)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Id)
            .ProjectToClaim()
            .ToListAsync(cancellationToken);
    }
}
