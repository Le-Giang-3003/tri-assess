using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Analytics;
using TriAssess.Infrastructure.Evidence;

namespace TriAssess.Infrastructure.Analytics;

/// <summary>
/// Đọc commit và pull request từ REST API của GitHub — hiện thực của
/// <see cref="IGitHubActivityClient"/> (FR-ANL-01).
/// </summary>
/// <remarks>
/// <para>
/// <b>Chi phí lời gọi, nói thẳng ra vì nó là ràng buộc thật của FR-ANL-01
/// (<i>"aware of rate limits"</i>):</b> danh sách commit lấy được theo trang 100 cái một lần,
/// nhưng <b>số dòng thêm/xoá và danh sách file chỉ có ở endpoint CHI TIẾT của từng commit</b>.
/// Vì vậy một lần đồng bộ tốn khoảng <c>⌈n/100⌉ + n</c> lời gọi với <c>n</c> commit mới.
/// </para>
/// <para>
/// Điều đó chấp nhận được <b>vì đồng bộ là tăng dần</b>: lần đầu của một repository 500 commit tốn
/// khoảng 505 lời gọi, nhưng mỗi lần sau đó chỉ tốn vài cái vì <c>since</c> loại hết phần đã có.
/// <c>maxCommits</c> chặn trên cho lần đầu, và phần còn lại thuộc lần chạy sau — không commit nào
/// bị bỏ sót.
/// </para>
/// <para>
/// <b>Commit chi tiết lỗi thì commit vẫn được trả về</b>, chỉ không có số dòng và danh sách file.
/// Hệ quả là metric <c>owned_path_commit_share</c> (nhận định <c>A1</c>) thiếu commit đó, trong
/// khi <c>commit_share</c> vẫn đủ. Bỏ hẳn commit vì thiếu phần phụ sẽ làm sai cả hai (BR-34).
/// </para>
/// <para>
/// Dùng chung <see cref="GitHubOptions"/> với <see cref="GitHubRepositoryClient"/>: cùng một
/// token, cùng một gốc API, cùng một chính sách timeout và retry. Hai lớp vì hai hợp đồng khác
/// nhau (xem <see cref="IGitHubActivityClient"/>), không vì hai cấu hình khác nhau.
/// </para>
/// </remarks>
public sealed class GitHubActivityClient : IGitHubActivityClient
{
    /// <summary>Số bản ghi mỗi trang — mức tối đa mà GitHub cho phép.</summary>
    private const int PageSize = 100;

    /// <summary>
    /// Phiên bản REST API khai ở header <c>X-GitHub-Api-Version</c>.
    /// </summary>
    /// <remarks>
    /// Ghim phiên bản để một thay đổi phía GitHub không âm thầm đổi hình dạng JSON. Cùng giá trị
    /// được ghi vào <c>AnalyticsSnapshots.ToolVersions</c> (FR-ANL-02), nên hai chỗ phải khớp.
    /// </remarks>
    private const string ApiVersion = "2022-11-28";

    private readonly HttpClient _http;
    private readonly GitHubOptions _options;
    private readonly ILogger<GitHubActivityClient> _logger;

    public GitHubActivityClient(
        HttpClient http,
        IOptions<GitHubOptions> options,
        ILogger<GitHubActivityClient> logger)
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
        _http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", ApiVersion);

