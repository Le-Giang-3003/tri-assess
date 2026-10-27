using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Commands;
using TriAssess.Application.Frameworks.Common;

namespace TriAssess.Application.Frameworks.Queries;

/// <summary>
/// FR-FWK-07 · Lịch sử các phiên bản của một mã khung — <c>docs/api/fwk.md</c>, màn hình SCR-19.
/// </summary>
/// <remarks>
/// Nhận MÃ KHUNG chứ không nhận id: câu hỏi của FR-FWK-07 là <i>"mã này đã có những phiên bản
/// nào"</i>, và người đọc có mã trong tay (<c>SE-COMMITTEE-1.1</c>) chứ không có id của một phiên
/// bản cụ thể. Nhận id cũng được, nhưng khi đó frontend phải biết trước một phiên bản để hỏi về
/// cả chuỗi — vòng vo không cần thiết.
/// </remarks>
public sealed record GetFrameworkHistoryQuery(string Code) : IRequest<FrameworkHistoryDto>;

/// <summary>
/// FR-FWK-07 · Mọi phiên bản của một mã khung theo thứ tự, kèm trạng thái, người publish, thời
/// điểm publish, <c>supersedesFrameworkId</c> và số mốc đã dùng.
/// </summary>
/// <remarks>
/// <para>
/// CHỈ ĐỌC: không có thao tác sửa hay xoá ở đây; mọi thay đổi vẫn phải qua FR-FWK-05.
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
/// </para>
/// <para>
/// Mã khung được chuẩn hoá CHỮ HOA như lúc tạo, nên <c>se-committee-1.1</c> trong URL vẫn tra
/// đúng chuỗi phiên bản.
/// </para>
/// </remarks>
public sealed class GetFrameworkHistoryQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetFrameworkHistoryQuery, FrameworkHistoryDto>
{
    public async Task<FrameworkHistoryDto> Handle(
        GetFrameworkHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var code = CreateFrameworkCommandHandler.NormalizeCode(request.Code);

        var versions = await db.AssessmentFrameworks
            .AsNoTracking()
            .Where(f => f.Code == code)
            .OrderBy(f => f.Version)
            .Select(f => new FrameworkHistoryVersionDto
            {
                Id = f.Id,
                Version = f.Version,
                MilestoneType = f.MilestoneType,
                Name = f.Name,
                Status = f.Status,
                SupersedesFrameworkId = f.SupersedesFrameworkId,
                PublishedAt = f.PublishedAt,
                PublishedByUserId = f.PublishedByUserId,
                PublishedByName = db.Users
                    .Where(u => u.Id == f.PublishedByUserId)
                    .Select(u => u.FullName)
                    .FirstOrDefault(),
                ClaimCount = f.Claims.Count,
                UsedByRoundCount = db.AssessmentRounds.Count(r => r.FrameworkId == f.Id),
                CreatedAt = f.CreatedAt,
            })
            .ToListAsync(cancellationToken);

        if (versions.Count == 0)
        {
            throw new NotFoundException("mã khung đánh giá", code);
        }

        return new FrameworkHistoryDto { Code = code, Versions = versions };
    }
}
