using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Commands;

/// <summary>
/// FR-SCH-07 · Lập một hội đồng và xếp nhóm THỦ CÔNG — <c>docs/api/sch.md</c>.
/// </summary>
/// <remarks>
/// <b>Dùng chung bộ kiểm tra với FR-SCH-05</b> (<see cref="ScheduleRules"/>) — đó là tiêu chí chấp
/// nhận của FR-SCH-07. Lập tay không phải đường tránh ràng buộc cứng: nó chỉ là đường khác để đến
/// cùng một kết quả, nên H1–H9 áp nguyên vẹn.
/// </remarks>
/// <param name="RoundId">Mốc nhận hội đồng; phải ở <c>Scheduling</c> hoặc muộn hơn, chưa <c>Closed</c>.</param>
/// <param name="Code">Mã hội đồng; <c>null</c> = hệ thống sinh theo thứ tự mốc.</param>
/// <param name="Members">Thành viên; số người mỗi vai phải khớp <c>RoundCouncilRoles</c> (H9).</param>
/// <param name="Assignments">Nhóm được xếp vào từng slot; rỗng = lập hội đồng trước, xếp nhóm sau.</param>
public sealed record CreateCouncilCommand(
    int RoundId,
    string? Code,
    IReadOnlyList<CouncilMemberInput> Members,
    IReadOnlyList<SlotAssignmentInput> Assignments) : IRequest<CouncilDto>;

/// <summary>Một thành viên hội đồng được khai bằng tay.</summary>
/// <param name="LecturerId"><c>Lecturers.UserId</c>.</param>
/// <param name="CouncilRole"><c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c>.</param>
public sealed record CouncilMemberInput(int LecturerId, string CouncilRole);

/// <summary>Các nhóm được xếp vào một slot của hội đồng.</summary>
/// <param name="TimeSlotId">Slot của chính mốc đó.</param>
/// <param name="TeamIds">Thứ tự trong danh sách LÀ vị trí trong slot (BR-11).</param>
public sealed record SlotAssignmentInput(int TimeSlotId, IReadOnlyList<int> TeamIds);

internal sealed class CreateCouncilCommandValidator : AbstractValidator<CreateCouncilCommand>
{
    public CreateCouncilCommandValidator()
    {
        RuleFor(x => x.Code)
            .MaximumLength(20).WithMessage("Mã hội đồng tối đa 20 ký tự.")
            .When(x => x.Code is not null);

        RuleFor(x => x.Members)
            .NotEmpty().WithMessage("Hội đồng phải có thành viên.");

        RuleFor(x => x.Members)
            .Must(m => m.Select(x => x.LecturerId).Distinct().Count() == m.Count)
            .When(x => x.Members is { Count: > 0 })
            .WithMessage("Một giảng viên chỉ giữ một vai trong một hội đồng.");

        RuleForEach(x => x.Members).ChildRules(member =>
        {
            member.RuleFor(m => m.LecturerId).GreaterThan(0).WithMessage("`lecturerId` phải > 0.");

            member.RuleFor(m => m.CouncilRole)
                .Must(CouncilRoles.IsValid)
                .WithMessage($"`councilRole` phải là một trong: {string.Join(", ", CouncilRoles.All)}.");
        });

        RuleForEach(x => x.Assignments).ChildRules(assignment =>
        {
            assignment.RuleFor(a => a.TimeSlotId).GreaterThan(0).WithMessage("`timeSlotId` phải > 0.");

            assignment.RuleFor(a => a.TeamIds)
                .NotEmpty().WithMessage("Mỗi slot phải có ít nhất một nhóm — bỏ slot đó nếu chưa xếp ai.")
                .Must(ids => ids.Distinct().Count() == ids.Count)
                .WithMessage("Một nhóm chỉ xuất hiện một lần trong một slot.");
        });

        RuleFor(x => x.Assignments)
            .Must(a => a.Select(x => x.TimeSlotId).Distinct().Count() == a.Count)
            .When(x => x.Assignments is { Count: > 0 })
            .WithMessage("Mỗi slot chỉ được khai một lần; nhiều nhóm thì gửi trong `teamIds`.");

        RuleFor(x => x.Assignments)
            .Must(a => a.SelectMany(x => x.TeamIds).Distinct().Count() == a.Sum(x => x.TeamIds.Count))
            .When(x => x.Assignments is { Count: > 0 })
            .WithMessage("Một nhóm chỉ được xếp một lần (ràng buộc cứng H1).");
    }
}

