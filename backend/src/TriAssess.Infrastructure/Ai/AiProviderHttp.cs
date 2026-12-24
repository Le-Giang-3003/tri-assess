using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using TriAssess.Application.Common.Options;

namespace TriAssess.Infrastructure.Ai;

/// <summary>Tiện ích HTTP dùng chung cho các client nhà cung cấp LLM.</summary>
internal static class AiProviderHttp
{
    /// <summary>
    /// Đọc thông điệp lỗi của nhà cung cấp để GHI LOG; không bao giờ ném và không bao giờ ra
    /// response.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Bắt buộc phải có, vì nếu không thì một mã <c>400</c> là không gỡ được: nhà cung cấp dùng
    /// cùng một mã cho hết credit, sai tên model, <c>max_tokens</c> vượt trần và prompt quá dài,
    /// và bốn nguyên nhân đó cần bốn cách sửa khác nhau. Log là nhật ký của người vận hành, không
    /// phải response, nên nó không rơi vào lý do trả ra API của chính hệ thống.
    /// </para>
    /// <para>
    /// Cắt còn 1 000 ký tự: thông điệp lỗi của nhà cung cấp vốn ngắn, phần dài bất thường là dấu
    /// hiệu response không phải lỗi chuẩn và cũng không đáng đổ hết vào log.
    /// </para>
    /// </remarks>
    internal static async Task<string> ReadErrorBodyAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(body)) return "(body rỗng)";

            return body.Length > 1000 ? body[..1000] + "…" : body;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException)
        {
            return $"(không đọc được body: {ex.GetType().Name})";
        }
    }

    /// <summary>
    /// Gửi request; gặp 429 hoặc 5xx tạm thời thì chờ rồi thử lại (NFR-10: lỗi nhà cung cấp là
    /// "thiếu bằng chứng", nhưng một lỗi chờ vài giây là hết thì không đáng làm mất cả lần chạy).
    /// </summary>
    /// <remarks>
    /// Tôn trọng <c>Retry-After</c> khi có, nhưng chặn ở <c>RetryMaxDelaySeconds</c>. Trả về response
    /// CUỐI (kể cả khi vẫn là lỗi) để chỗ gọi báo đúng mã. Chỉ thử lại các mã chờ-là-hết: 429, 502, 503,
    /// 504 — không thử lại 400/401/403 vì thử lại không đổi được kết quả.
    /// </remarks>
    internal static async Task<HttpResponseMessage> PostWithRetryAsync<TPayload>(
        HttpClient httpClient,
        string path,
        TPayload payload,
        AiOptions options,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            var response = await httpClient.PostAsJsonAsync(
                path, payload, AiResponseParser.JsonOptions, cancellationToken);

            if (!IsRetryable(response.StatusCode) || attempt >= options.MaxRetries) return response;

            var delay = RetryDelay(response, attempt, options);

            logger.LogWarning(
                "Nhà cung cấp AI trả {StatusCode}; thử lại lần {Attempt}/{Max} sau {Delay}s.",
                (int)response.StatusCode, attempt + 1, options.MaxRetries, (int)delay.TotalSeconds);

            response.Dispose();
            await Task.Delay(delay, cancellationToken);
        }
    }

    private static bool IsRetryable(HttpStatusCode status) =>
        status is HttpStatusCode.TooManyRequests
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;

    private static TimeSpan RetryDelay(
        HttpResponseMessage response,
        int attempt,
        AiOptions options)
    {
        var exponential = TimeSpan.FromSeconds(options.RetryBaseDelaySeconds * Math.Pow(2, attempt));
        var asked = response.Headers.RetryAfter?.Delta ?? TimeSpan.Zero;
        var cap = TimeSpan.FromSeconds(options.RetryMaxDelaySeconds);

        var wanted = asked > exponential ? asked : exponential;

        return wanted > cap ? cap : wanted;
    }
}
