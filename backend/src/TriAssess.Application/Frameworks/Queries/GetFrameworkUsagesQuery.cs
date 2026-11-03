using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;

namespace TriAssess.Application.Frameworks.Queries;

/// <summary>
/// FR-FWK-07 · Phiên bản khung này đã được dùng ở đâu — <c>docs/api/fwk.md</c>, SCR-19.
/// </summary>
public sealed record GetFrameworkUsagesQuery(int FrameworkId) : IRequest<FrameworkUsageDto>;

/// <summary>
/// FR-FWK-07 · Danh sách mốc đang trỏ tới phiên bản này, và danh sách quyết định đã công bố dựa
/// trên nó.
/// </summary>
/// <remarks>
/// <para>
/// CHỈ ĐỌC. Lỗi: NOT_FOUND · FORBIDDEN_ROLE.
/// </para>
/// <para>
/// <b>Phần quyết định chưa có dữ liệu.</b> Bảng <c>MilestoneDecisions</c> thuộc module TRI và
/// chưa được migrate, nên <c>decisions</c> LUÔN rỗng và <c>decisionsNotAvailableYet</c> là
/// <c>true</c>. Hai field đã có trong hợp đồng ngay từ phiên bản này có chủ ý: frontend phân biệt
/// được <i>"chưa làm xong phần đó"</i> với <i>"thật sự chưa có quyết định nào"</i>, và khi TRI lên
/// thì chỉ phần đọc dữ liệu được điền — hợp đồng API không đổi, nên màn hình SCR-19 không phải
/// sửa.
/// </para>
/// <para>
/// Đây cũng là nửa còn lại của tiêu chí <i>"từ một quyết định truy ngược về đúng phiên bản khung
/// đã dùng"</i>: nửa kia là <c>MilestoneDecisions.FrameworkId</c> + <c>FrameworkVersion</c> được
/// chép lúc soạn quyết định, KHÔNG đọc lại từ mốc (FR-TRI-06) — vì PM đổi được
/// <c>AssessmentRounds.FrameworkId</c> khi mốc còn <c>Draft</c>/<c>SlotRegistration</c>.
/// </para>
/// </remarks>
public sealed class GetFrameworkUsagesQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetFrameworkUsagesQuery, FrameworkUsageDto>
{
    public async Task<FrameworkUsageDto> Handle(
        GetFrameworkUsagesQuery request,
        CancellationToken cancellationToken)
    {
        var framework = await db.AssessmentFrameworks
            .AsNoTracking()
            .Where(f => f.Id == request.FrameworkId)
            .Select(f => new { f.Id, f.Code, f.Version })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("khung đánh giá", request.FrameworkId);

        var rounds = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.FrameworkId == framework.Id)
            .OrderBy(r => r.TermId)
            .ThenBy(r => r.Sequence)
            .Select(r => new FrameworkUsageRoundDto
            {
                RoundId = r.Id,
                TermId = r.TermId,
                TermCode = r.Term.Code,
                Name = r.Name,
                MilestoneType = r.MilestoneType,
                Sequence = r.Sequence,
                Status = r.Status,
            })
            .ToListAsync(cancellationToken);

        return new FrameworkUsageDto
        {
            FrameworkId = framework.Id,
            Code = framework.Code,
            Version = framework.Version,
            Rounds = rounds,
            Decisions = [],
            DecisionsNotAvailableYet = true,
        };
    }
}
