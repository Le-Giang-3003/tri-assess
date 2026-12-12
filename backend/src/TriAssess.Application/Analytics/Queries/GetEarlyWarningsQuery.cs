using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.Analytics.Queries;

/// <summary>
/// FR-ANL-04 · Cảnh báo sớm của một nhóm trước một mốc — <c>docs/api/anl.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ưu tiên <i>Should</i>, không phải <i>Must</i>: hệ thống vẫn chạy đúng mà không có nó. Nó tồn
/// tại để nhóm sửa được TRƯỚC buổi hội đồng thay vì biết lý do trượt sau đó.
/// </para>
/// <para>
/// <b>Cảnh báo không phải phán định</b> (BR-08). Mỗi dòng trả về mang số đo được VÀ ngưỡng đã so,
/// nên nhóm kiểm chứng và phản biện được. Không cảnh báo nào ghi vào <c>ClaimObservations</c> —
/// quan sát Industry là việc của FR-TRI-01, và một cảnh báo tự biến thành quan sát sẽ là công cụ
/// tự kết luận.
/// </para>
/// </remarks>
public sealed record GetEarlyWarningsQuery(int TeamId, int RoundId) : IRequest<EarlyWarningSetDto>;

/// <summary>
/// FR-ANL-04 · Tra ngưỡng từ khung của mốc, tính số đo, rồi chạy bốn quy tắc.
/// </summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 · NFR-21 (ngưỡng từ khung, không hard-code) · BR-08 · BR-33 · BR-34.
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// <para>
/// Dùng chung <see cref="AnalyticsAccess.EnsureCanReadTeamAnalyticsAsync"/> với dashboard: cảnh
/// báo được dựng trên đúng những số đo của dashboard, nên cho phép đọc cái này mà chặn cái kia sẽ
/// là một lỗ của BR-31.
/// </para>
/// <para>
/// Quy tắc nào thiếu ngưỡng thì bị BỎ QUA im lặng trong danh sách <c>warnings</c>, nhưng
/// <c>evaluatedAgainstFrameworkCode</c> cho người đọc biết khung nào đã được tra — một danh sách
/// rỗng vì mốc chưa gắn khung nhìn khác hẳn một danh sách rỗng vì nhóm đang ổn.
/// </para>
/// </remarks>
public sealed class GetEarlyWarningsQueryHandler(
    IApplicationDbContext db,
    AnalyticsAccess access,
    MetricCalculator metricCalculator,
    EarlyWarningThresholds thresholds,
    IDateTimeProvider clock)
    : IRequestHandler<GetEarlyWarningsQuery, EarlyWarningSetDto>
{
    public async Task<EarlyWarningSetDto> Handle(
        GetEarlyWarningsQuery request,
        CancellationToken cancellationToken)
    {
        await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await access.EnsureCanReadTeamAnalyticsAsync(request.TeamId, cancellationToken);

        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == request.RoundId)
            .Select(r => new { r.Id, r.MilestoneType })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("mốc", request.RoundId);

        var resolved = await thresholds.ResolveAsync(round.Id, cancellationToken);

        var repository = await db.TeamRepositories
            .AsNoTracking()
            .Where(r => r.TeamId == request.TeamId && r.IsActive)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var warnings = new List<EarlyWarning>();
        IReadOnlyList<TeamMemberIdentity> members = [];

        if (repository != 0)
        {
            var result = await metricCalculator.CalculateAsync(
                request.TeamId, repository, round.Id, clock.UtcNow, cancellationToken);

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
                request.TeamId, cancellationToken);

            var warning = EarlyWarningRules.NotEnoughMediumUseCases(mediumCompleted, required);
            if (warning is not null) warnings.Add(warning);
        }

        var nameByStudent = members.ToDictionary(m => m.StudentId, m => m.FullName);

        return new EarlyWarningSetDto
        {
            TeamId = request.TeamId,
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
