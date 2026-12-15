using TriAssess.Application.Common.Options;
using Microsoft.Extensions.Options;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Scheduling.Common;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Commands;

/// <summary>
/// FR-SCH-05 · Chạy xếp lịch pha 1 — lập hội đồng đủ vai và xếp mọi nhóm vào slot + vị trí.
/// Trả <c>202 Accepted</c>; client poll <c>GET /schedule-runs/{id}</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Chạy bao nhiêu lần cũng được</b>: mỗi lần chạy là một PHƯƠNG ÁN, chưa phải lịch thật. PM so
/// sánh các phương án rồi áp dụng một (FR-SCH-06). Chỉ việc ÁP DỤNG mới bị giới hạn một lần mỗi
/// pha.
/// </para>
/// <para>
/// <b>Xếp lịch KHÔNG phụ thuộc việc nộp tài liệu</b> (FR-SCH-05 [v1.1]): mọi nhóm của mốc trừ nhóm
/// <c>Suspended</c> đều được xếp, kể cả nhóm chưa tải lên gì — lịch được công bố TRƯỚC cửa sổ nộp.
/// </para>
/// </remarks>
/// <param name="RoundId">Mốc cần xếp lịch; phải ở <c>Scheduling</c>.</param>
/// <param name="Parameters">Trọng số các mục tiêu mềm; <c>null</c> = bộ mặc định.</param>
public sealed record StartScheduleRunCommand(
    int RoundId,
    SchedulingParameters? Parameters) : IRequest<ScheduleRunDto>;

internal sealed class StartScheduleRunCommandValidator : AbstractValidator<StartScheduleRunCommand>
{
    public StartScheduleRunCommandValidator()
    {
        When(x => x.Parameters is not null, () =>
        {
            RuleFor(x => x.Parameters!.WorkloadBalanceWeight).GreaterThanOrEqualTo(0)
                .WithMessage("Trọng số không được âm.");
            RuleFor(x => x.Parameters!.SlotFillWeight).GreaterThanOrEqualTo(0)
                .WithMessage("Trọng số không được âm.");
            RuleFor(x => x.Parameters!.ConsecutiveSlotWeight).GreaterThanOrEqualTo(0)
                .WithMessage("Trọng số không được âm.");
            RuleFor(x => x.Parameters!.ReviewDaySpreadWeight).GreaterThanOrEqualTo(0)
                .WithMessage("Trọng số không được âm.");
            RuleFor(x => x.Parameters!.RoomChangeWeight).GreaterThanOrEqualTo(0)
                .WithMessage("Trọng số không được âm.");
            RuleFor(x => x.Parameters!.SameBuildingWeight).GreaterThanOrEqualTo(0)
                .WithMessage("Trọng số không được âm.");
        });
    }
}

/// <summary>
/// FR-SCH-05 · Tạo bản ghi lần chạy ở <c>Running</c> rồi đẩy thuật toán vào hàng đợi nền.
/// </summary>
/// <remarks>
/// <para>Quy tắc: ràng buộc cứng H1–H9 (SRS §5.4), áp trong <c>ScheduleRules</c>.
/// Lỗi: VALIDATION_FAILED · ROUND_NOT_SCHEDULING · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// Bản ghi được lưu TRƯỚC khi xếp hàng, cùng lý do với import (FR-ACD-02): việc nền đọc bản ghi
/// theo id, nên id phải commit xong trước khi hàng đợi được đẩy.
/// </para>
/// </remarks>
public sealed class StartScheduleRunCommandHandler(
    IApplicationDbContext db,
    IBackgroundJobQueue jobQueue,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    IOptions<SchedulingOptions> weights)
    : IRequestHandler<StartScheduleRunCommand, ScheduleRunDto>
{
    public async Task<ScheduleRunDto> Handle(
        StartScheduleRunCommand request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        if (round.Status != RoundStatuses.Scheduling)
        {
            throw SchedulingErrors.RoundNotScheduling(round.Status);
        }

        var run = new ScheduleRun
        {
            RoundId = round.Id,
            RunType = ScheduleRunTypes.TeamScheduling,
            Algorithm = ScheduleAlgorithms.Greedy,
            Parameters = (request.Parameters ?? weights.Value.ToParameters()).ToJson(),
            Status = ScheduleRunStatuses.Running,
            TriggeredByUserId = currentUser.RequireUserId(),
            StartedAt = clock.UtcNow,
        };

        db.ScheduleRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);

        var runId = run.Id;

        await jobQueue.EnqueueAsync(
            $"schedule-run-{runId}",
            (services, ct) => services.GetRequiredService<ScheduleRunProcessor>().ProcessAsync(runId, ct));

        return run.ToDto(councilCount: 0, sessionCount: 0);
    }
}

