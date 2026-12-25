using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Options;
using TriAssess.Application.Reporting.Common;
using TriAssess.Infrastructure.Triangulation;

namespace TriAssess.Infrastructure.Reporting;

/// <summary>Bật/tắt và chu kỳ của job nhắc việc, bind từ section <c>Reminders</c>.</summary>
public sealed class ReminderJobOptions
{
    /// <summary>Mặc định <c>true</c>; bộ test tích hợp đặt <c>false</c> (bẫy #13).</summary>
    public bool JobsEnabled { get; set; } = true;

    /// <summary>Chu kỳ quét, phút. Hạn nhắc tính theo giờ nên trễ 15 phút không đổi gì.</summary>
    public int IntervalMinutes { get; set; } = 15;

    /// <summary>Chu kỳ tính cảnh báo sớm, giờ — thưa hơn vì nó đọc toàn bộ commit của từng nhóm.</summary>
    public int EarlyWarningIntervalHours { get; set; } = 6;
}

/// <summary>FR-RPT-04, FR-ANL-04 · Chạy <see cref="ReminderService"/> theo chu kỳ.</summary>
/// <remarks>Chỉ là bộ hẹn giờ; nghiệp vụ và phép tự bù ở tầng Application.</remarks>
public sealed class ReminderBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<ReminderJobOptions> jobOptions,
    ILogger<ReminderBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!jobOptions.Value.JobsEnabled)
        {
            logger.LogInformation("Job nhắc việc đang TẮT theo cấu hình ({Section}).", ReminderOptions.SectionName);
            return;
        }

        using var timer = new PeriodicTimer(
            TimeSpan.FromMinutes(Math.Max(1, jobOptions.Value.IntervalMinutes)));

        var nextEarlyWarnings = DateTime.MinValue;

        do
        {
            var includeEarlyWarnings = DateTime.UtcNow >= nextEarlyWarnings;

            if (includeEarlyWarnings)
            {
                nextEarlyWarnings = DateTime.UtcNow.AddHours(
                    Math.Max(1, jobOptions.Value.EarlyWarningIntervalHours));
            }

            await RunOnceAsync(includeEarlyWarnings, stoppingToken);
        }
        while (await ClaimResultRecomputeBackgroundService.WaitAsync(timer, stoppingToken));
    }

    private async Task RunOnceAsync(bool includeEarlyWarnings, CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<ReminderService>();

            await service.RunAsync(includeEarlyWarnings, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown bình thường.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Một vòng của job nhắc việc đã lỗi.");
        }
    }
}
