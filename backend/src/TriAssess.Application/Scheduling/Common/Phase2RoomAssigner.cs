using System.Text;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Pha 2 của FR-SCH-09: gán phòng cho các council slot đã có.
/// </summary>
/// <remarks>
/// <para>
/// Tách khỏi pha 1 vì <b>BR-16</b>: phòng thường được cấp SAU khi lịch người đã chốt, nên hai pha
/// không được ràng nhau. Hệ quả thực tế: lịch công bố được khi chưa có phòng nào (FR-SCH-10), và
/// chạy lại pha 2 không làm đổi một dòng nào của pha 1.
/// </para>
/// <para>
/// Mục tiêu mềm: một hội đồng giữ NGUYÊN một phòng qua các slot của nó, và nếu phải đổi thì đổi
/// trong cùng toà nhà. Số lần đổi được báo lại ở <c>ScheduleRuns.RoomChanges</c> — đó là số đo mà
/// tiêu chí chấp nhận của FR-SCH-09 yêu cầu.
/// </para>
/// </remarks>
public static class Phase2RoomAssigner
{
    public static Phase2Result Run(
        IReadOnlyList<CouncilSlotToAssign> councilSlots,
        IReadOnlyList<RoomCandidate> rooms,
        SchedulingParameters parameters)
    {
        var log = new StringBuilder();

        if (rooms.Count == 0)
        {
            log.AppendLine(
                "Không có phòng nào đang hoạt động. Thêm phòng rồi chạy lại — lịch vẫn công bố được "
                + "khi chưa gán phòng (BR-16).");

            return new Phase2Result([], 0, log.ToString(), 0m, Feasible: false);
        }

        // (timeSlotId, roomId) đã bị chiếm — một phòng một hội đồng mỗi slot.
        var occupied = new HashSet<(int TimeSlotId, int RoomId)>();
        var assignments = new List<RoomAssignment>();
        var roomChanges = 0;

        // Hội đồng nhiều slot trước: nó khó giữ được một phòng duy nhất nhất, nên nó được chọn
        // phòng trước khi các hội đồng một-slot lấp hết chỗ.
        var byCouncil = councilSlots
            .GroupBy(s => s.CouncilId)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key);

        foreach (var council in byCouncil)
        {
            var slots = council.OrderBy(s => s.SlotNumber).ThenBy(s => s.StartAt).ToList();
            var home = PickHomeRoom(slots, rooms, occupied);

            string? previousBuilding = null;
            int? previousRoomId = null;

            foreach (var slot in slots)
            {
                var room = ChooseRoom(slot, home, previousBuilding, rooms, occupied, parameters);

                if (room is null)
                {
                    log.AppendLine(
                        $"Council slot #{slot.CouncilSlotId} (slot {slot.SlotNumber}, "
                        + $"{slot.StartAt:yyyy-MM-dd HH:mm} UTC): hết phòng trống.");

                    continue;
                }

                occupied.Add((slot.TimeSlotId, room.Id));
                assignments.Add(new RoomAssignment(slot.CouncilSlotId, room.Id));

                if (previousRoomId is not null && previousRoomId != room.Id) roomChanges++;

                previousRoomId = room.Id;
                previousBuilding = room.Building;
            }
        }

        var objective = parameters.RoomChangeWeight * roomChanges
            + parameters.SameBuildingWeight * CrossBuildingMoves(councilSlots, assignments, rooms);

        var unassigned = councilSlots.Count - assignments.Count;

        log.AppendLine(
            $"Đã gán phòng cho {assignments.Count}/{councilSlots.Count} council slot, "
            + $"{roomChanges} lần đổi phòng.");

