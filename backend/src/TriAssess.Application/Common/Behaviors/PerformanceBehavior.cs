using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace TriAssess.Application.Common.Behaviors;

/// <summary>
/// Đo thời gian xử lý mỗi request và cảnh báo khi vượt ngưỡng của NFR-01.
/// </summary>
/// <remarks>
/// NFR-01 đặt p95 ≤ 1 s cho đọc và ≤ 2 s cho ghi. Behavior này không thay thế k6 — nó chỉ để
/// một handler chậm lộ ra trong log ngay khi đang phát triển, thay vì chờ tới lúc đo tải.
/// Ngưỡng cảnh báo lấy mốc ghi (2 s) cho mọi request để không báo động giả.
/// </remarks>
public sealed class PerformanceBehavior<TRequest, TResponse>(ILogger<PerformanceBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const int WarnThresholdMilliseconds = 2000;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = await next();
        stopwatch.Stop();

        if (stopwatch.ElapsedMilliseconds > WarnThresholdMilliseconds)
        {
            logger.LogWarning(
                "{RequestName} mất {Elapsed} ms, vượt ngưỡng {Threshold} ms của NFR-01",
                typeof(TRequest).Name, stopwatch.ElapsedMilliseconds, WarnThresholdMilliseconds);
        }

        return response;
    }
}
