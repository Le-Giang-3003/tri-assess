using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Frameworks.Common;

/// <summary>
/// Cửa duy nhất mà mọi thao tác GHI của FWK đi qua: nạp khung rồi ép BR-21 — khung đã
/// <c>Published</c> hoặc <c>Archived</c> là CHỈ ĐỌC.
/// </summary>
/// <remarks>
/// <para>
/// MỘT service duy nhất cho tám command ghi của module. Viết lại lần kiểm này ở từng handler là
/// bảo đảm sẽ có một handler quên, và chỗ quên đó là chỗ một khung đã publish bị sửa — nghĩa là
/// kết quả của một kỳ đã đóng không còn giải thích được bằng bộ ngưỡng đã dùng để ra nó. Đó đúng
/// là thứ BR-21 tồn tại để chặn.
/// </para>
/// <para>
/// Service chứ không interface: chỉ có một hiện thực, và unit test dựng nó trực tiếp với SQLite
/// in-memory (CLAUDE.md §2.4).
/// </para>
/// </remarks>
public sealed class FrameworkEditGuard(IApplicationDbContext db)
{
    /// <summary>
    /// Nạp khung ĐANG THEO DÕI để handler sửa, sau khi đã kiểm nó còn sửa được.
    /// </summary>
    /// <exception cref="NotFoundException">Khung không tồn tại.</exception>
    /// <exception cref="LockedException">Khung đã <c>Published</c> hoặc <c>Archived</c> (BR-21).</exception>
    public async Task<AssessmentFramework> LoadEditableAsync(
        int frameworkId,
        CancellationToken cancellationToken)
    {
        var framework = await db.AssessmentFrameworks
            .FirstOrDefaultAsync(f => f.Id == frameworkId, cancellationToken)
            ?? throw new NotFoundException("khung đánh giá", frameworkId);

        EnsureEditable(framework);

        return framework;
    }

    /// <summary>
    /// Nạp khung chứa một nhận định, sau khi đã kiểm khung còn sửa được. Dùng bởi các endpoint
    /// nhận <c>claimId</c> chứ không nhận <c>frameworkId</c>.
    /// </summary>
    /// <remarks>
    /// Trả về cả nhận định ĐANG THEO DÕI, kèm nguồn và neo tiêu chuẩn đã nạp — các command
    /// <c>PUT</c> thay cả tập nên cần tập hiện tại trong tay.
    /// </remarks>
    public async Task<(AssessmentFramework Framework, ClaimDefinition Claim)> LoadEditableClaimAsync(
        int claimId,
        CancellationToken cancellationToken)
    {
        var claim = await db.ClaimDefinitions
            .Include(c => c.Sources)
            .Include(c => c.StandardRefs)
            .FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken)
            ?? throw new NotFoundException("nhận định", claimId);

        var framework = await db.AssessmentFrameworks
            .FirstAsync(f => f.Id == claim.FrameworkId, cancellationToken);

        EnsureEditable(framework);

        return (framework, claim);
    }

    /// <summary>
    /// BR-21 · Chỉ khung <c>Draft</c> sửa được. Public vì command publish cần đúng lần kiểm này
    /// nhưng với mã lỗi khác (<c>FRAMEWORK_ALREADY_PUBLISHED</c> thay vì
    /// <c>FRAMEWORK_NOT_EDITABLE</c>) — hai nguyên nhân khác nhau thì hai mã khác nhau
    /// (CLAUDE.md §3.2).
    /// </summary>
    public static void EnsureEditable(AssessmentFramework framework)
    {
        if (!framework.IsEditable)
        {
            throw FrameworkErrors.NotEditable(framework.Id, framework.Status);
        }
    }

    /// <summary>
    /// FR-FWK-04 · Mức trần CHỈ khai được ở khung <c>EligibilityCommittee</c>. Gọi trước khi ghi
    /// một nhận định có mức trần.
    /// </summary>
    public static void EnsureCeilingAllowed(AssessmentFramework framework, bool hasAnyCeiling)
    {
        if (hasAnyCeiling && !framework.AllowsClaimCeilings)
        {
            throw FrameworkErrors.ClaimCeilingNotAllowed(framework.MilestoneType);
        }
    }

    /// <summary>FR-FWK-01 [v1.1] · Thành phần điểm CHỈ khai được ở khung <c>DefenseCommittee</c>.</summary>
    public static void EnsureScoreComponentsAllowed(AssessmentFramework framework)
    {
        if (!framework.AllowsScoreComponents)
        {
            throw FrameworkErrors.ScoreComponentsNotAllowed(framework.MilestoneType);
        }
    }

    /// <summary>
    /// Database Design §5.1 · <c>PassScoreThreshold</c> chỉ có nghĩa với khung
    /// <c>DefenseCommittee</c>. Kiểm ở Application để người gọi nhận mã lỗi riêng thay vì một
    /// <c>500</c> từ CHECK constraint.
    /// </summary>
    public static void EnsurePassScoreThresholdAllowed(AssessmentFramework framework, decimal? passScoreThreshold)
    {
        if (passScoreThreshold is not null && !framework.AllowsScoreComponents)
        {
            throw FrameworkErrors.PassScoreThresholdNotAllowed(framework.MilestoneType);
        }
    }
}
