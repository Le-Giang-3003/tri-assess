using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Commands;

/// <summary>
/// FR-SCH-06 · Áp dụng MỘT lần chạy: biến phương án đã lưu thành lịch thật, và tính
/// <c>LockAt</c> cho mọi bộ minh chứng liên quan (BR-18).
/// </summary>
/// <remarks>
/// <para>
/// <b>Áp dụng KHÔNG chuyển trạng thái mốc</b> (FR-SCH-06 [v1.1]) — việc đó thuộc FR-SCH-10 (công
/// bố lịch). Tách hai việc là có lý do: PM áp dụng rồi còn muốn sửa tay (FR-SCH-07) trước khi mọi
/// người nhận thông báo.
/// </para>
/// <para>
/// Phương án được KIỂM LẠI trước khi ghi. Giữa lúc chạy và lúc áp dụng, lịch rảnh hoặc danh sách
/// nhóm có thể đã đổi; ghi một phương án đã hết hợp lệ là cách tạo ra một lịch vi phạm ràng buộc
/// cứng mà không ai biết.
/// </para>
/// </remarks>
public sealed record ApplyScheduleRunCommand(int ScheduleRunId) : IRequest<ScheduleRunDto>;

/// <summary>
/// FR-SCH-06 · Ghi phương án của một lần chạy <c>Succeeded</c> vào lịch thật, trong MỘT transaction.
/// </summary>
/// <remarks>
/// <para>Quy tắc: H1–H9 (kiểm lại) · BR-11 · BR-16 · BR-18 (tính <c>LockAt</c>) · BR-19.
/// Lỗi: SCHEDULE_RUN_NOT_SUCCEEDED · SCHEDULE_RUN_ALREADY_APPLIED ·
/// SCHEDULE_PHASE_ALREADY_APPLIED · SCHEDULE_CONSTRAINT_VIOLATED · ROOM_OCCUPIED ·
/// NOT_FOUND · FORBIDDEN_ROLE · CONFLICT.</para>
/// <para>
/// <b>Một transaction cho cả thao tác</b> vì nó ghi năm bảng (<c>Councils</c>,
/// <c>CouncilMembers</c>, <c>CouncilSlots</c>, <c>ReviewSessions</c>, <c>Submissions</c>) và một
/// nửa lịch là trạng thái vô nghĩa. Mức <c>Serializable</c> vì phép <i>kiểm rồi ghi</i> "pha này
/// chưa có lần chạy nào được áp dụng" phải đọc trong cùng transaction với lần ghi — ngoài ra còn
/// unique index có điều kiện làm lưới an toàn thứ hai (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public sealed class ApplyScheduleRunCommandHandler(
    IApplicationDbContext db,
    SubmissionLockAt submissionLockAt,
    IDateTimeProvider clock)
    : IRequestHandler<ApplyScheduleRunCommand, ScheduleRunDto>
{
    public async Task<ScheduleRunDto> Handle(
        ApplyScheduleRunCommand request,
        CancellationToken cancellationToken)
    {
        // Kiểm sơ bộ ngoài transaction để lỗi thường gặp không phải trả giá một transaction
        // Serializable; mọi phép kiểm quyết định được làm lại BÊN TRONG.
        var preview = await db.ScheduleRuns
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == request.ScheduleRunId, cancellationToken)
            ?? throw new NotFoundException("lần chạy xếp lịch", request.ScheduleRunId);

        if (preview.IsApplied) throw SchedulingErrors.ScheduleRunAlreadyApplied();

        if (preview.Status != ScheduleRunStatuses.Succeeded)
        {
            throw SchedulingErrors.ScheduleRunNotSucceeded(preview.Status);
        }

        await db.ExecuteInTransactionAsync(
            async ct =>
            {
                // Đọc lại MỌI entity sẽ sửa ở trong lambda: operation có thể được chạy lại với
                // change tracker đã xoá sạch (CLAUDE.md bẫy #9).
                var run = await db.ScheduleRuns.FirstAsync(r => r.Id == request.ScheduleRunId, ct);

                if (run.IsApplied) throw SchedulingErrors.ScheduleRunAlreadyApplied();

                if (run.Status != ScheduleRunStatuses.Succeeded)
                {
                    throw SchedulingErrors.ScheduleRunNotSucceeded(run.Status);
                }

                var appliedOther = await db.ScheduleRuns
                    .Where(r => r.RoundId == run.RoundId && r.RunType == run.RunType && r.IsApplied)
                    .Select(r => (int?)r.Id)
                    .FirstOrDefaultAsync(ct);

                if (appliedOther is not null)
                {
                    throw SchedulingErrors.SchedulePhaseAlreadyApplied(run.RunType, appliedOther.Value);
                }

                if (run.RunType == ScheduleRunTypes.TeamScheduling)
                {
                    await ApplyPhase1Async(run, ct);
                }
                else
                {
                    await ApplyPhase2Async(run, ct);
                }

                run.IsApplied = true;
                run.AppliedAt = clock.UtcNow;

                await db.SaveChangesAsync(ct);
                return true;
            },
            IsolationLevel.Serializable,
            cancellationToken);

        return await ScheduleRunReader.ReadAsync(db, request.ScheduleRunId, cancellationToken);
    }

    private async Task ApplyPhase1Async(ScheduleRun run, CancellationToken cancellationToken)
    {
        var snapshot = SchedulePlanSnapshot.FromJson(run.ProposedPlan)
            ?? throw SchedulingErrors.ScheduleRunNotSucceeded(run.Status);

        var round = await db.AssessmentRounds
            .Include(r => r.CouncilRoles)
            .FirstAsync(r => r.Id == run.RoundId, cancellationToken);

        // H1 ở mức cả mốc: phương án không ghi được nếu nhóm nào đó đã có lượt — dù từ lịch lập
        // tay (FR-SCH-07) hay từ một lần áp dụng trước.
        var alreadyScheduled = await db.ReviewSessions
            .Where(s => s.RoundId == round.Id && s.Status != ReviewSessionStatuses.Cancelled)
            .Select(s => s.TeamId)
            .ToListAsync(cancellationToken);

        if (alreadyScheduled.Count > 0)
        {
            throw SchedulingErrors.ConstraintViolated(alreadyScheduled
                .Select(teamId => ScheduleBlocker.ForConstraint(
                    HardConstraints.OneSessionPerTeam,
                    $"Nhóm #{teamId} đã có lượt review ở mốc này (lịch lập tay hoặc một lần áp dụng trước). "
                    + "Huỷ hoặc xoá lịch đó trước khi áp dụng một lần chạy."))
                .ToList());
        }

        var data = await SchedulingData.LoadAsync(db, round, cancellationToken);
        var validation = SchedulePlan.Empty();
        var blockers = new List<ScheduleBlocker>();

        // Dựng lại phương án trong bộ nhớ và kiểm từng bước đặt — cùng bộ kiểm tra mà thuật toán
        // đã dùng, nên "hợp lệ lúc chạy" và "hợp lệ lúc áp dụng" là cùng một định nghĩa.
        foreach (var council in snapshot.Councils)
        {
            var planned = validation.AddCouncil(council.Code, council.Code);
            planned.Members.AddRange(council.Members.Select(m => new PlannedMember(m.LecturerId, m.CouncilRole)));

            blockers.AddRange(ScheduleRules.CheckComposition(data, planned.Members));
        }

        foreach (var council in snapshot.Councils)
        {
            var planned = validation.Council(council.Code)!;

            foreach (var session in council.Sessions.OrderBy(s => s.Position))
            {
                blockers.AddRange(
                    ScheduleRules.CheckPlacement(data, validation, planned, session.TimeSlotId, session.TeamId));

                validation.Place(planned.Key, session.TimeSlotId, session.TeamId);
            }
        }

        if (blockers.Count > 0)
        {
            throw SchedulingErrors.ConstraintViolated(blockers.DistinctBy(b => b.Message).ToList());
        }

        foreach (var council in snapshot.Councils)
        {
            var entity = new Council
            {
                RoundId = round.Id,
                Code = council.Code,
                ScheduleRunId = run.Id,
            };

            foreach (var member in council.Members)
            {
                entity.Members.Add(new CouncilMember
                {
                    LecturerId = member.LecturerId,
                    CouncilRole = member.CouncilRole,
                });
            }

            foreach (var slotGroup in council.Sessions.GroupBy(s => s.TimeSlotId))
            {
                var councilSlot = new CouncilSlot { TimeSlotId = slotGroup.Key };

                foreach (var session in slotGroup.OrderBy(s => s.Position))
                {
                    councilSlot.Sessions.Add(new ReviewSession
                    {
                        RoundId = round.Id,
                        TeamId = session.TeamId,
                        Position = session.Position,
                        Status = ReviewSessionStatuses.Scheduled,
                    });
                }

                entity.Slots.Add(councilSlot);
            }

            db.Councils.Add(entity);
        }

        // Một lần lưu cho cả đồ thị: EF tự sắp thứ tự insert và tự điền khoá ngoại.
        await db.SaveChangesAsync(cancellationToken);

        // BR-18 · LockAt tính SAU khi lượt đã có id và slot đã gắn — công thức đọc giờ của slot.
        await submissionLockAt.SyncForRoundAsync(round, cancellationToken);
    }

    private async Task ApplyPhase2Async(ScheduleRun run, CancellationToken cancellationToken)
    {
        var snapshot = RoomPlanSnapshot.FromJson(run.ProposedPlan)
            ?? throw SchedulingErrors.ScheduleRunNotSucceeded(run.Status);

        var councilSlots = await db.CouncilSlots
            .Where(s => s.Council.RoundId == run.RoundId)
            .ToListAsync(cancellationToken);

        var byId = councilSlots.ToDictionary(s => s.Id);

        var roomIds = snapshot.Assignments.Select(a => a.RoomId).Distinct().ToList();

        var rooms = await db.Rooms
            .Where(r => roomIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        foreach (var assignment in snapshot.Assignments)
        {
            if (!byId.TryGetValue(assignment.CouncilSlotId, out var councilSlot)) continue;

            if (!rooms.TryGetValue(assignment.RoomId, out var room)) continue;

            // Phòng bị vô hiệu hoá GIỮA lúc chạy và lúc áp dụng: bỏ qua slot đó thay vì làm đổ cả
            // lần áp dụng. BR-16 cho phép gán phòng sau, nên một slot thiếu phòng không phải lỗi.
            if (!room.IsActive) continue;

            councilSlot.RoomId = room.Id;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>
/// Đọc một lần chạy kèm số hội đồng và số lượt nó đã tạo. Dùng bởi query chi tiết và bởi command
/// áp dụng — handler không gọi handler khác (CLAUDE.md §2.1).
/// </summary>
public static class ScheduleRunReader
{
    public static async Task<ScheduleRunDto> ReadAsync(
        IApplicationDbContext db,
        int scheduleRunId,
        CancellationToken cancellationToken)
    {
        var run = await db.ScheduleRuns
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == scheduleRunId, cancellationToken)
            ?? throw new NotFoundException("lần chạy xếp lịch", scheduleRunId);

        var councilCount = await db.Councils
            .CountAsync(c => c.ScheduleRunId == scheduleRunId, cancellationToken);

        var sessionCount = await db.ReviewSessions
            .CountAsync(s => s.CouncilSlot.Council.ScheduleRunId == scheduleRunId, cancellationToken);

        // Lần chạy chưa áp dụng chưa có bản ghi nào, nên số đếm lấy từ PHƯƠNG ÁN để PM so sánh
        // được các lần chạy trước khi chọn (FR-SCH-06).
        if (!run.IsApplied && run.RunType == ScheduleRunTypes.TeamScheduling)
        {
            var snapshot = SchedulePlanSnapshot.FromJson(run.ProposedPlan);

            if (snapshot is not null)
            {
                councilCount = snapshot.Councils.Count;
                sessionCount = snapshot.SessionCount;
            }
        }

        return run.ToDto(councilCount, sessionCount);
    }
}
