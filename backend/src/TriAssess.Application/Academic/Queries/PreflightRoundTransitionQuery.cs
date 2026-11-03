using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Application.Academic.Queries;

/// <summary>
/// FR-ACD-08 · Kiểm TRƯỚC điều kiện chuyển trạng thái, KHÔNG chuyển — api doc §4.2.
/// </summary>
/// <remarks>
/// Endpoint riêng thay vì để frontend tự suy ra từ dữ liệu mốc: điều kiện của FR-ACD-08 đọc năm
/// bảng khác nhau, và nếu frontend tự đoán thì màn hình sẽ nói "được" trong khi server từ chối.
/// Query này và command chuyển trạng thái dùng CHUNG một
/// <see cref="RoundTransitionPreflight"/> nên hai câu trả lời không bao giờ lệch nhau.
/// </remarks>
public sealed record PreflightRoundTransitionQuery(int RoundId) : IRequest<RoundTransitionPreflightDto>;

/// <summary>FR-ACD-08 · Liệt kê các bước đi được và điều kiện của từng bước.</summary>
/// <remarks>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class PreflightRoundTransitionQueryHandler(
    IApplicationDbContext db,
    RoundTransitionPreflight preflight)
    : IRequestHandler<PreflightRoundTransitionQuery, RoundTransitionPreflightDto>
{
    public async Task<RoundTransitionPreflightDto> Handle(
        PreflightRoundTransitionQuery request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        return await preflight.InspectAsync(round, cancellationToken);
    }
}
