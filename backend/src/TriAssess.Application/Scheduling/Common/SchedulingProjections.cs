using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Map dữ liệu SCH sang DTO. Ở một chỗ vì nhiều query trả cùng những hình dạng này, và vì giờ của
/// một lượt là một PHÉP TÍNH (BR-11) chứ không phải một cột — tính ở hai nơi là lệch ở hai nơi.
/// </summary>
public static class SchedulingProjections
{
    public static SlotTemplateDto ToDto(this DailySlotTemplate template) => new()
    {
        SlotNumber = template.SlotNumber,
        StartTime = template.StartTime.ToString("HH\\:mm"),
        EndTime = template.EndTime.ToString("HH\\:mm"),
        IsActive = template.IsActive,
    };

    public static TimeSlotDto ToDto(this TimeSlot slot) => new()
    {
        Id = slot.Id,
        SlotNumber = slot.SlotNumber,
        StartAt = slot.StartAt,
        EndAt = slot.EndAt,
    };

    public static RoomDto ToDto(this Room room) => new()
    {
        Id = room.Id,
        Code = room.Code,
        Building = room.Building,
        IsActive = room.IsActive,
    };

    public static ScheduleRunDto ToDto(this ScheduleRun run, int councilCount, int sessionCount) => new()
    {
        Id = run.Id,
        RoundId = run.RoundId,
        RunType = run.RunType,
        Algorithm = run.Algorithm,
        Status = run.Status,
        ObjectiveValue = run.ObjectiveValue,
        UnscheduledTeams = run.UnscheduledTeams,
        RoomChanges = run.RoomChanges,
        Log = run.Log,
        IsApplied = run.IsApplied,
        AppliedAt = run.AppliedAt,
        TriggeredByUserId = run.TriggeredByUserId,
        StartedAt = run.StartedAt,
        FinishedAt = run.FinishedAt,
        CouncilCount = councilCount,
        SessionCount = sessionCount,
    };

    /// <summary>
    /// Các hội đồng của một mốc, kèm thành viên, slot, phòng và lượt review.
    /// </summary>
    /// <remarks>
    /// Một truy vấn phẳng rồi gộp trong bộ nhớ, không dùng <c>Include</c> lồng ba tầng: hội
    /// đồng → slot → lượt là hai quan hệ một-nhiều nối tiếp, nên <c>Include</c> sẽ nhân dòng và
    /// kéo mỗi hội đồng về nhiều lần.
    /// </remarks>
    public static async Task<IReadOnlyList<CouncilDto>> LoadCouncilsAsync(
        IApplicationDbContext db,
        int roundId,
        CancellationToken cancellationToken,
        int? councilId = null)
    {
        var teamsPerSlot = await db.AssessmentRounds
            .Where(r => r.Id == roundId)
            .Select(r => r.TeamsPerCouncilSlot)
            .FirstOrDefaultAsync(cancellationToken);

        var councils = await db.Councils
            .Where(c => c.RoundId == roundId && (councilId == null || c.Id == councilId))
            .OrderBy(c => c.Code)
            .Select(c => new { c.Id, c.RoundId, c.Code, c.ScheduleRunId })
            .ToListAsync(cancellationToken);

        if (councils.Count == 0) return [];

        var councilIds = councils.Select(c => c.Id).ToList();

        var members = await db.CouncilMembers
            .Where(m => councilIds.Contains(m.CouncilId))
            .OrderBy(m => m.CouncilRole)
            .ThenBy(m => m.Lecturer.LecturerCode)
            .Select(m => new
            {
                m.CouncilId,
                Dto = new CouncilMemberDto
                {
                    LecturerId = m.LecturerId,
                    LecturerCode = m.Lecturer.LecturerCode,
                    FullName = m.Lecturer.User.FullName,
                    CouncilRole = m.CouncilRole,
                },
            })
            .ToListAsync(cancellationToken);

        var slots = await db.CouncilSlots
            .Where(s => councilIds.Contains(s.CouncilId))
            .OrderBy(s => s.TimeSlot.StartAt)
            .Select(s => new
            {
                s.Id,
                s.CouncilId,
                s.TimeSlotId,
                s.TimeSlot.SlotNumber,
                s.TimeSlot.StartAt,
                s.TimeSlot.EndAt,
                s.RoomId,
                RoomCode = s.Room != null ? s.Room.Code : null,
                Building = s.Room != null ? s.Room.Building : null,
                s.MeetingUrl,
            })
            .ToListAsync(cancellationToken);

        var sessions = await db.ReviewSessions
            .Where(s => councilIds.Contains(s.CouncilSlot.CouncilId))
            .OrderBy(s => s.Position)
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
            .ToListAsync(cancellationToken);

        var sessionsBySlot = sessions
            .GroupBy(s => s.CouncilSlotId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ReviewSessionDto>)g
                .Select(s => BuildSessionDto(
                    s.Id, s.RoundId, s.CouncilSlotId, s.TeamId, s.ProjectCode, s.Position,
                    s.Status, s.JudgmentLockedAt, s.CancellationReason,
                    s.SlotStartAt, s.SlotEndAt, teamsPerSlot))
                .ToList());

        var slotsByCouncil = slots
            .GroupBy(s => s.CouncilId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<CouncilSlotDto>)g
                .Select(s => new CouncilSlotDto
                {
                    Id = s.Id,
                    TimeSlotId = s.TimeSlotId,
                    SlotNumber = s.SlotNumber,
                    StartAt = s.StartAt,
                    EndAt = s.EndAt,
                    RoomId = s.RoomId,
                    RoomCode = s.RoomCode,
                    Building = s.Building,
                    MeetingUrl = s.MeetingUrl,
                    Sessions = sessionsBySlot.TryGetValue(s.Id, out var list) ? list : [],
                })
                .ToList());

        var membersByCouncil = members
            .GroupBy(m => m.CouncilId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<CouncilMemberDto>)g.Select(m => m.Dto).ToList());

        return councils
            .Select(c => new CouncilDto
            {
                Id = c.Id,
                RoundId = c.RoundId,
                Code = c.Code,
                ScheduleRunId = c.ScheduleRunId,
                Members = membersByCouncil.TryGetValue(c.Id, out var m) ? m : [],
                Slots = slotsByCouncil.TryGetValue(c.Id, out var s) ? s : [],
            })
            .ToList();
    }

    /// <summary>
    /// Dựng DTO của một lượt, kèm giờ bắt đầu và kết thúc TÍNH RA từ slot và vị trí (BR-11).
    /// </summary>
    public static ReviewSessionDto BuildSessionDto(
        int id,
        int roundId,
        int councilSlotId,
        int teamId,
        string projectCode,
        byte position,
        string status,
        DateTime? judgmentLockedAt,
        string? cancellationReason,
        DateTime slotStartAt,
        DateTime slotEndAt,
        int teamsPerCouncilSlot)
    {
        var duration = slotEndAt - slotStartAt;

        var startAt = ReviewScheduleMath.SessionStartAt(
            slotStartAt, duration, position, teamsPerCouncilSlot);

        return new ReviewSessionDto
        {
            Id = id,
            RoundId = roundId,
            TeamId = teamId,
            ProjectCode = projectCode,
            CouncilSlotId = councilSlotId,
            Position = position,
            StartAt = startAt,
            EndAt = startAt + ReviewScheduleMath.SessionDuration(duration, teamsPerCouncilSlot),
            Status = status,
            JudgmentLockedAt = judgmentLockedAt,
            CancellationReason = cancellationReason,
        };
    }
}
