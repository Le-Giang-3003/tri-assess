using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Registration.Common;

/// <summary>
/// BR-25 · Ba luật về chuỗi phiên bản phiếu đăng ký, viết một lần và dùng ở cả năm command của
/// FR-REG-01…05.
/// </summary>
/// <remarks>
/// <para>
/// Cả ba là <i>kiểm rồi ghi</i> trên dữ liệu mà một request khác đổi được, nên chúng chỉ ĐÚNG khi
/// được gọi trong transaction mà lần ghi cũng nằm trong (CLAUDE.md §2.5). Hai luật có ràng buộc
/// database đỡ sau — unique <c>(TeamId, Sequence)</c> và unique có điều kiện cho baseline — nên
/// kể cả khi hai request lọt qua cùng lúc thì database vẫn chặn; luật "không có bản đang chờ"
/// thì không có ràng buộc nào ép được, nên nó dựa hoàn toàn vào transaction.
/// </para>
/// </remarks>
public static class RegistrationVersionRules
{
    /// <summary>Bản baseline của nhóm, hoặc <c>null</c> nếu chưa chốt.</summary>
    public static Task<RegistrationFormVersion?> FindBaselineAsync(
        this IApplicationDbContext db,
        int teamId,
        CancellationToken cancellationToken) =>
        db.RegistrationFormVersions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                v => v.TeamId == teamId && v.Status == RegistrationVersionStatuses.Baseline,
                cancellationToken);

    /// <summary>
    /// BR-25 · Ném <c>REGISTRATION_BASELINE_EXISTS</c> nếu nhóm đã chốt baseline.
    /// </summary>
    /// <remarks>
    /// Vì sao chặn: baseline là phạm vi CHÍNH THỨC mà Hội đồng 1.1 đối chiếu. Cho tạo phiên bản
    /// sau baseline là cho phạm vi trôi đi sau khi đã chốt, và khi đó mọi con số đếm use case
    /// theo baseline không còn nghĩa.
    /// </remarks>
    public static async Task EnsureNoBaselineAsync(
        this IApplicationDbContext db,
        int teamId,
        CancellationToken cancellationToken)
    {
        var baselineLabel = await db.RegistrationFormVersions
            .Where(v => v.TeamId == teamId && v.Status == RegistrationVersionStatuses.Baseline)
            .Select(v => v.VersionLabel)
            .FirstOrDefaultAsync(cancellationToken);

        if (baselineLabel is not null) throw RegistrationErrors.BaselineExists(baselineLabel);
    }

    /// <summary>
    /// Ném <c>REGISTRATION_VERSION_PENDING</c> nếu nhóm đang có bản <c>Draft</c> hoặc
    /// <c>Submitted</c>.
    /// </summary>
    /// <remarks>
    /// Không phải một dòng trong SRS mà là hệ quả trực tiếp của FR-REG-03 và FR-REG-04: hai bản
    /// cùng chờ duyệt thì GVHD không biết duyệt bản nào, và bản được chốt baseline có thể không
    /// phải bản mới nhất. Một bản chờ tại một thời điểm là cách duy nhất giữ chuỗi phiên bản
    /// thẳng.
    /// </remarks>
    public static async Task EnsureNoPendingVersionAsync(
        this IApplicationDbContext db,
        int teamId,
        CancellationToken cancellationToken)
    {
        var pending = await db.RegistrationFormVersions
            .Where(v => v.TeamId == teamId
                        && (v.Status == RegistrationVersionStatuses.Draft
                            || v.Status == RegistrationVersionStatuses.Submitted))
            .OrderByDescending(v => v.Sequence)
            .Select(v => new { v.VersionLabel, v.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (pending is not null)
        {
            throw RegistrationErrors.VersionPending(pending.VersionLabel, pending.Status);
        }
    }

    /// <summary>
    /// Thứ tự của phiên bản TIẾP THEO — <c>max + 1</c>, hoặc
    /// <see cref="RegistrationVersionLabels.InitialSequence"/> khi nhóm chưa có bản nào.
    /// </summary>
    public static async Task<int> NextSequenceAsync(
        this IApplicationDbContext db,
        int teamId,
        CancellationToken cancellationToken)
    {
        var maxSequence = await db.RegistrationFormVersions
            .Where(v => v.TeamId == teamId)
            .Select(v => (int?)v.Sequence)
            .MaxAsync(cancellationToken);

        return (maxSequence ?? 0) + 1;
    }

    /// <summary>
    /// Phiên bản mới nhất của nhóm theo <c>Sequence</c>, hoặc <c>null</c>. Đây là bản mà
    /// FR-REG-02 CHÉP tính năng từ đó.
    /// </summary>
    public static Task<RegistrationFormVersion?> FindLatestAsync(
        this IApplicationDbContext db,
        int teamId,
        CancellationToken cancellationToken) =>
        db.RegistrationFormVersions
            .Include(v => v.Features)
            .OrderByDescending(v => v.Sequence)
            .FirstOrDefaultAsync(v => v.TeamId == teamId, cancellationToken);

    /// <summary>
    /// Phiên bản theo id, kèm tính năng và Record of Changes, hoặc <c>404</c>.
    /// </summary>
    public static async Task<RegistrationFormVersion> RequireVersionAsync(
        this IApplicationDbContext db,
        int versionId,
        CancellationToken cancellationToken) =>
        await db.RegistrationFormVersions
            .Include(v => v.Features)
            .Include(v => v.Changes)
            .FirstOrDefaultAsync(v => v.Id == versionId, cancellationToken)
        ?? throw new NotFoundException("phiên bản phiếu đăng ký", versionId);
}
