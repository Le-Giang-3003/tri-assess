using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Academic.Common;

/// <summary>
/// Các luật của FR-ACD-04 cần TRUY VẤN DATABASE, nên chúng không ở validator (SRS §5.1 cột Tầng).
/// Dùng chung bởi command tạo mốc, command sửa mốc và command clone chuỗi mốc.
/// </summary>
/// <remarks>
/// Ba chỗ đó phải ép CÙNG một bộ luật: clone tạo ra mốc giống y mốc gốc, nên nếu clone bỏ qua
/// luật "khung phải Published và cùng loại mốc" thì cả chuỗi mốc kỳ mới sẽ sai mà không ai biết
/// tới lúc chuyển trạng thái.
/// </remarks>
public static class RoundConfigurationRules
{
    /// <summary>
    /// Kiểm cặp <c>frameworkId</c> / <c>sourceRoundId</c> đúng với loại mốc, và cả hai thứ được
    /// trỏ tới đều hợp lệ. Trả về khung đã kiểm (<c>null</c> với mốc <c>SecondDefense</c>).
    /// </summary>
    /// <param name="termId">Kỳ của mốc — mốc nguồn phải CÙNG KỲ (FR-ACD-08).</param>
    /// <param name="milestoneType">Loại mốc.</param>
    /// <param name="frameworkId">Khung được chọn; phải <c>null</c> với <c>SecondDefense</c>.</param>
    /// <param name="sourceRoundId">Mốc nguồn; chỉ <c>SecondDefense</c> có.</param>
    /// <param name="excludeRoundId">Mốc đang sửa — để nó không nhận chính nó làm mốc nguồn.</param>
    public static async Task EnsureFrameworkPairingAsync(
        IApplicationDbContext db,
        int termId,
        string milestoneType,
        int? frameworkId,
        int? sourceRoundId,
        int? excludeRoundId,
        CancellationToken cancellationToken)
    {
        if (milestoneType == MilestoneTypes.SecondDefense)
        {
            // Mốc SecondDefense: khung đến từ quyết định nguồn, không từ cấu hình của mốc (SRS §5.5.1).
            if (frameworkId is not null) throw AcademicErrors.FrameworkNotAllowedForSecondDefense();
            if (sourceRoundId is null) throw AcademicErrors.SourceRoundRequired();

            await EnsureSourceRoundUsableAsync(
                db, termId, sourceRoundId.Value, excludeRoundId, cancellationToken);

            return;
        }

        if (sourceRoundId is not null) throw AcademicErrors.SourceRoundNotAllowed(milestoneType);

        if (frameworkId is null)
        {
            throw new AppValidationException(
                "frameworkId",
                $"Mốc loại {milestoneType} phải trỏ tới một khung đánh giá đã Published (FR-ACD-04).");
        }

        await EnsureFrameworkUsableAsync(db, frameworkId.Value, milestoneType, cancellationToken);
    }

    /// <summary>
    /// Khung phải tồn tại, đã <c>Published</c> và CÙNG <c>MilestoneType</c> với mốc (FR-ACD-04, BR-21).
    /// </summary>
    public static async Task EnsureFrameworkUsableAsync(
        IApplicationDbContext db,
        int frameworkId,
        string milestoneType,
        CancellationToken cancellationToken)
    {
        var framework = await db.AssessmentFrameworks
            .AsNoTracking()
            .Where(f => f.Id == frameworkId)
            .Select(f => new { f.Status, f.MilestoneType })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("khung đánh giá", frameworkId);

        if (framework.MilestoneType != milestoneType)
        {
            throw AcademicErrors.FrameworkMilestoneTypeMismatch(framework.MilestoneType, milestoneType);
        }

        if (framework.Status != FrameworkStatuses.Published)
        {
            throw AcademicErrors.FrameworkNotPublished(framework.Status);
        }
    }

    /// <summary>
    /// Mốc nguồn của một mốc <c>SecondDefense</c>: phải tồn tại, cùng kỳ, là mốc BINDING, và
    /// không phải chính mốc đang cấu hình.
    /// </summary>
    /// <remarks>
    /// "Mốc binding" = mốc có ra kết luận, tức <c>OutcomeMode ≠ None</c> (SRS §5.5.1). Review 1 và
    /// Review 2 không ra kết luận nên chúng không sinh ra hạng mục nào để chuyển sang Council 2.
    /// Đây đúng là lý do <c>OutcomeMode</c> tồn tại: luật ở đây đọc nó, không rẽ nhánh theo
    /// <c>MilestoneType</c> (NFR-21).
    /// </remarks>
    public static async Task EnsureSourceRoundUsableAsync(
        IApplicationDbContext db,
        int termId,
        int sourceRoundId,
        int? excludeRoundId,
        CancellationToken cancellationToken)
    {
        if (sourceRoundId == excludeRoundId)
        {
            throw new AppValidationException(
                "sourceRoundId", "Mốc không nhận chính nó làm mốc nguồn.");
        }

        var source = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == sourceRoundId)
            .Select(r => new { r.TermId, r.OutcomeMode })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("mốc nguồn", sourceRoundId);

        if (source.TermId != termId) throw AcademicErrors.SourceRoundNotInSameTerm();

        if (source.OutcomeMode == OutcomeModes.None)
        {
            throw AcademicErrors.SourceRoundNotBinding(source.OutcomeMode);
        }
    }

    /// <summary>
    /// Mọi tag phải tồn tại và đang <c>IsActive = 1</c> (FR-ACD-04 [v1.1]).
    /// </summary>
    /// <remarks>
    /// Tag không tồn tại và tag đã vô hiệu hoá là HAI nguyên nhân khác nhau, nên hai mã lỗi khác
    /// nhau: <c>NOT_FOUND</c> và <c>ARTIFACT_TYPE_INACTIVE</c> (CLAUDE.md §3.2).
    /// </remarks>
    public static async Task EnsureArtifactTypesSelectableAsync(
        IApplicationDbContext db,
        IReadOnlyList<string> codes,
        CancellationToken cancellationToken)
    {
        if (codes.Count == 0) return;

        var found = await db.ArtifactTypes
            .AsNoTracking()
            .Where(a => codes.Contains(a.Code))
            .Select(a => new { a.Code, a.IsActive })
            .ToListAsync(cancellationToken);

        var missing = codes.Except(found.Select(a => a.Code)).ToList();
        if (missing.Count > 0)
        {
            throw new NotFoundException("tag tài liệu", string.Join(", ", missing));
        }

        var inactive = found.Where(a => !a.IsActive).Select(a => a.Code).ToList();
        if (inactive.Count > 0) throw AcademicErrors.ArtifactTypeInactive(inactive);
    }

    /// <summary>
    /// Mốc còn <c>Draft</c>/<c>SlotRegistration</c> thì cấu hình sửa được; <c>Closed</c> là chỉ
    /// đọc và nhận mã lỗi RIÊNG vì nó là trạng thái cuối, không phải "tạm thời chưa sửa được".
    /// </summary>
    public static void EnsureConfigurable(AssessmentRound round)
    {
        if (round.Status == RoundStatuses.Closed) throw AcademicErrors.RoundClosed();
        if (!round.IsConfigurable) throw AcademicErrors.RoundNotConfigurable(round.Status);
    }
}
