using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;

namespace TriAssess.Domain.Scheduling;

/// <summary>
/// Lượt review của MỘT nhóm trong một council slot. Khoá nghiệp vụ: <see cref="RoundId"/> +
/// <see cref="TeamId"/> — Database Design §6.10.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-SCH-05, FR-SCH-07, FR-SCH-12, FR-OBS-04, FR-OBS-10, FR-OBS-11, FR-TRI-13, BR-31.
/// <b>Đây là bản ghi trung tâm của nửa sau hệ thống</b>: quan sát External, biên bản, điểm danh,
/// lỗi demo, điểm bảo vệ và quyết định đều treo vào nó.
/// </para>
/// <para>
/// <see cref="RoundId"/> được LẶP LẠI dù suy ra được qua <see cref="CouncilSlotId"/> → hội đồng →
/// mốc. Lặp lại có chủ ý: khoá nghiệp vụ <i>"một nhóm một lượt mỗi mốc"</i> (ràng buộc cứng H1) chỉ
/// ép được bằng unique index khi cả hai cột nằm cùng bảng. Quy tắc <i>(app)</i> đi kèm: giá trị
/// này phải bằng mốc của hội đồng.
/// </para>
/// <para>
/// <see cref="JudgmentLockedAt"/> là <b>khoá thứ ba</b> của hệ thống (SRS §5.5.6): trước mốc này hội
/// đồng không thấy bằng chứng Industry (BR-31) và không nhập điểm được (FR-TRI-13).
/// </para>
/// </remarks>
public class ReviewSession : IAuditable
{
    public int Id { get; set; }

    /// <summary>Mốc của lượt; <i>(app)</i> bằng mốc của hội đồng.</summary>
    public int RoundId { get; set; }

    public int CouncilSlotId { get; set; }

    public int TeamId { get; set; }

    /// <summary>Thứ tự trong slot, ≥ 1; <i>(app)</i> ≤ <c>TeamsPerCouncilSlot</c> (BR-11).</summary>
    public byte Position { get; set; }

    /// <summary><see cref="ReviewSessionStatuses"/>.</summary>
    public string Status { get; set; } = ReviewSessionStatuses.Scheduled;

    /// <summary>
    /// Hội đồng đã khoá đánh giá ban đầu (FR-OBS-10). Bằng chứng Industry và việc chấm điểm chỉ
    /// mở sau mốc này (BR-31, FR-TRI-13).
    /// </summary>
    public DateTime? JudgmentLockedAt { get; set; }

    /// <summary>SHA mà bản demo hiển thị; so với <c>Submissions.CommitSha</c> (BR-42).</summary>
    public string? DemoBuildSha { get; set; }

    /// <summary>BẮT BUỘC khi <see cref="Status"/> là <c>Cancelled</c> (FR-SCH-12).</summary>
    public string? CancellationReason { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public AssessmentRound Round { get; set; } = null!;
    public CouncilSlot CouncilSlot { get; set; } = null!;
    public Team Team { get; set; } = null!;

    /// <summary>Lượt đã <c>Completed</c> không mở lại, không huỷ, không xếp lại (FR-SCH-12).</summary>
    public bool IsFinished => Status == ReviewSessionStatuses.Completed;

    /// <summary>Lượt <c>Cancelled</c> bị MỌI job và mọi thao tác hội đồng bỏ qua (FR-EVD-05).</summary>
    public bool IsCancelled => Status == ReviewSessionStatuses.Cancelled;

    /// <summary>Hội đồng đã khoá đánh giá — cửa của BR-31.</summary>
    public bool IsJudgmentLocked => JudgmentLockedAt is not null;
}

/// <summary>
/// Bốn trạng thái của một lượt review — Database Design §6.10, SRS §3.1.5.
/// </summary>
/// <remarks>
/// Chủ sở hữu chuyển trạng thái: <b>FR-OBS-10</b> cho mở / đóng, <b>FR-SCH-12</b> cho huỷ. Không
/// có FR nào khác được đổi cột này — mọi chuyển trạng thái phải có một FR làm chủ (SRS §3.1.5).
/// </remarks>
public static class ReviewSessionStatuses
{
    /// <summary>Đã xếp lịch, buổi chưa mở.</summary>
    public const string Scheduled = "Scheduled";

    /// <summary>Buổi đang diễn ra (FR-OBS-10 mở).</summary>
    public const string InProgress = "InProgress";

