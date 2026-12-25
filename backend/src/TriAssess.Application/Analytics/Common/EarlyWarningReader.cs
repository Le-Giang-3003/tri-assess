using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Analytics.Common;

/// <summary>
/// FR-ANL-04 · Tính cảnh báo sớm của một nhóm trước một mốc: tra ngưỡng từ khung, tính số đo, chạy
/// bốn quy tắc.
/// </summary>
/// <remarks>
/// KHÔNG kiểm quyền: endpoint đọc kiểm ở handler, còn job nhắc việc chạy không có người gọi. Hai nơi
/// dùng chung lớp này để thứ được GỬI ĐI và thứ đọc trên màn hình không bao giờ lệch nhau.
/// </remarks>
public sealed class EarlyWarningReader(
    IApplicationDbContext db,
    MetricCalculator metricCalculator,
    EarlyWarningThresholds thresholds,
    IDateTimeProvider clock)
{
    public async Task<EarlyWarningSetDto> ReadAsync(
        int teamId,
        int roundId,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == roundId)
            .Select(r => new { r.Id, r.MilestoneType })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("mốc", roundId);

        var resolved = await thresholds.ResolveAsync(round.Id, cancellationToken);

        var repository = await db.TeamRepositories
            .AsNoTracking()
            .Where(r => r.TeamId == teamId && r.IsActive)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var warnings = new List<EarlyWarning>();
        IReadOnlyList<TeamMemberIdentity> members = [];

        if (repository != 0)
        {
            var result = await metricCalculator.CalculateAsync(
                teamId, repository, round.Id, clock.UtcNow, cancellationToken);

            members = result.Members;

            Add(warnings, resolved.MaxCommitSharePercent, t =>
                EarlyWarningRules.CommitsConcentratedOnOnePerson(result.CommitSharePercent, t));

            Add(warnings, resolved.WeekConcentrationPercent, t =>
                EarlyWarningRules.CommitsConcentratedInLastWeeks(
                    ContributionMetrics.WeekConcentrationPercent(result.Commits, clock.UtcNow), t));

            Add(warnings, resolved.DeclaredShareTolerancePercent, t =>
                EarlyWarningRules.DeclaredShareGap(
                    result.DeclaredSharePercent, result.CommitSharePercent, t));
        }

        // Quy tắc use case KHÔNG cần repository: nó đếm use case đã khai, không đếm commit. Vì
        // vậy nó nằm ngoài nhánh trên — một nhóm chưa khai repository vẫn phải nhận cảnh báo này.
        if (resolved.MediumUseCaseCount is { } required)
        {
            var mediumCompleted = await CountMediumCompletedUseCasesAsync(
                teamId, cancellationToken);

            var warning = EarlyWarningRules.NotEnoughMediumUseCases(mediumCompleted, required);
            if (warning is not null) warnings.Add(warning);
        }

        var nameByStudent = members.ToDictionary(m => m.StudentId, m => m.FullName);

        return new EarlyWarningSetDto
        {
            TeamId = teamId,
            RoundId = round.Id,
            MilestoneType = round.MilestoneType,
            EvaluatedAgainstFrameworkCode = resolved.FrameworkCode,
            GeneratedAt = clock.UtcNow,
            Warnings = warnings
                .Select(w => new EarlyWarningDto(
                    w.Key,
                    w.Value,
                    w.Threshold,
                    w.StudentId,
                    w.StudentId is not null && nameByStudent.TryGetValue(w.StudentId.Value, out var n)
                        ? n
                        : null))
                .ToList(),
        };
    }

    /// <summary>
    /// Số use case cỡ TRUNG đã hoàn thành — mẫu số của nhận định <c>B2</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// "Hoàn thành" theo BR-33: chỉ tính khi DEMO ĐẠT, không tính lời khai của nhóm. Đó là lý do
    /// điều kiện lọc là <c>DemoResult == Passed</c> chứ không phải <c>TeamStatus == Completed</c>
    /// — hai cột đó là hai trụ khác nhau (Internal và External).
    /// </para>
    /// <para>
    /// Dải "cỡ trung" (3–7 transaction) là ĐỊNH NGHĨA của nhận định B2 trong SRS §5.5.5, không
    /// phải ngưỡng PM cấu hình, nên nó đọc từ <see cref="UseCaseSizes"/> của Domain. Con số mà
    /// NFR-21 bảo vệ là <i>bao nhiêu use case như vậy thì đủ</i>, và con số đó đến từ khung.
    /// </para>
    /// </remarks>
    private Task<int> CountMediumCompletedUseCasesAsync(int teamId, CancellationToken cancellationToken) =>
        db.UseCases
            .AsNoTracking()
            .Where(u => u.TeamId == teamId
                && u.DemoResult == UseCaseDemoResults.Passed
                && u.TransactionCount >= UseCaseSizes.MediumMinTransactions
                && u.TransactionCount <= UseCaseSizes.MediumMaxTransactions)
            .CountAsync(cancellationToken);

    /// <summary>
    /// Chạy một quy tắc chỉ khi ngưỡng của nó đã được cấu hình.
    /// </summary>
    /// <remarks>
    /// Gói lại thành một hàm để ba chỗ gọi không ai quên phép kiểm <c>null</c>: thiếu nó thì
    /// ngưỡng chưa cấu hình sẽ thành <c>0</c>, và mọi nhóm nhận mọi cảnh báo.
    /// </remarks>
    private static void Add(
        List<EarlyWarning> warnings,
        decimal? threshold,
        Func<decimal, EarlyWarning?> rule)
    {
        if (threshold is not { } value) return;

        var warning = rule(value);
        if (warning is not null) warnings.Add(warning);
    }
}