/// <summary>
/// FR-SCH-07 · Tạo hội đồng và các lượt review của nó, sau khi qua bộ kiểm tra dùng chung.
/// </summary>
/// <remarks>
/// <para>Quy tắc: H1–H9 · BR-02 · BR-09 · BR-11 · BR-12 · BR-18 (tính <c>LockAt</c>).
/// Lỗi: VALIDATION_FAILED · COUNCIL_CODE_TAKEN · SCHEDULE_CONSTRAINT_VIOLATED ·
/// TIME_SLOT_NOT_IN_ROUND · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Thứ tự: kiểm thành phần (H9, H6) → kiểm từng bước đặt nhóm (H1–H8) → ghi. Không ghi một phần
/// rồi kiểm phần sau: một hội đồng đủ vai nhưng không xếp được nhóm nào vẫn là bản ghi hợp lệ, còn
/// một hội đồng thiếu vai thì không.
/// </para>
/// </remarks>
public sealed class CreateCouncilCommandHandler(
    IApplicationDbContext db,
    SubmissionLockAt submissionLockAt)
    : IRequestHandler<CreateCouncilCommand, CouncilDto>
{
    public async Task<CouncilDto> Handle(CreateCouncilCommand request, CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .Include(r => r.CouncilRoles)
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        if (round.Status == RoundStatuses.Closed) throw AcademicErrors.RoundClosed();

        var code = request.Code?.Trim();

        if (!string.IsNullOrEmpty(code)
            && await db.Councils.AnyAsync(c => c.RoundId == round.Id && c.Code == code, cancellationToken))
        {
            throw SchedulingErrors.CouncilCodeTaken(code);
        }

        code ??= await NextCouncilCodeAsync(db, round, cancellationToken);

        var timeSlotIds = request.Assignments.Select(a => a.TimeSlotId).ToList();

        await ReplaceMyAvailabilityCommandHandler.EnsureSlotsBelongToRoundAsync(
            db, round.Id, timeSlotIds, cancellationToken);

        var data = await SchedulingData.LoadAsync(db, round, cancellationToken);
        var plan = await SchedulePlan.LoadAsync(db, round.Id, cancellationToken);

        var planned = plan.AddCouncil($"manual:{code}", code);
        planned.Members.AddRange(request.Members.Select(m => new PlannedMember(m.LecturerId, m.CouncilRole)));

        var blockers = new List<ScheduleBlocker>();
        blockers.AddRange(ScheduleRules.CheckComposition(data, planned.Members));

        foreach (var assignment in request.Assignments)
        {
            foreach (var teamId in assignment.TeamIds)
            {
                blockers.AddRange(ScheduleRules.CheckPlacement(
                    data, plan, planned, assignment.TimeSlotId, teamId));

                plan.Place(planned.Key, assignment.TimeSlotId, teamId);
            }
        }

        if (blockers.Count > 0)
        {
            throw SchedulingErrors.ConstraintViolated(blockers.DistinctBy(b => b.Message).ToList());
        }

        var council = new Council { RoundId = round.Id, Code = code, ScheduleRunId = null };

        foreach (var member in request.Members)
        {
            council.Members.Add(new CouncilMember
            {
                LecturerId = member.LecturerId,
                CouncilRole = member.CouncilRole,
            });
        }

        foreach (var assignment in request.Assignments)
        {
            var councilSlot = new CouncilSlot { TimeSlotId = assignment.TimeSlotId };
            byte position = 1;

            foreach (var teamId in assignment.TeamIds)
            {
                councilSlot.Sessions.Add(new ReviewSession
                {
                    RoundId = round.Id,
                    TeamId = teamId,
                    Position = position++,
                    Status = ReviewSessionStatuses.Scheduled,
                });
            }

            council.Slots.Add(councilSlot);
        }

        db.Councils.Add(council);
        await db.SaveChangesAsync(cancellationToken);

        await submissionLockAt.SyncForRoundAsync(round, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var councils = await SchedulingProjections.LoadCouncilsAsync(
            db, round.Id, cancellationToken, council.Id);

        return councils[0];
    }

    /// <summary>
    /// Mã hội đồng kế tiếp của mốc. Đếm hội đồng hiện có rồi cộng một; trùng thì đi tiếp — rẻ hơn
    /// và an toàn hơn so với tin vào số đếm, vì một hội đồng đã bị xoá sẽ làm số đếm lệch.
    /// </summary>
    internal static async Task<string> NextCouncilCodeAsync(
        IApplicationDbContext db,
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        var taken = await db.Councils
            .Where(c => c.RoundId == round.Id)
            .Select(c => c.Code)
            .ToListAsync(cancellationToken);

        var existing = taken.ToHashSet();

        for (var i = 1; i <= existing.Count + 1; i++)
        {
            var candidate = CouncilCode.For(round, i);
            if (!existing.Contains(candidate)) return candidate;
        }

        return CouncilCode.For(round, existing.Count + 1);
    }
}

/// <summary>
/// FR-SCH-07 · Sửa mã hội đồng, hoặc thay CẢ tập thành viên khi hội đồng CHƯA có lượt review nào.
/// </summary>
/// <remarks>
/// <b>Thay thành viên của hội đồng ĐÃ CÓ lượt thì dùng FR-SCH-13</b>
/// (<see cref="ReplaceCouncilMemberCommand"/>), không dùng endpoint này: FR-SCH-13 bắt buộc có lý
/// do, thông báo cho người cũ và người mới, và ghi <c>AuditLogs</c> — thay cả tập một cách im lặng
/// sẽ bỏ qua cả ba việc đó.
/// </remarks>
public sealed record UpdateCouncilCommand(
    int CouncilId,
    string? Code,
    IReadOnlyList<CouncilMemberInput>? Members) : IRequest<CouncilDto>;

internal sealed class UpdateCouncilCommandValidator : AbstractValidator<UpdateCouncilCommand>
{
    public UpdateCouncilCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Mã hội đồng không được rỗng.")
            .MaximumLength(20).WithMessage("Mã hội đồng tối đa 20 ký tự.")
            .When(x => x.Code is not null);

        When(x => x.Members is not null, () =>
        {
            RuleFor(x => x.Members!)
                .NotEmpty().WithMessage("Hội đồng phải có thành viên.")
                .Must(m => m.Select(x => x.LecturerId).Distinct().Count() == m.Count)
                .WithMessage("Một giảng viên chỉ giữ một vai trong một hội đồng.");

            RuleForEach(x => x.Members!).ChildRules(member =>
            {
                member.RuleFor(m => m.LecturerId).GreaterThan(0).WithMessage("`lecturerId` phải > 0.");

                member.RuleFor(m => m.CouncilRole)
                    .Must(CouncilRoles.IsValid)
                    .WithMessage($"`councilRole` phải là một trong: {string.Join(", ", CouncilRoles.All)}.");
            });
        });
    }
}

