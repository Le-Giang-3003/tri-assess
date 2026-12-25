using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.SystemConfig;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Scheduling.Commands;

/// <summary>
/// FR-SCH-07 và FR-SCH-12 · Chuyển một lượt review sang council slot khác —
/// <c>docs/api/sch.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Dùng chung bộ kiểm tra với FR-SCH-05 (<see cref="ScheduleRules"/>) và <b>tính lại
/// <c>LockAt</c></b> — hai tiêu chí chấp nhận của FR-SCH-12.
/// </para>
/// <para>
/// <b>Bộ minh chứng đã niêm phong thì GIỮ NGUYÊN</b> (BR-19) dù <c>LockAt</c> mới muộn hơn; response
/// bật <c>submissionKeptSealed</c> để PM biết nhóm vẫn được chấm trên bản đã niêm phong.
/// </para>
/// </remarks>
/// <param name="ReviewSessionId">Lượt cần chuyển; phải còn <c>Scheduled</c> hoặc <c>InProgress</c>.</param>
/// <param name="CouncilId">Hội đồng đích.</param>
/// <param name="TimeSlotId">Slot đích, thuộc cùng mốc.</param>
public sealed record MoveReviewSessionCommand(
    int ReviewSessionId,
    int CouncilId,
    int TimeSlotId) : IRequest<ReviewSessionChangeDto>;

internal sealed class MoveReviewSessionCommandValidator : AbstractValidator<MoveReviewSessionCommand>
{
    public MoveReviewSessionCommandValidator()
    {
        RuleFor(x => x.CouncilId).GreaterThan(0).WithMessage("`councilId` phải > 0.");
        RuleFor(x => x.TimeSlotId).GreaterThan(0).WithMessage("`timeSlotId` phải > 0.");
    }
}

