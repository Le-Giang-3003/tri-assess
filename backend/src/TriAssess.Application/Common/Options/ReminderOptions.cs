namespace TriAssess.Application.Common.Options;

/// <summary>
/// RPT · Khi nào thì nhắc trước hạn, bind từ section <c>Reminders</c> (FR-RPT-04, FR-ANL-04, NFR-21).
/// </summary>
public sealed class ReminderOptions
{
    public const string SectionName = "Reminders";

    /// <summary>FR-RPT-04 · Nhắc trước <c>LockAt</c> và trước hạn của mục cần xử lý bao nhiêu giờ.</summary>
    public int LeadHours { get; set; } = 24;

    /// <summary>
    /// Chỉ báo "đã niêm phong" cho bộ vừa niêm phong trong khoảng này, để lần chạy đầu trên một
    /// database cũ không báo lại mọi mốc đã qua.
    /// </summary>
    public int SealedLookbackHours { get; set; } = 24;

    /// <summary>FR-ANL-04 · Gửi cảnh báo sớm trước <c>LockAt</c> bao nhiêu ngày.</summary>
    public int EarlyWarningLeadDays { get; set; } = 7;
}
