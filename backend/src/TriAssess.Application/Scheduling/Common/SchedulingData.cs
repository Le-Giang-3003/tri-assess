using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Toàn bộ dữ liệu ĐỌC mà bài toán xếp lịch của một mốc cần, nạp một lần.
/// </summary>
/// <remarks>
/// <para>
/// Nạp một lần vì ràng buộc cứng H1–H9 tra cùng một bộ dữ liệu hàng nghìn lần trong một lần chạy
/// thuật toán: NFR-02 đặt trần 120 s cho 60 nhóm / 40 giảng viên, và một truy vấn cho mỗi phép
/// kiểm thì không có cách nào đạt được con số đó.
/// </para>
/// <para>
/// Dùng CHUNG bởi bốn function — FR-SCH-05 (thuật toán), FR-SCH-07 (lập tay), FR-SCH-12 (xếp
/// lại), FR-SCH-13 (thay người) — vì tiêu chí chấp nhận của FR-SCH-07 ghi rõ <i>"dùng chung bộ
/// kiểm tra"</i>. Bốn bản chép tay là bốn chỗ sẽ lệch nhau.
/// </para>
/// </remarks>
public sealed class SchedulingData
{
    private SchedulingData(
        AssessmentRound round,
        IReadOnlyDictionary<string, int> requiredRoleCounts,
        IReadOnlyList<TimeSlot> slots,
        IReadOnlyDictionary<int, HashSet<int>> teamAvailability,
        IReadOnlyDictionary<int, HashSet<int>> lecturerAvailability,
        IReadOnlyDictionary<int, HashSet<int>> supervisorsOfTeam,
        IReadOnlyList<int> activeTeamIds,
        IReadOnlyDictionary<int, HashSet<int>> previousReviewersOfTeam)
    {
        Round = round;
        RequiredRoleCounts = requiredRoleCounts;
        Slots = slots;
        TeamAvailability = teamAvailability;
        LecturerAvailability = lecturerAvailability;
        SupervisorsOfTeam = supervisorsOfTeam;
        ActiveTeamIds = activeTeamIds;
        PreviousReviewersOfTeam = previousReviewersOfTeam;
    }

    /// <summary>Mốc đang xếp lịch; mọi ngưỡng của bài toán đọc từ đây, không từ hằng số (NFR-21).</summary>
    public AssessmentRound Round { get; }

    /// <summary>Số thành viên mỗi vai mà mốc yêu cầu (ràng buộc cứng H9, BR-09).</summary>
    public IReadOnlyDictionary<string, int> RequiredRoleCounts { get; }

    /// <summary>Slot của mốc, theo thứ tự thời gian.</summary>
    public IReadOnlyList<TimeSlot> Slots { get; }

    /// <summary>Nhóm → các slot nhóm khai rảnh (ràng buộc cứng H2).</summary>
    public IReadOnlyDictionary<int, HashSet<int>> TeamAvailability { get; }

    /// <summary>Giảng viên → các slot khai rảnh (ràng buộc cứng H3).</summary>
    public IReadOnlyDictionary<int, HashSet<int>> LecturerAvailability { get; }

    /// <summary>Nhóm → các GVHD của nhóm (ràng buộc cứng H6, BR-02).</summary>
    public IReadOnlyDictionary<int, HashSet<int>> SupervisorsOfTeam { get; }

    /// <summary>
    /// Các nhóm PHẢI được xếp lịch: nhóm của kỳ, trừ nhóm <c>Suspended</c>.
    /// </summary>
    /// <remarks>
    /// <b>Không lọc theo việc nhóm đã nộp tài liệu hay chưa</b> (FR-SCH-05 [v1.1]): mọi nhóm đều
    /// được xếp, kể cả nhóm chưa tải lên gì, vì lịch được công bố TRƯỚC cửa sổ nộp. Đây là câu trả
    /// lời cho Review 1 — <i>"ko nộp doc thì có xếp lịch ko"</i>.
    /// </remarks>
    public IReadOnlyList<int> ActiveTeamIds { get; }

    /// <summary>
    /// Nhóm → các giảng viên từng là <c>Reviewer</c> của nhóm đó ở MỐC LIỀN TRƯỚC (ràng buộc cứng
    /// H7, BR-12). Rỗng ở mốc đầu tiên của kỳ.
    /// </summary>
    public IReadOnlyDictionary<int, HashSet<int>> PreviousReviewersOfTeam { get; }

    /// <summary>Tra nhanh slot theo id.</summary>
    public IReadOnlyDictionary<int, TimeSlot> SlotById { get; private init; } = new Dictionary<int, TimeSlot>();

