using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Application.Academic.Queries;

/// <summary>
/// FR-ACD-07 · Bộ phần OGA của một kỳ, kèm trạng thái khoá — api doc §4.2. Quyền <c>any</c>:
/// GVHD cần biết trọng số và điểm sàn để hiểu OGA mình đang nhập (FR-OBS-03).
/// </summary>
public sealed record GetOgaComponentsQuery(int TermId) : IRequest<OgaComponentSetDto>;

/// <summary>
/// FR-ACD-07 · Đọc bảy phần OGA của kỳ. Trả cả <c>isLocked</c> để frontend vô hiệu hoá form NGAY,
/// thay vì để PM sửa xong mới nhận <c>423</c>.
/// </summary>
/// <remarks>Lỗi: NOT_FOUND.</remarks>
public sealed class GetOgaComponentsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetOgaComponentsQuery, OgaComponentSetDto>
{
    public async Task<OgaComponentSetDto> Handle(
        GetOgaComponentsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.Terms.AnyAsync(t => t.Id == request.TermId, cancellationToken))
        {
            throw new NotFoundException("kỳ học", request.TermId);
        }

        return await db.ReadOgaComponentsAsync(request.TermId, cancellationToken);
    }
}
