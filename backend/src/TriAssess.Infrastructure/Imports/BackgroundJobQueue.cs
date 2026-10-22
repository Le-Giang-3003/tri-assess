using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Infrastructure.Imports;

/// <summary>
/// Hàng đợi việc nền trong BỘ NHỚ của tiến trình — hiện thực của <see cref="IBackgroundJobQueue"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Giới hạn đã biết, và vì sao chấp nhận được bây giờ:</b> hàng đợi nằm trong bộ nhớ, nên tiến
/// trình chết giữa đường thì việc đang chờ bị mất và bản ghi <c>ImportBatches</c> sẽ đứng mãi ở
/// <c>Processing</c>. Chấp nhận được vì mọi lần import đều IDEMPOTENT theo khoá nghiệp vụ: PM nạp
/// lại đúng file đó là xong, không sinh bản ghi trùng. Khi hệ thống chạy nhiều instance thì thay
/// bằng một hàng đợi bền (Azure Queue, Hangfire) — chỉ cần một hiện thực khác của interface.
/// </para>
/// <para>
/// <c>BoundedChannelOptions</c> chứ không <c>Unbounded</c>: hàng đợi không trần sẽ biến một vòng
/// lặp gọi import thành một đường làm cạn bộ nhớ của tiến trình.
/// </para>
/// </remarks>
public sealed class BackgroundJobQueue : IBackgroundJobQueue
{
    /// <summary>
    /// Trần số việc chờ. Mỗi việc là một lần import của PM nên trần này rất rộng so với thực tế;
    /// nó ở đây để chặn trường hợp bất thường, không để điều tiết tải.
    /// </summary>
    private const int Capacity = 100;

    private readonly Channel<BackgroundJob> _channel = Channel.CreateBounded<BackgroundJob>(
        new BoundedChannelOptions(Capacity)
        {
            // Hàng đợi đầy thì người đẩy CHỜ, không bị mất việc: mất một lần import mà không ai
            // biết tệ hơn nhiều so với một request chậm.
            FullMode = BoundedChannelFullMode.Wait,
        });

    public ValueTask EnqueueAsync(string jobName, Func<IServiceProvider, CancellationToken, Task> work) =>
        _channel.Writer.WriteAsync(new BackgroundJob(jobName, work));

    /// <summary>Dành cho <see cref="BackgroundJobWorker"/>.</summary>
    internal IAsyncEnumerable<BackgroundJob> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

/// <summary>Một việc trong hàng đợi.</summary>
internal sealed record BackgroundJob(string Name, Func<IServiceProvider, CancellationToken, Task> Work);

/// <summary>
/// Chạy từng việc trong <see cref="BackgroundJobQueue"/>, mỗi việc trong MỘT SCOPE DI RIÊNG.
/// </summary>
/// <remarks>
/// <para>
/// Scope riêng là bắt buộc: việc nền chạy sau khi request đã kết thúc, nên <c>DbContext</c> của
/// request đã bị dispose. Dùng lại nó sẽ ném <c>ObjectDisposedException</c> ở một chỗ rất khó lần.
/// </para>
/// <para>
/// Một việc hỏng KHÔNG được làm chết worker: nếu worker chết thì mọi lần import sau đó im lặng
/// không chạy, và không có gì báo. Vì vậy mỗi việc được bọc <c>try/catch</c> và lỗi chỉ được ghi
/// log — trạng thái thất bại của chính lần import đã được <c>ImportBatchProcessor</c> ghi vào
/// database.
/// </para>
/// </remarks>
public sealed class BackgroundJobWorker(
    BackgroundJobQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<BackgroundJobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                await job.Work(scope.ServiceProvider, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Tiến trình đang tắt — không phải lỗi.
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Việc nền {JobName} thất bại.", job.Name);
            }
        }
    }
}
