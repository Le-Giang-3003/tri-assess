using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Infrastructure.Evidence;

/// <summary>Cấu hình truy cập GitHub, bind từ section <c>GitHub</c>.</summary>
public sealed class GitHubOptions
{
    public const string SectionName = "GitHub";

    /// <summary>Gốc REST API. Đổi được để trỏ sang GitHub Enterprise.</summary>
    public string ApiBaseUrl { get; set; } = "https://api.github.com/";

    /// <summary>
    /// Token đọc. Để trống thì chỉ đọc được repository CÔNG KHAI.
    /// </summary>
    /// <remarks>
    /// <b>Là secret</b> — chỉ đặt ở <c>appsettings.Development.json</c> hoặc biến môi trường, không
    /// bao giờ ở <c>appsettings.json</c> (NFR-08). Khi GitHub App được cấu hình
    /// (SRS §5.4 #11) thì chỗ này thành installation token và repository riêng tư của nhóm cũng
    /// đọc được.
    /// </remarks>
    public string? AccessToken { get; set; }

    /// <summary>Timeout mỗi lời gọi, giây — NFR-10.</summary>
    public int TimeoutSeconds { get; set; } = 10;

    /// <summary>Số lần thử lại khi GitHub trả lỗi tạm thời — NFR-10.</summary>
    public int RetryCount { get; set; } = 2;
}

/// <summary>
/// Gọi REST API của GitHub — hiện thực của <see cref="IGitHubRepositoryClient"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>NFR-10 quyết định hình dạng của lớp này</b>: mỗi lời gọi có timeout, có retry với backoff,
/// và <see cref="TryGetHeadCommitShaAsync"/> KHÔNG BAO GIỜ ném — vì job niêm phong không được
/// chặn vì GitHub (FR-EVD-05).
/// </para>
/// <para>
/// Retry chỉ cho lỗi TẠM THỜI (5xx, 429, timeout, lỗi mạng). <c>404</c> và <c>401</c> là câu trả
/// lời dứt khoát — thử lại chúng chỉ làm người dùng chờ lâu hơn để nhận cùng một kết quả.
/// </para>
/// <para>
/// ⚠ Xác thực bằng một token tĩnh, chưa phải GitHub App (SRS §5.4 #11). Hệ quả thực tế: repository
/// riêng tư của nhóm chỉ đọc được nếu token có quyền trên đó. Hợp đồng
/// <see cref="IGitHubRepositoryClient"/> không đổi khi App lên.
/// </para>
/// </remarks>
public sealed class GitHubRepositoryClient : IGitHubRepositoryClient
{
    private readonly HttpClient _http;
    private readonly GitHubOptions _options;
    private readonly ILogger<GitHubRepositoryClient> _logger;

    public GitHubRepositoryClient(
        HttpClient http,
        IOptions<GitHubOptions> options,
        ILogger<GitHubRepositoryClient> logger)
    {
        _options = options.Value;
        _logger = logger;
        _http = http;

        _http.BaseAddress = new Uri(_options.ApiBaseUrl);
        _http.Timeout = TimeSpan.FromSeconds(Math.Max(1, _options.TimeoutSeconds));

        // GitHub từ chối request không có User-Agent.
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("TriAssess/1.0");
        _http.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        if (!string.IsNullOrWhiteSpace(_options.AccessToken))
        {
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _options.AccessToken);
        }
    }

    public async Task<GitHubAccessResult> CheckAccessAsync(
        string owner,
        string name,
        CancellationToken cancellationToken)
    {
        var outcome = await SendWithRetryAsync(
            $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(name)}", cancellationToken);

        if (outcome.TransientFailure) return GitHubAccessResult.Unavailable;

        if (outcome.Response is null) return GitHubAccessResult.Unavailable;

        using var response = outcome.Response;

        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Unauthorized
            or HttpStatusCode.Forbidden)
        {
            return GitHubAccessResult.NotAccessible;
        }

        if (!response.IsSuccessStatusCode) return GitHubAccessResult.Unavailable;

        var payload = await response.Content.ReadFromJsonAsync<RepositoryPayload>(cancellationToken);

        if (payload?.DefaultBranch is null) return GitHubAccessResult.Unavailable;

        return GitHubAccessResult.Accessible(payload.DefaultBranch, payload.Private);
    }

    public async Task<string?> TryGetHeadCommitShaAsync(
        string owner,
        string name,
        string branch,
        CancellationToken cancellationToken)
    {
        var path = $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(name)}"
            + $"/commits/{Uri.EscapeDataString(branch)}";

        var outcome = await SendWithRetryAsync(path, cancellationToken);

        if (outcome.Response is null) return null;

        using var response = outcome.Response;

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "GitHub trả {StatusCode} khi lấy HEAD của {Owner}/{Name}@{Branch}; niêm phong tiếp "
                + "tục với CommitSha = null (NFR-10).",
                (int)response.StatusCode, owner, name, branch);

            return null;
        }

        var payload = await response.Content.ReadFromJsonAsync<CommitPayload>(cancellationToken);

        return payload?.Sha;
    }

    /// <summary>
    /// Gọi GitHub, thử lại với backoff khi lỗi TẠM THỜI. Không bao giờ ném — người gọi quyết định
    /// nghĩa của việc không có kết quả (NFR-10).
    /// </summary>
    private async Task<(HttpResponseMessage? Response, bool TransientFailure)> SendWithRetryAsync(
        string path,
        CancellationToken cancellationToken)
    {
        var attempts = Math.Max(0, _options.RetryCount) + 1;

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            try
            {
                var response = await _http.GetAsync(path, cancellationToken);

                var isTransient = (int)response.StatusCode >= 500
                    || response.StatusCode == HttpStatusCode.TooManyRequests;

                if (!isTransient || attempt == attempts) return (response, false);

                response.Dispose();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Huỷ do người gọi (shutdown, request bị abort) KHÔNG phải lỗi của GitHub và
                // không được thử lại.
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                if (attempt == attempts)
                {
                    _logger.LogWarning(ex, "Gọi GitHub {Path} thất bại sau {Attempts} lần.", path, attempts);
                    return (null, true);
                }
            }

            // Backoff tuyến tính: 200 ms, 400 ms… Đủ để vượt một nhịp rate limit mà không làm một
            // request của người dùng chờ hàng giây.
            await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt), cancellationToken);
        }

        return (null, true);
    }

    private sealed record RepositoryPayload
    {
        [JsonPropertyName("default_branch")] public string? DefaultBranch { get; init; }
        [JsonPropertyName("private")] public bool Private { get; init; }
    }

    private sealed record CommitPayload
    {
        [JsonPropertyName("sha")] public string? Sha { get; init; }
    }
}
