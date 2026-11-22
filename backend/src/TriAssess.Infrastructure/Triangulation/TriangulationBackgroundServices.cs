using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Triangulation.Common;

namespace TriAssess.Infrastructure.Triangulation;

/// <summary>Cấu hình hai job nền của TRI, bind từ section <c>Triangulation</c>.</summary>
/// <remarks>
/// Tách khỏi tầng Application vì nó chỉ nói chuyện HẠ TẦNG (bật/tắt job, chu kỳ) — Application
/// không được biết là có một <c>BackgroundService</c> nào tồn tại. Cùng mẫu với
/// <c>AnalyticsJobOptions</c> của ANL và <c>SealingOptions</c> của EVD.
/// </remarks>
public sealed class TriangulationJobOptions
{
    /// <summary>Tên section trong <c>appsettings</c>.</summary>
    public const string SectionName = "Triangulation";

    /// <summary>
    /// Tắt cả hai job. Mặc định <c>true</c>; bộ test tích hợp đặt <c>false</c> để job không chạy
    /// song song với test và làm dữ liệu đổi dưới chân nó.
    /// </summary>
    public bool JobsEnabled { get; set; } = true;

    /// <summary>
    /// Chu kỳ job tính lại kết quả nhận định, phút.
    /// </summary>
    /// <remarks>
    /// 5 phút giống job niêm phong của EVD: đủ nhanh để hội đồng thấy số liệu mới trước buổi
    /// review, và nó không gọi dịch vụ ngoài nào nên một vòng chỉ là vài truy vấn database.
    /// </remarks>
    public int RecomputeIntervalMinutes { get; set; } = 5;

    /// <summary>
    /// Chu kỳ job theo dõi hạn sửa, phút.
    /// </summary>
    /// <remarks>
    /// 15 phút: hạn sửa là một mốc theo NGÀY, nên độ trễ 15 phút không đổi kết quả nào — và một
    /// vòng thưa hơn giữ tải database thấp hơn.
    /// </remarks>
    public int FollowUpIntervalMinutes { get; set; } = 15;
}

/// <summary>
/// FR-TRI-01, FR-TRI-02 · Chạy <see cref="ClaimResultRecomputeService"/> theo chu kỳ.
/// </summary>
/// <remarks>
/// <para>
/// Lớp này cố tình MỎNG: nó chỉ biết <i>bao lâu chạy một lần</i>, toàn bộ nghiệp vụ nằm ở tầng
/// Application — cùng lý do với <c>AnalyticsSnapshotBackgroundService</c> của ANL, và nhờ vậy unit
/// test gọi thẳng service mà không cần dựng host.
/// </para>
/// <para>
/// <b>Tự bù sau khởi động lại</b> đến từ điều kiện quét của service (mọi lượt review ở mốc đang
/// hoạt động), không từ lịch chạy ở đây: nó không ghi nhớ "đã chạy tới đâu", nên không có gì để
/// mất khi tiến trình dừng.
/// </para>
/// </remarks>
public sealed class ClaimResultRecomputeBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<TriangulationJobOptions> jobOptions,
    ILogger<ClaimResultRecomputeBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!jobOptions.Value.JobsEnabled)
        {
            logger.LogInformation("Job tính lại kết quả nhận định đang TẮT theo cấu hình.");
            return;
        }

        var interval = TimeSpan.FromMinutes(
            Math.Max(1, jobOptions.Value.RecomputeIntervalMinutes));

        logger.LogInformation(
            "Job tính lại kết quả nhận định chạy mỗi {Minutes} phút (FR-TRI-01, FR-TRI-02).",
            interval.TotalMinutes);

        using var timer = new PeriodicTimer(interval);

        // Chạy NGAY một lần trước khi vào vòng chờ: đó là lần tự bù sau khởi động lại.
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
            var service = scope.ServiceProvider.GetRequiredService<ClaimResultRecomputeService>();

            await service.RunAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown bình thường.
        }
        catch (Exception ex)
        {
            // Một vòng hỏng KHÔNG được làm job dừng hẳn; vòng sau vẫn chạy, và vì phép tính là
            // idempotent nên chạy lại không sinh dữ liệu trùng.
            logger.LogError(ex, "Một vòng của job tính lại kết quả nhận định đã lỗi.");
        }
    }

    /// <summary>Chờ nhịp kế tiếp; <c>false</c> khi host đang dừng.</summary>
    internal static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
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

/// <summary>
/// FR-TRI-10 · Chạy <see cref="RevisionFollowUpService"/> theo chu kỳ.
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao một job theo chu kỳ chứ không một lịch hẹn tại <c>RevisionDueAt</c>.</b> Một lịch hẹn
/// trong tiến trình mất khi tiến trình khởi động lại, và hạn sửa cách lúc công bố nhiều tuần. Điều
/// kiện quét của service (<i>"đã công bố, đã tới hạn, chưa theo dõi"</i>) không phụ thuộc vào việc
/// tiến trình có sống liên tục hay không (NFR-09).
/// </para>
/// <para>
/// Lớp này cũng chỉ là bộ hẹn giờ; nghiệp vụ ở tầng Application nên test gọi thẳng service.
/// </para>
/// </remarks>
public sealed class RevisionFollowUpBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<TriangulationJobOptions> jobOptions,
    ILogger<RevisionFollowUpBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!jobOptions.Value.JobsEnabled)
        {
            logger.LogInformation("Job theo dõi hạn sửa đang TẮT theo cấu hình.");
            return;
        }

        var interval = TimeSpan.FromMinutes(
            Math.Max(1, jobOptions.Value.FollowUpIntervalMinutes));

        logger.LogInformation(
            "Job theo dõi hạn sửa chạy mỗi {Minutes} phút (FR-TRI-10, BR-30).",
            interval.TotalMinutes);

        using var timer = new PeriodicTimer(interval);

        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await ClaimResultRecomputeBackgroundService.WaitAsync(timer, stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<RevisionFollowUpService>();

            await service.RunAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown bình thường.
        }
        catch (Exception ex)
        {
            // Một vòng hỏng KHÔNG dừng job; vì `FollowUpResult` vẫn null nên vòng sau thử lại.
            logger.LogError(ex, "Một vòng của job theo dõi hạn sửa đã lỗi.");
        }
    }
}
