using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Triangulation;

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
/// <b>Phần quyết định đã có dữ liệu thật</b> từ đợt module TRI, nên
/// <c>decisionsNotAvailableYet</c> nay luôn <c>false</c>. Chỉ đếm quyết định đã
/// <c>Published</c>: một quyết định còn <c>Draft</c> hay <c>PendingApproval</c> chưa ràng buộc ai
/// nên không phải bằng chứng rằng phiên bản khung này đã được DÙNG.
/// </para>
/// <para>
/// Lọc theo <c>FrameworkId</c> của chính quyết định, KHÔNG theo mốc: PM đổi được
/// <c>AssessmentRounds.FrameworkId</c> khi mốc còn <c>Draft</c>/<c>SlotRegistration</c>, nên đi
/// qua mốc sẽ gán quyết định cũ cho phiên bản khung mới.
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

        var decisions = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.FrameworkId == framework.Id
                && d.Status == DecisionStatuses.Published)
            .OrderByDescending(d => d.PublishedAt)
            .Select(d => new FrameworkUsageDecisionDto
            {
                DecisionId = d.Id,
                RoundId = d.RoundId,
                TeamId = d.TeamId,
                TeamProjectCode = d.Team.ProjectCode,
                FrameworkVersion = d.FrameworkVersion,
                PublishedAt = d.PublishedAt!.Value,
            })
            .ToListAsync(cancellationToken);

        return new FrameworkUsageDto
        {
            FrameworkId = framework.Id,
            Code = framework.Code,
            Version = framework.Version,
            Rounds = rounds,
            Decisions = decisions,
            DecisionsNotAvailableYet = false,
        };
    }
}
