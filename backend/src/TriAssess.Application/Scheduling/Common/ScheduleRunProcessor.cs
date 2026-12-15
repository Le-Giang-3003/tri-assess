using TriAssess.Application.Common.Options;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Chạy một lần xếp lịch trong HÀNG ĐỢI NỀN, cho cả hai pha — FR-SCH-05 và FR-SCH-09.
/// </summary>
/// <remarks>
/// <para>
/// Bất đồng bộ vì NFR-02 đặt trần <b>120 s</b> cho 60 nhóm / 40 giảng viên, trong khi NFR-01 đặt
/// trần p95 <b>2 s</b> cho một request ghi — hai con số đó không cùng tồn tại trong một request.
/// Endpoint trả <c>202</c>, client poll <c>GET /schedule-runs/{id}</c>
/// (<c>docs/api/README.md</c> §1.10).
/// </para>
/// <para>
/// <b>Không ném exception ra ngoài.</b> Việc nền không có ai bắt lỗi cho nó, nên mọi hỏng hóc được
/// ghi vào chính bản ghi lần chạy ở trạng thái <c>Failed</c> — nếu không, PM sẽ thấy một lần chạy
/// kẹt ở <c>Running</c> mãi mãi và không biết vì sao.
/// </para>
/// </remarks>
public sealed class ScheduleRunProcessor(
    IApplicationDbContext db,
    IDateTimeProvider clock,
    ILogger<ScheduleRunProcessor> logger,
    IOptions<SchedulingOptions> weights)
{
    public async Task ProcessAsync(int scheduleRunId, CancellationToken cancellationToken)
    {
        var run = await db.ScheduleRuns
            .FirstOrDefaultAsync(r => r.Id == scheduleRunId, cancellationToken);

        if (run is null || run.Status != ScheduleRunStatuses.Running)
        {
            // Idempotent: hàng đợi chạy lại một việc đã xong thì không được làm đổ dữ liệu đã có.
            logger.LogInformation(
                "Bỏ qua lần chạy xếp lịch {ScheduleRunId}: không tồn tại hoặc không còn Running.",
                scheduleRunId);

            return;
        }

        try
        {
            if (run.RunType == ScheduleRunTypes.TeamScheduling)
            {
                await RunPhase1Async(run, cancellationToken);
            }
            else
            {
                await RunPhase2Async(run, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lần chạy xếp lịch {ScheduleRunId} lỗi.", scheduleRunId);

            db.ChangeTracker.Clear();

            var failed = await db.ScheduleRuns.FirstAsync(r => r.Id == scheduleRunId, cancellationToken);
            failed.Status = ScheduleRunStatuses.Failed;
            failed.FinishedAt = clock.UtcNow;

            // Thông điệp nội bộ KHÔNG ra response lỗi của API, nhưng ở đây nó là nội dung mà PM
            // phải đọc để biết lần chạy hỏng vì gì — và chỉ PM đọc được bản ghi này.
            failed.Log = $"Thuật toán lỗi: {ex.Message}";

            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task RunPhase1Async(ScheduleRun run, CancellationToken cancellationToken)
    {
        var round = await db.AssessmentRounds
            .Include(r => r.CouncilRoles)
            .FirstAsync(r => r.Id == run.RoundId, cancellationToken);

        var data = await SchedulingData.LoadAsync(db, round, cancellationToken);
        var parameters = ReadParameters(run);

        // Ứng viên hội đồng = giảng viên có khai rảnh ít nhất một slot của mốc. Lọc ở đây chứ không
        // lấy mọi giảng viên: người không khai gì sẽ bị H3 loại ở từng phép thử, và để họ trong pool
        // chỉ làm thuật toán chậm hơn mà không đổi kết quả (NFR-02).
        var eligibleLecturerIds = data.LecturerAvailability.Keys.OrderBy(id => id).ToList();

        var result = Phase1Scheduler.Run(data, eligibleLecturerIds, parameters);

        run.Status = result.IsFeasible ? ScheduleRunStatuses.Succeeded : ScheduleRunStatuses.Infeasible;
        run.ObjectiveValue = result.ObjectiveValue;
        run.UnscheduledTeams = result.Unscheduled.Count;
        run.Log = result.Log;
        run.FinishedAt = clock.UtcNow;

        // Lưu phương án kể cả khi vô nghiệm: PM vẫn muốn thấy phần xếp được để biết sửa gì
        // (FR-SCH-05 — "giải thích được khi vô nghiệm").
        run.ProposedPlan = SchedulePlanSnapshot.From(result.Plan).ToJson();

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task RunPhase2Async(ScheduleRun run, CancellationToken cancellationToken)
    {
        var councilSlots = await db.CouncilSlots
            .Where(s => s.Council.RoundId == run.RoundId)
            .Select(s => new CouncilSlotToAssign(
                s.Id,
                s.CouncilId,
                s.TimeSlotId,
                s.TimeSlot.SlotNumber,
                s.TimeSlot.StartAt))
            .ToListAsync(cancellationToken);

        var rooms = await db.Rooms
            .Where(r => r.IsActive)
            .OrderBy(r => r.Code)
            .Select(r => new RoomCandidate(r.Id, r.Code, r.Building))
            .ToListAsync(cancellationToken);

        var result = Phase2RoomAssigner.Run(councilSlots, rooms, ReadParameters(run));

        run.Status = result.Feasible ? ScheduleRunStatuses.Succeeded : ScheduleRunStatuses.Infeasible;
        run.ObjectiveValue = result.ObjectiveValue;
        run.RoomChanges = result.RoomChanges;
        run.Log = result.Log;
        run.FinishedAt = clock.UtcNow;
        run.ProposedPlan = RoomPlanSnapshot.From(result.Assignments).ToJson();

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Bộ trọng số đã lưu cùng lần chạy. Hỏng JSON thì dùng mặc định thay vì làm lần chạy đổ: đó
    /// là dữ liệu của chính hệ thống, và một lần chạy có kết quả còn hữu ích hơn một lần chạy lỗi.
    /// </summary>
    private SchedulingParameters ReadParameters(ScheduleRun run)
    {
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<SchedulingParameters>(run.Parameters)
                ?? weights.Value.ToParameters();
        }
        catch (System.Text.Json.JsonException)
        {
            return weights.Value.ToParameters();
        }
    }
}

/// <summary>Dạng lưu trữ của phương án pha 2 — nội dung <c>ProposedPlan</c> của lần chạy gán phòng.</summary>
public sealed record RoomPlanSnapshot(IReadOnlyList<RoomAssignment> Assignments)
{
    public static RoomPlanSnapshot From(IReadOnlyList<RoomAssignment> assignments) => new(assignments);

    public string ToJson() => System.Text.Json.JsonSerializer.Serialize(this);

    public static RoomPlanSnapshot? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<RoomPlanSnapshot>(json);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
