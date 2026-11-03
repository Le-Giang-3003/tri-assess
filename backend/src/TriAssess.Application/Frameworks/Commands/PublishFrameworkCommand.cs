using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Frameworks.Common;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Commands;

/// <summary>
/// FR-FWK-04 · Publish một khung sau khi kiểm hợp lệ — <c>docs/api/fwk.md</c>.
/// </summary>
/// <remarks>
/// Publish là CỬA MỘT CHIỀU: BR-21 làm khung thành chỉ đọc vĩnh viễn, và chỉ khung
/// <c>Published</c> mới gán được cho một mốc (FR-ACD-04). Vì vậy nó là thao tác quan trọng nhất
/// của module, và là chỗ duy nhất ở FWK cần transaction tường minh.
/// </remarks>
public sealed record PublishFrameworkCommand(int FrameworkId) : IRequest<FrameworkDto>;

/// <summary>
/// FR-FWK-04 · Kiểm lại toàn bộ điều kiện publish rồi đổi trạng thái sang <c>Published</c>, ghi
/// người publish và thời điểm publish.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-21 (đã <c>Published</c> là chỉ đọc).
/// Lỗi: FRAMEWORK_ALREADY_PUBLISHED · FRAMEWORK_NOT_READY_TO_PUBLISH (kèm <c>blockers</c>) ·
/// NOT_FOUND · FORBIDDEN_ROLE · CONFLICT.
/// </para>
/// <para>
/// <b>Vì sao có transaction <c>Serializable</c> ở đây mà không ở các command khác của FWK.</b>
/// Đây là một thao tác <i>kiểm rồi ghi</i> trên dữ liệu mà request khác đổi được: lần kiểm đọc
/// 25 nhận định và vài chục nguồn, rồi mới ghi trạng thái. Nếu PM thứ hai xoá một nguồn đúng giữa
/// hai bước đó, khung sẽ được publish — và khoá lại vĩnh viễn — ở một trạng thái mà chính lần
/// kiểm vừa rồi sẽ từ chối. Bảng không có concurrency token, nên transaction là cơ chế đúng
/// (CLAUDE.md §2.5).
/// </para>
/// <para>
/// Hai request publish song song: một bên thắng, bên kia đọc lại thấy <c>Published</c> và nhận
/// <c>409 FRAMEWORK_ALREADY_PUBLISHED</c> — chứ không âm thầm ghi đè <c>PublishedByUserId</c>,
/// vốn là thứ FR-FWK-07 hiển thị như một dữ kiện truy vết.
/// </para>
/// <para>
/// Lần kiểm dùng ĐÚNG <see cref="FrameworkPublishPreflight"/> mà endpoint preflight dùng, nên
/// không bao giờ có chuyện preflight nói xanh mà publish lại đỏ.
/// </para>
/// </remarks>
public sealed class PublishFrameworkCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<PublishFrameworkCommand, FrameworkDto>
{
    public async Task<FrameworkDto> Handle(
        PublishFrameworkCommand request,
        CancellationToken cancellationToken)
    {
        await db.ExecuteInTransactionAsync(
            ct => PublishAsync(request.FrameworkId, ct),
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

        return await db.ReadFrameworkAsync(request.FrameworkId, cancellationToken);
    }

    /// <remarks>
    /// Operation của <c>ExecuteInTransactionAsync</c> có thể được CHẠY LẠI sau deadlock với change
    /// tracker đã xoá sạch, nên nó phải tự đọc trong thân mình mọi entity nó sửa (CLAUDE.md bẫy #9).
    /// </remarks>
    private async Task<Unit> PublishAsync(int frameworkId, CancellationToken cancellationToken)
    {
        var framework = await db.AssessmentFrameworks
            .Include(f => f.Claims).ThenInclude(c => c.Sources)
            .Include(f => f.ScoreComponents)
            .FirstOrDefaultAsync(f => f.Id == frameworkId, cancellationToken)
            ?? throw new NotFoundException("khung đánh giá", frameworkId);

        if (!framework.IsEditable)
        {
            throw FrameworkErrors.AlreadyPublished(framework.Id, framework.Status);
        }

        var blockers = FrameworkPublishPreflight.Evaluate(framework);

        if (blockers.Count > 0)
        {
            throw FrameworkErrors.NotReadyToPublish(blockers.Cast<object>().ToList());
        }

        framework.Status = FrameworkStatuses.Published;
        framework.PublishedAt = clock.UtcNow;
        framework.PublishedByUserId = currentUser.RequireUserId();

        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
