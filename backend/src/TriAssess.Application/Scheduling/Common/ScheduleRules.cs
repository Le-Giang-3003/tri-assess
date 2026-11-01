using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Chín ràng buộc cứng H1–H9 của pha 1 (SRS §3.2.6.1), ở MỘT chỗ.
/// </summary>
/// <remarks>
/// <para>
/// Đây là <i>"bộ kiểm tra dùng chung"</i> mà tiêu chí chấp nhận của FR-SCH-07 nói tới, và nó được
/// gọi bởi cả bốn đường: thuật toán pha 1 (FR-SCH-05), lập hội đồng và xếp nhóm thủ công
/// (FR-SCH-07), xếp lại một lượt (FR-SCH-12), thay thành viên hội đồng (FR-SCH-13).
/// </para>
/// <para>
/// Hàm thuần: nhận <see cref="SchedulingData"/> (dữ liệu đọc) và <see cref="SchedulePlan"/> (trạng
/// thái phân công), trả về danh sách <see cref="ScheduleBlocker"/> rỗng nếu hợp lệ. Không truy vấn
/// database, không ném exception — người gọi quyết định biến danh sách rỗng-hay-không thành lỗi gì.
/// Nhờ vậy thuật toán thử hàng nghìn phương án mà không phải bắt exception.
/// </para>
/// </remarks>
public static class ScheduleRules
{
    /// <summary>
    /// <b>H9</b> · Số thành viên mỗi vai khớp <c>RoundCouncilRoles</c> của mốc (BR-09).
    /// </summary>
    /// <remarks>
    /// Kiểm cả hai chiều: thiếu người ở một vai, VÀ có vai mà mốc không khai. Chiều thứ hai quan
    /// trọng không kém — thêm một Secretary vào hội đồng Review 1 (mốc chỉ khai 2 Reviewer) làm
    /// biên bản có một người không có cơ sở phân công nào.
    /// </remarks>
    public static IReadOnlyList<ScheduleBlocker> CheckComposition(
        SchedulingData data,
        IReadOnlyList<PlannedMember> members)
    {
        var blockers = new List<ScheduleBlocker>();

        var actual = members
            .GroupBy(m => m.CouncilRole)
            .ToDictionary(g => g.Key, g => g.Count());

        foreach (var (role, required) in data.RequiredRoleCounts)
        {
            var count = actual.GetValueOrDefault(role);

            if (count != required)
            {
                blockers.Add(ScheduleBlocker.ForConstraint(
                    HardConstraints.CouncilCompositionMatchesRound,
                    $"Vai {role} cần {required} người, hiện có {count}."));
            }
        }

        foreach (var role in actual.Keys.Where(r => !data.RequiredRoleCounts.ContainsKey(r)))
        {
            blockers.Add(ScheduleBlocker.ForConstraint(
                HardConstraints.CouncilCompositionMatchesRound,
                $"Mốc này không khai vai {role} nên không nhận thành viên ở vai đó."));
        }

        // Một người không giữ hai vai trong cùng một hội đồng — khoá nghiệp vụ của CouncilMembers.
        var duplicate = members.GroupBy(m => m.LecturerId).FirstOrDefault(g => g.Count() > 1);

        if (duplicate is not null)
        {
            blockers.Add(ScheduleBlocker.ForConstraint(
                HardConstraints.CouncilCompositionMatchesRound,
                $"Giảng viên #{duplicate.Key} được khai hai lần trong cùng hội đồng."));
        }

        return blockers;
    }