/// <summary>FR-SCH-07, FR-SCH-12 · Gán lượt sang council slot khác và tính lại <c>LockAt</c>.</summary>
/// <remarks>
/// <para>Quy tắc: H1–H9 · BR-11 · BR-18 · BR-19.
/// Lỗi: VALIDATION_FAILED · SESSION_ALREADY_COMPLETED · SESSION_ALREADY_CANCELLED ·
/// SCHEDULE_CONSTRAINT_VIOLATED · TIME_SLOT_NOT_IN_ROUND · ROUND_CLOSED · NOT_FOUND ·
/// FORBIDDEN_ROLE.</para>
/// <para>
/// Lượt <c>Completed</c> không chuyển được: buổi đã diễn ra, và mọi quan sát đã ghi gắn với giờ đó.
/// </para>
/// </remarks>
public sealed class MoveReviewSessionCommandHandler(
    IApplicationDbContext db,
    SubmissionLockAt submissionLockAt,
    ScheduleNotifier notifier)
    : IRequestHandler<MoveReviewSessionCommand, ReviewSessionChangeDto>
{
    public async Task<ReviewSessionChangeDto> Handle(
        MoveReviewSessionCommand request,
        CancellationToken cancellationToken)
    {
        var session = await db.ReviewSessions
            .FirstOrDefaultAsync(s => s.Id == request.ReviewSessionId, cancellationToken)
            ?? throw new NotFoundException("lượt review", request.ReviewSessionId);

        if (session.IsFinished) throw SchedulingErrors.SessionAlreadyCompleted();
        if (session.IsCancelled) throw SchedulingErrors.SessionAlreadyCancelled();

        var round = await db.AssessmentRounds
            .Include(r => r.CouncilRoles)
            .FirstAsync(r => r.Id == session.RoundId, cancellationToken);

        if (round.Status == RoundStatuses.Closed) throw AcademicErrors.RoundClosed();

        var council = await db.Councils
            .FirstOrDefaultAsync(c => c.Id == request.CouncilId && c.RoundId == round.Id, cancellationToken)
            ?? throw new NotFoundException("hội đồng", request.CouncilId);

        await ReplaceMyAvailabilityCommandHandler.EnsureSlotsBelongToRoundAsync(
            db, round.Id, [request.TimeSlotId], cancellationToken);

        var data = await SchedulingData.LoadAsync(db, round, cancellationToken);
        var plan = await SchedulePlan.LoadAsync(db, round.Id, cancellationToken);

        var plannedCouncil = plan.CouncilById(council.Id)
            ?? throw new NotFoundException("hội đồng", request.CouncilId);

        // Lượt đang chuyển không được tự chặn chính nó ở H1, H4, H5 và H8.
        var moving = plan.Sessions.FirstOrDefault(s => s.ReviewSessionId == session.Id);

        var blockers = ScheduleRules.CheckPlacement(
            data, plan, plannedCouncil, request.TimeSlotId, session.TeamId, moving);

        if (blockers.Count > 0)
        {
            throw SchedulingErrors.ConstraintViolated(blockers.DistinctBy(b => b.Message).ToList());
        }

        var councilSlot = await db.CouncilSlots
            .FirstOrDefaultAsync(
                s => s.CouncilId == council.Id && s.TimeSlotId == request.TimeSlotId, cancellationToken);

        if (councilSlot is null)
        {
            councilSlot = new CouncilSlot { CouncilId = council.Id, TimeSlotId = request.TimeSlotId };
            db.CouncilSlots.Add(councilSlot);
            await db.SaveChangesAsync(cancellationToken);
        }

        var occupiedPositions = await db.ReviewSessions
            .Where(s => s.CouncilSlotId == councilSlot.Id
                && s.Id != session.Id
                && s.Status != ReviewSessionStatuses.Cancelled)
            .Select(s => s.Position)
            .ToListAsync(cancellationToken);

        var previousCouncil = await notifier.LoadCouncilOfSessionAsync(
            session.Id, round.TeamsPerCouncilSlot, cancellationToken);

        session.CouncilSlotId = councilSlot.Id;
        session.Position = NextPosition(occupiedPositions, round.TeamsPerCouncilSlot);

        var slot = data.SlotById[request.TimeSlotId];

        var sessionStartAt = ReviewScheduleMath.SessionStartAt(
            slot.StartAt, slot.Duration, session.Position, round.TeamsPerCouncilSlot);

        var lockResult = await submissionLockAt.SyncForTeamAsync(
            round, session.TeamId, sessionStartAt, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        var notified = await notifier.NotifySessionChangedAsync(
            session.Id,
            "Lượt review của nhóm đã được xếp lại.",
            NotificationTypes.SessionRescheduled,
            cancellationToken);

        // FR-SCH-12 · hội đồng cũ cũng phải biết, nếu không họ vẫn tới buổi đã không còn của mình.
        notified += await notifier.NotifyReleasedCouncilAsync(
            previousCouncil, session.Id, round.Name, cancellationToken);

        return await BuildChangeDtoAsync(
            db, session.Id, lockResult, notified, round.TeamsPerCouncilSlot, cancellationToken);
    }

    /// <summary>
    /// Vị trí trống nhỏ nhất trong slot. Lấp chỗ trống thay vì luôn thêm vào cuối: một lượt bị huỷ
    /// để lại một vị trí trống, và unique index (<c>CouncilSlotId</c>, <c>Position</c>) sẽ từ chối
    /// nếu ta cứ cộng dồn.
    /// </summary>
    private static byte NextPosition(IReadOnlyList<byte> occupied, int capacity)
    {
        for (byte position = 1; position <= capacity; position++)
        {
            if (!occupied.Contains(position)) return position;
        }

        throw SchedulingErrors.CouncilSlotCapacityReached(capacity);
    }

    internal static async Task<ReviewSessionChangeDto> BuildChangeDtoAsync(
        IApplicationDbContext db,
        int reviewSessionId,
        LockAtSyncResult lockResult,
        int notifiedUserCount,
        int teamsPerCouncilSlot,
        CancellationToken cancellationToken)
    {
        var row = await db.ReviewSessions
            .AsNoTracking()
            .Where(s => s.Id == reviewSessionId)
            .Select(s => new
            {
                s.Id,
                s.RoundId,
                s.CouncilSlotId,
                s.TeamId,
                ProjectCode = s.Team.ProjectCode,
                s.Position,
                s.Status,
                s.JudgmentLockedAt,
                s.CancellationReason,
                SlotStartAt = s.CouncilSlot.TimeSlot.StartAt,
                SlotEndAt = s.CouncilSlot.TimeSlot.EndAt,
            })
            .FirstAsync(cancellationToken);

        var lockAt = await db.Submissions
            .AsNoTracking()
            .Where(s => s.RoundId == row.RoundId && s.TeamId == row.TeamId)
            .Select(s => s.LockAt)
            .FirstOrDefaultAsync(cancellationToken);

        return new ReviewSessionChangeDto
        {
            Session = SchedulingProjections.BuildSessionDto(
                row.Id, row.RoundId, row.CouncilSlotId, row.TeamId, row.ProjectCode, row.Position,
                row.Status, row.JudgmentLockedAt, row.CancellationReason,
                row.SlotStartAt, row.SlotEndAt, teamsPerCouncilSlot),
            LockAt = lockAt,
            SubmissionKeptSealed = lockResult.KeptSealedTeamIds.Contains(row.TeamId),
            NotifiedUserCount = notifiedUserCount,
        };
    }
}

/// <summary>
/// FR-SCH-12 · Huỷ một lượt review, BẮT BUỘC kèm lý do — <c>docs/api/sch.md</c>.
/// </summary>
/// <remarks>
/// Lý do là bắt buộc ở cả ba tầng: validator (hình dạng), handler (nghiệp vụ) và CHECK constraint
/// của database. Không phải thừa — một lượt bị huỷ mà không ai biết vì sao sẽ làm nhóm đó không
/// giải thích được tại sao mình không có kết quả ở mốc đó.
/// </remarks>
public sealed record CancelReviewSessionCommand(
    int ReviewSessionId,
    string Reason) : IRequest<ReviewSessionChangeDto>;

internal sealed class CancelReviewSessionCommandValidator : AbstractValidator<CancelReviewSessionCommand>
{
    public CancelReviewSessionCommandValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Huỷ lượt review bắt buộc có lý do (FR-SCH-12).")
            .MaximumLength(500).WithMessage("Lý do tối đa 500 ký tự.");
    }
}

