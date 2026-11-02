using System.Text;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Pha 1 của FR-SCH-05: lập hội đồng đủ vai và xếp mọi nhóm vào slot + vị trí, thoả ràng buộc
/// cứng H1–H9.
/// </summary>
/// <remarks>
/// <para>
/// <b>Thuật toán: greedy "nhóm bị ràng buộc nhất trước"</b>, rồi tinh chỉnh bằng các mục tiêu mềm
/// khi chọn người và chọn slot. Không phải ILP hay GA — và đó là lựa chọn có chủ ý: bài toán thực
/// tế của một kỳ là 60 nhóm / 40 giảng viên (NFR-02), ở cỡ đó greedy chạy dưới một giây và PM
/// chạy vài lần với trọng số khác nhau rồi chọn (FR-SCH-06) là cách tìm phương án tốt rẻ hơn nhiều
/// so với một solver. <c>ScheduleRuns.Algorithm</c> lưu <c>Greedy</c> để một lần chạy cũ vẫn biết
/// nó được sinh ra bằng cách nào.
/// </para>
/// <para>
/// <b>Vì sao "bị ràng buộc nhất trước".</b> Nhóm khai ít slot rảnh có ít chỗ đặt; đặt nó sau cùng
/// thì gần như chắc chắn hết chỗ, và lần chạy thành vô nghiệm dù có nghiệm. Thứ tự này là phần
/// khác biệt lớn nhất giữa một greedy dùng được và một greedy vô dụng.
/// </para>
/// <para>
/// Không ném exception: nhóm nào không xếp được thì vào <see cref="Phase1Result.Unscheduled"/> và
/// lần chạy ra <c>Infeasible</c> kèm <see cref="Phase1Result.Log"/> — FR-SCH-05 đòi
/// <i>"giải thích được khi vô nghiệm"</i>, không đòi từ chối.
/// </para>
/// </remarks>
public static class Phase1Scheduler
{
    public static Phase1Result Run(
        SchedulingData data,
        IReadOnlyList<int> eligibleLecturerIds,
        SchedulingParameters parameters)
    {
        var plan = SchedulePlan.Empty();
        var log = new StringBuilder();
        var unscheduled = new List<UnscheduledTeam>();

        if (data.RequiredRoleCounts.Count == 0)
        {
            log.AppendLine(
                "Mốc chưa khai thành phần hội đồng (RoundCouncilRoles) nên không lập được hội đồng nào "
                + "— cấu hình mốc trước khi xếp lịch (FR-ACD-04).");

            return new Phase1Result(plan, data.ActiveTeamIds
                .Select(id => new UnscheduledTeam(
                    id,
                    [ScheduleBlocker.ForConstraint(HardConstraints.CouncilCompositionMatchesRound)]))
                .ToList(), log.ToString(), 0m);
        }

        if (data.Slots.Count == 0)
        {
            log.AppendLine("Mốc chưa có slot nào. Sinh slot trước khi xếp lịch (FR-SCH-02).");

            return new Phase1Result(plan, data.ActiveTeamIds
                .Select(id => new UnscheduledTeam(id, [ScheduleBlocker.ForConstraint(HardConstraints.TeamAvailable)]))
                .ToList(), log.ToString(), 0m);
        }

        // Nhóm bị ràng buộc nhất trước; ProjectCode làm tie-break để hai lần chạy cùng đầu vào cho
        // cùng kết quả — một lần chạy không tái lập được thì PM không so sánh được gì (FR-SCH-06).
        var teamsByTightness = data.ActiveTeamIds
            .OrderBy(id => data.TeamAvailability.TryGetValue(id, out var s) ? s.Count : 0)
            .ThenBy(id => id)
            .ToList();

        var councilSequence = 0;

        foreach (var teamId in teamsByTightness)
        {
            var slotsForTeam = data.TeamAvailability.TryGetValue(teamId, out var available)
                ? data.Slots.Where(s => available.Contains(s.Id)).ToList()
                : [];

            if (slotsForTeam.Count == 0)
            {
                unscheduled.Add(new UnscheduledTeam(teamId, [
                    ScheduleBlocker.ForConstraint(
                        HardConstraints.TeamAvailable,
                        $"Nhóm #{teamId} chưa đăng ký slot rảnh nào cho mốc này."),
                ]));
                continue;
            }

            if (TryPlaceInExistingCouncil(data, plan, teamId, slotsForTeam, parameters)) continue;

            if (TryFormNewCouncil(
                    data, plan, teamId, slotsForTeam, eligibleLecturerIds, ref councilSequence, out var reasons))
            {
                continue;
            }

            unscheduled.Add(new UnscheduledTeam(teamId, reasons));
        }

        foreach (var team in unscheduled)
        {
            log.AppendLine($"Nhóm #{team.TeamId} không xếp được:");

            foreach (var blocker in team.Blockers.DistinctBy(b => b.Message))
            {
                log.AppendLine($"  · [{blocker.Constraint}] {blocker.Message}");
            }
        }

        var objective = Objective.Evaluate(data, plan, parameters);

        log.AppendLine(
            $"Đã lập {plan.Councils.Count} hội đồng, xếp {plan.Sessions.Count}/{data.ActiveTeamIds.Count} nhóm. "
            + $"Giá trị hàm mục tiêu (càng nhỏ càng tốt): {objective:0.####}.");

        return new Phase1Result(plan, unscheduled, log.ToString(), objective);
    }

