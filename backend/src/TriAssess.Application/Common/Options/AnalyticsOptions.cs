namespace TriAssess.Application.Common.Options;

/// <summary>
/// Tham số vận hành của Analytics Engine, bind từ section <c>Analytics</c> của
/// <c>appsettings</c> (FR-ANL-01, FR-ANL-02).
/// </summary>
/// <remarks>
/// <para>
/// <b>Không có ngưỡng nghiệp vụ nào ở đây</b> — mọi giá trị dưới đây là tham số HẠ TẦNG: chu kỳ
/// job, chặn trên số bản ghi, hạn mức gọi. Ngưỡng đạt của nhận định vẫn ở
/// <c>ClaimSources.PassThreshold</c> và PM sửa qua API (NFR-21). Hai loại con số này hay bị nhầm
/// lẫn: <i>"6 giờ một lần"</i> là quyết định của người vận hành, còn <i>"tối thiểu 20 use case
/// cỡ trung"</i> là quyết định của hội đồng.
/// </para>
/// <para>
/// Giá trị mặc định ở đây là giá trị của FR-ANL-01 (<i>"every 6 hours"</i>); người triển khai đổi
/// được qua cấu hình mà không build lại.
/// </para>
/// </remarks>
public sealed class AnalyticsOptions
{
    /// <summary>Tên section trong <c>appsettings</c>.</summary>
    public const string SectionName = "Analytics";

    /// <summary>Chu kỳ đồng bộ nền, theo giờ — FR-ANL-01 <i>"every 6 hours"</i>.</summary>
    public int SyncIntervalHours { get; set; } = 6;

    /// <summary>
    /// Khoảng cách tối thiểu giữa hai lần đồng bộ THEO YÊU CẦU của cùng một nhóm, theo phút.
    /// </summary>
    /// <remarks>
    /// Bảo vệ hạn mức API của GitHub, thứ dùng chung cho cả hệ thống: nếu không có nó thì một
    /// nhóm bấm liên tục sẽ làm job nền của mọi nhóm khác hỏng (FR-ANL-01 <i>"aware of rate
    /// limits"</i>).
    /// </remarks>
    public int OnDemandSyncCooldownMinutes { get; set; } = 10;

    /// <summary>Số commit tối đa đọc về trong MỘT lần đồng bộ của một repository.</summary>
    /// <remarks>
    /// Chia lô để một repository lớn không làm một lần chạy kéo dài vô hạn; phần còn lại thuộc
    /// lần chạy sau, và vì đồng bộ là tăng dần nên không commit nào bị bỏ sót.
    /// </remarks>
    public int MaxCommitsPerSync { get; set; } = 500;

    /// <summary>Số pull request tối đa đọc về trong một lần đồng bộ.</summary>
    public int MaxPullRequestsPerSync { get; set; } = 200;

    /// <summary>Số repository tối đa xử lý trong MỘT lần chạy job nền.</summary>
    public int MaxRepositoriesPerRun { get; set; } = 50;
}
