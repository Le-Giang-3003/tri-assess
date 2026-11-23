using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Common.Options;

namespace TriAssess.Infrastructure.Analytics;

/// <summary>Cấu hình hai job nền của ANL, bind từ section <c>Analytics</c>.</summary>
/// <remarks>
/// Tách khỏi <see cref="AnalyticsOptions"/> của tầng Application vì nó chỉ nói chuyện HẠ TẦNG
/// (bật/tắt job, chu kỳ chụp snapshot) — Application không được biết là có một
/// <c>BackgroundService</c> nào tồn tại. Cùng mẫu với <c>SealingOptions</c> của EVD.
/// </remarks>
public sealed class AnalyticsJobOptions
{
    /// <summary>Cùng section với <see cref="AnalyticsOptions"/> để người vận hành chỉ sửa một chỗ.</summary>
    public const string SectionName = AnalyticsOptions.SectionName;

    /// <summary>
    /// Tắt cả hai job. Chỉ dùng cho môi trường test và cho một instance phụ không được chạy job.
    /// </summary>
    /// <remarks>
    /// Mặc định <c>true</c> nhưng bộ test tích hợp đặt <c>false</c>: một job gọi GitHub thật trong
    /// lúc test chạy là một lời gọi mạng không ai muốn, và nó cũng tiêu hạn mức API.
    /// </remarks>
    public bool JobsEnabled { get; set; } = true;

    /// <summary>
    /// Chu kỳ job chụp snapshot, phút.
    /// </summary>
    /// <remarks>
    /// Ngắn hơn chu kỳ đồng bộ (6 giờ) có chủ ý: snapshot phải được chụp SỚM sau khi niêm phong
    /// để hội đồng có số liệu trước buổi review, và nó không gọi GitHub nên chi phí một vòng chỉ
    /// là vài truy vấn database.
    /// </remarks>
    public int SnapshotIntervalMinutes { get; set; } = 5;
}

/// <summary>
/// FR-ANL-01 · Chạy <see cref="RepositorySyncService"/> theo chu kỳ của <c>SyncIntervalHours</c>.
/// </summary>
/// <remarks>
/// <para>
/// Lớp này cố tình MỎNG: nó chỉ biết <i>bao lâu chạy một lần</i>, toàn bộ nghiệp vụ nằm ở tầng
/// Application — cùng lý do với <c>SubmissionSealingService</c> của EVD, và nhờ vậy
/// <c>RepositorySyncTests</c> gọi thẳng service mà không cần dựng host.
/// </para>
/// <para>
/// <b>Tự bù sau khởi động lại</b> đến từ điều kiện truy vấn của service
/// (<c>LastSyncedAt &lt;= now - interval</c>), không từ lịch chạy ở đây.
/// </para>
/// <para>
/// Vòng chạy mỗi GIỜ thay vì mỗi 6 giờ, nhưng mỗi vòng chỉ xử lý repository đã quá hạn. Lý do:
/// một vòng 6 giờ có nghĩa là một repository vừa quá hạn phải chờ tới gần 6 giờ nữa, nên khoảng
/// trễ thực tế lên tới 12 giờ — gấp đôi thứ FR-ANL-01 yêu cầu.
/// </para>
/// </remarks>
public sealed class RepositorySyncBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<AnalyticsJobOptions> jobOptions,
    ILogger<RepositorySyncBackgroundService> logger) : BackgroundService
{
    /// <summary>Khoảng giữa hai lần QUÉT tìm repository quá hạn — xem ghi chú của lớp.</summary>
    private static readonly TimeSpan PollInterval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!jobOptions.Value.JobsEnabled)
        {
            logger.LogInformation("Job đồng bộ repository đang TẮT theo cấu hình.");
            return;
        }

        logger.LogInformation(
            "Job đồng bộ repository quét mỗi {PollMinutes} phút và đồng bộ repository đã quá hạn "
            + "(FR-ANL-01).",
            PollInterval.TotalMinutes);

        using var timer = new PeriodicTimer(PollInterval);

        // Chạy NGAY một lần trước khi vào vòng chờ: đó là lần tự bù sau khởi động lại.
        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await AnalyticsJobTimer.WaitAsync(timer, stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<RepositorySyncService>();

            await service.RunAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown bình thường.
        }
        catch (Exception ex)
        {
            // Một vòng hỏng KHÔNG được làm job dừng hẳn; vòng sau vẫn chạy, và vì `LastSyncedAt`
            // chỉ dời sau khi lưu xong nên repository bị bỏ sẽ được thử lại.
            logger.LogError(ex, "Một vòng của job đồng bộ repository đã lỗi.");
        }
    }
}

/// <summary>
/// FR-ANL-02 · Chạy <see cref="AnalyticsSnapshotService"/> để chụp số đo cho các bộ minh chứng
/// vừa niêm phong.
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao một job theo chu kỳ chứ không đẩy việc từ chính lúc niêm phong.</b> Job niêm phong
/// (FR-EVD-05) chốt từng bộ trong transaction riêng, và nó KHÔNG được chờ bất cứ thứ gì sau đó
/// (NFR-10). Một job độc lập quét theo điều kiện <i>"đã Sealed mà chưa có snapshot thành công"</i>
/// cho cùng kết quả, cộng thêm hai tính chất mà cách đẩy việc không có: nó tự bù sau khi hệ thống
/// khởi động lại giữa hai bước, và nó tự thử lại những bộ từng thất bại vì công cụ lỗi (BR-34).
/// </para>
/// <para>
/// Hệ quả phải biết: snapshot xuất hiện <i>sau</i> niêm phong vài phút, không phải tức thì. Đó là
/// lý do <c>GET /submissions/{id}/analytics-snapshot</c> có mã lỗi riêng
/// <c>ANALYTICS_SNAPSHOT_NOT_AVAILABLE</c> nói rõ "đang chụp, thử lại sau" thay vì trả 404.
/// </para>
/// </remarks>
public sealed class AnalyticsSnapshotBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<AnalyticsJobOptions> jobOptions,
    ILogger<AnalyticsSnapshotBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = jobOptions.Value;

        if (!settings.JobsEnabled)
        {
            logger.LogInformation("Job chụp snapshot số đo đang TẮT theo cấu hình.");
            return;
        }

        var interval = TimeSpan.FromMinutes(Math.Max(1, settings.SnapshotIntervalMinutes));

        logger.LogInformation(
            "Job chụp snapshot số đo chạy mỗi {IntervalMinutes} phút (FR-ANL-02).",
            interval.TotalMinutes);

        using var timer = new PeriodicTimer(interval);

        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await AnalyticsJobTimer.WaitAsync(timer, stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<AnalyticsSnapshotService>();

            await service.RunAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown bình thường.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Một vòng của job chụp snapshot số đo đã lỗi.");
        }
    }
}

/// <summary>Chờ nhịp kế tiếp, coi huỷ là "dừng vòng lặp" chứ không phải lỗi.</summary>
/// <remarks>
/// Dùng chung bởi hai job ở trên để không có hai cách xử lý shutdown khác nhau — một trong hai sẽ
/// ném <c>OperationCanceledException</c> ra ngoài và làm log shutdown bẩn.
/// </remarks>
internal static class AnalyticsJobTimer
{
    public static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
