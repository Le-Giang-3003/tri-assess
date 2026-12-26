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
using TriAssess.Infrastructure.GitHub;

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
/// Vì vậy một lần đồng bộ tốn khoảng <c>⌈n/100⌉ + k</c> lời gọi, với <c>n</c> là số commit trong
/// cửa sổ và <c>k</c> là số commit CHƯA CÓ trong database — phần đã có không bị đọc lại chi tiết.
/// Pull request tốn thêm <c>⌈m/100⌉</c> cộng một lời gọi cho mỗi pull request <b>vừa đổi</b>.
/// </para>
/// <para>
/// Điều đó chấp nhận được <b>vì đồng bộ là tăng dần</b>: lần đầu của một repository 500 commit tốn
/// khoảng 505 lời gọi, nhưng mỗi lần sau đó chỉ tốn vài cái vì <c>since</c> loại hết phần đã có.
/// Các lời gọi chi tiết chạy SONG SONG, tối đa <see cref="GitHubOptions.MaxConcurrentRequests"/>
/// cái một lúc: số lượt không đổi, chỉ thời gian chờ ngắn lại.
/// Khi cửa sổ rộng hơn <c>maxCommits</c>, lớp này lấy phần <b>CŨ NHẤT</b> và báo
/// <c>HasMore</c>: con trỏ đồng bộ là một mốc thời gian đi tới, nên chỉ chiều đó mới không để lại
/// lỗ hổng.
/// </para>
/// <para>
/// Mọi lời gọi đi qua <see cref="GitHubRateLimitGate"/>, và vì đồng bộ là việc NỀN nên nó dừng
/// sớm hơn: khi hạn mức còn tới mức dự trữ cho thao tác của người dùng, không phải khi cạn hẳn.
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

    /// <summary>
    /// Số trang danh sách tối đa một lần đồng bộ đi qua.
    /// </summary>
    /// <remarks>
    /// shortcut: cửa sổ rộng hơn 5 000 commit thì phần cũ nhất nằm ngoài tầm với và bị bỏ qua;
    /// nâng khi có repository thật vượt mức đó, bằng cách đi ngược bằng con trỏ `until`.
    /// </remarks>
    private const int MaxListPages = 50;

    /// <summary>Số trang danh sách đọc cùng lúc.</summary>
    private const int ListPageBatch = 5;

    private readonly HttpClient _http;
    private readonly GitHubOptions _options;
    private readonly GitHubRateLimitGate _rateLimit;
    private readonly ILogger<GitHubActivityClient> _logger;

    public GitHubActivityClient(
        HttpClient http,
        IOptions<GitHubOptions> options,
        GitHubRateLimitGate rateLimit,
        ILogger<GitHubActivityClient> logger)
    {
        _options = options.Value;
        _rateLimit = rateLimit;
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
        IReadOnlySet<string> knownShas,
        CancellationToken cancellationToken)
    {
        var repo = $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(name)}";
        var summaries = new List<CommitListItem>();
        var reachedEnd = false;

        // Đi HẾT cửa sổ chứ không dừng ở `maxCommits`. Trang danh sách rẻ (100 commit một lượt),
        // còn chi tiết thì một lượt một commit — nên dừng sớm ở đây không tiết kiệm được mấy mà
        // lại làm mất phần CŨ NHẤT của cửa sổ: GitHub trả mới nhất trước, và `since` chỉ cắt được
        // đầu cũ. Chặn trên áp lên phần lấy chi tiết, bên dưới.
        //
        // Lần đầu đọc luôn nhiều trang; những lần sau thường chỉ có một trang nên trang 1 đi một mình.
        var batch = since is null ? ListPageBatch : 1;

        for (var page = 1; page <= MaxListPages && !reachedEnd; page += batch, batch = ListPageBatch)
        {
            var pages = await Task.WhenAll(Enumerable.Range(page, batch)
                .Select(p => ReadAsync<List<CommitListItem>>(
                    CommitListPath(repo, branch, since, p), cancellationToken)));

            foreach (var read in pages)
            {
                if (!read.IsAvailable)
                {
                    return GitHubActivityResult<GitHubCommitRecord>.Unavailable(read.Reason!);
                }

                var items = read.Value ?? [];
                summaries.AddRange(items);

                // Trang chưa đầy nghĩa là đã hết lịch sử.
                if (items.Count < PageSize)
                {
                    reachedEnd = true;
                    break;
                }
            }
        }

        // Chạm chặn trên thì lấy phần CŨ NHẤT của cửa sổ, không phải phần mới nhất. Con trỏ đồng
        // bộ là một mốc thời gian đi tới, nên chỉ phần cũ nhất mới dời được con trỏ mà không để
        // lại lỗ hổng: lấy phần mới nhất rồi dời con trỏ tới hiện tại là vĩnh viễn mất khúc giữa.
        var hasMore = summaries.Count > maxCommits || !reachedEnd;

        if (summaries.Count > maxCommits)
        {
            summaries = summaries.TakeLast(maxCommits).ToList();
        }

        if (hasMore)
        {
            _logger.LogInformation(
                "Cửa sổ đồng bộ của {Repo} vượt {MaxCommits} commit; lần này xử lý phần cũ nhất và "
                + "lần chạy sau đi tiếp.",
                repo, maxCommits);
        }

        // Commit đã có trong database thì BỎ lời gọi chi tiết: nội dung một commit không đổi, nên
        // lượt gọi đó chỉ để dựng lại một bản ghi mà tầng ghi sẽ bỏ qua. Vẫn trả bản ghi về để con
        // trỏ đồng bộ dời đúng tới commit mới nhất đã xử lý.
        // Đọc từ CŨ tới mới để khi bị chặn giữa chừng thì phần đã đọc vẫn dùng được.
        var listed = summaries.Where(s => !string.IsNullOrWhiteSpace(s.Sha)).Reverse().ToList();
        var records = await Task.WhenAll(listed
            .Select(s => knownShas.Contains(s.Sha!)
                ? Task.FromResult<GitHubCommitRecord?>(Skeleton(s))
                : ReadCommitDetailAsync(repo, s, cancellationToken)));

        // Lỗi mạng khi chạy dồn thì đọc lại TỪNG CÁI một lần nữa: commit đã lưu không bao giờ được đọc
        // lại chi tiết, nên thiếu lúc này là thiếu vĩnh viễn.
        for (var i = 0; i < records.Length; i++)
        {
            if (records[i] is null && _rateLimit.TryEnter(background: true, out _))
            {
                records[i] = await ReadCommitDetailAsync(repo, listed[i], cancellationToken, isLastTry: true);
            }
        }

        // GitHub chặn giữa chừng: chỉ nhận phần CŨ NHẤT đã đọc đủ, phần còn lại để lần sau. Lưu
        // commit thiếu chi tiết là thiếu vĩnh viễn, vì commit đã có không bao giờ được đọc lại.
        var complete = records.TakeWhile(r => r is not null).Select(r => r!).ToList();

        if (complete.Count == 0 && records.Length > 0)
        {
            return GitHubActivityResult<GitHubCommitRecord>.Unavailable(
                $"GitHub chặn vì hạn mức khi đọc chi tiết commit của {repo}.");
        }

        return GitHubActivityResult<GitHubCommitRecord>.Ok(
            complete, hasMore || complete.Count < records.Length);
    }

    private static string CommitListPath(string repo, string branch, DateTime? since, int page)
    {
        var path = $"{repo}/commits?sha={Uri.EscapeDataString(branch)}&per_page={PageSize}&page={page}";

        // `since` của GitHub là ĐÓNG (>=), nên gửi đúng `LastSyncedAt` sẽ trả lại commit cuối của
        // lần trước. Không sao: khoá chính ghép (RepositoryId, Sha) loại nó ở tầng ghi, còn cộng
        // thêm một giây thì có nguy cơ bỏ sót commit cùng giây đó.
        return since is { } sinceUtc
            ? path + $"&since={Uri.EscapeDataString(sinceUtc.ToString("O", CultureInfo.InvariantCulture))}"
            : path;
    }

    public async Task<GitHubActivityResult<GitHubPullRequestRecord>> ListPullRequestsAsync(
        string owner,
        string name,
        int maxPullRequests,
        IReadOnlyDictionary<int, DateTime> reviewsReadAt,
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

            var reviewCounts = await Task.WhenAll(items.Select(item =>
            {
                // Pull request không đổi kể từ lần đọc trước thì số review của nó cũng không đổi:
                // `updated_at` của GitHub nhích theo mọi commit, bình luận và review. Bỏ được lời
                // gọi này là bỏ được phần tốn hạn mức nhất của cả lần đồng bộ — trước đây nó là
                // một lượt cho MỖI pull request, mỗi 6 giờ, kể cả pull request đã đóng từ lâu.
                var unchanged = reviewsReadAt.TryGetValue(item.Number, out var readAt)
                    && ToUtc(item.UpdatedAt ?? item.CreatedAt) <= readAt;

                return unchanged
                    ? Task.FromResult<int?>(null)
                    : CountReviewsAsync(repo, item.Number, cancellationToken);
            }));

            // Bị chặn giữa chừng thì số review vừa đọc không đủ tin; lưu lại là lần sau coi như đã đọc.
            if (!_rateLimit.TryEnter(background: true, out var blocked))
            {
                return GitHubActivityResult<GitHubPullRequestRecord>.Unavailable(blocked!);
            }

            foreach (var (item, reviewCount) in items.Zip(reviewCounts))
            {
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
    /// danh sách, không cần chi tiết. Trả <c>null</c> khi còn cơ hội đọc lại: GitHub chặn vì hạn mức,
    /// hoặc chưa phải lần thử cuối.
    /// </remarks>
    private async Task<GitHubCommitRecord?> ReadCommitDetailAsync(
        string repo,
        CommitListItem summary,
        CancellationToken cancellationToken,
        bool isLastTry = false)
    {
        var isMerge = (summary.Parents?.Count ?? 0) > 1;

        var committedAt = ToUtc(
            summary.Commit?.Author?.Date
            ?? summary.Commit?.Committer?.Date
            ?? DateTimeOffset.UnixEpoch);

        var detail = await ReadAsync<CommitDetail>(
            $"{repo}/commits/{Uri.EscapeDataString(summary.Sha!)}", cancellationToken);

        if (!detail.IsAvailable && (!isLastTry || !_rateLimit.TryEnter(background: true, out _))) return null;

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
    /// <summary>
    /// Bản ghi tối thiểu cho một commit ĐÃ CÓ: đủ để dời con trỏ đồng bộ, không gọi API.
    /// </summary>
    /// <remarks>
    /// <c>Additions</c>, <c>Deletions</c> và <c>Paths</c> để rỗng là an toàn vì tầng ghi bỏ qua
    /// commit đã có (<c>RepositorySyncService.SaveCommitsAsync</c>) và chỉ ghi đường dẫn của
    /// commit có đường dẫn — bản ghi này không ghi đè dữ liệu nào.
    /// </remarks>
    private static GitHubCommitRecord Skeleton(CommitListItem summary) => new(
        summary.Sha!,
        summary.Author?.Login,
        summary.Commit?.Author?.Email,
        ToUtc(summary.Commit?.Author?.Date
            ?? summary.Commit?.Committer?.Date
            ?? DateTimeOffset.UnixEpoch),
        Additions: 0,
        Deletions: 0,
        (summary.Parents?.Count ?? 0) > 1,
        FirstLine(summary.Commit?.Message),
        Paths: []);

    private async Task<int?> CountReviewsAsync(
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
        // Chờ tới lượt TRƯỚC khi hỏi cổng hạn mức: GitHub vừa chặn thì những lời gọi đang xếp hàng
        // dừng tại chỗ.
        await _rateLimit.BackgroundSlots.WaitAsync(cancellationToken);

        try
        {
            return await ReadWithRetryAsync<T>(path, cancellationToken);
        }
        finally
        {
            _rateLimit.BackgroundSlots.Release();
        }
    }

    private async Task<(bool IsAvailable, T? Value, string? Reason)> ReadWithRetryAsync<T>(
        string path,
        CancellationToken cancellationToken)
    {
        var attempts = Math.Max(0, _options.RetryCount) + 1;

        // Đồng bộ là việc NỀN: nó dừng khi hạn mức tụt xuống phần dự trữ cho thao tác của người
        // dùng, chứ không chờ tới lúc cạn hẳn (xem GitHubRateLimitGate).
        if (!_rateLimit.TryEnter(background: true, out var blocked)) return (false, default, blocked);

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            try
            {
                using var response = await _http.GetAsync(path, cancellationToken);

                if (_rateLimit.Observe(response))
                {
                    // Thử lại một lời gọi đã bị chặn vì hạn mức chỉ tốn thêm lượt và kéo dài thời
                    // gian bị chặn. Dừng cả lần đồng bộ; lần chạy sau tiếp tục từ con trỏ cũ.
                    return (false, default, $"GitHub chặn vì hạn mức khi gọi {path}.");
                }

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
        [JsonPropertyName("updated_at")] public DateTimeOffset? UpdatedAt { get; init; }
        [JsonPropertyName("merged_at")] public DateTimeOffset? MergedAt { get; init; }
        [JsonPropertyName("closed_at")] public DateTimeOffset? ClosedAt { get; init; }
    }

    private sealed record ReviewItem
    {
        [JsonPropertyName("id")] public long Id { get; init; }
    }
}