        return new Phase2Result(assignments, roomChanges, log.ToString(), objective, unassigned == 0);
    }

    /// <summary>
    /// Phòng "nhà" của một hội đồng: phòng còn trống ở NHIỀU slot nhất của hội đồng đó. Giữ được
    /// phòng nhà ở mọi slot thì số lần đổi phòng của hội đồng đó bằng 0.
    /// </summary>
    private static RoomCandidate? PickHomeRoom(
        IReadOnlyList<CouncilSlotToAssign> slots,
        IReadOnlyList<RoomCandidate> rooms,
        IReadOnlySet<(int TimeSlotId, int RoomId)> occupied) =>
        rooms
            .Select(room => (room, free: slots.Count(s => !occupied.Contains((s.TimeSlotId, room.Id)))))
            .OrderByDescending(x => x.free)
            .ThenBy(x => x.room.Code)
            .Select(x => x.room)
            .FirstOrDefault();

    /// <summary>
    /// Phòng cho một slot: phòng nhà nếu còn trống; nếu không thì phòng trống CÙNG TOÀ NHÀ với slot
    /// trước; nếu không nữa thì phòng trống bất kỳ.
    /// </summary>
    private static RoomCandidate? ChooseRoom(
        CouncilSlotToAssign slot,
        RoomCandidate? home,
        string? previousBuilding,
        IReadOnlyList<RoomCandidate> rooms,
        IReadOnlySet<(int TimeSlotId, int RoomId)> occupied,
        SchedulingParameters parameters)
    {
        bool IsFree(RoomCandidate r) => !occupied.Contains((slot.TimeSlotId, r.Id));

        if (home is not null && IsFree(home)) return home;

        return rooms
            .Where(IsFree)
            .OrderByDescending(r => previousBuilding is not null && r.Building == previousBuilding)
            .ThenBy(r => r.Code)
            .FirstOrDefault();
    }

    /// <summary>Số lần một hội đồng phải đi sang toà nhà khác giữa hai slot liên tiếp.</summary>
    private static decimal CrossBuildingMoves(
        IReadOnlyList<CouncilSlotToAssign> councilSlots,
        IReadOnlyList<RoomAssignment> assignments,
        IReadOnlyList<RoomCandidate> rooms)
    {
        var roomById = rooms.ToDictionary(r => r.Id);
        var assignedRoom = assignments.ToDictionary(a => a.CouncilSlotId, a => a.RoomId);
        decimal moves = 0;

        foreach (var council in councilSlots.GroupBy(s => s.CouncilId))
        {
            var ordered = council
                .OrderBy(s => s.StartAt)
                .Select(s => assignedRoom.TryGetValue(s.CouncilSlotId, out var id)
                    ? roomById[id].Building
                    : null)
                .ToList();

            for (var i = 1; i < ordered.Count; i++)
            {
                if (ordered[i] is not null && ordered[i - 1] is not null && ordered[i] != ordered[i - 1])
                {
                    moves++;
                }
            }
        }

        return moves;
    }
}

/// <summary>Một council slot cần phòng — đầu vào của pha 2.</summary>
public sealed record CouncilSlotToAssign(
    int CouncilSlotId,
    int CouncilId,
    int TimeSlotId,
    byte SlotNumber,
    DateTime StartAt);

/// <summary>Một phòng ứng viên. <see cref="Building"/> dùng cho mục tiêu mềm "cùng toà nhà".</summary>
public sealed record RoomCandidate(int Id, string Code, string? Building);

/// <summary>Phòng được gán cho một council slot.</summary>
public sealed record RoomAssignment(int CouncilSlotId, int RoomId);

/// <summary>Kết quả một lần chạy pha 2.</summary>
/// <param name="Feasible">
/// <c>false</c> khi còn council slot không có phòng. Lần chạy ra <c>Infeasible</c>, nhưng điều đó
/// KHÔNG chặn việc công bố lịch — BR-16 cho thêm phòng sau.
/// </param>
public sealed record Phase2Result(
    IReadOnlyList<RoomAssignment> Assignments,
    int RoomChanges,
    string Log,
    decimal ObjectiveValue,
    bool Feasible);