/// <summary>FR-SCH-07 · Sửa một hội đồng chưa bắt đầu làm việc.</summary>
/// <remarks>
/// Lỗi: VALIDATION_FAILED · COUNCIL_CODE_TAKEN · COUNCIL_HAS_SESSIONS ·
/// SCHEDULE_CONSTRAINT_VIOLATED · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.
/// </remarks>
public sealed class UpdateCouncilCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateCouncilCommand, CouncilDto>
{
    public async Task<CouncilDto> Handle(UpdateCouncilCommand request, CancellationToken cancellationToken)
    {
        var council = await db.Councils
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Id == request.CouncilId, cancellationToken)
            ?? throw new NotFoundException("hội đồng", request.CouncilId);

        var round = await db.AssessmentRounds
            .Include(r => r.CouncilRoles)
            .FirstAsync(r => r.Id == council.RoundId, cancellationToken);

        if (round.Status == RoundStatuses.Closed) throw AcademicErrors.RoundClosed();

        if (request.Code is not null)
        {
            var code = request.Code.Trim();

            if (code != council.Code && await db.Councils.AnyAsync(
                    c => c.RoundId == council.RoundId && c.Code == code, cancellationToken))
            {
                throw SchedulingErrors.CouncilCodeTaken(code);
            }

            council.Code = code;
        }

