using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Analytics;

namespace TriAssess.Application.Analytics.Common;

/// <summary>
/// FR-ANL-01 · Đồng bộ commit và pull request của repository nhóm — TĂNG DẦN, biết hạn mức, chạy
/// mỗi 6 giờ và theo yêu cầu.
/// </summary>
/// <remarks>
/// <para>
/// <b>Ba tính chất mà đặc tả đòi, và chỗ hiện thực chúng:</b>
/// </para>
/// <list type="table">
/// <item>
/// <term>Tăng dần</term>
/// <description>
/// <see cref="SyncOneAsync"/> truyền <c>LastSyncedAt</c> làm <c>since</c>, nên lần đồng bộ thứ
/// hai chỉ đọc phần mới. Khoá chính ghép <c>(RepositoryId, Sha)</c> là lưới an toàn: một commit
/// đọc hai lần vẫn chỉ có một dòng.
/// </description>
/// </item>
/// <item>
/// <term>Biết hạn mức</term>
/// <description>
/// Đường theo yêu cầu có thời gian chờ (<c>OnDemandSyncCooldownMinutes</c>), mỗi lần đồng bộ có
/// chặn trên số bản ghi, và mỗi lần chạy nền có chặn trên số repository.
/// </description>
/// </item>
/// <item>
/// <term>Lỗi nhà cung cấp không làm đổ job</term>
/// <description>
/// <see cref="RunAsync"/> ghi lý do rồi đi tiếp sang repository kế tiếp. Chỉ đường THEO YÊU CẦU
/// ném, vì ở đó có một người đang chờ câu trả lời (NFR-10, BR-34).
/// </description>
/// </item>
/// </list>
/// <para>
/// <b>ACID tradeoff: GitHub được gọi NGOÀI transaction</b> — đổi lấy việc không giữ khoá dòng
/// trong lúc chờ một dịch vụ ngoài có thể mất vài giây, và đổi lấy việc một repository hỏng không
/// chặn những repository còn lại. Chấp nhận được vì phần ghi là <b>idempotent</b>: nó chỉ thêm
/// commit chưa có và ghi đè trạng thái pull request, nên chạy lại sau một lần hỏng giữa đường
/// cho đúng kết quả. <c>LastSyncedAt</c> chỉ được dời SAU khi dữ liệu đã lưu, nên một lần hỏng
/// để lại mốc cũ và lần sau đọc lại đúng khoảng đó.
/// </para>
/// </remarks>
public sealed class RepositorySyncService(
    IApplicationDbContext db,
    IGitHubActivityClient gitHub,
    IDateTimeProvider clock,
    IOptions<AnalyticsOptions> options,
    ILogger<RepositorySyncService> logger)
{
    private readonly AnalyticsOptions _options = options.Value;

    /// <summary>
    /// Đồng bộ MỌI repository đã đến hạn — job nền mỗi <c>SyncIntervalHours</c> giờ (FR-ANL-01).
    /// </summary>
    /// <remarks>
    /// Điều kiện là <i>"chưa đồng bộ lần nào, HOẶC lần cuối đã quá chu kỳ"</i>, không phải
    /// <i>"lần cuối rơi vào 6 giờ vừa qua"</i>. Nhờ vậy job TỰ BÙ sau khi hệ thống tắt vài ngày —
    /// cùng tính chất mà NFR-09 đòi ở job niêm phong.
    /// </remarks>
    public async Task<RepositorySyncRunResultDto> RunAsync(CancellationToken cancellationToken)
    {
        var dueBefore = clock.UtcNow.AddHours(-_options.SyncIntervalHours);

        var due = await db.TeamRepositories
            .AsNoTracking()
            .Where(r => r.IsActive && (r.LastSyncedAt == null || r.LastSyncedAt <= dueBefore))

            // Lâu chưa đồng bộ nhất trước; `null` (chưa bao giờ) đứng đầu vì nó nhỏ nhất.
            .OrderBy(r => r.LastSyncedAt)
            .Take(_options.MaxRepositoriesPerRun)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        var synced = 0;
        var unavailable = 0;
        var newCommits = 0;

        foreach (var repositoryId in due)
        {
            try
            {
                var result = await SyncOneAsync(repositoryId, throwOnUnavailable: false, cancellationToken);

                if (result.UnavailableReason is not null)
                {
                    unavailable++;
                    continue;
                }

                synced++;
                newCommits += result.NewCommitCount;
            }
            catch (Exception ex)
            {
                // Một repository hỏng KHÔNG được làm cả lần chạy đổ: những nhóm còn lại vẫn phải
                // được đồng bộ. Vì `LastSyncedAt` chưa dời, lần chạy sau sẽ thử lại chính nó.
                logger.LogError(ex, "Không đồng bộ được repository {RepositoryId}.", repositoryId);
                unavailable++;
            }
        }

        if (synced > 0 || unavailable > 0)
        {
            logger.LogInformation(
                "Đồng bộ {Synced}/{Examined} repository ({NewCommits} commit mới), "
                + "{Unavailable} repository không đọc được.",
                synced, due.Count, newCommits, unavailable);
        }

        return new RepositorySyncRunResultDto(due.Count, synced, unavailable, newCommits);
    }

    /// <summary>
    /// Đồng bộ MỘT repository (FR-ANL-01).
    /// </summary>
    /// <param name="repositoryId"><c>TeamRepositories.Id</c>.</param>
    /// <param name="throwOnUnavailable">
    /// <c>true</c> ở đường THEO YÊU CẦU — người vừa bấm nút phải biết nó không chạy.
    /// <c>false</c> ở job nền, nơi lỗi được ghi lại và lần chạy sau thử lại (NFR-10).
    /// </param>
    /// <param name="cancellationToken">Token huỷ.</param>
    /// <remarks>
    /// Lỗi: ANALYTICS_PROVIDER_UNAVAILABLE (chỉ khi <paramref name="throwOnUnavailable"/>) ·
    /// NOT_FOUND.
    /// </remarks>
    public async Task<RepositorySyncResultDto> SyncOneAsync(
        int repositoryId,
        bool throwOnUnavailable,
        CancellationToken cancellationToken)
    {
        var repository = await db.TeamRepositories
            .FirstOrDefaultAsync(r => r.Id == repositoryId, cancellationToken)
            ?? throw new NotFoundException("repository của nhóm", repositoryId);

        var knownShas = await KnownShasAsync(repository.Id, repository.LastSyncedAt, cancellationToken);

        var reviewsReadAt = await db.RepoPullRequests
            .AsNoTracking()
            .Where(p => p.RepositoryId == repository.Id)
            .Select(p => new { p.Number, p.SyncedAt })
            .ToDictionaryAsync(p => p.Number, p => p.SyncedAt, cancellationToken);

        // Hai phần không phụ thuộc nhau nên chạy cùng lúc: có người đang chờ sau nút đồng bộ.
        var commitsTask = gitHub.ListCommitsAsync(
            repository.Owner,
            repository.Name,
            repository.DefaultBranch,
            repository.LastSyncedAt,
            _options.MaxCommitsPerSync,
            knownShas,
            cancellationToken);

        var pullRequestsTask = gitHub.ListPullRequestsAsync(
            repository.Owner,
            repository.Name,
            _options.MaxPullRequestsPerSync,
            reviewsReadAt,
            cancellationToken);

        await Task.WhenAll(commitsTask, pullRequestsTask);

        var commits = await commitsTask;
        var pullRequests = await pullRequestsTask;

        if (!commits.IsAvailable)
        {
            return Unavailable(repository, commits.UnavailableReason, throwOnUnavailable);
        }

        // Pull request không đọc được thì commit VẪN được lưu: `pr_review_ratio` chỉ là metric
        // tham khảo của TC2, còn commit là nền của C4, A1 và TC2 — bỏ cả hai vì một cái hỏng là
        // mất nhiều hơn cần thiết (BR-34).
        if (!pullRequests.IsAvailable)
        {
            logger.LogWarning(
                "Không đọc được pull request của {FullName}: {Reason}. Commit vẫn được đồng bộ.",
                repository.FullName,
                pullRequests.UnavailableReason);
        }

        var newCommitCount = await SaveCommitsAsync(repository.Id, commits.Items, cancellationToken);
        var newFileCount = await SaveCommitFilesAsync(repository.Id, commits.Items, cancellationToken);
        var pullRequestCount = pullRequests.IsAvailable
            ? await SavePullRequestsAsync(repository.Id, pullRequests.Items, cancellationToken)
            : 0;

        // `LastSyncedAt` dời SAU khi dữ liệu đã lưu — xem phần ACID tradeoff ở ghi chú của lớp.
        // Còn phần chưa đọc thì con trỏ chỉ dời tới commit MỚI NHẤT vừa xử lý, không tới hiện
        // tại: dời tới hiện tại là bỏ qua vĩnh viễn khúc chưa đọc, và vì mốc đó vẫn cũ hơn chu kỳ
        // nên repository tự đến hạn ở vòng quét kế tiếp và đi tiếp một lô nữa.
        repository.LastSyncedAt = commits is { HasMore: true, Items.Count: > 0 }
            ? commits.Items.Max(c => c.CommittedAt)
            : clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return new RepositorySyncResultDto(
            repository.Id,
            repository.FullName,
            newCommitCount,
            newFileCount,
            pullRequestCount,
            repository.LastSyncedAt,
            UnavailableReason: null);
    }

    /// <summary>
    /// SHA đã lưu của những commit nằm trong cửa sổ sắp đọc — để client bỏ lời gọi chi tiết.
    /// </summary>
    /// <remarks>
    /// Lọc theo <paramref name="since"/> chứ không lấy cả bảng: cửa sổ đọc chỉ bắt đầu từ đó, nên
    /// phần lịch sử cũ hơn không giúp gì mà lại kéo cả nghìn SHA vào bộ nhớ mỗi lần đồng bộ.
    /// </remarks>
    private async Task<IReadOnlySet<string>> KnownShasAsync(
        int repositoryId,
        DateTime? since,
        CancellationToken cancellationToken)
    {
        var query = db.RepoCommits.AsNoTracking().Where(c => c.RepositoryId == repositoryId);

        if (since is { } sinceUtc) query = query.Where(c => c.CommittedAt >= sinceUtc);

        return (await query.Select(c => c.Sha).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Thời gian còn phải chờ trước lần đồng bộ theo yêu cầu kế tiếp, hoặc <c>null</c>.</summary>
    /// <remarks>
    /// Ở đây chứ không ở handler vì cả command đồng bộ và (sau này) màn hình trạng thái đều cần
    /// cùng câu trả lời, và khoảng chờ là một tham số cấu hình mà chỉ service này đọc.
    /// </remarks>
    public TimeSpan? CooldownRemaining(DateTime? lastSyncedAt)
    {
        if (lastSyncedAt is null) return null;

        var readyAt = lastSyncedAt.Value.AddMinutes(_options.OnDemandSyncCooldownMinutes);
        var remaining = readyAt - clock.UtcNow;

        return remaining > TimeSpan.Zero ? remaining : null;
    }

    private RepositorySyncResultDto Unavailable(
        Domain.Evidence.TeamRepository repository,
        string? reason,
        bool throwOnUnavailable)
    {
        if (throwOnUnavailable) throw AnalyticsErrors.ProviderUnavailable(MetricProviders.GitHub);

        logger.LogWarning(
            "Không đọc được hoạt động của {FullName}: {Reason}. Lần chạy sau sẽ thử lại.",
            repository.FullName,
            reason);

        return new RepositorySyncResultDto(
            repository.Id,
            repository.FullName,
            NewCommitCount: 0,
            NewCommitFileCount: 0,
            PullRequestCount: 0,
            repository.LastSyncedAt,
            reason ?? "Không đọc được hoạt động của repository.");
    }

    /// <summary>
    /// Thêm những commit CHƯA CÓ. Commit đã có thì bỏ qua, không cập nhật.
    /// </summary>
    /// <remarks>
    /// Bỏ qua chứ không ghi đè vì một commit là BẤT BIẾN trong Git: cùng một SHA thì cùng một
    /// tác giả, cùng một thời điểm, cùng một nội dung. Ghi đè chỉ tạo thêm dòng audit vô nghĩa.
    /// </remarks>
    private async Task<int> SaveCommitsAsync(
        int repositoryId,
        IReadOnlyList<GitHubCommitRecord> commits,
        CancellationToken cancellationToken)
    {
        if (commits.Count == 0) return 0;

        var shas = commits.Select(c => c.Sha).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var existing = (await db.RepoCommits
                .AsNoTracking()
                .Where(c => c.RepositoryId == repositoryId && shas.Contains(c.Sha))
                .Select(c => c.Sha)
                .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var added = 0;

        foreach (var commit in commits)
        {
            if (!existing.Add(commit.Sha)) continue;

            db.RepoCommits.Add(new RepoCommit
            {
                RepositoryId = repositoryId,
                Sha = commit.Sha,
                AuthorLogin = commit.AuthorLogin,
                AuthorEmail = commit.AuthorEmail,
                CommittedAt = commit.CommittedAt,
                Additions = commit.Additions,
                Deletions = commit.Deletions,
                IsMerge = commit.IsMerge,
                Message = Truncate(commit.Message, MessageMaxLength),
            });

            added++;
        }

        return added;
    }

    /// <summary>
    /// Thêm đường dẫn của những commit vừa thêm — nền của metric <c>owned_path_commit_share</c>.
    /// </summary>
    /// <remarks>
    /// Đường dẫn dài hơn cột bị BỎ QUA chứ không bị cắt: một đường dẫn bị cắt sẽ khớp sai mẫu
    /// glob của một người khác, và gán sai công còn tệ hơn thiếu dữ liệu (xem
    /// <see cref="RepoCommitFile.Path"/>).
    /// </remarks>
    private async Task<int> SaveCommitFilesAsync(
        int repositoryId,
        IReadOnlyList<GitHubCommitRecord> commits,
        CancellationToken cancellationToken)
    {
        var withPaths = commits.Where(c => c.Paths.Count > 0).ToList();
        if (withPaths.Count == 0) return 0;

        var shas = withPaths.Select(c => c.Sha).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var existing = (await db.RepoCommitFiles
                .AsNoTracking()
                .Where(f => f.RepositoryId == repositoryId && shas.Contains(f.Sha))
                .Select(f => new { f.Sha, f.Path })
                .ToListAsync(cancellationToken))
            .Select(f => $"{f.Sha}\n{f.Path}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var added = 0;

        foreach (var commit in withPaths)
        {
            foreach (var path in commit.Paths.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(path) || path.Length > PathMaxLength) continue;
                if (!existing.Add($"{commit.Sha}\n{path}")) continue;

                db.RepoCommitFiles.Add(new RepoCommitFile
                {
                    RepositoryId = repositoryId,
                    Sha = commit.Sha,
                    Path = path,
                });

                added++;
            }
        }

        return added;
    }

    /// <summary>
    /// Ghi hoặc CẬP NHẬT pull request.
    /// </summary>
    /// <remarks>
    /// Khác commit: pull request thì phải cập nhật, vì số review và trạng thái của nó đổi theo
    /// thời gian — và chính số review là tử số của <c>pr_review_ratio</c>.
    /// </remarks>
    private async Task<int> SavePullRequestsAsync(
        int repositoryId,
        IReadOnlyList<GitHubPullRequestRecord> pullRequests,
        CancellationToken cancellationToken)
    {
        if (pullRequests.Count == 0) return 0;

        var numbers = pullRequests.Select(p => p.Number).ToList();

        var existing = await db.RepoPullRequests
            .Where(p => p.RepositoryId == repositoryId && numbers.Contains(p.Number))
            .ToDictionaryAsync(p => p.Number, cancellationToken);

        var now = clock.UtcNow;

        foreach (var incoming in pullRequests)
        {
            if (!existing.TryGetValue(incoming.Number, out var entity))
            {
                entity = new RepoPullRequest { RepositoryId = repositoryId, Number = incoming.Number };
                db.RepoPullRequests.Add(entity);
            }

            entity.Title = Truncate(incoming.Title, TitleMaxLength) ?? string.Empty;
            entity.AuthorLogin = incoming.AuthorLogin;
            entity.State = incoming.State;
            // `null` = lần này không đọc lại review vì pull request không đổi; giữ số đã lưu.
            entity.ReviewCount = incoming.ReviewCount ?? entity.ReviewCount;
            entity.CommentCount = incoming.CommentCount;
            entity.CreatedAt = incoming.CreatedAt;
            entity.MergedAt = incoming.MergedAt;
            entity.ClosedAt = incoming.ClosedAt;
            entity.SyncedAt = now;
        }

        return pullRequests.Count;
    }

    /// <summary>Độ dài tối đa của <c>RepoCommits.Message</c> — khớp cấu hình EF.</summary>
    private const int MessageMaxLength = 1000;

    /// <summary>Độ dài tối đa của <c>RepoPullRequests.Title</c> — khớp cấu hình EF.</summary>
    private const int TitleMaxLength = 300;

    /// <summary>Độ dài tối đa của <c>RepoCommitFiles.Path</c> — khớp cấu hình EF.</summary>
    private const int PathMaxLength = 400;

    /// <summary>
    /// Cắt chuỗi cho vừa cột.
    /// </summary>
    /// <remarks>
    /// Cắt được với message và tiêu đề vì chúng chỉ để người đọc; KHÔNG cắt được với đường dẫn,
    /// nơi một ký tự thiếu đổi hẳn kết quả khớp glob — ở đó dòng bị bỏ qua thay vì cắt.
    /// </remarks>
    private static string? Truncate(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];
}