    /// <summary>
    /// Thử nhét nhóm vào một hội đồng ĐÃ CÓ. Ưu tiên lấp đầy council slot đang mở dở — đó là mục
    /// tiêu mềm <i>"lấp đầy council slot"</i>, và cũng là cách giảm tổng số hội đồng phải lập.
    /// </summary>
    private static bool TryPlaceInExistingCouncil(
        SchedulingData data,
        SchedulePlan plan,
        int teamId,
        IReadOnlyList<TimeSlot> slotsForTeam,
        SchedulingParameters parameters)
    {
        var candidates =
            from council in plan.Councils
            from slot in slotsForTeam
            let occupied = plan.ActiveSessionsIn(council.Key, slot.Id).Count()
            where occupied > 0 && occupied < data.Round.TeamsPerCouncilSlot
            where ScheduleRules.CheckPlacement(data, plan, council, slot.Id, teamId).Count == 0
            orderby occupied descending, slot.StartAt, council.Code
            select (council, slot);

        var best = candidates.FirstOrDefault();

        if (best.council is null) return false;

        plan.Place(best.council.Key, best.slot.Id, teamId);
        return true;
    }

    /// <summary>
    /// Lập một hội đồng MỚI cho nhóm này. Trả <c>false</c> kèm lý do khi không có tổ hợp người nào
    /// thoả H3, H6, H7, H8 ở bất kỳ slot nào nhóm rảnh.
    /// </summary>
    private static bool TryFormNewCouncil(
        SchedulingData data,
        SchedulePlan plan,
        int teamId,
        IReadOnlyList<TimeSlot> slotsForTeam,
        IReadOnlyList<int> eligibleLecturerIds,
        ref int councilSequence,
        out IReadOnlyList<ScheduleBlocker> reasons)
    {
        var collected = new List<ScheduleBlocker>();

        foreach (var slot in slotsForTeam.OrderBy(s => s.StartAt))
        {
            var members = PickMembers(data, plan, teamId, slot.Id, eligibleLecturerIds, collected);

            if (members is null) continue;

            var key = $"new:{++councilSequence}";
            var council = plan.AddCouncil(key, CouncilCode.For(data.Round, councilSequence));
            council.Members.AddRange(members);

            var blockers = ScheduleRules.CheckPlacement(data, plan, council, slot.Id, teamId);

            if (blockers.Count == 0)
            {
                plan.Place(key, slot.Id, teamId);
                reasons = [];
                return true;
            }

            // Tổ hợp này không dùng được: rút hội đồng vừa thêm ra khỏi plan để nó không ảnh hưởng
            // H4 và H8 của các lần thử sau.
            collected.AddRange(blockers);
            plan.RemoveCouncil(key);
            councilSequence--;
        }

        reasons = collected.Count > 0
            ? collected
            : [ScheduleBlocker.ForConstraint(
                HardConstraints.AllCouncilMembersAvailable,
                $"Không đủ giảng viên rảnh và hợp lệ ở bất kỳ slot nào mà nhóm #{teamId} đăng ký.")];

        return false;
    }

    /// <summary>
    /// Chọn người cho từng vai mà mốc yêu cầu, ở một slot cụ thể.
    /// </summary>
    /// <remarks>
    /// Chọn theo KHỐI LƯỢNG HIỆN TẠI tăng dần — đó là mục tiêu mềm <i>"cân bằng khối lượng"</i> áp
    /// ngay lúc chọn, rẻ hơn nhiều so với xếp xong rồi đi hoán đổi. Vai <c>Chair</c> được chọn
    /// trước vì nó khó thay nhất (mỗi hội đồng đúng một người).
    /// </remarks>
    private static List<PlannedMember>? PickMembers(
        SchedulingData data,
        SchedulePlan plan,
        int teamId,
        int timeSlotId,
        IReadOnlyList<int> eligibleLecturerIds,
        List<ScheduleBlocker> reasons)
    {
        var members = new List<PlannedMember>();
        var taken = new HashSet<int>();

        foreach (var role in RolesInPickOrder(data.RequiredRoleCounts.Keys))
        {
            var needed = data.RequiredRoleCounts[role];

            var pool = eligibleLecturerIds
                .Where(id => !taken.Contains(id))
                .Where(id => data.IsLecturerAvailable(id, timeSlotId))

                // H6 · BR-02 — loại ngay GVHD của nhóm, ở mọi vai.
                .Where(id => !data.Supervises(id, teamId))

                // H4 · không trùng slot với một hội đồng khác người đó đã ngồi.
                .Where(id => !plan.OccupiedSlotsOf(id).Contains(timeSlotId))

                // H8 · còn dưới trần khối lượng.
                .Where(id => data.Round.MaxSessionsPerLecturer is not { } cap || plan.WorkloadOf(id) < cap)

                // H7 · BR-12 chỉ áp cho vai Reviewer, và chỉ khi nhóm có phản biện ở mốc trước.
                .Where(id => role != CouncilRoles.Reviewer || PassesContinuity(data, teamId, id))
                .OrderBy(plan.WorkloadOf)
                .ThenBy(id => id)
                .ToList();

            if (pool.Count < needed)
            {
                reasons.Add(ScheduleBlocker.ForConstraint(
                    HardConstraints.AllCouncilMembersAvailable,
                    $"Vai {role} cần {needed} người rảnh và hợp lệ ở slot #{timeSlotId}, chỉ có {pool.Count}."));

                return null;
            }

            var picked = SelectForRole(data, teamId, role, pool, needed);

            if (picked is null)
            {
                reasons.Add(ScheduleBlocker.ForConstraint(
                    HardConstraints.ReviewerContinuity,
                    $"Không chọn được {needed} phản biện cho nhóm #{teamId} thoả chính sách "
                    + $"{data.Round.ReviewerPolicy} ở slot #{timeSlotId}."));

                return null;
            }

            foreach (var id in picked)
            {
                members.Add(new PlannedMember(id, role));
                taken.Add(id);
            }
        }

        return members;
    }

