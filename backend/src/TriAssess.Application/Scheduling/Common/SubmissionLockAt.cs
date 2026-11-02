using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Tính và ghi <c>Submissions.LockAt</c> cho các nhóm đã có lượt review (BR-18).
/// </summary>
/// <remarks>
/// <para>
/// MỘT chỗ duy nhất, dùng bởi ba function: FR-SCH-06 (áp dụng lịch — <i>"áp dụng thì tính
/// LockAt"</i>), FR-SCH-07 và FR-SCH-12 (<i>"chuyển nhóm thì tính lại LockAt"</i>). Ba công thức
/// chép tay là ba chỗ sẽ lệch nhau, và hệ quả của lệch ở đây là nhóm bị niêm phong sớm hơn hoặc
/// muộn hơn hạn thật.
/// </para>
/// <para>
/// <b>BR-19 được ép ở đây, không ở chỗ gọi.</b> Bộ minh chứng đã <c>Sealed</c> giữ nguyên
/// <c>LockAt</c> dù lượt bị xếp lại sang slot muộn hơn — nhóm vẫn được chấm trên bản đã niêm
/// phong. Hàm trả về danh sách nhóm bị bỏ qua vì lý do đó, để FR-SCH-12 cảnh báo PM đúng như
/// tiêu chí chấp nhận của nó.
/// </para>
/// </remarks>
public sealed class SubmissionLockAt(IApplicationDbContext db, IDateTimeProvider clock)
{
    /// <summary>
    /// Đồng bộ <c>LockAt</c> của mọi nhóm có lượt review CÒN HIỆU LỰC ở một mốc. Tạo dòng
    /// <c>Submissions</c> nếu nhóm chưa có.
    /// </summary>
    /// <remarks>
    /// Không gọi <c>SaveChangesAsync</c>: người gọi gom việc này vào cùng một lần lưu với phần
    /// còn lại của thao tác, để lịch và <c>LockAt</c> không bao giờ commit lệch nhau (CLAUDE.md §2.5).
    /// </remarks>
    public async Task<LockAtSyncResult> SyncForRoundAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        var sessions = await db.ReviewSessions
            .Where(s => s.RoundId == round.Id && s.Status != ReviewSessionStatuses.Cancelled)
            .Select(s => new
            {
                s.TeamId,
                s.Position,
                s.CouncilSlot.TimeSlot.StartAt,
                s.CouncilSlot.TimeSlot.EndAt,
            })
            .ToListAsync(cancellationToken);

        if (sessions.Count == 0) return new LockAtSyncResult(0, []);

        var teamIds = sessions.Select(s => s.TeamId).ToList();

        var existing = await db.Submissions
            .Where(s => s.RoundId == round.Id && teamIds.Contains(s.TeamId))
            .ToListAsync(cancellationToken);

        var byTeam = existing.ToDictionary(s => s.TeamId);
        var updated = 0;
        var keptSealed = new List<int>();

        foreach (var session in sessions)
        {
            var sessionStart = ReviewScheduleMath.SessionStartAt(
                session.StartAt,
                session.EndAt - session.StartAt,
                session.Position,
                round.TeamsPerCouncilSlot);

            var lockAt = ReviewScheduleMath.LockAtFor(sessionStart, round.FinalizeCutoffHours);

            if (byTeam.TryGetValue(session.TeamId, out var submission))
            {
                // BR-19 · bản đã niêm phong KHÔNG BAO GIỜ đổi, kể cả khi LockAt mới muộn hơn.
                if (submission.IsSealed)
                {
                    keptSealed.Add(session.TeamId);
                    continue;
                }

                if (submission.LockAt == lockAt) continue;

                submission.LockAt = lockAt;
                updated++;
                continue;
            }

            db.Submissions.Add(new Submission
            {
                TeamId = session.TeamId,
                RoundId = round.Id,
                Status = SubmissionStatuses.Draft,
                LockAt = lockAt,
            });

            updated++;
        }

        return new LockAtSyncResult(updated, keptSealed);
    }

    /// <summary>
    /// Tính lại <c>LockAt</c> cho MỘT nhóm sau khi lượt của nó được chuyển slot (FR-SCH-07,
    /// FR-SCH-12).
    /// </summary>
    public async Task<LockAtSyncResult> SyncForTeamAsync(
        AssessmentRound round,
        int teamId,
        DateTime sessionStartAt,
        CancellationToken cancellationToken)
    {
        var lockAt = ReviewScheduleMath.LockAtFor(sessionStartAt, round.FinalizeCutoffHours);

        var submission = await db.Submissions
            .FirstOrDefaultAsync(s => s.RoundId == round.Id && s.TeamId == teamId, cancellationToken);

        if (submission is null)
        {
            db.Submissions.Add(new Submission
            {
                TeamId = teamId,
                RoundId = round.Id,
                Status = SubmissionStatuses.Draft,
                LockAt = lockAt,
            });

            return new LockAtSyncResult(1, []);
        }

        if (submission.IsSealed) return new LockAtSyncResult(0, [teamId]);

        if (submission.LockAt == lockAt) return new LockAtSyncResult(0, []);

        submission.LockAt = lockAt;
        return new LockAtSyncResult(1, []);
    }

    /// <summary>Số bộ minh chứng của một mốc đã có <c>LockAt</c> — dùng ở kết quả công bố lịch.</summary>
    public Task<int> CountWithLockAtAsync(int roundId, CancellationToken cancellationToken) =>
        db.Submissions.CountAsync(s => s.RoundId == roundId && s.LockAt != null, cancellationToken);

    /// <summary>Thời điểm hiện tại — để người gọi ghi mốc áp dụng cùng một đồng hồ.</summary>
    public DateTime UtcNow => clock.UtcNow;
}

/// <summary>
/// Kết quả đồng bộ <c>LockAt</c>.
/// </summary>
/// <param name="UpdatedCount">Số dòng được tạo hoặc đổi.</param>
/// <param name="KeptSealedTeamIds">
/// Nhóm bị BỎ QUA vì bộ minh chứng đã niêm phong (BR-19). FR-SCH-12 cảnh báo PM rằng những nhóm
/// này vẫn được chấm trên bản đã niêm phong.
/// </param>
public sealed record LockAtSyncResult(int UpdatedCount, IReadOnlyList<int> KeptSealedTeamIds);