/// <summary>
/// FR-SCH-09 · Chạy gán phòng pha 2. Trả <c>202 Accepted</c> như pha 1.
/// </summary>
/// <remarks>
/// Cần pha 1 ĐÃ ÁP DỤNG (hoặc lịch lập tay) vì pha 2 gán phòng cho các council slot đã có — không
/// có council slot thì không có gì để gán. Đây là ràng buộc thứ tự duy nhất giữa hai pha; ngoài nó
/// ra chúng độc lập (BR-16).
/// </remarks>
public sealed record StartRoomAssignmentRunCommand(
    int RoundId,
    SchedulingParameters? Parameters) : IRequest<ScheduleRunDto>;

/// <summary>FR-SCH-09 · Tạo lần chạy pha 2 rồi đẩy vào hàng đợi nền.</summary>
/// <remarks>
/// <para>Quy tắc: BR-16 (phòng thêm được sau khi đã xếp lịch).
/// Lỗi: SCHEDULE_PHASE1_NOT_APPLIED · NOT_FOUND · FORBIDDEN_ROLE.</para>
/// <para>
/// <b>Không</b> yêu cầu mốc ở <c>Scheduling</c>: BR-16 cho phép gán phòng sau khi lịch đã công bố,
/// tức khi mốc đã sang <c>Submission</c>. Chỉ chặn khi mốc đã <c>Closed</c> — lúc đó mọi thứ chỉ đọc.
/// </para>
/// </remarks>
public sealed class StartRoomAssignmentRunCommandHandler(
    IApplicationDbContext db,
    IBackgroundJobQueue jobQueue,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    IOptions<SchedulingOptions> weights)
    : IRequestHandler<StartRoomAssignmentRunCommand, ScheduleRunDto>
{
    public async Task<ScheduleRunDto> Handle(
        StartRoomAssignmentRunCommand request,
        CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new NotFoundException("mốc đánh giá", request.RoundId);

        if (round.Status == RoundStatuses.Closed) throw AcademicErrors.RoundClosed();

        if (!await db.CouncilSlots.AnyAsync(s => s.Council.RoundId == round.Id, cancellationToken))
        {
            throw SchedulingErrors.SchedulePhase1NotApplied();
        }

        var run = new ScheduleRun
        {
            RoundId = round.Id,
            RunType = ScheduleRunTypes.RoomAssignment,
            Algorithm = ScheduleAlgorithms.Greedy,
            Parameters = (request.Parameters ?? weights.Value.ToParameters()).ToJson(),
            Status = ScheduleRunStatuses.Running,
            TriggeredByUserId = currentUser.RequireUserId(),
            StartedAt = clock.UtcNow,
        };

        db.ScheduleRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);

        var runId = run.Id;

        await jobQueue.EnqueueAsync(
            $"room-assignment-run-{runId}",
            (services, ct) => services.GetRequiredService<ScheduleRunProcessor>().ProcessAsync(runId, ct));

        return run.ToDto(councilCount: 0, sessionCount: 0);
    }
}