    /// <summary>
    /// <b>H6</b> · BR-02 cho MỌI vai: không thành viên nào hướng dẫn nhóm mà hội đồng này chấm.
    /// </summary>
    /// <remarks>
    /// Kiểm trên TẬP NHÓM mà hội đồng đang (hoặc sắp) chấm, chứ không trên một nhóm: BR-02 bị vi
    /// phạm ngay khi một thành viên hướng dẫn BẤT KỲ nhóm nào của hội đồng đó — đổi chỗ nhóm trong
    /// cùng hội đồng không cứu được.
    /// </remarks>
    public static IReadOnlyList<ScheduleBlocker> CheckSupervisorConflict(
        SchedulingData data,
        IReadOnlyList<PlannedMember> members,
        IEnumerable<int> teamIds)
    {
        var blockers = new List<ScheduleBlocker>();

        foreach (var teamId in teamIds.Distinct())
        {
            foreach (var member in members.Where(m => data.Supervises(m.LecturerId, teamId)))
            {
                blockers.Add(ScheduleBlocker.ForConstraint(
                    HardConstraints.SupervisorNotOnOwnCouncil,
                    $"Giảng viên #{member.LecturerId} là GVHD của nhóm #{teamId} nên không ngồi hội đồng "
                    + $"chấm nhóm đó (vai {member.CouncilRole})."));
            }
        }

        return blockers;
    }