    public static async Task<SchedulingData> LoadAsync(
        IApplicationDbContext db,
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        var requiredRoleCounts = await db.RoundCouncilRoles
            .Where(r => r.RoundId == round.Id)
            .ToDictionaryAsync(r => r.CouncilRole, r => r.MemberCount, cancellationToken);

        var slots = await db.TimeSlots
            .Where(s => s.RoundId == round.Id)
            .OrderBy(s => s.StartAt)
            .ToListAsync(cancellationToken);

        var slotIds = slots.Select(s => s.Id).ToHashSet();

        var teamAvailability = (await db.TeamAvailabilities
                .Where(a => slotIds.Contains(a.TimeSlotId))
                .Select(a => new { a.TeamId, a.TimeSlotId })
                .ToListAsync(cancellationToken))
            .GroupBy(a => a.TeamId)
            .ToDictionary(g => g.Key, g => g.Select(a => a.TimeSlotId).ToHashSet());

        var lecturerAvailability = (await db.LecturerAvailabilities
                .Where(a => slotIds.Contains(a.TimeSlotId))
                .Select(a => new { a.LecturerId, a.TimeSlotId })
                .ToListAsync(cancellationToken))
            .GroupBy(a => a.LecturerId)
            .ToDictionary(g => g.Key, g => g.Select(a => a.TimeSlotId).ToHashSet());

        // Nhóm Suspended KHÔNG được xếp lịch (Database Design §3.3); nhóm chưa nộp gì thì VẪN được
        // (FR-SCH-05 [v1.1]).
        var activeTeamIds = await db.Teams
            .Where(t => t.TermId == round.TermId && t.Status != TeamStatuses.Suspended)
            .OrderBy(t => t.ProjectCode)
            .Select(t => t.Id)
            .ToListAsync(cancellationToken);

        var supervisorsOfTeam = (await db.TeamSupervisors
                .Where(s => activeTeamIds.Contains(s.TeamId))
                .Select(s => new { s.TeamId, s.LecturerId })
                .ToListAsync(cancellationToken))
            .GroupBy(s => s.TeamId)
            .ToDictionary(g => g.Key, g => g.Select(s => s.LecturerId).ToHashSet());

        var previousReviewers = await LoadPreviousReviewersAsync(db, round, cancellationToken);

        return new SchedulingData(
            round,
            requiredRoleCounts,
            slots,
            teamAvailability,
            lecturerAvailability,
            supervisorsOfTeam,
            activeTeamIds,
            previousReviewers)
        {
            SlotById = slots.ToDictionary(s => s.Id),
        };
    }

    /// <summary>
    /// Ai từng phản biện nhóm nào ở mốc LIỀN TRƯỚC trong cùng kỳ — đầu vào của BR-12.
    /// </summary>
    /// <remarks>
    /// "Mốc liền trước" là mốc có <c>Sequence</c> nhỏ hơn gần nhất, không phải <c>SourceRoundId</c>:
    /// <c>SourceRoundId</c> chỉ tồn tại ở mốc <c>SecondDefense</c> và mang nghĩa khác (mốc lấy
    /// hạng mục chuyển tiếp). Lượt <c>Cancelled</c> bị loại — nhóm đó không thực sự được phản biện.
    /// </remarks>
    private static async Task<IReadOnlyDictionary<int, HashSet<int>>> LoadPreviousReviewersAsync(
        IApplicationDbContext db,
        AssessmentRound round,
        CancellationToken cancellationToken)
    {
        var previousRoundId = await db.AssessmentRounds
            .Where(r => r.TermId == round.TermId && r.Sequence < round.Sequence)
            .OrderByDescending(r => r.Sequence)
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (previousRoundId is null) return new Dictionary<int, HashSet<int>>();

        // JOIN tường minh chứ không SelectMany lồng điều kiện: SelectMany có lọc bên trong dịch
        // thành SQL APPLY, mà SQLite — provider của cả hai bộ test — không hỗ trợ. Một truy vấn chỉ
        // chạy trên SQL Server là một truy vấn không bao giờ được test (CLAUDE.md §4.1).
        var rows = await db.ReviewSessions
            .Where(s => s.RoundId == previousRoundId && s.Status != ReviewSessionStatuses.Cancelled)
            .Join(
                db.CouncilMembers.Where(m => m.CouncilRole == CouncilRoles.Reviewer),
                session => session.CouncilSlot.CouncilId,
                member => member.CouncilId,
                (session, member) => new { session.TeamId, member.LecturerId })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.TeamId)
            .ToDictionary(g => g.Key, g => g.Select(r => r.LecturerId).ToHashSet());
    }

    /// <summary>Nhóm có khai rảnh ở slot này không (H2).</summary>
    public bool IsTeamAvailable(int teamId, int timeSlotId) =>
        TeamAvailability.TryGetValue(teamId, out var slots) && slots.Contains(timeSlotId);

    /// <summary>Giảng viên có khai rảnh ở slot này không (H3).</summary>
    public bool IsLecturerAvailable(int lecturerId, int timeSlotId) =>
        LecturerAvailability.TryGetValue(lecturerId, out var slots) && slots.Contains(timeSlotId);

    /// <summary>Giảng viên này có hướng dẫn nhóm này không (H6, BR-02).</summary>
    public bool Supervises(int lecturerId, int teamId) =>
        SupervisorsOfTeam.TryGetValue(teamId, out var supervisors) && supervisors.Contains(lecturerId);
}
