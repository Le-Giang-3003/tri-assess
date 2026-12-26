using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Reporting.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Observations;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Observations.Common;

/// <summary>
/// FR-OBS-09 · Cảnh báo sinh viên và GVHD khi một điều kiện cá nhân (<c>A3</c>, <c>S1</c>,
/// <c>S2</c>) của Hội đồng 1.1 vừa chuyển sang không đạt.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-39 (báo TRƯỚC buổi kèm lý do; sinh viên không đạt vẫn dự Hội đồng 1.1) · BR-34
/// (thiếu dữ liệu không phải không đạt, nên không cảnh báo).
/// </para>
/// <para>
/// Hai command ghi điểm OGA và ghi đánh giá Internal cùng dùng: gọi <see cref="ReadBaselineAsync"/>
/// TRƯỚC khi lưu, <see cref="WarnNewFailuresAsync"/> SAU khi lưu. So hai lần đọc để chỉ báo điều
/// kiện MỚI không đạt — GVHD lưu bảng điểm nhiều lần, và báo lại điều đã báo là dạy người nhận bỏ
/// qua chuông.
/// </para>
/// </remarks>
public sealed class EligibilityWarningNotifier(
    IApplicationDbContext db,
    OgaReader ogaReader,
    IndividualEligibilityCalculator calculator,
    NotificationWriter notifications)
{
    /// <summary>Route của FRONTEND: trang chủ của sinh viên có panel "Điều kiện cá nhân".</summary>
    private const string StudentPath = "/";

    /// <summary>
    /// Những điều kiện đang không đạt trước khi lưu. <c>null</c> = không còn gì để cảnh báo trước:
    /// kỳ chưa có Hội đồng 1.1, mốc đã đóng, hoặc buổi của nhóm đã bắt đầu.
    /// </summary>
    public async Task<EligibilityWarningBaseline?> ReadBaselineAsync(
        int teamId,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.MilestoneType == MilestoneTypes.EligibilityCommittee
                && r.Status != RoundStatuses.Closed
                && db.Teams.Any(t => t.Id == teamId && t.TermId == r.TermId))
            .OrderBy(r => r.Sequence)
            .Select(r => new { r.Id, r.Name })
            .FirstOrDefaultAsync(cancellationToken);

        if (round is null) return null;

        var lockState = await ogaReader.ReadLockAsync(teamId, cancellationToken);
        if (lockState.EligibilityCommitteeStartedAt is not null) return null;

        var students = await calculator.CalculateAsync(teamId, round.Id, cancellationToken);

        return new EligibilityWarningBaseline(
            teamId,
            round.Id,
            round.Name,
            students
                .SelectMany(s => FailedReasons(s).Select(reason => (s.StudentId, reason)))
                .ToHashSet());
    }

    /// <summary>
    /// Tính lại sau khi lưu và báo cho sinh viên có điều kiện mới không đạt, cùng mọi GVHD của nhóm.
    /// </summary>
    /// <remarks>
    /// Mỗi sinh viên chỉ nhận thông báo về CHÍNH MÌNH; danh sách cả nhóm chỉ tới GVHD.
    /// </remarks>
    public async Task WarnNewFailuresAsync(
        EligibilityWarningBaseline? before,
        CancellationToken cancellationToken)
    {
        if (before is null) return;

        var students = await calculator.CalculateAsync(
            before.TeamId, before.RoundId, cancellationToken);

        var affected = students
            .Where(s => FailedReasons(s).Any(reason => !before.Failures.Contains((s.StudentId, reason))))
            .ToList();

        if (affected.Count == 0) return;

        foreach (var student in affected)
        {
            await notifications.WriteAsync(
                [student.StudentId],
                NotificationTypes.EarlyWarning,
                $"Bạn có điều kiện cá nhân chưa đạt cho {before.RoundName}",
                $"Lý do: {Describe(student)}. Bạn vẫn dự buổi này; điều kiện được xét chính thức tại buổi.",
                StudentPath,
                cancellationToken);
        }

        var team = await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == before.TeamId)
            .Select(t => new
            {
                t.ProjectCode,
                SupervisorIds = t.Supervisors.Select(s => s.LecturerId).ToList(),
            })
            .FirstAsync(cancellationToken);

        await notifications.WriteAsync(
            team.SupervisorIds,
            NotificationTypes.EarlyWarning,
            $"{team.ProjectCode}: {affected.Count} sinh viên có điều kiện cá nhân chưa đạt cho {before.RoundName}",
            string.Join("\n", affected.Select(s => $"{s.StudentName}: {Describe(s)}.")),
            $"/sup/teams/{before.TeamId}/internal",
            cancellationToken);
    }

    /// <summary>Lý do KHÔNG ĐẠT — bỏ <c>insufficient_data</c>, vì đó là chưa kết luận được (BR-34).</summary>
    private static IEnumerable<string> FailedReasons(IndividualEligibilityDto student) =>
        student.ReasonCodes.Where(r => r != IndividualEligibilityReasons.InsufficientData);

    private static string Describe(IndividualEligibilityDto student) =>
        string.Join("; ", FailedReasons(student).Select(reason => reason switch
        {
            IndividualEligibilityReasons.OgaPartBelowFloor => "có phần OGA dưới mức sàn",
            IndividualEligibilityReasons.OgaAverageBelowThreshold => "điểm OGA trung bình dưới ngưỡng",
            IndividualEligibilityReasons.MeetingAttendanceBelowThreshold => "dự họp với GVHD dưới ngưỡng",
            _ => reason,
        }));
}

/// <summary>Các cặp (sinh viên, lý do) đang không đạt trước một lần lưu (FR-OBS-09).</summary>
public sealed record EligibilityWarningBaseline(
    int TeamId,
    int RoundId,
    string RoundName,
    IReadOnlySet<(int StudentId, string Reason)> Failures);
