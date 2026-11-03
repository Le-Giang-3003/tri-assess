using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Evidence.Common;

namespace TriAssess.Infrastructure.Evidence;

/// <summary>Cấu hình job niêm phong, bind từ section <c>Sealing</c>.</summary>
public sealed class SealingOptions
{
    public const string SectionName = "Sealing";

    /// <summary>Chu kỳ chạy, phút. FR-EVD-05 yêu cầu <b>mỗi 5 phút</b>.</summary>
    public int IntervalMinutes { get; set; } = 5;

    /// <summary>
    /// Tắt job. Chỉ dùng cho môi trường test và cho một instance phụ không được chạy job.
    /// </summary>
    public bool Enabled { get; set; } = true;
}

/// <summary>
/// FR-EVD-05 · Chạy <see cref="SubmissionSealer"/> mỗi 5 phút.
/// </summary>
/// <remarks>
/// <para>
/// Lớp này cố tình MỎNG: nó chỉ biết *bao lâu chạy một lần*, còn toàn bộ nghiệp vụ niêm phong nằm
/// ở <see cref="SubmissionSealer"/> của tầng Application. Nhờ vậy nghiệp vụ test được mà không
/// cần dựng một host (<c>SubmissionSealingTests</c> gọi thẳng sealer), và việc thay cơ chế hẹn giờ
/// — ví dụ sang Hangfire hay một cron bên ngoài — không chạm tới nghiệp vụ.
/// </para>
/// <para>
/// <b>Tự bù sau khởi động lại</b> (NFR-09) đến từ chính điều kiện truy vấn của sealer
/// (<c>LockAt &lt;= now</c>), không từ lịch chạy ở đây: hệ thống tắt hai ngày thì lần chạy đầu sau
/// khi bật sẽ chốt hết phần bị bỏ, không cần job này biết nó đã nghỉ bao lâu.
/// </para>
/// <para>
/// Mỗi vòng lấy một SCOPE RIÊNG: <c>DbContext</c> là scoped, và giữ một context sống suốt đời
/// tiến trình sẽ tích luỹ change tracker cho tới khi hết bộ nhớ.
/// </para>
/// </remarks>
public sealed class SubmissionSealingService(
    IServiceScopeFactory scopeFactory,
    IOptions<SealingOptions> options,
    ILogger<SubmissionSealingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;

        if (!settings.Enabled)
        {
            logger.LogInformation("Job niêm phong bộ minh chứng đang TẮT theo cấu hình.");
            return;
        }

        var interval = TimeSpan.FromMinutes(Math.Max(1, settings.IntervalMinutes));

        logger.LogInformation(
            "Job niêm phong bộ minh chứng chạy mỗi {IntervalMinutes} phút (FR-EVD-05).",
            interval.TotalMinutes);

        using var timer = new PeriodicTimer(interval);

        // Chạy NGAY một lần trước khi vào vòng chờ: đó là lần tự bù sau khởi động lại (NFR-09).
        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var sealer = scope.ServiceProvider.GetRequiredService<SubmissionSealer>();

            await sealer.RunAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown bình thường.
        }
        catch (Exception ex)
        {
            // Một vòng hỏng KHÔNG được làm job dừng hẳn: vòng sau vẫn phải chạy, và vì sealer
            // idempotent nên nó sẽ xử lý lại đúng những bộ còn thiếu.
            logger.LogError(ex, "Một vòng của job niêm phong bộ minh chứng đã lỗi.");
        }
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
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
