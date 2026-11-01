namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Hàm mục tiêu của các MỤC TIÊU MỀM (SRS §3.2.6.1) — thứ PM dùng để so sánh các lần chạy
/// (FR-SCH-06).
/// </summary>
/// <remarks>
/// <para>
/// <b>Giá trị là TỔNG PHẠT: càng nhỏ càng tốt.</b> Chọn dạng phạt thay vì dạng điểm thưởng vì mọi
/// mục tiêu mềm ở đây đều phát biểu dưới dạng "ít ... hơn", nên phạt cho ra một con số có nghĩa
/// ngay cả khi thêm mục tiêu mới: phương án hoàn hảo là 0.
/// </para>
/// <para>
/// Hai lần chạy chỉ so sánh được khi dùng CÙNG bộ trọng số — vì vậy
/// <c>ScheduleRuns.Parameters</c> lưu bộ trọng số đã dùng, và frontend hiện nó cạnh
/// <c>objectiveValue</c>.
/// </para>
/// </remarks>
public static class Objective
{
    public static decimal Evaluate(SchedulingData data, SchedulePlan plan, SchedulingParameters weights)
    {
        if (plan.Sessions.Count == 0) return 0m;

        return weights.WorkloadBalanceWeight * WorkloadSpread(plan)
            + weights.SlotFillWeight * EmptySeats(data, plan)
            + weights.ConsecutiveSlotWeight * SlotGaps(data, plan)
            + weights.ReviewDaySpreadWeight * ExtraReviewDays(data, plan);
    }

    /// <summary>
    /// Cân bằng khối lượng: khoảng cách giữa người làm nhiều nhất và người làm ít nhất.
    /// </summary>
    /// <remarks>
    /// Dùng khoảng (max − min) chứ không dùng phương sai: nó là con số PM đọc được ngay ("có người
    /// chấm 9 lượt, có người chấm 2"), và chính con số đó là điều người ta phàn nàn.
    /// </remarks>
    private static decimal WorkloadSpread(SchedulePlan plan)
    {
        var workloads = plan.Councils
            .SelectMany(c => c.Members.Select(m => m.LecturerId))
            .Distinct()
            .Select(plan.WorkloadOf)
            .ToList();

        return workloads.Count == 0 ? 0m : workloads.Max() - workloads.Min();
    }

    /// <summary>Lấp đầy council slot: số chỗ còn trống trong các slot đã mở (BR-11).</summary>
    private static decimal EmptySeats(SchedulingData data, SchedulePlan plan)
    {
        var capacity = data.Round.TeamsPerCouncilSlot;

        return plan.Councils
            .SelectMany(c => c.Slots.Select(s => (c.Key, s.TimeSlotId)))
            .Sum(x => Math.Max(0, capacity - plan.ActiveSessionsIn(x.Key, x.TimeSlotId).Count()));
    }

    /// <summary>
    /// Slot liên tiếp: số khoảng trống giữa các slot của MỘT hội đồng trong MỘT ngày.
    /// </summary>
    /// <remarks>
    /// Hội đồng ngồi slot 1 rồi slot 4 phải chờ giữa buổi; hai slot cạnh nhau thì không. Tính trên
    /// <c>SlotNumber</c> chứ không trên giờ, vì khoảng nghỉ giữa các slot không đều nhau (BR-10).
    /// </remarks>
    private static decimal SlotGaps(SchedulingData data, SchedulePlan plan)
    {
        decimal gaps = 0;

        foreach (var council in plan.Councils)
        {
            var byDay = council.Slots
                .Select(s => data.SlotById.GetValueOrDefault(s.TimeSlotId))
                .Where(s => s is not null)
                .GroupBy(s => s!.StartAt.Date);

            foreach (var day in byDay)
            {
                var numbers = day.Select(s => (int)s!.SlotNumber).OrderBy(n => n).ToList();

                for (var i = 1; i < numbers.Count; i++)
                {
                    gaps += numbers[i] - numbers[i - 1] - 1;
                }
            }
        }

        return gaps;
    }

    /// <summary>
    /// Ít ngày review hơn cho mỗi giảng viên: mỗi ngày THỨ HAI trở đi của một người là một phạt.
    /// </summary>
    private static decimal ExtraReviewDays(SchedulingData data, SchedulePlan plan)
    {
        decimal extra = 0;

        var lecturerIds = plan.Councils
            .SelectMany(c => c.Members.Select(m => m.LecturerId))
            .Distinct();

        foreach (var lecturerId in lecturerIds)
        {
            var days = plan.OccupiedSlotsOf(lecturerId)
                .Select(id => data.SlotById.GetValueOrDefault(id))
                .Where(s => s is not null)
                .Select(s => s!.StartAt.Date)
                .Distinct()
                .Count();

            extra += Math.Max(0, days - 1);
        }

        return extra;
    }
}
