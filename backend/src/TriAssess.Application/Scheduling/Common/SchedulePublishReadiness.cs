using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// FR-SCH-10 · Kiểm lịch của một mốc đã đủ điều kiện công bố chưa, và LIỆT KÊ từng lý do chưa đủ.
/// </summary>
/// <remarks>
/// <para>
/// Dùng ở HAI chỗ với cùng một bộ luật: <c>POST /rounds/{id}/schedule/publish</c> (FR-SCH-10) gọi
/// nó rồi từ chối nếu còn lý do, và mục <c>schedule.published</c> của
/// <c>GET /rounds/{id}/transitions/preflight</c> (FR-ACD-08) gọi nó để trả lời bước
/// <c>Scheduling → Submission</c>. Một bộ luật duy nhất, nên không bao giờ có chuyện preflight của
/// ACD nói xanh mà FR-SCH-10 lại đỏ — cùng lý do với <c>FrameworkPublishPreflight</c>.
/// </para>
/// <para>
/// Vì sao liệt kê thay vì chỉ trả <c>bool</c>: PM cần biết THIẾU NHÓM NÀO, không phải biết "chưa
/// đủ điều kiện". Ở một kỳ 30 nhóm, một câu trả lời <c>false</c> bắt PM tự dò cả danh sách.
/// </para>
/// </remarks>
public sealed class SchedulePublishReadiness(IApplicationDbContext db)
{
    /// <summary>
    /// Rỗng = lịch công bố được. Mỗi phần tử là một lý do chưa công bố được, kèm thông điệp đã
    /// viết sẵn cho người dùng.
    /// </summary>
    public async Task<IReadOnlyList<ScheduleBlocker>> CollectBlockersAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        var blockers = new List<ScheduleBlocker>();

        // Nhóm Suspended KHÔNG cần lịch; mọi nhóm còn lại thì có — kể cả nhóm chưa nộp gì
        // (FR-SCH-05 [v1.1]).
        var expectedTeams = await db.Teams
            .Where(t => t.TermId == round.TermId && t.Status != TeamStatuses.Suspended)
            .Select(t => new { t.Id, t.ProjectCode })
            .ToListAsync(cancellationToken);

        // Kỳ chưa có nhóm nào đang hoạt động thì KHÔNG có gì để xếp, nên cũng không có gì chặn:
        // "mọi nhóm đều có lịch" đúng một cách tầm thường. Trả SCHEDULE_MISSING ở đây sẽ khoá
        // vĩnh viễn một mốc mà không ai sửa được, vì không có nhóm nào để thêm vào lịch.
        if (expectedTeams.Count == 0) return blockers;

        var scheduledTeamIds = await db.ReviewSessions
            .Where(s => s.RoundId == round.Id && s.Status != ReviewSessionStatuses.Cancelled)
            .Select(s => s.TeamId)
            .ToListAsync(cancellationToken);

        if (scheduledTeamIds.Count == 0)
        {
            blockers.Add(new ScheduleBlocker(
                "SCHEDULE_MISSING",
                "Mốc chưa có lịch: áp dụng một lần chạy pha 1 (FR-SCH-06) hoặc lập hội đồng và xếp "
                + "nhóm bằng tay (FR-SCH-07) trước khi công bố."));

            return blockers;
        }

        var scheduled = scheduledTeamIds.ToHashSet();
        var missing = expectedTeams.Where(t => !scheduled.Contains(t.Id)).ToList();

        if (missing.Count > 0)
        {
            blockers.Add(new ScheduleBlocker(
                "TEAMS_WITHOUT_SESSION",
                $"{missing.Count} nhóm chưa có lượt review: "
                + $"{string.Join(", ", missing.Take(10).Select(t => t.ProjectCode))}"
                + (missing.Count > 10 ? ", …" : string.Empty)
                + ". Mọi nhóm không bị tạm dừng đều phải có lịch trước khi công bố (FR-SCH-10)."));
        }

        return blockers;
    }
}