/// <summary>FR-SCH-12 · Đặt lượt về <c>Cancelled</c> kèm lý do và thông báo cho những người liên quan.</summary>
/// <remarks>
/// <para>Quy tắc: BR-19 · NFR-13 (ghi <c>AuditLogs</c> qua interceptor).
/// Lỗi: VALIDATION_FAILED · SESSION_ALREADY_COMPLETED · SESSION_ALREADY_CANCELLED ·
/// ROUND_CLOSED · SESSION_DECISION_ALREADY_APPROVED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Tiêu chí <i>"không huỷ được khi <c>MilestoneDecisions</c> của nhóm đã <c>Approved</c>/
/// <c>Published</c>"</i> đã áp từ đợt TRI: một quyết định đã chốt được giải thích bằng các quan
/// sát ghi trong lượt này, nên huỷ lượt sẽ để lại một quyết định không còn nguồn. Mã riêng
/// <c>SESSION_DECISION_ALREADY_APPROVED</c>, không gộp vào <c>SESSION_ALREADY_COMPLETED</c>: lượt
/// có thể vẫn đang <c>InProgress</c>, cái đã khoá là quyết định.
/// </para>
/// </remarks>
public sealed class CancelReviewSessionCommandHandler(
    IApplicationDbContext db,
    ScheduleNotifier notifier)
    : IRequestHandler<CancelReviewSessionCommand, ReviewSessionChangeDto>
{
    public async Task<ReviewSessionChangeDto> Handle(
        CancelReviewSessionCommand request,
        CancellationToken cancellationToken)
    {
        var session = await db.ReviewSessions
            .FirstOrDefaultAsync(s => s.Id == request.ReviewSessionId, cancellationToken)
            ?? throw new NotFoundException("lượt review", request.ReviewSessionId);

        if (session.IsFinished) throw SchedulingErrors.SessionAlreadyCompleted();
        if (session.IsCancelled) throw SchedulingErrors.SessionAlreadyCancelled();

        var round = await db.AssessmentRounds
            .FirstAsync(r => r.Id == session.RoundId, cancellationToken);

        if (round.Status == RoundStatuses.Closed) throw AcademicErrors.RoundClosed();

        // FR-SCH-12 · Quyết định của mốc đã chốt thì lượt không huỷ được nữa. Đọc theo
        // (TeamId, RoundId) — khoá nghiệp vụ của MilestoneDecisions — chứ không theo lượt: một
        // nhóm có thể có nhiều lượt ở một mốc, và quyết định là của cặp nhóm × mốc.
        var lockedDecisionStatus = await db.MilestoneDecisions
            .Where(d => d.TeamId == session.TeamId
                && d.RoundId == session.RoundId
                && (d.Status == DecisionStatuses.Approved
                    || d.Status == DecisionStatuses.Published))
            .Select(d => d.Status)
            .FirstOrDefaultAsync(cancellationToken);

        if (lockedDecisionStatus is not null)
            throw SchedulingErrors.SessionDecisionAlreadyApproved(lockedDecisionStatus);

        // Thông báo TRƯỚC khi đổi trạng thái: sau khi lượt thành Cancelled, hội đồng của nó không
        // còn là "hội đồng của một lượt đang diễn ra" nên danh sách người nhận sẽ rỗng.
        var notified = await notifier.NotifySessionChangedAsync(
            session.Id,
            $"Lượt review đã bị huỷ. Lý do: {request.Reason}",
            NotificationTypes.SessionCancelled,
            cancellationToken);

        session.Status = ReviewSessionStatuses.Cancelled;
        session.CancellationReason = request.Reason.Trim();

        await db.SaveChangesAsync(cancellationToken);

        return await MoveReviewSessionCommandHandler.BuildChangeDtoAsync(
            db, session.Id, new LockAtSyncResult(0, []), notified,
            round.TeamsPerCouncilSlot, cancellationToken);
    }
}

