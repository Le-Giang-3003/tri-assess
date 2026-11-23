using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Reporting.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Reporting.Queries;

/// <summary>
/// FR-RPT-01 · Bảng tiến độ của một mốc: slot, bộ minh chứng, quan sát, xung đột, quyết định, kết luận.
/// </summary>
public sealed record GetRoundProgressQuery(int RoundId) : IRequest<RoundProgressDto>;

/// <summary>
/// FR-RPT-01 · Đếm sáu nhóm số của <c>SCR-27</c> cho một mốc.
/// </summary>
/// <remarks>
/// <para>
/// <b>Chỉ <c>ProgramManager</c> (lớp 1 ở controller), KHÔNG có lớp 2 của NFR-05.</b> Đây là một
/// trong hai chỗ của hệ thống mà điều đó đúng chứ không phải thiếu — cùng lý do với FWK: bảng tiến
/// độ là cái nhìn TOÀN MỐC, không thuộc nhóm hay hội đồng nào, nên không có phân công nào để kiểm.
/// PM là vai duy nhất có cái nhìn đó (<c>docs/srs/04-screens.md</c>, <c>SCR-27</c> chỉ có một dấu X).
/// </para>
/// <para>
/// <b>Không áp <c>BR-31</c> (blind-then-reveal).</b> Quy tắc đó che dữ liệu Industry khỏi THÀNH VIÊN
/// HỘI ĐỒNG tới khi khoá đánh giá, để họ không bị neo bởi số đo. PM không chấm, nên không có gì để
/// neo; và chặn PM đọc tiến độ sẽ làm họ không thấy được việc còn phải làm — đúng thứ màn hình này
/// tồn tại để trả lời. Nếu một vai khác được mở quyền về sau thì <c>AnalyticsAccess</c> là chỗ phải
/// gọi, KHÔNG phải viết lại phép kiểm ở đây.
/// </para>
/// <para>
/// <b>Mỗi nhóm số là một truy vấn <c>GroupBy</c> riêng, không một truy vấn khổng lồ.</b> Sáu nguồn
/// nằm ở sáu bảng không có đường join tự nhiên nào ngoài <c>RoundId</c>; nối chúng bằng
/// <c>LEFT JOIN</c> sẽ nhân bản dòng và mọi con số đếm được sẽ sai theo một cách khó thấy. Chi phí
/// là vài truy vấn <c>COUNT</c> có index trên <c>RoundId</c> — đổi lại là số đúng.
/// </para>
/// <para>Lỗi: NOT_FOUND · FORBIDDEN_ROLE.</para>
/// </remarks>
public sealed class GetRoundProgressQueryHandler(IApplicationDbContext db, IDateTimeProvider clock)
    : IRequestHandler<GetRoundProgressQuery, RoundProgressDto>
{
    public async Task<RoundProgressDto> Handle(
        GetRoundProgressQuery request, CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .AsNoTracking()
            .Where(r => r.Id == request.RoundId)
            .Select(r => new { r.Id, r.Name, r.Status, r.OutcomeMode, r.TermId })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        // Mẫu số: nhóm KHÔNG BỊ TREO của kỳ chứa mốc. Hai lựa chọn có chủ ý ở đây:
        //  · theo `TermId` chứ không `RoundId` — mốc không sở hữu nhóm, một kỳ có nhiều mốc trên
        //    cùng tập nhóm;
        //  · loại `Suspended` chứ không chỉ lấy `Active` — đúng tiêu chí mà FR-SCH-10 dùng để xếp
        //    lịch ("mọi nhóm không bị treo"). Lấy riêng `Active` sẽ bỏ nhóm `Completed` khỏi mẫu số
        //    và làm tỉ lệ hoàn thành của một mốc đã xong vượt 100%.
        var totalTeams = await db.Teams
            .AsNoTracking()
            .CountAsync(
                t => t.TermId == round.TermId && t.Status != TeamStatuses.Suspended,
                cancellationToken);

        return new RoundProgressDto
        {
            RoundId = round.Id,
            RoundName = round.Name,
            RoundStatus = round.Status,
            OutcomeMode = round.OutcomeMode,
            TotalTeams = totalTeams,
            Slots = await ReadSlotsAsync(round.Id, totalTeams, cancellationToken),
            Submissions = await ReadSubmissionsAsync(round.Id, totalTeams, cancellationToken),
            Observations = await ReadObservationsAsync(round.Id, cancellationToken),
            Conflicts = await ReadConflictsAsync(round.Id, cancellationToken),
            Decisions = await ReadDecisionsAsync(round.Id, totalTeams, cancellationToken),
            Outcomes = await ReadOutcomesAsync(round.Id, cancellationToken),
            GeneratedAt = clock.UtcNow,
        };
    }

    private async Task<RoundSlotProgressDto> ReadSlotsAsync(
        int roundId, int totalTeams, CancellationToken cancellationToken)
    {
        var councilSlots = await db.CouncilSlots
            .AsNoTracking()
            .CountAsync(s => s.Council.RoundId == roundId, cancellationToken);

        var byStatus = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.RoundId == roundId)
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        // DISTINCT theo nhóm: một nhóm có thể có nhiều lượt ở một mốc (lượt cũ bị huỷ rồi xếp lại),
        // nên đếm lượt sẽ cho số nhóm lớn hơn thực tế.
        var teamsScheduled = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.RoundId == roundId && s.Status != ReviewSessionStatuses.Cancelled)
            .Select(s => s.TeamId)
            .Distinct()
            .CountAsync(cancellationToken);

        int Count(string status) => byStatus.FirstOrDefault(x => x.Status == status)?.Count ?? 0;

        return new RoundSlotProgressDto
        {
            CouncilSlots = councilSlots,
            TeamsScheduled = teamsScheduled,
            TeamsUnscheduled = Math.Max(0, totalTeams - teamsScheduled),
            SessionsScheduled = Count(ReviewSessionStatuses.Scheduled),
            SessionsInProgress = Count(ReviewSessionStatuses.InProgress),
            SessionsCompleted = Count(ReviewSessionStatuses.Completed),
            SessionsCancelled = Count(ReviewSessionStatuses.Cancelled),
        };
    }

    private async Task<RoundSubmissionProgressDto> ReadSubmissionsAsync(
        int roundId, int totalTeams, CancellationToken cancellationToken)
    {
        var byStatus = await db.Submissions
            .AsNoTracking()
            .Where(s => s.RoundId == roundId)
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        int Count(string status) => byStatus.FirstOrDefault(x => x.Status == status)?.Count ?? 0;

        var withSubmission = byStatus.Sum(x => x.Count);

        return new RoundSubmissionProgressDto
        {
            Draft = Count(SubmissionStatuses.Draft),
            Finalized = Count(SubmissionStatuses.Finalized),
            Sealed = Count(SubmissionStatuses.Sealed),
            Missing = Math.Max(0, totalTeams - withSubmission),
        };
    }

    private async Task<RoundObservationProgressDto> ReadObservationsAsync(
        int roundId, CancellationToken cancellationToken)
    {
        var byPillar = await db.ClaimObservations
            .AsNoTracking()
            .Where(o => o.RoundId == roundId)
            .GroupBy(o => o.Source)
            .Select(g => new { Source = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        int Count(string pillar) => byPillar.FirstOrDefault(x => x.Source == pillar)?.Count ?? 0;

        return new RoundObservationProgressDto
        {
            Internal = Count(ClaimSourcePillars.Internal),
            Industry = Count(ClaimSourcePillars.Industry),
            External = Count(ClaimSourcePillars.External),
            Total = byPillar.Sum(x => x.Count),
        };
    }

    private async Task<RoundConflictProgressDto> ReadConflictsAsync(
        int roundId, CancellationToken cancellationToken)
    {
        var byStatus = await db.ClaimResults
            .AsNoTracking()
            .Where(c => c.RoundId == roundId)
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var insufficient = await db.ClaimResults
            .AsNoTracking()
            .CountAsync(c => c.RoundId == roundId && c.InsufficientEvidence, cancellationToken);

        int Count(string status) => byStatus.FirstOrDefault(x => x.Status == status)?.Count ?? 0;

        return new RoundConflictProgressDto
        {
            Pending = Count(ClaimResultStatuses.Pending),
            SingleSource = Count(ClaimResultStatuses.SingleSource),
            Consistent = Count(ClaimResultStatuses.Consistent),
            Conflict = Count(ClaimResultStatuses.Conflict),
            Resolved = Count(ClaimResultStatuses.Resolved),
            InsufficientEvidence = insufficient,
        };
    }

    private async Task<RoundDecisionProgressDto> ReadDecisionsAsync(
        int roundId, int totalTeams, CancellationToken cancellationToken)
    {
        var byStatus = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.RoundId == roundId)
            .GroupBy(d => d.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var publishedLate = await db.MilestoneDecisions
            .AsNoTracking()
            .CountAsync(
                d => d.RoundId == roundId
                    && d.Status == DecisionStatuses.Published
                    && d.PublishedLate,
                cancellationToken);

        var openMandatory = await db.ActionItems
            .AsNoTracking()
            .CountAsync(
                a => a.Decision.RoundId == roundId
                    && a.Priority == ActionItemPriorities.Mandatory
                    && a.Status != ActionItemStatuses.Verified,
                cancellationToken);

        int Count(string status) => byStatus.FirstOrDefault(x => x.Status == status)?.Count ?? 0;

        return new RoundDecisionProgressDto
        {
            Draft = Count(DecisionStatuses.Draft),
            PendingApproval = Count(DecisionStatuses.PendingApproval),
            Approved = Count(DecisionStatuses.Approved),
            Published = Count(DecisionStatuses.Published),
            Missing = Math.Max(0, totalTeams - byStatus.Sum(x => x.Count)),
            PublishedLate = publishedLate,
            OpenMandatoryActionItems = openMandatory,
        };
    }

    /// <summary>
    /// Phân bố kết luận, CHỈ quyết định đã <c>Published</c>.
    /// </summary>
    /// <remarks>
    /// Chỉ bản đã công bố vì một quyết định <c>Draft</c> còn đổi được; đưa nó vào phân bố sẽ cho PM
    /// một tỉ lệ đạt/trượt tự thay đổi mỗi lần một hội đồng sửa nháp của mình.
    /// Dùng <c>EffectiveOutcome</c> chứ không <c>FinalOutcome</c>: sau khi theo dõi hạn sửa thất bại
    /// (FR-TRI-12), kết luận có hiệu lực là thứ sinh viên nhận, và hai cột đó khác nhau đúng ở đó.
    /// </remarks>
    private async Task<IReadOnlyList<RoundOutcomeCountDto>> ReadOutcomesAsync(
        int roundId, CancellationToken cancellationToken)
    {
        var counts = await db.MilestoneDecisions
            .AsNoTracking()
            .Where(d => d.RoundId == roundId
                && d.Status == DecisionStatuses.Published
                && d.EffectiveOutcome != null)
            .GroupBy(d => d.EffectiveOutcome!)
            .Select(g => new { Outcome = g.Key, Teams = g.Count() })
            .ToListAsync(cancellationToken);

        // Trả theo thứ tự mức trần của MilestoneOutcomes (tốt → xấu), không theo thứ tự database:
        // SCR-27 vẽ nó thành một dải, và một dải đảo thứ tự đọc ra nghĩa ngược.
        return MilestoneOutcomes.All
            .Select(outcome => new RoundOutcomeCountDto
            {
                Outcome = outcome,
                Teams = counts.FirstOrDefault(c => c.Outcome == outcome)?.Teams ?? 0,
            })
            .ToList();
    }
}
