using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Trạng thái phân công của một mốc, ở dạng mà <see cref="ScheduleRules"/> kiểm được.
/// </summary>
/// <remarks>
/// <para>
/// Cùng một kiểu phục vụ hai việc khác nhau, và đó là điểm chính của thiết kế này: thuật toán pha 1
/// DỰNG DẦN một plan trong bộ nhớ (<see cref="Empty"/> rồi <see cref="Place"/>), còn các thao tác
/// thủ công NẠP plan hiện có từ database (<see cref="LoadAsync"/>) rồi hỏi cùng những hàm kiểm.
/// Nhờ vậy FR-SCH-05, 07, 12 và 13 thực sự dùng chung một bộ kiểm tra chứ không chỉ nói là dùng
/// chung.
/// </para>
/// <para>
/// <see cref="PlannedCouncil"/> dùng một <c>Key</c> trung tính thay vì <c>Id</c> của database, vì khi
/// thuật toán đang chạy thì hội đồng còn chưa được lưu và chưa có <c>Id</c>.
/// </para>
/// </remarks>
public sealed class SchedulePlan
{
    private readonly Dictionary<string, PlannedCouncil> _councils = [];
    private readonly List<PlannedSession> _sessions = [];

    private SchedulePlan() { }

    public static SchedulePlan Empty() => new();

    /// <summary>Các hội đồng của plan, theo thứ tự thêm vào.</summary>
    public IReadOnlyCollection<PlannedCouncil> Councils => _councils.Values;

    /// <summary>Các lượt đã xếp.</summary>
    public IReadOnlyList<PlannedSession> Sessions => _sessions;

    /// <summary>
    /// Nạp trạng thái hiện có của một mốc. Lượt <c>Cancelled</c> được GIỮ LẠI nhưng
    /// <see cref="PlannedSession.IsCancelled"/> đánh dấu, vì ràng buộc H1 không tính lượt đã huỷ
    /// (nhóm đó được xếp lại) còn H4 và H5 cũng không (chỗ đó đã trống).
    /// </summary>
    public static async Task<SchedulePlan> LoadAsync(
        IApplicationDbContext db,
        int roundId,
        CancellationToken cancellationToken)
    {
        var plan = new SchedulePlan();

        var councils = await db.Councils
            .Where(c => c.RoundId == roundId)
            .Select(c => new
            {
                c.Id,
                c.Code,
                Members = c.Members.Select(m => new { m.LecturerId, m.CouncilRole }).ToList(),
                Slots = c.Slots.Select(s => new { s.Id, s.TimeSlotId }).ToList(),
            })
            .ToListAsync(cancellationToken);

        foreach (var council in councils)
        {
            var planned = new PlannedCouncil(KeyOf(council.Id), council.Code) { CouncilId = council.Id };

            foreach (var member in council.Members)
            {
                planned.Members.Add(new PlannedMember(member.LecturerId, member.CouncilRole));
            }

            foreach (var slot in council.Slots)
            {
                planned.Slots.Add(new PlannedCouncilSlot(slot.TimeSlotId) { CouncilSlotId = slot.Id });
            }

            plan._councils[planned.Key] = planned;
        }

        var sessions = await db.ReviewSessions
            .Where(s => s.RoundId == roundId)
            .Select(s => new
            {
                s.Id,
                CouncilId = s.CouncilSlot.CouncilId,
                s.CouncilSlot.TimeSlotId,
                s.TeamId,
                s.Position,
                s.Status,
            })
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            plan._sessions.Add(new PlannedSession(
                KeyOf(session.CouncilId),
                session.TimeSlotId,
                session.TeamId,
                session.Position)
            {
                ReviewSessionId = session.Id,
                IsCancelled = session.Status == ReviewSessionStatuses.Cancelled,
            });
        }

