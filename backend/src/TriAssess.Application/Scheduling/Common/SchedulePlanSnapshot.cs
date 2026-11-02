using System.Text.Json;

namespace TriAssess.Application.Scheduling.Common;

/// <summary>
/// Dạng lưu trữ của một phương án xếp lịch — nội dung của <c>ScheduleRuns.ProposedPlan</c>.
/// </summary>
/// <remarks>
/// Kiểu riêng, không serialize thẳng <see cref="SchedulePlan"/>: plan trong bộ nhớ mang cả những
/// thứ chỉ có nghĩa trong một lần chạy (khoá tạm <c>new:1</c>, cờ huỷ), còn thứ cần lưu lại là
/// <i>hội đồng nào, ai, nhóm nào, slot nào</i>. Tách ra cũng khiến đổi cấu trúc nội bộ của thuật
/// toán không phá dữ liệu của những lần chạy cũ.
/// </remarks>
/// <param name="Councils">Các hội đồng mà phương án đề xuất.</param>
public sealed record SchedulePlanSnapshot(IReadOnlyList<PlannedCouncilSnapshot> Councils)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public static SchedulePlanSnapshot From(SchedulePlan plan) => new(plan.Councils
        .Select(c => new PlannedCouncilSnapshot(
            c.Code,
            c.Members.Select(m => new PlannedMemberSnapshot(m.LecturerId, m.CouncilRole)).ToList(),
            plan.Sessions
                .Where(s => !s.IsCancelled && s.CouncilKey == c.Key)
                .OrderBy(s => s.TimeSlotId)
                .ThenBy(s => s.Position)
                .Select(s => new PlannedSessionSnapshot(s.TimeSlotId, s.TeamId, s.Position))
                .ToList()))
        .OrderBy(c => c.Code)
        .ToList());

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    /// <summary>
    /// Đọc lại phương án đã lưu. Trả <c>null</c> khi chuỗi không phải JSON hợp lệ — người gọi biến
    /// nó thành lỗi nghiệp vụ, vì một phương án không đọc được thì không áp dụng được.
    /// </summary>
    public static SchedulePlanSnapshot? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<SchedulePlanSnapshot>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Số lượt review mà phương án đề xuất.</summary>
    public int SessionCount => Councils.Sum(c => c.Sessions.Count);
}

/// <summary>Một hội đồng trong phương án đã lưu.</summary>
public sealed record PlannedCouncilSnapshot(
    string Code,
    IReadOnlyList<PlannedMemberSnapshot> Members,
    IReadOnlyList<PlannedSessionSnapshot> Sessions);

/// <summary>Một thành viên hội đồng trong phương án đã lưu.</summary>
public sealed record PlannedMemberSnapshot(int LecturerId, string CouncilRole);

/// <summary>Một lượt review trong phương án đã lưu.</summary>
public sealed record PlannedSessionSnapshot(int TimeSlotId, int TeamId, byte Position);