        if (!string.IsNullOrWhiteSpace(_options.AccessToken))
        {
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _options.AccessToken);
        }
    }

    public async Task<GitHubActivityResult<GitHubCommitRecord>> ListCommitsAsync(
        string owner,
        string name,
        string branch,
        DateTime? since,
        int maxCommits,
        CancellationToken cancellationToken)
    {
        var repo = $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(name)}";
        var summaries = new List<CommitListItem>();

        for (var page = 1; summaries.Count < maxCommits; page++)
        {
            var path = $"{repo}/commits?sha={Uri.EscapeDataString(branch)}"
                + $"&per_page={PageSize}&page={page}";

            if (since is { } sinceUtc)
            {
                // `since` của GitHub là ĐÓNG (>=), nên gửi đúng `LastSyncedAt` sẽ trả lại commit
                // cuối của lần trước. Không sao: khoá chính ghép (RepositoryId, Sha) loại nó ở
                // tầng ghi, còn cộng thêm một giây thì có nguy cơ bỏ sót commit cùng giây đó.
                path += $"&since={Uri.EscapeDataString(sinceUtc.ToString("O", CultureInfo.InvariantCulture))}";
            }

            var listed = await ReadAsync<List<CommitListItem>>(path, cancellationToken);

            if (!listed.IsAvailable)
            {
                return GitHubActivityResult<GitHubCommitRecord>.Unavailable(listed.Reason!);
            }

            var items = listed.Value ?? [];
            summaries.AddRange(items);

            // Trang chưa đầy nghĩa là đã hết lịch sử.
            if (items.Count < PageSize) break;
        }

        if (summaries.Count > maxCommits) summaries = summaries.Take(maxCommits).ToList();

        var records = new List<GitHubCommitRecord>(summaries.Count);

        foreach (var summary in summaries)
        {
            if (string.IsNullOrWhiteSpace(summary.Sha)) continue;

            records.Add(await ReadCommitDetailAsync(repo, summary, cancellationToken));
        }

        return GitHubActivityResult<GitHubCommitRecord>.Ok(records);
    }

    public async Task<GitHubActivityResult<GitHubPullRequestRecord>> ListPullRequestsAsync(
        string owner,
        string name,
        int maxPullRequests,
        CancellationToken cancellationToken)
    {
        var repo = $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(name)}";
        var records = new List<GitHubPullRequestRecord>();

        for (var page = 1; records.Count < maxPullRequests; page++)
        {
            // `state=all` vì `pr_review_ratio` tính trên MỌI pull request, không chỉ cái còn mở.
            var path = $"{repo}/pulls?state=all&sort=created&direction=desc"
                + $"&per_page={PageSize}&page={page}";

            var listed = await ReadAsync<List<PullRequestItem>>(path, cancellationToken);

            if (!listed.IsAvailable)
            {
                return GitHubActivityResult<GitHubPullRequestRecord>.Unavailable(listed.Reason!);
            }

            var items = listed.Value ?? [];

            foreach (var item in items)
            {
                var reviewCount = await CountReviewsAsync(repo, item.Number, cancellationToken);

                records.Add(new GitHubPullRequestRecord(
                    item.Number,
                    item.Title ?? $"#{item.Number}",
                    item.User?.Login,
                    MapState(item),
                    reviewCount,
                    item.Comments,
                    ToUtc(item.CreatedAt),
                    item.MergedAt is null ? null : ToUtc(item.MergedAt.Value),
                    item.ClosedAt is null ? null : ToUtc(item.ClosedAt.Value)));
            }

            if (items.Count < PageSize) break;
        }

        if (records.Count > maxPullRequests) records = records.Take(maxPullRequests).ToList();

        return GitHubActivityResult<GitHubPullRequestRecord>.Ok(records);
    }

    /// <summary>
    /// Lấy chi tiết một commit: số dòng thêm/xoá và danh sách file.
    /// </summary>
    /// <remarks>
    /// Chi tiết lỗi thì trả bản ghi với <c>Additions = 0</c>, <c>Deletions = 0</c> và danh sách
    /// file rỗng — xem phần ghi chú của lớp. <c>IsMerge</c> vẫn đúng vì nó suy từ số cha có trong
    /// danh sách, không cần chi tiết.
    /// </remarks>
    private async Task<GitHubCommitRecord> ReadCommitDetailAsync(
        string repo,
        CommitListItem summary,
        CancellationToken cancellationToken)
    {
        var isMerge = (summary.Parents?.Count ?? 0) > 1;

        var committedAt = ToUtc(
            summary.Commit?.Author?.Date
            ?? summary.Commit?.Committer?.Date
            ?? DateTimeOffset.UnixEpoch);

        var detail = await ReadAsync<CommitDetail>(
            $"{repo}/commits/{Uri.EscapeDataString(summary.Sha!)}", cancellationToken);

        if (!detail.IsAvailable || detail.Value is null)
        {
            _logger.LogDebug(
                "Không đọc được chi tiết commit {Sha}; metric theo đường dẫn sẽ thiếu commit này.",
                summary.Sha);

            return new GitHubCommitRecord(
                summary.Sha!,
                summary.Author?.Login,
                summary.Commit?.Author?.Email,
                committedAt,
                Additions: 0,
                Deletions: 0,
                isMerge,
                FirstLine(summary.Commit?.Message),
                Paths: []);
        }

        var files = detail.Value.Files ?? [];

        return new GitHubCommitRecord(
            summary.Sha!,
            summary.Author?.Login,
            summary.Commit?.Author?.Email,
            committedAt,
            detail.Value.Stats?.Additions ?? 0,
            detail.Value.Stats?.Deletions ?? 0,
            isMerge,
            FirstLine(summary.Commit?.Message),
            files.Where(f => !string.IsNullOrWhiteSpace(f.Filename)).Select(f => f.Filename!).ToList());
    }

    /// <summary>
    /// Số review của một pull request.
    /// </summary>
    /// <remarks>
    /// Một lời gọi nữa cho mỗi pull request, vì endpoint danh sách không mang số review. Lỗi thì
    /// trả <c>0</c>: <c>pr_review_ratio</c> là metric tham khảo của <c>TC2</c>, nên một con số
    /// thiếu chính xác ở đó không được làm cả lần đồng bộ hỏng.
    /// </remarks>
    private async Task<int> CountReviewsAsync(
        string repo,
        int number,
        CancellationToken cancellationToken)
    {
        var result = await ReadAsync<List<ReviewItem>>(
            $"{repo}/pulls/{number}/reviews?per_page={PageSize}", cancellationToken);

        return result.Value?.Count ?? 0;
    }

    /// <summary>
    /// Trạng thái GitHub của một pull request, ánh xạ sang <see cref="PullRequestStates"/>.
    /// </summary>
    /// <remarks>
    /// GitHub chỉ có <c>open</c> và <c>closed</c>; <c>Merged</c> được suy từ <c>merged_at</c>.
    /// Phân biệt hai cái là cần thiết: một pull request đóng mà không merge nghĩa là công việc bị
    /// bỏ, và nó không giống công việc đã vào nhánh chính.
    /// </remarks>
    private static string MapState(PullRequestItem item) => item switch
    {
        { MergedAt: not null } => PullRequestStates.Merged,
        { State: "closed" } => PullRequestStates.Closed,
        _ => PullRequestStates.Open,
    };

    /// <summary>Dòng đầu của commit message — phần duy nhất có ích khi liệt kê.</summary>
    private static string? FirstLine(string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) return null;

        var end = message.IndexOfAny(['\r', '\n']);

        return end < 0 ? message : message[..end];
    }

    /// <summary>
    /// Đổi thời điểm của GitHub sang <c>DateTime</c> UTC.
    /// </summary>
    /// <remarks>
    /// GitHub trả ISO-8601 có offset. Chuẩn hoá sang UTC ở đây vì mọi thời điểm trong hệ thống là
    /// UTC thuần (Database Design §0) và <c>UtcDateTimeConverter</c> dựa vào điều đó để trả hậu tố
    /// <c>Z</c> ra API (CLAUDE.md bẫy #10).
    /// </remarks>
    private static DateTime ToUtc(DateTimeOffset value) => value.UtcDateTime;

    /// <summary>
    /// Gọi GitHub và giải mã JSON, thử lại khi lỗi TẠM THỜI. Không bao giờ ném vì lỗi của GitHub.
    /// </summary>
    /// <remarks>
    /// Cùng chính sách retry với <see cref="GitHubRepositoryClient"/>: chỉ thử lại 5xx, 429,
    /// timeout và lỗi mạng. <c>404</c> và <c>401</c> là câu trả lời dứt khoát (NFR-10).
    /// </remarks>
    private async Task<(bool IsAvailable, T? Value, string? Reason)> ReadAsync<T>(
        string path,
        CancellationToken cancellationToken)
    {
        var attempts = Math.Max(0, _options.RetryCount) + 1;

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            try
            {
                using var response = await _http.GetAsync(path, cancellationToken);

                var isTransient = (int)response.StatusCode >= 500
                    || response.StatusCode == HttpStatusCode.TooManyRequests;

                if (isTransient && attempt < attempts)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt), cancellationToken);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var reason = $"GitHub trả {(int)response.StatusCode} cho {path}.";
                    _logger.LogWarning("{Reason}", reason);

                    return (false, default, reason);
                }

                return (true, await response.Content.ReadFromJsonAsync<T>(cancellationToken), null);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Huỷ do người gọi (shutdown, request bị abort) KHÔNG phải lỗi của GitHub.
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                if (attempt == attempts)
                {
                    _logger.LogWarning(ex, "Gọi GitHub {Path} thất bại sau {Attempts} lần.", path, attempts);

                    return (false, default, $"Không kết nối được tới GitHub khi gọi {path}.");
                }

                await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt), cancellationToken);
            }
        }

        return (false, default, $"Không đọc được {path} từ GitHub.");
    }

    // ── Hình dạng JSON của GitHub ────────────────────────────────────────────────

    private sealed record CommitListItem
    {
        [JsonPropertyName("sha")] public string? Sha { get; init; }
        [JsonPropertyName("commit")] public CommitBody? Commit { get; init; }
        [JsonPropertyName("author")] public UserRef? Author { get; init; }
        [JsonPropertyName("parents")] public List<ParentRef>? Parents { get; init; }
    }

    private sealed record CommitBody
    {
        [JsonPropertyName("message")] public string? Message { get; init; }
        [JsonPropertyName("author")] public SignatureBody? Author { get; init; }
        [JsonPropertyName("committer")] public SignatureBody? Committer { get; init; }
    }

    private sealed record SignatureBody
    {
        [JsonPropertyName("email")] public string? Email { get; init; }
        [JsonPropertyName("date")] public DateTimeOffset? Date { get; init; }
    }

    private sealed record UserRef
    {
        [JsonPropertyName("login")] public string? Login { get; init; }
    }

    private sealed record ParentRef
    {
        [JsonPropertyName("sha")] public string? Sha { get; init; }
    }

    private sealed record CommitDetail
    {
        [JsonPropertyName("stats")] public CommitStats? Stats { get; init; }
        [JsonPropertyName("files")] public List<CommitFileRef>? Files { get; init; }
    }

    private sealed record CommitStats
    {
        [JsonPropertyName("additions")] public int Additions { get; init; }
        [JsonPropertyName("deletions")] public int Deletions { get; init; }
    }

    private sealed record CommitFileRef
    {
        [JsonPropertyName("filename")] public string? Filename { get; init; }
    }

    private sealed record PullRequestItem
    {
        [JsonPropertyName("number")] public int Number { get; init; }
        [JsonPropertyName("title")] public string? Title { get; init; }
        [JsonPropertyName("state")] public string? State { get; init; }
        [JsonPropertyName("comments")] public int Comments { get; init; }
        [JsonPropertyName("user")] public UserRef? User { get; init; }
        [JsonPropertyName("created_at")] public DateTimeOffset CreatedAt { get; init; }
        [JsonPropertyName("merged_at")] public DateTimeOffset? MergedAt { get; init; }
        [JsonPropertyName("closed_at")] public DateTimeOffset? ClosedAt { get; init; }
    }

    private sealed record ReviewItem
    {
        [JsonPropertyName("id")] public long Id { get; init; }
    }
}
