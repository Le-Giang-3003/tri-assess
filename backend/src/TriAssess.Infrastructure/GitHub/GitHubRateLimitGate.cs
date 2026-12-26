using System.Globalization;
using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Infrastructure.Evidence;

namespace TriAssess.Infrastructure.GitHub;

/// <summary>
/// Trạng thái hạn mức GitHub dùng chung cho cả hai client — FR-ANL-01 <i>"aware of rate limits"</i>,
/// NFR-10.
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao một đối tượng dùng chung chứ không phải phép kiểm trong từng client.</b> Hạn mức của
/// GitHub tính theo TÀI KHOẢN, không theo tiến trình hay theo client: lượt gọi của job đồng bộ
/// (<see cref="IGitHubActivityClient"/>) và của thao tác người dùng
/// (<see cref="IGitHubRepositoryClient"/>) rút từ cùng một túi. Hai bộ đếm riêng không bao giờ
/// nhìn thấy nhau, nên chỉ một bộ đếm chung mới trả lời được câu hỏi thật sự quan trọng:
/// <i>"còn đủ cho việc người dùng đang chờ không?"</i>.
/// </para>
/// <para>
/// <b>Hai mức chặn, vì hai loại lời gọi có giá trị khác nhau:</b>
/// </para>
/// <list type="bullet">
/// <item>
/// Lời gọi NỀN (đồng bộ) dừng khi phần còn lại tụt xuống dưới
/// <see cref="GitHubOptions.ReserveRequestsForUserActions"/>. Đồng bộ chậm vài giờ không ai thấy;
/// đăng ký repository hỏng vì hết hạn mức thì nhóm bị chặn ngay trước mặt.
/// </item>
/// <item>
/// Lời gọi của NGƯỜI DÙNG chỉ dừng khi hạn mức đã cạn hẳn, và khi đó nó biết chính xác thời điểm
/// được phép thử lại để báo cho người dùng thay vì ném ra một lỗi mơ hồ.
/// </item>
/// </list>
/// <para>
/// <b>Secondary rate limit</b> (GitHub chặn vì gọi quá nhanh, không vì hết hạn mức) trả <c>403</c>
/// hoặc <c>429</c> kèm <c>Retry-After</c> và KHÔNG kèm <c>x-ratelimit-remaining: 0</c>. Nó được
/// xử lý ở cùng chỗ: tạm dừng tới thời điểm header chỉ ra. Thử lại ngay một lời gọi đã bị chặn là
/// cách chắc chắn nhất để bị chặn lâu hơn.
/// </para>
/// <para>
/// Singleton và dùng được từ nhiều luồng: trạng thái chỉ là ba giá trị nguyên thuỷ, đọc/ghi dưới
/// một khoá. Không bền vững qua lần khởi động lại — chấp nhận được, vì lần gọi đầu tiên sau khi
/// khởi động lại đọc lại header và dựng lại trạng thái ngay.
/// </para>
/// </remarks>
public sealed class GitHubRateLimitGate(
    IDateTimeProvider clock,
    IOptions<GitHubOptions> options,
    ILogger<GitHubRateLimitGate> logger)
{
    /// <summary>Chờ bao lâu khi GitHub chặn mà không nói rõ thời điểm — mặc định của secondary limit.</summary>
    private static readonly TimeSpan DefaultBackoff = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Chỗ cho lời gọi ĐỒNG BỘ chạy cùng lúc. Chung cho cả hệ thống vì GitHub đếm lời gọi đồng thời theo
    /// tài khoản: đồng bộ theo yêu cầu và job nền chạy trùng nhau vẫn không vượt mức.
    /// </summary>
    public SemaphoreSlim BackgroundSlots { get; } =
        new(Math.Max(1, options.Value.MaxConcurrentRequests));

    private readonly object _sync = new();
    private readonly GitHubOptions _options = options.Value;

    private DateTime? _resumeAt;
    private int? _remaining;
    private DateTime? _windowResetAt;

    /// <summary>Phần hạn mức còn lại mà lần gọi gần nhất báo về; <c>null</c> = chưa gọi lần nào.</summary>
    public int? Remaining { get { lock (_sync) return _remaining; } }

    /// <summary>Thời điểm được phép gọi lại; <c>null</c> = đang không bị chặn.</summary>
    public DateTime? ResumeAt { get { lock (_sync) return _resumeAt; } }

    /// <summary>
    /// Có được gọi GitHub lúc này không.
    /// </summary>
    /// <param name="background">
    /// <c>true</c> cho job đồng bộ — nó phải nhường phần dự trữ cho thao tác của người dùng.
    /// </param>
    /// <param name="reason">Lý do bị chặn, đã kèm thời điểm thử lại; <c>null</c> khi được phép.</param>
    public bool TryEnter(bool background, out string? reason)
    {
        lock (_sync)
        {
            if (_resumeAt is { } resumeAt && clock.UtcNow < resumeAt)
            {
                reason = $"GitHub đã hết hạn mức; thử lại sau {Format(resumeAt)}.";
                return false;
            }

            var reserve = Math.Max(0, _options.ReserveRequestsForUserActions);

            if (background && _remaining is { } remaining && remaining <= reserve
                && _windowResetAt is { } windowReset && clock.UtcNow < windowReset)
            {
                reason = $"Hạn mức GitHub còn {remaining} lượt, dưới mức dự trữ {reserve} cho thao "
                    + $"tác của người dùng; đồng bộ tiếp tục sau {Format(windowReset)}.";

                return false;
            }

            reason = null;
            return true;
        }
    }

    /// <summary>
    /// Đọc header hạn mức của một response và cập nhật trạng thái.
    /// </summary>
    /// <returns><c>true</c> khi chính response này là một lần bị chặn vì hạn mức.</returns>
    /// <remarks>
    /// GitHub trả <b>403</b> cho hạn mức chính đã cạn và <c>403</c> hoặc <c>429</c> cho secondary
    /// limit — <c>429</c> KHÔNG phải mã duy nhất. Phân biệt bằng header chứ không bằng mã: một
    /// <c>403</c> kèm <c>x-ratelimit-remaining: 0</c> là hết hạn mức (thử lại sau là xong), một
    /// <c>403</c> không kèm gì là không có quyền (thử lại bao nhiêu lần cũng thế).
    /// </remarks>
    public bool Observe(HttpResponseMessage response)
    {
        var remaining = ReadInt(response, "x-ratelimit-remaining");
        var resetAt = ReadUnixSeconds(response, "x-ratelimit-reset");
        var retryAfter = ReadRetryAfter(response);

        var isRateLimited =
            response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests
            && (remaining == 0 || retryAfter is not null);

        lock (_sync)
        {
            if (remaining is not null) _remaining = remaining;
            if (resetAt is not null) _windowResetAt = resetAt;

            if (!isRateLimited) return false;

            var until = retryAfter is { } wait
                ? clock.UtcNow.Add(wait)
                : resetAt ?? clock.UtcNow.Add(DefaultBackoff);

            // Giữ mốc XA hơn: hai lần bị chặn liên tiếp không được rút ngắn thời gian chờ.
            if (_resumeAt is null || until > _resumeAt) _resumeAt = until;

            logger.LogWarning(
                "GitHub chặn vì hạn mức ({StatusCode}); tạm dừng gọi tới {ResumeAt:O}.",
                (int)response.StatusCode, _resumeAt);

            return true;
        }
    }

    private string Format(DateTime resumeAt)
    {
        var wait = resumeAt - clock.UtcNow;

        return wait < TimeSpan.FromMinutes(1)
            ? $"{Math.Max(1, (int)wait.TotalSeconds)} giây"
            : $"{(int)Math.Ceiling(wait.TotalMinutes)} phút";
    }

    private static int? ReadInt(HttpResponseMessage response, string header) =>
        response.Headers.TryGetValues(header, out var values)
            && int.TryParse(
                values.FirstOrDefault(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;

    private static DateTime? ReadUnixSeconds(HttpResponseMessage response, string header) =>
        ReadInt(response, header) is { } seconds
            ? DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime
            : null;

    /// <summary>
    /// <c>Retry-After</c> dạng số giây; dạng ngày HTTP thì <c>HttpClient</c> đã phân giải sẵn.
    /// </summary>
    private static TimeSpan? ReadRetryAfter(HttpResponseMessage response)
    {
        var retryAfter = response.Headers.RetryAfter;

        if (retryAfter is null) return null;
        if (retryAfter.Delta is { } delta) return delta;

        return retryAfter.Date is { } date ? date - DateTimeOffset.UtcNow : null;
    }
}
