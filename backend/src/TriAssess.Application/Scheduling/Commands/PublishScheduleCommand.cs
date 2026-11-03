using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Commands;

/// <summary>
/// FR-SCH-10 · Công bố lịch của một mốc: thông báo cho MỌI người liên quan và chuyển mốc
/// <c>Scheduling → Submission</c> — <c>docs/api/sch.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là nơi cửa sổ nộp minh chứng mở ra</b> (FR-SCH-10 [v1.1]): công bố lịch và mở cửa sổ nộp
/// là MỘT việc, không hai. Lý do nghiệp vụ: nhóm chỉ biết <c>LockAt</c> của mình sau khi biết giờ
/// review, nên mở cửa sổ nộp trước khi công bố lịch là bắt nhóm nộp mà không biết hạn.
/// </para>
/// <para>
/// <b>Gán phòng KHÔNG phải điều kiện</b> (BR-16): phòng thêm được sau khi công bố, nên council slot
/// chưa có phòng chỉ là một con số trong response để frontend nhắc PM.
/// </para>
/// </remarks>
public sealed record PublishScheduleCommand(int RoundId) : IRequest<SchedulePublishResultDto>;

/// <summary>
/// FR-SCH-10 · Kiểm điều kiện, chuyển trạng thái mốc, rồi thông báo.
/// </summary>
/// <remarks>
/// <para>Quy tắc: BR-16 · BR-18 · FR-ACD-08 (vòng đời mốc).
/// Lỗi: ROUND_NOT_SCHEDULING · SCHEDULE_NOT_READY_TO_PUBLISH · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Hai điều kiện, liệt kê ở <c>blockers</c> thay vì từ chối im lặng (FR-SCH-10): phải có lịch —
/// một lần chạy pha 1 đã áp dụng HOẶC lịch lập tay — và lịch đó phải phủ MỌI nhóm hợp lệ của mốc.
/// Điều kiện thứ hai là thứ thực sự quan trọng: công bố một lịch thiếu nhóm nghĩa là nhóm đó không
/// bao giờ biết mình review lúc nào.
/// </para>
/// <para>
/// Thông báo gửi SAU khi trạng thái đã commit, không trong transaction: nếu gửi trước, một lần lưu
/// thất bại sẽ để lại hàng trăm người đã nhận thư về một lịch chưa công bố (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class PublishScheduleCommandHandler(
    IApplicationDbContext db,
    SubmissionLockAt submissionLockAt,
    ScheduleNotifier notifier,
    IDateTimeProvider clock)
    : IRequestHandler<PublishScheduleCommand, SchedulePublishResultDto>
{
    public async Task<SchedulePublishResultDto> Handle(
        PublishScheduleCommand request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        if (round.Status != RoundStatuses.Scheduling)
        {
            throw SchedulingErrors.RoundNotScheduling(round.Status);
        }

        var blockers = await CollectBlockersAsync(round, cancellationToken);

        if (blockers.Count > 0) throw SchedulingErrors.ScheduleNotReadyToPublish(blockers);

        // BR-18 · bảo đảm mọi nhóm có lượt đều có LockAt trước khi cửa sổ nộp mở: nhóm nào không có
        // LockAt sẽ nộp được vô thời hạn, và job niêm phong không bao giờ chạm tới nó.
        await submissionLockAt.SyncForRoundAsync(round, cancellationToken);

        round.Status = RoundStatuses.Submission;
        await db.SaveChangesAsync(cancellationToken);

        var (lecturerCount, studentCount) = await notifier.NotifyRoundPublishedAsync(
            round, cancellationToken);

        var sessionCount = await db.ReviewSessions
            .CountAsync(s => s.RoundId == round.Id && s.Status != ReviewSessionStatuses.Cancelled,
                cancellationToken);

        var slotsWithoutRoom = await db.CouncilSlots
            .CountAsync(s => s.Council.RoundId == round.Id && s.RoomId == null, cancellationToken);

        return new SchedulePublishResultDto
        {
            RoundId = round.Id,
            RoundStatus = round.Status,
            PublishedAt = clock.UtcNow,
            SessionCount = sessionCount,
            NotifiedLecturerCount = lecturerCount,
            NotifiedStudentCount = studentCount,
            CouncilSlotsWithoutRoom = slotsWithoutRoom,
            SubmissionsWithLockAt = await submissionLockAt.CountWithLockAtAsync(round.Id, cancellationToken),
        };
    }

    private async Task<IReadOnlyList<ScheduleBlocker>> CollectBlockersAsync(
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        var blockers = new List<ScheduleBlocker>();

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

        // Nhóm Suspended KHÔNG cần lịch; mọi nhóm còn lại thì có — kể cả nhóm chưa nộp gì
        // (FR-SCH-05 [v1.1]).
        var expectedTeams = await db.Teams
            .Where(t => t.TermId == round.TermId && t.Status != TeamStatuses.Suspended)
            .Select(t => new { t.Id, t.ProjectCode })
            .ToListAsync(cancellationToken);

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
