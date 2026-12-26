using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Infrastructure.Analytics;
using TriAssess.Infrastructure.Evidence;
using TriAssess.Infrastructure.GitHub;

namespace TriAssess.Application.UnitTests.Analytics;

/// <summary>
/// FR-ANL-01 · Đọc chi tiết commit SONG SONG mà không thiếu dữ liệu và không vượt mức của GitHub.
/// </summary>
public sealed class GitHubActivityClientTests
{
    private static readonly DateTime Now = new(2026, 12, 26, 8, 0, 0, DateTimeKind.Utc);

    /// <summary>Danh sách commit giả, mới nhất trước như GitHub; chi tiết do từng test quyết định.</summary>
    private sealed class StubGitHub(int commits, Func<string, int, HttpResponseMessage> detail) : HttpMessageHandler
    {
        private readonly ConcurrentDictionary<string, int> _attempts = new();
        private int _running;
        private int _peak;

        public int Peak => _peak;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var running = Interlocked.Increment(ref _running);
            int peak;
            while (running > (peak = _peak)) Interlocked.CompareExchange(ref _peak, running, peak);

            await Task.Delay(20, cancellationToken);
            Interlocked.Decrement(ref _running);

            var uri = request.RequestUri!;

            if (uri.AbsolutePath.EndsWith("/commits", StringComparison.Ordinal))
            {
                var page = int.Parse(uri.Query.Split("&page=")[1]);

                return Json(Enumerable.Range(1, commits).Reverse().Skip((page - 1) * 100).Take(100)
                    .Select(i => new
                    {
                        sha = $"sha{i}",
                        commit = new { message = "m", author = new { email = "a@b", date = Now.AddMinutes(i) } },
                    }));
            }

            var sha = uri.Segments[^1];

            return detail(sha, _attempts.AddOrUpdate(sha, 1, (_, n) => n + 1));
        }
    }

    private static HttpResponseMessage Json(object body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };

    private static HttpResponseMessage Detail(string sha) => Json(new
    {
        stats = new { additions = 3, deletions = 1 },
        files = new[] { new { filename = $"{sha}.cs" } },
    });

    private static HttpResponseMessage RateLimited()
    {
        var response = new HttpResponseMessage(HttpStatusCode.Forbidden);
        response.Headers.Add("x-ratelimit-remaining", "0");
        response.Headers.Add(
            "x-ratelimit-reset", new DateTimeOffset(Now.AddMinutes(20)).ToUnixTimeSeconds().ToString());

        return response;
    }

    private static GitHubActivityClient Build(StubGitHub handler, int maxConcurrent)
    {
        var options = Options.Create(new GitHubOptions { RetryCount = 0, MaxConcurrentRequests = maxConcurrent });
        var gate = new GitHubRateLimitGate(new FakeClock(Now), options, NullLogger<GitHubRateLimitGate>.Instance);

        return new GitHubActivityClient(
            new HttpClient(handler), options, gate, NullLogger<GitHubActivityClient>.Instance);
    }

    private static Task<Application.Common.Abstractions.GitHubActivityResult<
        Application.Common.Abstractions.GitHubCommitRecord>> List(GitHubActivityClient client) =>
        client.ListCommitsAsync("o", "n", "main", since: null, maxCommits: 500, new HashSet<string>(), default);

    [Fact]
    public async Task Doc_song_song_du_moi_commit_dung_file_va_khong_vuot_gioi_han()
    {
        var handler = new StubGitHub(250, (sha, _) => Detail(sha));

        var result = await List(Build(handler, maxConcurrent: 10));

        result.HasMore.Should().BeFalse();
        result.Items.Should().HaveCount(250).And.OnlyHaveUniqueItems(c => c.Sha);
        result.Items.Should().OnlyContain(c => c.Paths.Single() == $"{c.Sha}.cs" && c.Additions == 3);
        handler.Peak.Should().BeInRange(2, 10);
    }

    [Fact]
    public async Task Mot_commit_loi_mang_thi_doc_lai_chu_khong_luu_ban_thieu_file()
    {
        var handler = new StubGitHub(5, (sha, attempt) => sha == "sha3" && attempt == 1
            ? new HttpResponseMessage(HttpStatusCode.BadGateway)
            : Detail(sha));

        var result = await List(Build(handler, maxConcurrent: 5));

        result.Items.Should().HaveCount(5).And.OnlyContain(c => c.Paths.Count == 1);
    }

    [Fact]
    public async Task Bi_chan_giua_chung_thi_chi_nhan_phan_cu_nhat_va_bao_con_nua()
    {
        var handler = new StubGitHub(6, (sha, _) => sha == "sha4" ? RateLimited() : Detail(sha));

        var result = await List(Build(handler, maxConcurrent: 1));

        // Nhận cả sha4 với danh sách file rỗng là thiếu vĩnh viễn: commit đã lưu không được đọc lại.
        result.Items.Select(c => c.Sha).Should().Equal("sha1", "sha2", "sha3");
        result.HasMore.Should().BeTrue();
    }
}