    /// <summary>
    /// <b>H7</b> · BR-12 — tính liên tục của phản biện, theo <c>ReviewerPolicy</c> của mốc. Chỉ áp
    /// cho vai <c>Reviewer</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Ở mốc đầu tiên của kỳ (không có mốc trước) mọi chính sách đều thoả: không có ai để giữ lại
    /// cũng không có ai để loại ra. Chính sách <c>KeepAtLeastOne</c> cũng thoả khi nhóm KHÔNG CÓ
    /// lượt ở mốc trước — nhóm mới vào kỳ giữa chừng thì không có phản biện cũ nào để giữ.
    /// </para>
    /// <para>
    /// Đọc <c>ReviewerPolicy</c> từ cấu hình của mốc, không từ <c>MilestoneType</c>: thêm một loại
    /// mốc là thêm dữ liệu, không phải thêm nhánh <c>if</c> (NFR-21).
    /// </para>
    /// </remarks>
    public static IReadOnlyList<ScheduleBlocker> CheckReviewerContinuity(
        SchedulingData data,
        IReadOnlyList<PlannedMember> members,
        IEnumerable<int> teamIds)
    {
        if (data.Round.ReviewerPolicy == ReviewerPolicies.Free) return [];

        var blockers = new List<ScheduleBlocker>();

        var reviewerIds = members
            .Where(m => m.CouncilRole == CouncilRoles.Reviewer)
            .Select(m => m.LecturerId)
            .ToHashSet();

        foreach (var teamId in teamIds.Distinct())
        {
            if (!data.PreviousReviewersOfTeam.TryGetValue(teamId, out var previous) || previous.Count == 0)
            {
                continue;
            }

            var kept = reviewerIds.Intersect(previous).ToList();

            switch (data.Round.ReviewerPolicy)
            {
                case ReviewerPolicies.KeepAtLeastOne when kept.Count == 0:
                    blockers.Add(ScheduleBlocker.ForConstraint(
                        HardConstraints.ReviewerContinuity,
                        $"Mốc yêu cầu giữ ít nhất một phản biện của mốc trước cho nhóm #{teamId}, "
                        + "hội đồng này không có ai trong số đó."));
                    break;

                case ReviewerPolicies.AllNew when kept.Count > 0:
                    blockers.Add(ScheduleBlocker.ForConstraint(
                        HardConstraints.ReviewerContinuity,
                        $"Mốc yêu cầu phản biện mới hoàn toàn cho nhóm #{teamId}, nhưng giảng viên "
                        + $"{string.Join(", ", kept.Select(id => $"#{id}"))} đã phản biện nhóm này ở mốc trước."));
                    break;
            }
        }

        return blockers;
    }

    /// <summary>
    /// <b>H1–H5, H8</b> · Kiểm việc xếp MỘT nhóm vào MỘT slot của MỘT hội đồng, trên trạng thái
    /// hiện có của plan.
    /// </summary>
    /// <param name="excludeSession">
    /// Lượt được coi như không tồn tại khi kiểm — dùng bởi FR-SCH-12 (xếp lại): lượt đang được
    /// chuyển không được tự chặn chính nó ở H1 và H4.
    /// </param>
    public static IReadOnlyList<ScheduleBlocker> CheckPlacement(
        SchedulingData data,
        SchedulePlan plan,
        PlannedCouncil council,
        int timeSlotId,
        int teamId,
        PlannedSession? excludeSession = null)
    {
        var blockers = new List<ScheduleBlocker>();

        bool NotExcluded(PlannedSession s) => excludeSession is null || !ReferenceEquals(s, excludeSession);

        // H1 · một nhóm một lượt mỗi mốc.
        if (plan.ActiveSessionsOf(teamId).Any(NotExcluded))
        {
            blockers.Add(ScheduleBlocker.ForConstraint(
                HardConstraints.OneSessionPerTeam,
                $"Nhóm #{teamId} đã có lượt review ở mốc này."));
        }

        // H2 · nhóm rảnh.
        if (!data.IsTeamAvailable(teamId, timeSlotId))
        {
            blockers.Add(ScheduleBlocker.ForConstraint(
                HardConstraints.TeamAvailable,
                $"Nhóm #{teamId} không đăng ký rảnh ở slot #{timeSlotId}."));
        }

        // H5 · trần số nhóm mỗi council slot (BR-11).
        var capacity = data.Round.TeamsPerCouncilSlot;
        var occupied = plan.ActiveSessionsIn(council.Key, timeSlotId).Count(NotExcluded);

        if (occupied >= capacity)
        {
            blockers.Add(ScheduleBlocker.ForConstraint(
                HardConstraints.CouncilSlotCapacity,
                $"Hội đồng {council.Code} đã nhận đủ {capacity} nhóm ở slot #{timeSlotId}."));
        }

        foreach (var member in council.Members)
        {
            // H3 · mọi thành viên hội đồng rảnh.
            if (!data.IsLecturerAvailable(member.LecturerId, timeSlotId))
            {
                blockers.Add(ScheduleBlocker.ForConstraint(
                    HardConstraints.AllCouncilMembersAvailable,
                    $"Giảng viên #{member.LecturerId} không đăng ký rảnh ở slot #{timeSlotId}."));
            }

            // H4 · một giảng viên chỉ ở một council slot tại một thời điểm. Chỉ vi phạm khi slot đó
            // đã bị chiếm bởi hội đồng KHÁC — cùng hội đồng cùng slot là chuyện bình thường (BR-11).
            var conflicting = plan.Councils
                .Where(c => c.Key != council.Key && c.Members.Any(m => m.LecturerId == member.LecturerId))
                .Any(c => plan.ActiveSessionsIn(c.Key, timeSlotId).Any(NotExcluded));

            if (conflicting)
            {
                blockers.Add(ScheduleBlocker.ForConstraint(
                    HardConstraints.LecturerNoOverlap,
                    $"Giảng viên #{member.LecturerId} đã ngồi một hội đồng khác ở slot #{timeSlotId}."));
            }

            // H8 · trần khối lượng. null = không giới hạn.
            if (data.Round.MaxSessionsPerLecturer is { } cap)
            {
                var workload = plan.Councils
                    .Where(c => c.Members.Any(m => m.LecturerId == member.LecturerId))
                    .Sum(c => plan.Sessions.Count(s =>
                        !s.IsCancelled && s.CouncilKey == c.Key && NotExcluded(s)));

                if (workload >= cap)
                {
                    blockers.Add(ScheduleBlocker.ForConstraint(
                        HardConstraints.LecturerWorkloadCap,
                        $"Giảng viên #{member.LecturerId} đã đạt trần {cap} lượt review của mốc."));
                }
            }
        }

        // H6 và H7 áp cho CẢ TẬP nhóm của hội đồng, nên phải tính lại với nhóm mới thêm vào.
        var teamsAfter = plan.Sessions
            .Where(s => !s.IsCancelled && s.CouncilKey == council.Key)
            .Where(NotExcluded)
            .Select(s => s.TeamId)
            .Append(teamId)
            .ToList();

        blockers.AddRange(CheckSupervisorConflict(data, council.Members, [teamId]));
        blockers.AddRange(CheckReviewerContinuity(data, council.Members, teamsAfter));

        return blockers;
    }
}
