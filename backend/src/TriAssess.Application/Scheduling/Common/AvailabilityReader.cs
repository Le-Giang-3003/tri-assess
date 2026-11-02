using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Academic;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Dựng bảng chọn lịch rảnh của một mốc — cho giảng viên (FR-SCH-03) và cho nhóm (FR-SCH-04).
/// </summary>
/// <remarks>
/// Là một service dùng chung chứ không phải một handler, vì cả query ĐỌC và command GHI đều cần
/// nó: command trả về trạng thái sau khi lưu, và handler KHÔNG được gọi handler khác
/// (CLAUDE.md §2.1).
/// </remarks>
public sealed class AvailabilityReader(IApplicationDbContext db, IDateTimeProvider clock)
{
    public async Task<LecturerAvailabilityDto> ReadForLecturerAsync(
        AssessmentRound round,
        int lecturerId,
        CancellationToken cancellationToken)
    {
        var slots = await LoadSlotsAsync(round.Id, cancellationToken);

        var selected = await db.LecturerAvailabilities
            .Where(a => a.LecturerId == lecturerId && a.TimeSlot.RoundId == round.Id)
            .Select(a => a.TimeSlotId)
            .ToListAsync(cancellationToken);

        var selectedSet = selected.ToHashSet();

        return new LecturerAvailabilityDto
        {
            RoundId = round.Id,
            RoundName = round.Name,
            RoundStatus = round.Status,
            Deadline = round.SlotRegistrationDeadline,
            IsOpen = IsOpen(round),
            SelectedCount = selectedSet.Count,
            Slots = Mark(slots, selectedSet),
        };
    }

    public async Task<TeamAvailabilityDto> ReadForTeamAsync(
        AssessmentRound round,
        int teamId,
        CancellationToken cancellationToken)
    {
        var team = await db.Teams
            .Where(t => t.Id == teamId)
            .Select(t => new { t.ProjectCode })
            .FirstAsync(cancellationToken);

        var slots = await LoadSlotsAsync(round.Id, cancellationToken);

        var selected = await db.TeamAvailabilities
            .Where(a => a.TeamId == teamId && a.TimeSlot.RoundId == round.Id)
            .Select(a => new { a.TimeSlotId, a.RegisteredByStudentId, a.CreatedAt })
            .ToListAsync(cancellationToken);

        var selectedSet = selected.Select(s => s.TimeSlotId).ToHashSet();

        return new TeamAvailabilityDto
        {
            RoundId = round.Id,
            RoundName = round.Name,
            RoundStatus = round.Status,
            TeamId = teamId,
            ProjectCode = team.ProjectCode,
            Deadline = round.SlotRegistrationDeadline,
            IsOpen = IsOpen(round),
            RequiredSlotCount = round.RequiredTeamSlots,
            SelectedCount = selectedSet.Count,
            RegisteredByStudentId = selected.Count > 0 ? selected[0].RegisteredByStudentId : null,
            RegisteredAt = selected.Count > 0 ? selected.Max(s => s.CreatedAt) : null,
            Slots = Mark(slots, selectedSet),
        };
    }

    private Task<List<TimeSlotDto>> LoadSlotsAsync(int roundId, CancellationToken cancellationToken) =>
        db.TimeSlots
            .Where(s => s.RoundId == roundId)
            .OrderBy(s => s.StartAt)
            .Select(s => new TimeSlotDto
            {
                Id = s.Id,
                SlotNumber = s.SlotNumber,
                StartAt = s.StartAt,
                EndAt = s.EndAt,
            })
            .ToListAsync(cancellationToken);

    private static IReadOnlyList<SlotAvailabilityDto> Mark(
        IReadOnlyList<TimeSlotDto> slots,
        IReadOnlySet<int> selected) =>
        slots
            .Select(s => new SlotAvailabilityDto
            {
                TimeSlotId = s.Id,
                SlotNumber = s.SlotNumber,
                StartAt = s.StartAt,
                EndAt = s.EndAt,
                IsAvailable = selected.Contains(s.Id),
            })
            .ToList();

    private bool IsOpen(AssessmentRound round) =>
        round.Status == RoundStatuses.SlotRegistration
        && (round.SlotRegistrationDeadline is null || clock.UtcNow <= round.SlotRegistrationDeadline);
}
