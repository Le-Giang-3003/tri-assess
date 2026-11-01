using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Scheduling;

/// <summary>
/// Một lần chạy thuật toán xếp lịch, của một trong hai pha — Database Design §6.6.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-SCH-05 (pha 1), FR-SCH-06 (so sánh và áp dụng), FR-SCH-09 (pha 2).
/// </para>
/// <para>
/// <b>Vì sao lưu cả lần chạy VÔ NGHIỆM.</b> FR-SCH-05 đòi <i>"giải thích được khi vô nghiệm"</i>:
/// PM phải biết nhóm nào không xếp được và vì ràng buộc nào, để sửa dữ liệu đầu vào (thêm slot
/// rảnh, nới <c>MaxSessionsPerLecturer</c>) rồi chạy lại. Lý do đó nằm ở <see cref="Log"/>.
/// </para>
/// <para>
/// Mỗi pha chỉ MỘT lần chạy được áp dụng — ép bằng unique index có điều kiện trên
/// (<see cref="RoundId"/>, <see cref="RunType"/>) WHERE <see cref="IsApplied"/> = 1, chứ không
/// bằng một đoạn <c>if</c> trong handler: hai lần áp dụng song song thì cả hai cùng vượt qua
/// phép kiểm trong code (CLAUDE.md §2.5).
/// </para>
/// </remarks>
public class ScheduleRun
{
    public int Id { get; set; }

    public int RoundId { get; set; }

    /// <summary><see cref="ScheduleRunTypes"/>.</summary>
    public string RunType { get; set; } = null!;

    /// <summary><see cref="ScheduleAlgorithms"/>.</summary>
    public string Algorithm { get; set; } = null!;

    /// <summary>JSON — tham số và trọng số của các mục tiêu mềm đã dùng.</summary>
    public string Parameters { get; set; } = "{}";

    /// <summary>
    /// JSON — PHƯƠNG ÁN mà lần chạy này đề xuất, chưa ghi vào lịch thật. <c>null</c> khi lần chạy
    /// còn <c>Running</c> hoặc đã <c>Failed</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Cột thêm so với Database Design v3.8 §6.6</b> (ghi ở §15). Nó là điều kiện để FR-SCH-06
    /// (<i>"so sánh các lần chạy và áp dụng một lần"</i>) thực sự chạy được: nếu phương án không
    /// được lưu, "áp dụng lần chạy #3" chỉ có thể hiện thực bằng cách chạy lại thuật toán, và lúc
    /// đó PM áp dụng một phương án KHÁC với phương án họ vừa so sánh — lịch rảnh có thể đã đổi
    /// giữa hai thời điểm.
    /// </para>
    /// <para>
    /// Hội đồng và lượt review chỉ được tạo thật khi áp dụng, vì <c>ReviewSessions</c> có UNIQUE
    /// (<c>RoundId</c>, <c>TeamId</c>): hai lần chạy cùng tồn tại ở dạng bản ghi thật là không thể.
    /// </para>
    /// </remarks>
    public string? ProposedPlan { get; set; }

    /// <summary><see cref="ScheduleRunStatuses"/>.</summary>
    public string Status { get; set; } = ScheduleRunStatuses.Running;

    /// <summary>Giá trị hàm mục tiêu — để PM so sánh các lần chạy (FR-SCH-06).</summary>
    public decimal? ObjectiveValue { get; set; }

    /// <summary>Số nhóm KHÔNG xếp được. 0 ở lần chạy <c>Succeeded</c>.</summary>
    public int? UnscheduledTeams { get; set; }

    /// <summary>Số lần đổi phòng — số đo chất lượng của pha 2 (BR-16).</summary>
    public int? RoomChanges { get; set; }

    /// <summary>Lý do vô nghiệm và cảnh báo, dạng văn bản cho PM đọc.</summary>
    public string? Log { get; set; }

    public bool IsApplied { get; set; }

    /// <summary>Thời điểm áp dụng; <c>null</c> khi chưa áp dụng.</summary>
    public DateTime? AppliedAt { get; set; }

    public int TriggeredByUserId { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? FinishedAt { get; set; }

    public AssessmentRound Round { get; set; } = null!;
    public User TriggeredByUser { get; set; } = null!;

    /// <summary>Chỉ lần chạy <c>Succeeded</c> mới áp dụng được (FR-SCH-06).</summary>
    public bool IsApplicable => Status == ScheduleRunStatuses.Succeeded && !IsApplied;
}

/// <summary>Hai pha xếp lịch — Database Design §6.6. Pha 2 tách ra vì phòng thường cấp sau (BR-16).</summary>
public static class ScheduleRunTypes
{
    /// <summary>Pha 1: lập hội đồng, gán nhóm vào slot và vị trí (ràng buộc cứng H1–H9).</summary>
    public const string TeamScheduling = "TeamScheduling";

    /// <summary>Pha 2: gán phòng cho từng council slot.</summary>
    public const string RoomAssignment = "RoomAssignment";

    public static readonly IReadOnlyList<string> All = [TeamScheduling, RoomAssignment];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Thuật toán đã dùng cho một lần chạy — Database Design §6.6.
/// </summary>
/// <remarks>
/// Lưu lại để một lần chạy cũ vẫn giải thích được sau khi hệ thống thêm thuật toán mới: hai lần
/// chạy có <see cref="ScheduleRun.ObjectiveValue"/> khác nhau chỉ so sánh được khi biết chúng tối
/// ưu hoá theo cùng một hàm. Hiện thực hiện tại là <see cref="Greedy"/>.
/// </remarks>
public static class ScheduleAlgorithms
{
    public const string Ilp = "ILP";
    public const string Ga = "GA";
    public const string Hybrid = "Hybrid";
    public const string Greedy = "Greedy";

    public static readonly IReadOnlyList<string> All = [Ilp, Ga, Hybrid, Greedy];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Bốn trạng thái của một lần chạy — Database Design §6.6.</summary>
public static class ScheduleRunStatuses
{
    /// <summary>Đang chạy trong hàng đợi nền; client poll <c>GET /schedule-runs/{id}</c>.</summary>
    public const string Running = "Running";

    /// <summary>Có nghiệm: mọi nhóm hợp lệ của mốc đều được xếp.</summary>
    public const string Succeeded = "Succeeded";

    /// <summary>Không có nghiệm thoả mọi ràng buộc cứng. <c>Log</c> nói vì sao.</summary>
    public const string Infeasible = "Infeasible";

    /// <summary>Thuật toán lỗi — khác <see cref="Infeasible"/>, đây là lỗi của hệ thống.</summary>
    public const string Failed = "Failed";

    public static readonly IReadOnlyList<string> All = [Running, Succeeded, Infeasible, Failed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
