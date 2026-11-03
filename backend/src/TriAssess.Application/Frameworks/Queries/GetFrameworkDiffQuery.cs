using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Queries;

/// <summary>
/// FR-FWK-07 · So sánh hai phiên bản của cùng một mã khung — <c>docs/api/fwk.md</c>, SCR-19.
/// </summary>
/// <param name="FrameworkId">Phiên bản trong URL.</param>
/// <param name="AgainstFrameworkId">Phiên bản để so, truyền qua query <c>against</c>.</param>
public sealed record GetFrameworkDiffQuery(int FrameworkId, int AgainstFrameworkId)
    : IRequest<FrameworkDiffDto>;

/// <summary>
/// FR-FWK-07 · Nhận định thêm / bỏ / đổi giữa hai phiên bản, và với mỗi nhận định đổi thì chỉ rõ
/// CỘT NÀO đổi.
/// </summary>
/// <remarks>
/// <para>
/// CHỈ ĐỌC. Lỗi: FRAMEWORK_DIFF_SAME_VERSION · FRAMEWORK_DIFF_CODE_MISMATCH · NOT_FOUND ·
/// FORBIDDEN_ROLE.
/// </para>
/// <para>
/// Hai phía được SẮP LẠI theo <c>Version</c> trước khi so: <c>from</c> luôn là phiên bản cũ hơn.
/// Nhờ vậy <c>GET /frameworks/5/diff?against=3</c> và <c>GET /frameworks/3/diff?against=5</c> cho
/// cùng một kết quả, và người đọc không bao giờ phải tự suy ra chiều của <i>"đã đổi từ … thành
/// …"</i>.
/// </para>
/// <para>
/// So hai mã khác nhau bị từ chối: tiêu chí chấp nhận của FR-FWK-07 nói <i>"so sánh hai phiên
/// bản"</i> của một mã. Hai mã khác nhau là hai bộ tiêu chí khác nhau, và danh sách "thêm 25, bỏ
/// 12" từ phép so đó không nói lên điều gì.
/// </para>
/// </remarks>
public sealed class GetFrameworkDiffQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetFrameworkDiffQuery, FrameworkDiffDto>
{
    public async Task<FrameworkDiffDto> Handle(
        GetFrameworkDiffQuery request,
        CancellationToken cancellationToken)
    {
        if (request.FrameworkId == request.AgainstFrameworkId)
        {
            throw FrameworkErrors.DiffSameVersion(request.FrameworkId);
        }

        var left = await LoadAsync(request.FrameworkId, cancellationToken);
        var right = await LoadAsync(request.AgainstFrameworkId, cancellationToken);

        if (!string.Equals(left.Code, right.Code, StringComparison.Ordinal))
        {
            throw FrameworkErrors.DiffCodeMismatch(left.Code, right.Code);
        }

        var (from, to) = left.Version <= right.Version ? (left, right) : (right, left);

        return FrameworkDiffBuilder.Build(from, to);
    }

    /// <remarks>
    /// Nạp cả cây vì phép so cần mọi cột của mọi nhận định. Không gọi <c>AsSplitQuery</c> ở đây:
    /// nó là API của EF Core Relational, mà tầng Application cố ý không tham chiếu provider nào
    /// (CLAUDE.md §2). Khung lớn nhất có 25 nhận định nên một câu JOIN vẫn nhỏ.
    /// </remarks>
    private async Task<AssessmentFramework> LoadAsync(int frameworkId, CancellationToken cancellationToken) =>
        await db.AssessmentFrameworks
            .AsNoTracking()
            .Include(f => f.Claims).ThenInclude(c => c.Sources)
            .Include(f => f.Claims).ThenInclude(c => c.StandardRefs)
            .Include(f => f.ScoreComponents)
            .FirstOrDefaultAsync(f => f.Id == frameworkId, cancellationToken)
        ?? throw new NotFoundException("khung đánh giá", frameworkId);
}
