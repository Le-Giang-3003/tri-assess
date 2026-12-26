using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Evidence.Queries;
using TriAssess.Application.Triangulation.Common;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Triangulation.Queries;

/// <summary>FR-TRI-11, FR-TRI-12 · Mở minh chứng mà nhóm đính kèm khi trả lời một mục cần xử lý.</summary>
/// <remarks>
/// Đường riêng thay vì <c>GET /artifacts/{id}/file</c>: nhóm thường đính tài liệu của mốc SAU, mà ở mốc
/// đó hội đồng của quyết định này không có phân công nên đường kia trả 404. Ở đây quyền đi theo quyết
/// định, và chỉ mở đúng tài liệu nhóm đã chủ động gửi — BR-24 vẫn giữ cho phần còn lại của bộ nháp.
/// </remarks>
/// <param name="ActionItemId">Mục cần xử lý.</param>
public sealed record DownloadResponseArtifactQuery(int ActionItemId) : IRequest<ArtifactDownload>;

/// <summary>FR-TRI-12 · Kiểm quyền theo quyết định rồi mở file.</summary>
/// <remarks>
/// Quy tắc: BR-23 · NFR-05 (lớp 2).
/// Lỗi: NOT_FOUND · ARTIFACT_HAS_NO_FILE · ARTIFACT_CHECKSUM_MISMATCH.
/// </remarks>
public sealed class DownloadResponseArtifactQueryHandler(
    IApplicationDbContext db,
    TriangulationAccess access,
    ArtifactFileReader files)
    : IRequestHandler<DownloadResponseArtifactQuery, ArtifactDownload>
{
    public async Task<ArtifactDownload> Handle(
        DownloadResponseArtifactQuery request,
        CancellationToken cancellationToken)
    {
        var item = await db.ActionItems
            .AsNoTracking()
            .Where(i => i.Id == request.ActionItemId)
            .Select(i => new
            {
                i.ResponseArtifactId,
                i.Decision.TeamId,
                i.Decision.RoundId,
                IsPublished = i.Decision.Status == DecisionStatuses.Published,
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("mục cần xử lý", request.ActionItemId);

        await access.ResolveReaderAsync(item.TeamId, item.RoundId, cancellationToken);

        // Nhóm chỉ trả lời được sau khi công bố, nên chưa công bố thì cũng chưa có gì để mở.
        if (!item.IsPublished || item.ResponseArtifactId is not { } artifactId)
        {
            throw new NotFoundException("minh chứng của mục cần xử lý", request.ActionItemId);
        }

        return await files.OpenAsync(artifactId, cancellationToken);
    }
}
