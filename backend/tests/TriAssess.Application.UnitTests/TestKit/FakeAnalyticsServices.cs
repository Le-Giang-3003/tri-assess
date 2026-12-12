using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Application.UnitTests.TestKit;

/// <summary>
/// Test double của <see cref="IGitHubActivityClient"/> (FR-ANL-01).
/// </summary>
/// <remarks>
/// <para>
/// Phải có một fake vì mọi test của ANL sẽ phải gọi mạng nếu không — và NFR-24 cùng tinh thần đòi
/// bộ test phủ được cả trường hợp nhà cung cấp trả dữ liệu rỗng và không khả dụng, thứ không dựng
/// lại được bằng một repository thật.
/// </para>
/// <para>
/// <see cref="CommitsSince"/> ghi lại giá trị <c>since</c> mà service truyền vào. Đó là cách duy
/// nhất để test chứng minh đồng bộ là TĂNG DẦN (FR-ANL-01): kết quả cuối cùng giống nhau dù service
/// đọc lại cả lịch sử, nên chỉ có tham số mới nói được điều đó.
/// </para>
/// </remarks>
public sealed class FakeGitHubActivityClient : IGitHubActivityClient
{
    /// <summary>Commit mà lần gọi kế tiếp trả về.</summary>
    public List<GitHubCommitRecord> Commits { get; set; } = [];

    /// <summary>Pull request mà lần gọi kế tiếp trả về.</summary>
    public List<GitHubPullRequestRecord> PullRequests { get; set; } = [];

    /// <summary><c>true</c> = giả lập GitHub lỗi khi đọc commit (NFR-10, BR-34).</summary>
    public bool CommitsUnavailable { get; set; }

    /// <summary><c>true</c> = giả lập GitHub lỗi khi đọc pull request.</summary>
    public bool PullRequestsUnavailable { get; set; }

    /// <summary>Giá trị <c>since</c> của lần gọi gần nhất — bằng chứng của đồng bộ tăng dần.</summary>
    public DateTime? CommitsSince { get; private set; }

    /// <summary>Số lần <see cref="ListCommitsAsync"/> được gọi.</summary>
    public int ListCommitsCallCount { get; private set; }

    /// <summary>SHA mà lần gọi gần nhất báo là đã có — bằng chứng client bỏ được lời gọi chi tiết.</summary>
    public IReadOnlySet<string> KnownShas { get; private set; } = new HashSet<string>();

    /// <summary>Mốc đọc review của lần gọi gần nhất — bằng chứng pull request cũ không bị đọc lại.</summary>
    public IReadOnlyDictionary<int, DateTime> ReviewsReadAt { get; private set; } =
        new Dictionary<int, DateTime>();

    /// <summary><c>true</c> = giả lập cửa sổ còn phần chưa đọc (chạm MaxCommitsPerSync).</summary>
    public bool CommitsHaveMore { get; set; }

    public Task<GitHubActivityResult<GitHubCommitRecord>> ListCommitsAsync(
        string owner,
        string name,
        string branch,
        DateTime? since,
        int maxCommits,
        IReadOnlySet<string> knownShas,
        CancellationToken cancellationToken)
    {
        ListCommitsCallCount++;
        CommitsSince = since;
        KnownShas = knownShas;

        return Task.FromResult(CommitsUnavailable
            ? GitHubActivityResult<GitHubCommitRecord>.Unavailable("GitHub trả 503 (giả lập).")
            : GitHubActivityResult<GitHubCommitRecord>.Ok(
                Commits.Take(maxCommits).ToList(), CommitsHaveMore));
    }

    public Task<GitHubActivityResult<GitHubPullRequestRecord>> ListPullRequestsAsync(
        string owner,
        string name,
        int maxPullRequests,
        IReadOnlyDictionary<int, DateTime> reviewsReadAt,
        CancellationToken cancellationToken)
    {
        ReviewsReadAt = reviewsReadAt;

        return Task.FromResult(PullRequestsUnavailable
            ? GitHubActivityResult<GitHubPullRequestRecord>.Unavailable("GitHub trả 503 (giả lập).")
            : GitHubActivityResult<GitHubPullRequestRecord>.Ok(
                PullRequests.Take(maxPullRequests).ToList()));
    }

    /// <summary>Một commit thường (không merge) với các đường dẫn đã cho.</summary>
    public static GitHubCommitRecord Commit(
        string sha,
        string? authorLogin,
        DateTime committedAt,
        params string[] paths) =>
        new(sha, authorLogin, $"{authorLogin}@fpt.edu.vn", committedAt, 10, 2, false, "feat: x", paths);

    /// <summary>Một commit MERGE — thứ phải bị loại khỏi mọi metric đóng góp (FR-ANL-03).</summary>
    public static GitHubCommitRecord MergeCommit(
        string sha,
        string? authorLogin,
        DateTime committedAt) =>
        new(sha, authorLogin, null, committedAt, 0, 0, true, "Merge branch 'x'", []);

    /// <summary>Một pull request đã merge, có <paramref name="reviewCount"/> review.</summary>
    public static GitHubPullRequestRecord PullRequest(
        int number,
        int reviewCount,
        DateTime createdAt) =>
        new(
            number,
            $"PR #{number}",
            "leader",
            TriAssess.Domain.Analytics.PullRequestStates.Merged,
            reviewCount,
            CommentCount: 0,
            createdAt,
            createdAt.AddHours(2),
            createdAt.AddHours(2));
}
