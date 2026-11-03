using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Application.Academic.Queries;

/// <summary>
/// FR-ACD-02, FR-ACD-06 · Trạng thái một lần import kèm LỖI THEO DÒNG — api doc §4.2.
/// Đây là endpoint client poll sau khi nhận <c>202</c>.
/// </summary>
public sealed record GetImportBatchQuery(int ImportBatchId) : IRequest<ImportBatchDto>;

/// <summary>
/// FR-ACD-02, FR-ACD-06 · Một lần import theo id.
/// </summary>
/// <remarks>
/// <para>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Trả <c>errors</c> ĐẦY ĐỦ, không phân trang: FR-ACD-02 yêu cầu báo lỗi theo dòng, và một file
/// lỗi hàng loạt là đúng lúc PM cần xem hết một lần để sửa file rồi nạp lại. Số dòng của một file
/// danh sách kỳ có trần tự nhiên theo nghiệp vụ nên không có nguy cơ response khổng lồ.
/// </para>
/// </remarks>
public sealed class GetImportBatchQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetImportBatchQuery, ImportBatchDto>
{
    public async Task<ImportBatchDto> Handle(
        GetImportBatchQuery request,
        CancellationToken cancellationToken)
    {
        var batch = await db.ImportBatches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == request.ImportBatchId, cancellationToken)
            ?? throw new NotFoundException("lần import", request.ImportBatchId);

        return ImportBatchMapping.ToDto(batch);
    }
}

/// <summary>
/// FR-ACD-02, FR-ACD-06 · Các lần import của một kỳ, mới nhất trước — api doc §4.2.
/// </summary>
/// <remarks>
/// Không có trong danh sách endpoint tối thiểu của api doc §4.2 nhưng cần cho màn hình SCR-20:
/// PM phải thấy lịch sử import của kỳ để biết lần nào đã nạp gì, chứ không chỉ xem được một batch
/// khi còn giữ id trong tay.
/// </remarks>
public sealed record ListImportBatchesQuery(int TermId) : IRequest<IReadOnlyList<ImportBatchDto>>;

/// <summary>FR-ACD-02, FR-ACD-06 · Lịch sử import của một kỳ.</summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class ListImportBatchesQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListImportBatchesQuery, IReadOnlyList<ImportBatchDto>>
{
    public async Task<IReadOnlyList<ImportBatchDto>> Handle(
        ListImportBatchesQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.Terms.AnyAsync(t => t.Id == request.TermId, cancellationToken))
        {
            throw new NotFoundException("kỳ học", request.TermId);
        }

        var batches = await db.ImportBatches
            .AsNoTracking()
            .Where(b => b.TermId == request.TermId)
            .OrderByDescending(b => b.CreatedAt)
            .ThenByDescending(b => b.Id)
            .ToListAsync(cancellationToken);

        return batches.Select(ImportBatchMapping.ToDto).ToList();
    }
}