    /// <summary>Buổi đã đóng. KHÔNG mở lại được (FR-OBS-10).</summary>
    public const string Completed = "Completed";

    /// <summary>Đã huỷ kèm lý do (FR-SCH-12). Không mở được.</summary>
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyList<string> All = [Scheduled, InProgress, Completed, Cancelled];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Hai phép tính thời gian của lịch review: giờ bắt đầu của một lượt trong slot, và
/// <c>LockAt</c> của bộ minh chứng (BR-18).
/// </summary>
/// <remarks>
/// <para>
/// Ở Domain vì cả hai là ĐỊNH NGHĨA nghiệp vụ, không phải ngưỡng cấu hình: BR-11 định nghĩa lượt
/// chia đều trong slot, BR-18 định nghĩa <c>LockAt</c> bằng một công thức. Mọi tham số của công
/// thức (<c>TeamsPerCouncilSlot</c>, <c>FinalizeCutoffHours</c>) vẫn là dữ liệu của mốc (NFR-21).
/// </para>
/// <para>
/// Đặt ở một chỗ vì bốn function cùng tính <c>LockAt</c> — FR-SCH-06 (áp dụng), FR-SCH-07 và
/// FR-SCH-12 (xếp lại), FR-EVD-05 (niêm phong đọc nó). Bốn công thức chép tay là bốn chỗ lệch.
/// </para>
/// </remarks>
public static class ReviewScheduleMath
{
    /// <summary>
    /// Độ lệch múi giờ của nơi triển khai, dùng DUY NHẤT để biết <i>"00:00 ngày review"</i> là mấy
    /// giờ UTC (BR-18).
    /// </summary>
    /// <remarks>
    /// Không phải ngưỡng nghiệp vụ mà NFR-21 cấm: đây là hằng số địa lý của cơ sở đào tạo, không
    /// phải con số PM điều chỉnh theo kỳ. Mọi thời điểm khác trong hệ thống là UTC thuần.
    /// </remarks>
    public static readonly TimeSpan CampusUtcOffset = TimeSpan.FromHours(7);

    /// <summary>
    /// Giờ bắt đầu của lượt thứ <paramref name="position"/> trong một slot: slot được chia ĐỀU cho
    /// <paramref name="teamsPerCouncilSlot"/> nhóm (BR-11 — 3 nhóm, 45 phút mỗi nhóm).
    /// </summary>
    /// <param name="position">Vị trí trong slot, bắt đầu từ 1.</param>
    public static DateTime SessionStartAt(
        DateTime slotStartAt,
        TimeSpan slotDuration,
        int position,
        int teamsPerCouncilSlot)
    {
        if (teamsPerCouncilSlot <= 0) return slotStartAt;

        var perTeam = slotDuration / teamsPerCouncilSlot;
        return slotStartAt + perTeam * (position - 1);
    }

    /// <summary>Độ dài một lượt — slot chia đều cho số nhóm mỗi slot (BR-11).</summary>
    public static TimeSpan SessionDuration(TimeSpan slotDuration, int teamsPerCouncilSlot) =>
        teamsPerCouncilSlot <= 0 ? slotDuration : slotDuration / teamsPerCouncilSlot;

    /// <summary>
    /// <c>LockAt</c> của bộ minh chứng: 00:00 giờ địa phương của NGÀY REVIEW, trừ
    /// <paramref name="finalizeCutoffHours"/> (BR-18).
    /// </summary>
    /// <remarks>
    /// Mốc là nửa đêm của ngày review chứ không phải giờ buổi review, để MỌI nhóm review trong
    /// cùng một ngày có cùng một hạn — nhóm xếp vào slot 1 (07:00) và nhóm xếp vào slot 5 (18:15)
    /// không được chênh nhau 11 giờ nộp tài liệu.
    /// </remarks>
    /// <param name="sessionStartAtUtc">Giờ bắt đầu buổi review, UTC.</param>
    /// <param name="finalizeCutoffHours">Số giờ trước nửa đêm ngày review (cấu hình của mốc).</param>
    public static DateTime LockAtFor(DateTime sessionStartAtUtc, int finalizeCutoffHours)
    {
        var local = sessionStartAtUtc + CampusUtcOffset;
        var localMidnight = local.Date;

        return localMidnight - CampusUtcOffset - TimeSpan.FromHours(finalizeCutoffHours);
    }
}