/// <summary>
/// FR-SCH-13 · Thay MỘT thành viên hội đồng sau khi lịch đã áp dụng — <c>docs/api/sch.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Chỉ được khi MỌI lượt của hội đồng còn <c>Scheduled</c> ⚠ (SRS v1.0 §5.3 #10 (Report 3 bỏ) — việc thay người khi
/// lượt đang <c>InProgress</c> chưa chốt). Lý do rất cụ thể: nếu buổi đã mở, người mới không có
/// mặt ở phần đã diễn ra, và những quan sát đã ghi không quy được cho ai (NFR-14).
/// </para>
/// <para>
/// Dùng chung bộ kiểm tra: <c>BR-02</c> cho mọi vai, <c>BR-12</c> cho vai <c>Reviewer</c>, số
/// lượng mỗi vai theo <c>RoundCouncilRoles</c>, và <c>H3</c> (người mới phải rảnh ở mọi slot của
/// hội đồng).
/// </para>
/// </remarks>
/// <param name="CouncilId">Hội đồng.</param>
/// <param name="CurrentLecturerId">Người bị thay ra.</param>
/// <param name="NewLecturerId">Người thay vào; giữ NGUYÊN vai của người cũ.</param>
/// <param name="Reason">BẮT BUỘC.</param>
public sealed record ReplaceCouncilMemberCommand(
    int CouncilId,
    int CurrentLecturerId,
    int NewLecturerId,
    string Reason) : IRequest<CouncilDto>;

internal sealed class ReplaceCouncilMemberCommandValidator : AbstractValidator<ReplaceCouncilMemberCommand>
{
    public ReplaceCouncilMemberCommandValidator()
    {
        RuleFor(x => x.NewLecturerId)
            .GreaterThan(0).WithMessage("`newLecturerId` phải > 0.")
            .NotEqual(x => x.CurrentLecturerId)
            .WithMessage("Người thay vào phải khác người bị thay ra.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Thay thành viên hội đồng bắt buộc có lý do (FR-SCH-13).")
            .MaximumLength(500).WithMessage("Lý do tối đa 500 ký tự.");
    }
}

