using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Application.Analytics.Commands;

/// <summary>
/// FR-ANL-01 · Đồng bộ ngay commit và pull request của một nhóm — <c>docs/api/anl.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Đường theo yêu cầu bên cạnh job nền 6 giờ. Nó tồn tại vì một tình huống rất cụ thể: GVHD mở
/// dashboard trước buổi gặp nhóm và cần số liệu của hôm nay, không phải của sáu giờ trước. Leader
/// cũng bấm được, để kiểm ngay sau khi khai repository hoặc đổi nhánh.
/// </para>
/// <para>
/// <b>Khác job nền ở đúng hai điểm</b>: nó có thời gian chờ giữa hai lần bấm (để một nhóm không
/// dùng hết hạn mức API của GitHub cho cả hệ thống), và nó <b>NÉM</b> khi GitHub lỗi thay vì ghi
/// log — người vừa bấm nút phải biết nút đó không chạy.
/// </para>
/// </remarks>
public sealed record SyncRepositoryCommand(int TeamId) : IRequest<RepositorySyncResultDto>;

/// <summary>
/// FR-ANL-01 · Kiểm quyền, kiểm thời gian chờ, rồi gọi <see cref="RepositorySyncService"/>.
/// </summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 (role + phân công) · BR-05 (leader) · NFR-10 · BR-34.
/// Lỗi: REPOSITORY_NOT_REGISTERED · REPOSITORY_SYNC_TOO_SOON ·
/// ANALYTICS_PROVIDER_UNAVAILABLE · NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT.</para>
/// <para>
/// Thứ tự kiểm là <i>nhóm tồn tại → được phép → có repository → hết thời gian chờ</i>. Không đảo
/// được: kiểm thời gian chờ trước kiểm quyền sẽ để người ngoài dò được nhóm nào vừa đồng bộ.
/// </para>
/// </remarks>
public sealed class SyncRepositoryCommandHandler(
    IApplicationDbContext db,
    AnalyticsAccess access,
    RepositorySyncService syncService)
    : IRequestHandler<SyncRepositoryCommand, RepositorySyncResultDto>
{
    public async Task<RepositorySyncResultDto> Handle(
        SyncRepositoryCommand request,
        CancellationToken cancellationToken)
    {
        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await access.EnsureCanSyncAsync(request.TeamId, cancellationToken);

        var repository = await db.TeamRepositories
            .AsNoTracking()
            .Where(r => r.TeamId == request.TeamId && r.IsActive)
            .Select(r => new { r.Id, r.LastSyncedAt })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw AnalyticsErrors.RepositoryNotRegistered(request.TeamId);

        var remaining = syncService.CooldownRemaining(repository.LastSyncedAt);

        if (remaining is { } wait)
        {
            throw AnalyticsErrors.SyncTooSoon(repository.LastSyncedAt!.Value, wait);
        }

        return await syncService.SyncOneAsync(
            repository.Id, throwOnUnavailable: true, cancellationToken);
    }
}