        if (request.Members is not null)
        {
            var sessionCount = await db.ReviewSessions
                .CountAsync(s => s.CouncilSlot.CouncilId == council.Id, cancellationToken);

            if (sessionCount > 0) throw SchedulingErrors.CouncilHasSessions(sessionCount);

            var data = await SchedulingData.LoadAsync(db, round, cancellationToken);

            var members = request.Members
                .Select(m => new PlannedMember(m.LecturerId, m.CouncilRole))
                .ToList();

            var blockers = ScheduleRules.CheckComposition(data, members);

            if (blockers.Count > 0) throw SchedulingErrors.ConstraintViolated(blockers);

            db.CouncilMembers.RemoveRange(council.Members.ToList());

            foreach (var member in members)
            {
                db.CouncilMembers.Add(new CouncilMember
                {
                    CouncilId = council.Id,
                    LecturerId = member.LecturerId,
                    CouncilRole = member.CouncilRole,
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        var councils = await SchedulingProjections.LoadCouncilsAsync(
            db, council.RoundId, cancellationToken, council.Id);

        return councils[0];
    }
}

/// <summary>
/// FR-SCH-07 · Xoá một hội đồng CHƯA có lượt review nào.
/// </summary>
/// <remarks>
/// Hội đồng là bản ghi phân công, không phải dữ liệu đánh giá, nên nó xoá cứng được — nhưng CHỈ
/// khi chưa có lượt nào treo vào: một lượt review mang quan sát, biên bản và quyết định, và
/// Database Design §0 cấm xoá cứng dữ liệu đánh giá. Hội đồng đã có lượt thì chuyển hoặc huỷ các
/// lượt đó trước (FR-SCH-12).
/// </remarks>
public sealed record DeleteCouncilCommand(int CouncilId) : IRequest<Unit>;

/// <summary>FR-SCH-07 · Xoá một hội đồng rỗng.</summary>
/// <remarks>Lỗi: COUNCIL_HAS_SESSIONS · ROUND_CLOSED · NOT_FOUND · FORBIDDEN_ROLE.</remarks>
public sealed class DeleteCouncilCommandHandler(IApplicationDbContext db)
    : IRequestHandler<DeleteCouncilCommand, Unit>
{
    public async Task<Unit> Handle(DeleteCouncilCommand request, CancellationToken cancellationToken)
    {
        var council = await db.Councils
            .FirstOrDefaultAsync(c => c.Id == request.CouncilId, cancellationToken)
            ?? throw new NotFoundException("hội đồng", request.CouncilId);

        var roundStatus = await db.AssessmentRounds
            .Where(r => r.Id == council.RoundId)
            .Select(r => r.Status)
            .FirstAsync(cancellationToken);

        if (roundStatus == RoundStatuses.Closed) throw AcademicErrors.RoundClosed();

        var sessionCount = await db.ReviewSessions
            .CountAsync(s => s.CouncilSlot.CouncilId == council.Id, cancellationToken);

        if (sessionCount > 0) throw SchedulingErrors.CouncilHasSessions(sessionCount);

        db.Councils.Remove(council);
        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
