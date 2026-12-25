using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Reporting.Common;

/// <summary>
/// FR-RPT-04, FR-ANL-04 · Các thông báo sinh ra vì THỜI GIAN trôi chứ không vì một thao tác: mở đăng
/// ký, sắp tới <c>LockAt</c>, đã niêm phong, mục cần xử lý sắp hạn, quyết định quá hạn công bố và
/// cảnh báo sớm trước mốc.
/// </summary>
/// <remarks>
/// <para>
/// <b>Quét theo điều kiện, không móc vào từng command.</b> Mỗi vòng hỏi lại "ai đang ở trạng thái này
/// mà chưa được báo", nên job tự bù sau khởi động lại (NFR-09), và niêm phong cùng chuyển trạng thái
/// mốc giữ nguyên — một lỗi gửi thông báo không bao giờ chạm được vào hai việc đó.
/// </para>
/// <para>
/// Chạy lại không sinh trùng nhờ <see cref="NotificationWriter.WriteOnceAsync"/>. Quy tắc: BR-29 ·
/// BR-08 (cảnh báo sớm chỉ nêu số đo và ngưỡng, không kết luận) · BR-31 (hội đồng KHÔNG nhận cảnh báo
/// sớm, vì đó là dữ liệu Industry).
/// </para>
/// </remarks>
public sealed class ReminderService(
    IApplicationDbContext db,
    NotificationWriter notifications,
    EarlyWarningReader earlyWarnings,
    IEmailSender emailSender,
    IOptions<ReminderOptions> options,
    IDateTimeProvider clock,
    ILogger<ReminderService> logger)
{
    // Route của FRONTEND — `frontend/src/constants/routes.ts`.
    private const string TeamResultsPath = "/team/results";
    private const string TeamAnalyticsPath = "/team/analytics";
    private const string ProgressPath = "/pm/progress";

    /// <summary>Chạy một vòng. Mỗi loại nhắc độc lập: một loại lỗi không làm mất các loại còn lại.</summary>
    /// <param name="includeEarlyWarnings">
    /// Cảnh báo sớm đọc toàn bộ commit của từng nhóm nên chạy thưa hơn các loại còn lại.
    /// </param>
    public async Task RunAsync(bool includeEarlyWarnings, CancellationToken cancellationToken)
    {
        await TryAsync(NotifyRegistrationOpenedAsync, "mở đăng ký", cancellationToken);
        await TryAsync(NotifyLockAtApproachingAsync, "sắp niêm phong", cancellationToken);
        await TryAsync(NotifySealedAsync, "đã niêm phong", cancellationToken);
        await TryAsync(NotifyActionItemsDueAsync, "mục cần xử lý sắp hạn", cancellationToken);
        await TryAsync(NotifyPublicationOverdueAsync, "quá hạn công bố", cancellationToken);

        if (includeEarlyWarnings)
        {
            await TryAsync(SendEarlyWarningsAsync, "cảnh báo sớm", cancellationToken);
        }
    }

    /// <summary>FR-RPT-04 · Mốc đang mở đăng ký: báo mọi thành viên nhóm và giảng viên khai slot.</summary>
    internal async Task NotifyRegistrationOpenedAsync(CancellationToken cancellationToken)
    {
        var rounds = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Status == RoundStatuses.SlotRegistration)
            .Select(r => new { r.Id, r.TermId, r.Name, r.SlotRegistrationDeadline })
            .ToListAsync(cancellationToken);

        if (rounds.Count == 0) return;

        var lecturerIds = await db.Lecturers
            .AsNoTracking()
            .Where(l => l.User.IsActive)
            .Select(l => l.UserId)
            .ToListAsync(cancellationToken);

        foreach (var round in rounds)
        {
            var title = $"Mốc {round.Name} đã mở đăng ký slot";
            var body = round.SlotRegistrationDeadline is { } deadline
                ? $"Hạn đăng ký: {VietnamTime(deadline)}."
                : null;

            var studentIds = await db.TeamMembers
                .AsNoTracking()
                .Where(m => m.Team.TermId == round.TermId && m.Team.Status == TeamStatuses.Active)
                .Select(m => m.StudentId)
                .ToListAsync(cancellationToken);

            await notifications.WriteOnceAsync(
                studentIds, NotificationTypes.RegistrationOpened, title, body,
                $"/team/availability/{round.Id}", cancellationToken);

            await notifications.WriteOnceAsync(
                lecturerIds, NotificationTypes.RegistrationOpened, title, body,
                $"/me/availability/{round.Id}", cancellationToken);
        }
    }

    /// <summary>FR-RPT-04 · Còn dưới 24 giờ tới <c>LockAt</c>: báo nhóm nộp, báo GVHD chấm Internal (BR-40).</summary>
    internal async Task NotifyLockAtApproachingAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var until = now.AddHours(options.Value.LeadHours);

        var submissions = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Status != SubmissionStatuses.Sealed && s.LockAt > now && s.LockAt <= until)
            .Select(s => new { s.TeamId, s.RoundId, RoundName = s.Round.Name, s.Team.ProjectCode, s.LockAt })
            .ToListAsync(cancellationToken);

        foreach (var submission in submissions)
        {
            var people = await ReadTeamAsync(submission.TeamId, cancellationToken);

            // Hạn nằm trong TIÊU ĐỀ: lượt bị dời là một hạn mới, và người nhận phải được nhắc lại.
            var title = $"{submission.ProjectCode}: hạn nộp mốc {submission.RoundName} là "
                + VietnamTime(submission.LockAt!.Value);

            await notifications.WriteOnceAsync(
                people.StudentIds, NotificationTypes.LockAtApproaching, title,
                "Sau thời điểm này bộ minh chứng được niêm phong và không sửa được nữa.",
                $"/team/evidence/{submission.RoundId}", cancellationToken);

            await notifications.WriteOnceAsync(
                people.SupervisorIds, NotificationTypes.LockAtApproaching, title,
                "Sau thời điểm này đánh giá Internal của bạn cũng không sửa được nữa.",
                $"/sup/teams/{submission.TeamId}/internal", cancellationToken);
        }
    }

    /// <summary>FR-RPT-04 · Bộ minh chứng vừa niêm phong: báo nhóm và GVHD.</summary>
    internal async Task NotifySealedAsync(CancellationToken cancellationToken)
    {
        var since = clock.UtcNow.AddHours(-options.Value.SealedLookbackHours);

        var submissions = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Status == SubmissionStatuses.Sealed && s.SealedAt >= since)
            .Select(s => new { s.TeamId, s.RoundId, RoundName = s.Round.Name, s.Team.ProjectCode, s.IsIncomplete })
            .ToListAsync(cancellationToken);

        foreach (var submission in submissions)
        {
            var people = await ReadTeamAsync(submission.TeamId, cancellationToken);
            var title = $"{submission.ProjectCode}: bộ minh chứng mốc {submission.RoundName} đã niêm phong";
            var body = submission.IsIncomplete ? "Bộ còn thiếu tài liệu bắt buộc." : null;

            await notifications.WriteOnceAsync(
                people.StudentIds, NotificationTypes.SubmissionSealed, title, body,
                $"/team/evidence/{submission.RoundId}", cancellationToken);

            await notifications.WriteOnceAsync(
                people.SupervisorIds, NotificationTypes.SubmissionSealed, title, body,
                $"/sup/teams/{submission.TeamId}/evidence", cancellationToken);
        }
    }

    /// <summary>FR-RPT-04 · Mục cần xử lý còn mở và sắp tới hạn: báo thành viên nhóm.</summary>
    internal async Task NotifyActionItemsDueAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var until = now.AddHours(options.Value.LeadHours);

        var items = await db.ActionItems
            .AsNoTracking()
            .Where(i => i.Decision.Status == DecisionStatuses.Published
                && (i.Status == ActionItemStatuses.Open || i.Status == ActionItemStatuses.Rejected))
            .Select(i => new
            {
                i.Code,
                i.Decision.TeamId,
                RoundName = i.Decision.Round.Name,
                DueAt = i.DueAt ?? i.Decision.RevisionDueAt,
            })
            .Where(i => i.DueAt > now && i.DueAt <= until)
            .ToListAsync(cancellationToken);

        foreach (var group in items.GroupBy(i => new { i.TeamId, i.RoundName, i.DueAt }))
        {
            var people = await ReadTeamAsync(group.Key.TeamId, cancellationToken);

            await notifications.WriteOnceAsync(
                people.StudentIds,
                NotificationTypes.ActionItemDue,
                $"Mục cần xử lý của mốc {group.Key.RoundName} đến hạn lúc {VietnamTime(group.Key.DueAt!.Value)}",
                $"Chưa xong: {string.Join(", ", group.Select(i => i.Code).Order())}.",
                TeamResultsPath,
                cancellationToken);
        }
    }

    /// <summary>
    /// BR-29 · Quyết định đã quá số giờ công bố mà CHƯA công bố: báo Program Manager để kịp can thiệp.
    /// </summary>
    /// <remarks>
    /// Cùng mốc đo với <c>PublishedLate</c> (từ lúc gửi duyệt) để cảnh báo này và cột đó không nói
    /// ngược nhau. Dùng loại <c>EarlyWarning</c> vì danh mục loại thông báo là đóng.
    /// </remarks>
    internal async Task NotifyPublicationOverdueAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var waiting = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => (d.Status == DecisionStatuses.PendingApproval || d.Status == DecisionStatuses.Approved)
                && d.SubmittedForApprovalAt != null)
            .Select(d => new
            {
                d.Team.ProjectCode,
                RoundName = d.Round.Name,
                d.Round.DecisionPublishHours,
                SubmittedAt = d.SubmittedForApprovalAt!.Value,
            })
            .ToListAsync(cancellationToken);

        var overdue = waiting
            .Where(d => (now - d.SubmittedAt).TotalHours > d.DecisionPublishHours)
            .ToList();

        if (overdue.Count == 0) return;

        var managers = await db.UserRoles
            .AsNoTracking()
            .Where(r => r.RoleId == RoleNames.Ids.ProgramManager && r.User.IsActive)
            .Select(r => new { r.User.Id, r.User.Email, r.User.FullName })
            .ToListAsync(cancellationToken);

        foreach (var decision in overdue)
        {
            var notified = await notifications.WriteOnceAsync(
                managers.Select(m => m.Id),
                NotificationTypes.EarlyWarning,
                $"{decision.ProjectCode}: quyết định mốc {decision.RoundName} quá hạn công bố",
                $"Đã gửi duyệt hơn {decision.DecisionPublishHours} giờ mà hội đồng chưa công bố.",
                ProgressPath,
                cancellationToken);

            foreach (var manager in managers.Where(m => notified.Contains(m.Id)))
            {
                await emailSender.SendDecisionPublicationOverdueAsync(
                    manager.Email,
                    manager.FullName,
                    decision.RoundName,
                    decision.ProjectCode,
                    decision.DecisionPublishHours,
                    (now - decision.SubmittedAt).TotalHours,
                    cancellationToken);
            }
        }
    }

    /// <summary>FR-ANL-04 · Gửi cảnh báo sớm cho GVHD và nhóm trong những ngày trước <c>LockAt</c>.</summary>
    /// <remarks>
    /// Mỗi mốc chỉ gửi một lần cho mỗi người; số liệu mới nhất luôn xem được ở màn phân tích. Nhóm đã
    /// được gửi thì bỏ qua TRƯỚC khi tính, vì phép tính đọc toàn bộ commit của nhóm.
    /// </remarks>
    internal async Task SendEarlyWarningsAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var until = now.AddDays(options.Value.EarlyWarningLeadDays);

        var submissions = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Status != SubmissionStatuses.Sealed && s.LockAt > now && s.LockAt <= until)
            .Select(s => new { s.TeamId, s.RoundId, RoundName = s.Round.Name, s.Team.ProjectCode })
            .ToListAsync(cancellationToken);

        foreach (var submission in submissions)
        {
            var people = await ReadTeamAsync(submission.TeamId, cancellationToken);
            var title = $"{submission.ProjectCode}: cảnh báo sớm trước mốc {submission.RoundName}";

            if (await notifications.AllNotifiedAsync(
                [.. people.StudentIds, .. people.SupervisorIds],
                NotificationTypes.EarlyWarning, title, cancellationToken))
            {
                continue;
            }

            var set = await earlyWarnings.ReadAsync(submission.TeamId, submission.RoundId, cancellationToken);
            if (set.Warnings.Count == 0) continue;

            var body = string.Join("\n", set.Warnings.Select(Describe));

            await notifications.WriteOnceAsync(
                people.StudentIds, NotificationTypes.EarlyWarning, title, body,
                TeamAnalyticsPath, cancellationToken);

            await notifications.WriteOnceAsync(
                people.SupervisorIds, NotificationTypes.EarlyWarning, title, body,
                $"/sup/teams/{submission.TeamId}/analytics", cancellationToken);
        }
    }

    /// <summary>Một dòng cảnh báo: số đo VÀ ngưỡng đã so (BR-08).</summary>
    private static string Describe(EarlyWarningDto warning)
    {
        var (label, unit) = warning.Key switch
        {
            EarlyWarningRules.Keys.CommitsConcentratedOnOnePerson => ("Commit dồn vào một người", "%"),
            EarlyWarningRules.Keys.CommitsConcentratedInLastWeeks => ("Commit dồn vào các tuần cuối", "%"),
            EarlyWarningRules.Keys.NotEnoughMediumUseCases => ("Chưa đủ use case cỡ trung bình", " use case"),
            EarlyWarningRules.Keys.DeclaredShareGap => ("Tỉ lệ đóng góp khai báo lệch với commit", " điểm %"),
            _ => (warning.Key, string.Empty),
        };

        var who = warning.StudentName is null ? string.Empty : $" ({warning.StudentName})";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{label}{who}: {warning.Value:0.#}{unit}, ngưỡng {warning.Threshold:0.#}{unit}.");
    }

    private async Task<TeamPeople> ReadTeamAsync(int teamId, CancellationToken cancellationToken) => new(
        await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == teamId && m.Student.User.IsActive)
            .Select(m => m.StudentId)
            .ToListAsync(cancellationToken),
        await db.TeamSupervisors
            .AsNoTracking()
            .Where(s => s.TeamId == teamId && s.Lecturer.User.IsActive)
            .Select(s => s.LecturerId)
            .ToListAsync(cancellationToken));

    /// <summary>Giờ Việt Nam (SRS C-6) — thông báo là chữ đã ghi sẵn nên frontend không đổi múi giờ hộ được.</summary>
    private static string VietnamTime(DateTime utc) =>
        utc.AddHours(7).ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture);

    private async Task TryAsync(
        Func<CancellationToken, Task> step,
        string name,
        CancellationToken cancellationToken)
    {
        try
        {
            await step(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Nhắc việc \"{Step}\" lỗi; vòng sau sẽ quét lại.", name);
        }
    }

    private sealed record TeamPeople(IReadOnlyList<int> StudentIds, IReadOnlyList<int> SupervisorIds);
}