    /// <summary>
    /// Chọn <paramref name="needed"/> người cho một vai. Vai <c>Reviewer</c> với chính sách
    /// <c>KeepAtLeastOne</c> cần một người từng phản biện nhóm — nên nó được chọn TRƯỚC, rồi mới
    /// lấp phần còn lại theo khối lượng.
    /// </summary>
    private static List<int>? SelectForRole(
        SchedulingData data,
        int teamId,
        string role,
        IReadOnlyList<int> pool,
        int needed)
    {
        var mustKeepOne = role == CouncilRoles.Reviewer
            && data.Round.ReviewerPolicy == ReviewerPolicies.KeepAtLeastOne
            && data.PreviousReviewersOfTeam.TryGetValue(teamId, out var previous)
            && previous.Count > 0;

        if (!mustKeepOne) return pool.Take(needed).ToList();

        var previousReviewers = data.PreviousReviewersOfTeam[teamId];
        var returning = pool.FirstOrDefault(id => previousReviewers.Contains(id), 0);

        if (returning == 0) return null;

        var selected = new List<int> { returning };
        selected.AddRange(pool.Where(id => id != returning).Take(needed - 1));

        return selected.Count == needed ? selected : null;
    }

    /// <summary>Một ứng viên phản biện có thoả <c>ReviewerPolicy</c> của mốc cho nhóm này không.</summary>
    private static bool PassesContinuity(SchedulingData data, int teamId, int lecturerId)
    {
        if (data.Round.ReviewerPolicy != ReviewerPolicies.AllNew) return true;

        return !data.PreviousReviewersOfTeam.TryGetValue(teamId, out var previous)
            || !previous.Contains(lecturerId);
    }

    /// <summary><c>Chair</c> trước, rồi <c>Secretary</c>, rồi <c>Reviewer</c> — khó thay trước.</summary>
    private static IEnumerable<string> RolesInPickOrder(IEnumerable<string> roles)
    {
        var set = roles.ToList();

        foreach (var role in new[] { CouncilRoles.Chair, CouncilRoles.Secretary, CouncilRoles.Reviewer })
        {
            if (set.Contains(role)) yield return role;
        }

        foreach (var role in set.Except([CouncilRoles.Chair, CouncilRoles.Secretary, CouncilRoles.Reviewer]))
        {
            yield return role;
        }
    }
}

/// <summary>Kết quả một lần chạy pha 1.</summary>
/// <param name="Plan">Phương án; rỗng khi vô nghiệm hoàn toàn.</param>
/// <param name="Unscheduled">Nhóm không xếp được, kèm ràng buộc đã chặn.</param>
/// <param name="Log">Văn bản cho PM đọc — tiêu chí "giải thích được khi vô nghiệm".</param>
/// <param name="ObjectiveValue">Tổng phạt của các mục tiêu mềm; CÀNG NHỎ CÀNG TỐT.</param>
public sealed record Phase1Result(
    SchedulePlan Plan,
    IReadOnlyList<UnscheduledTeam> Unscheduled,
    string Log,
    decimal ObjectiveValue)
{
    /// <summary>Có nghiệm khi MỌI nhóm hợp lệ của mốc đều được xếp.</summary>
    public bool IsFeasible => Unscheduled.Count == 0;
}

/// <summary>Một nhóm không xếp được và lý do.</summary>
public sealed record UnscheduledTeam(int TeamId, IReadOnlyList<ScheduleBlocker> Blockers);

/// <summary>Sinh mã hội đồng: <c>C{thứ tự mốc}-{số hiệu}</c>, ví dụ <c>C3-01</c>.</summary>
public static class CouncilCode
{
    public static string For(AssessmentRound round, int sequence) => $"C{round.Sequence}-{sequence:D2}";
}