        return plan;
    }

    /// <summary>Khoá của một hội đồng đã có trong database.</summary>
    public static string KeyOf(int councilId) => $"db:{councilId}";

    /// <summary>Thêm một hội đồng mới vào plan (thuật toán dùng).</summary>
    public PlannedCouncil AddCouncil(string key, string code)
    {
        var council = new PlannedCouncil(key, code);
        _councils[key] = council;
        return council;
    }

    public PlannedCouncil? Council(string key) => _councils.GetValueOrDefault(key);

    /// <summary>Hội đồng theo <c>Id</c> của database; <c>null</c> nếu plan không chứa nó.</summary>
    public PlannedCouncil? CouncilById(int councilId) => _councils.GetValueOrDefault(KeyOf(councilId));

    /// <summary>Xếp một nhóm vào một slot của một hội đồng. KHÔNG tự kiểm — người gọi kiểm trước.</summary>
    public PlannedSession Place(string councilKey, int timeSlotId, int teamId)
    {
        var council = _councils[councilKey];

        if (council.Slots.All(s => s.TimeSlotId != timeSlotId))
        {
            council.Slots.Add(new PlannedCouncilSlot(timeSlotId));
        }

        var position = (byte)(ActiveSessionsIn(councilKey, timeSlotId).Count() + 1);
        var session = new PlannedSession(councilKey, timeSlotId, teamId, position);

        _sessions.Add(session);
        return session;
    }

    /// <summary>Bỏ một lượt khỏi plan — dùng khi thử nghiệm và khi xếp lại (FR-SCH-12).</summary>
    public void Remove(PlannedSession session) => _sessions.Remove(session);

    /// <summary>
    /// Rút một hội đồng (và mọi lượt của nó) khỏi plan. Thuật toán dùng khi một tổ hợp người thử
    /// xong mà không dùng được: để lại nó thì nó vẫn chiếm slot của người đó ở H4 và H8.
    /// </summary>
    public void RemoveCouncil(string key)
    {
        _councils.Remove(key);
        _sessions.RemoveAll(s => s.CouncilKey == key);
    }

    /// <summary>Các lượt CÒN HIỆU LỰC của một hội đồng ở một slot (lượt huỷ không chiếm chỗ).</summary>
    public IEnumerable<PlannedSession> ActiveSessionsIn(string councilKey, int timeSlotId) =>
        _sessions.Where(s => !s.IsCancelled && s.CouncilKey == councilKey && s.TimeSlotId == timeSlotId);

    /// <summary>Các lượt còn hiệu lực của một nhóm trong mốc (ràng buộc H1).</summary>
    public IEnumerable<PlannedSession> ActiveSessionsOf(int teamId) =>
        _sessions.Where(s => !s.IsCancelled && s.TeamId == teamId);

    /// <summary>Các slot mà một giảng viên đã bị chiếm (ràng buộc H4).</summary>
    public IEnumerable<int> OccupiedSlotsOf(int lecturerId) =>
        _councils.Values
            .Where(c => c.Members.Any(m => m.LecturerId == lecturerId))
            .SelectMany(c => _sessions
                .Where(s => !s.IsCancelled && s.CouncilKey == c.Key)
                .Select(s => s.TimeSlotId))
            .Distinct();

    /// <summary>Số lượt mà một giảng viên đang phải dự (ràng buộc H8).</summary>
    public int WorkloadOf(int lecturerId) =>
        _councils.Values
            .Where(c => c.Members.Any(m => m.LecturerId == lecturerId))
            .Sum(c => _sessions.Count(s => !s.IsCancelled && s.CouncilKey == c.Key));

    /// <summary>Các nhóm chưa được xếp lượt nào.</summary>
    public IReadOnlyList<int> UnscheduledTeams(IEnumerable<int> allTeamIds)
    {
        var scheduled = _sessions.Where(s => !s.IsCancelled).Select(s => s.TeamId).ToHashSet();
        return allTeamIds.Where(id => !scheduled.Contains(id)).ToList();
    }
}

/// <summary>Một hội đồng trong plan. <see cref="CouncilId"/> chỉ có khi hội đồng đã nằm trong database.</summary>
public sealed class PlannedCouncil(string key, string code)
{
    public string Key { get; } = key;
    public string Code { get; set; } = code;
    public int? CouncilId { get; init; }
    public List<PlannedMember> Members { get; } = [];
    public List<PlannedCouncilSlot> Slots { get; } = [];

    public IEnumerable<int> ReviewerIds =>
        Members.Where(m => m.CouncilRole == Domain.Academic.CouncilRoles.Reviewer).Select(m => m.LecturerId);
}

/// <summary>Một thành viên hội đồng trong plan.</summary>
public sealed record PlannedMember(int LecturerId, string CouncilRole);

/// <summary>Một slot mà hội đồng chiếm.</summary>
public sealed class PlannedCouncilSlot(int timeSlotId)
{
    public int TimeSlotId { get; } = timeSlotId;
    public int? CouncilSlotId { get; init; }
}

/// <summary>Một lượt review trong plan.</summary>
public sealed class PlannedSession(string councilKey, int timeSlotId, int teamId, byte position)
{
    public string CouncilKey { get; } = councilKey;
    public int TimeSlotId { get; } = timeSlotId;
    public int TeamId { get; } = teamId;
    public byte Position { get; } = position;
    public int? ReviewSessionId { get; init; }

    /// <summary>Lượt đã huỷ: giữ trong plan để truy vết, nhưng không chiếm chỗ (FR-SCH-12).</summary>
    public bool IsCancelled { get; init; }
}