/// <summary>FR-SCH-13 · Thay một thành viên, giữ nguyên vai, rồi thông báo ba phía.</summary>
/// <remarks>
/// <para>Quy tắc: BR-02 · BR-09 · BR-12 · H3 · NFR-13 · NFR-14.
/// Lỗi: VALIDATION_FAILED · COUNCIL_NOT_REPLACEABLE · SCHEDULE_CONSTRAINT_VIOLATED ·
/// ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Lý do được ghi vào <c>AuditLogs</c> bằng cách nào: interceptor ghi mọi thay đổi của
/// <c>CouncilMembers</c>, và lý do đi vào thư thông báo. Đây là chỗ đánh đổi: bảng
/// <c>CouncilMembers</c> không có cột lý do (Database Design §6.8 ghi <i>"Thay người ghi lý do vào
/// AuditLogs"</i>), nên lý do sống ở dòng audit của chính lần ghi đó.
/// </para>
/// </remarks>
public sealed class ReplaceCouncilMemberCommandHandler(
    IApplicationDbContext db,
    ScheduleNotifier notifier)
    : IRequestHandler<ReplaceCouncilMemberCommand, CouncilDto>
{
    public async Task<CouncilDto> Handle(
        ReplaceCouncilMemberCommand request,
        CancellationToken cancellationToken)
    {
        var council = await db.Councils
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Id == request.CouncilId, cancellationToken)
            ?? throw new NotFoundException("hội đồng", request.CouncilId);

        var round = await db.AssessmentRounds
            .Include(r => r.CouncilRoles)
            .FirstAsync(r => r.Id == council.RoundId, cancellationToken);

        if (round.Status == RoundStatuses.Closed) throw AcademicErrors.RoundClosed();

        var current = council.Members.FirstOrDefault(m => m.LecturerId == request.CurrentLecturerId)
            ?? throw new NotFoundException("thành viên hội đồng", request.CurrentLecturerId);

        if (!await db.Lecturers.AnyAsync(l => l.UserId == request.NewLecturerId, cancellationToken))
        {
            throw new NotFoundException("giảng viên", request.NewLecturerId);
        }

        var blockingStatuses = await db.ReviewSessions
            .Where(s => s.CouncilSlot.CouncilId == council.Id
                && s.Status != ReviewSessionStatuses.Scheduled)
            .Select(s => s.Status)
            .ToListAsync(cancellationToken);

        if (blockingStatuses.Count > 0)
        {
            throw SchedulingErrors.CouncilNotReplaceable(blockingStatuses);
        }

        var data = await SchedulingData.LoadAsync(db, round, cancellationToken);
        var plan = await SchedulePlan.LoadAsync(db, round.Id, cancellationToken);
        var planned = plan.CouncilById(council.Id)!;

        var role = current.CouncilRole;

        var membersAfter = planned.Members
            .Where(m => m.LecturerId != request.CurrentLecturerId)
            .Append(new PlannedMember(request.NewLecturerId, role))
            .ToList();

        var teamIds = plan.Sessions
            .Where(s => !s.IsCancelled && s.CouncilKey == planned.Key)
            .Select(s => s.TeamId)
            .ToList();

        var blockers = new List<ScheduleBlocker>();
        blockers.AddRange(ScheduleRules.CheckComposition(data, membersAfter));
        blockers.AddRange(ScheduleRules.CheckSupervisorConflict(data, membersAfter, teamIds));
        blockers.AddRange(ScheduleRules.CheckReviewerContinuity(data, membersAfter, teamIds));

        // H3 · người mới phải rảnh ở MỌI slot mà hội đồng đã chiếm.
        foreach (var slot in planned.Slots)
        {
            if (!data.IsLecturerAvailable(request.NewLecturerId, slot.TimeSlotId))
            {
                blockers.Add(ScheduleBlocker.ForConstraint(
                    HardConstraints.AllCouncilMembersAvailable,
                    $"Giảng viên #{request.NewLecturerId} không đăng ký rảnh ở slot #{slot.TimeSlotId} "
                    + $"mà hội đồng {council.Code} đã chiếm."));
            }

            // H4 · người mới không được đang ngồi một hội đồng khác ở slot đó.
            var conflicting = plan.Councils
                .Where(c => c.Key != planned.Key
                    && c.Members.Any(m => m.LecturerId == request.NewLecturerId))
                .Any(c => plan.ActiveSessionsIn(c.Key, slot.TimeSlotId).Any());

            if (conflicting)
            {
                blockers.Add(ScheduleBlocker.ForConstraint(
                    HardConstraints.LecturerNoOverlap,
                    $"Giảng viên #{request.NewLecturerId} đã ngồi một hội đồng khác ở slot "
                    + $"#{slot.TimeSlotId}."));
            }
        }

        if (blockers.Count > 0)
        {
            throw SchedulingErrors.ConstraintViolated(blockers.DistinctBy(b => b.Message).ToList());
        }

        db.CouncilMembers.Remove(current);

        db.CouncilMembers.Add(new CouncilMember
        {
            CouncilId = council.Id,
            LecturerId = request.NewLecturerId,
            CouncilRole = role,
        });

        await db.SaveChangesAsync(cancellationToken);

        await notifier.NotifyMemberReplacedAsync(
            council.Id, request.CurrentLecturerId, request.NewLecturerId, role,
            request.Reason.Trim(), cancellationToken);

        var councils = await SchedulingProjections.LoadCouncilsAsync(
            db, council.RoundId, cancellationToken, council.Id);

        return councils[0];
    }
}
