namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Đọc hoạt động của một repository: commit (kèm danh sách file) và pull request — nguồn của
/// FR-ANL-01.
/// </summary>
/// <remarks>
/// <para>
/// <b>Tách khỏi <see cref="IGitHubRepositoryClient"/> chứ không thêm hàm vào đó</b>, vì hai
/// interface chịu hai ràng buộc khác nhau. <see cref="IGitHubRepositoryClient"/> nằm trên đường
/// NIÊM PHONG: NFR-10 buộc nó không bao giờ ném, nên nó trả <c>null</c> khi GitHub lỗi. Ở đây
/// ngược lại — đường đồng bộ theo yêu cầu phải <b>nói được là nó hỏng</b> để người vừa bấm nút
/// biết, nên các hàm dưới đây trả một kết quả PHÂN BIỆT được thành công với lỗi.
/// </para>
/// <para>
/// <b>Đồng bộ TĂNG DẦN là hình dạng của interface, không phải chi tiết hiện thực.</b>
/// <c>since</c> của <see cref="ListCommitsAsync"/> tồn tại vì FR-ANL-01 đòi
/// <i>"incremental; aware of rate limits"</i>: hạn mức của GitHub tính theo số lời gọi, nên tải
/// lại toàn bộ lịch sử mỗi 6 giờ cho 60 nhóm là cách chắc chắn tiêu hết hạn mức của cả hệ thống.
/// </para>
/// <para>
/// <see cref="GitHubCommitRecord.Paths"/> là thứ bắt buộc phải có ở ĐÂY chứ không lấy sau: nó là
/// nền của metric <c>owned_path_commit_share</c> và nhận định <c>A1</c>, và danh sách file của một
/// commit chỉ lấy được cùng lúc với chính commit đó — lấy sau là một lời gọi API nữa cho từng
/// commit.
/// </para>
/// <para>
/// Có interface vì điều kiện (a) VÀ (b) của CLAUDE.md §2.4: GitHub App sẽ thay cách xác thực
/// (SRS §5.4 #11) mà hợp đồng này không đổi, và cả hai bộ test cần một fake để chạy mà không gọi
/// mạng.
/// </para>
/// </remarks>
public interface IGitHubActivityClient
{
    /// <summary>
    /// Commit của một nhánh, chỉ những commit SAU <paramref name="since"/>.
    /// </summary>
    /// <param name="owner">Chủ repository.</param>
    /// <param name="name">Tên repository.</param>
    /// <param name="branch">Nhánh cần đọc — thường là nhánh mặc định của nhóm.</param>
    /// <param name="since">
    /// Mốc đồng bộ trước đó (<c>TeamRepositories.LastSyncedAt</c>); <c>null</c> = lần đầu, lấy từ
    /// đầu lịch sử.
    /// </param>
    /// <param name="maxCommits">
    /// Chặn trên số commit một lần gọi trả về, để một repository lớn không làm một lần đồng bộ
    /// chạy mãi. Phần còn lại thuộc lần đồng bộ sau — xem
    /// <see cref="GitHubActivityResult{T}.HasMore"/>.
    /// </param>
    /// <param name="knownShas">
    /// SHA đã có trong database. Hiện thực KHÔNG gọi endpoint chi tiết cho chúng và cũng không
    /// trả chúng về: chi tiết của một commit là bất biến, nên đọc lại chỉ tốn một lượt hạn mức
    /// cho một dòng sẽ bị bỏ qua ở tầng ghi.
    /// </param>
    /// <param name="cancellationToken">Token huỷ.</param>
    Task<GitHubActivityResult<GitHubCommitRecord>> ListCommitsAsync(
        string owner,
        string name,
        string branch,
        DateTime? since,
        int maxCommits,
        IReadOnlySet<string> knownShas,
        CancellationToken cancellationToken);

    /// <summary>
    /// Pull request của repository, mới nhất trước.
    /// </summary>
    /// <remarks>
    /// Không có <c>since</c>: một pull request đã mở từ lâu vẫn nhận thêm review hôm nay, nên
    /// <c>pr_review_ratio</c> phải đọc lại trạng thái hiện tại thay vì chỉ lấy cái mới. Chặn trên
    /// <paramref name="maxPullRequests"/> giữ chi phí hữu hạn.
    /// </remarks>
    /// <param name="owner">Chủ repository.</param>
    /// <param name="name">Tên repository.</param>
    /// <param name="maxPullRequests">Chặn trên số pull request đọc về.</param>
    /// <param name="reviewsReadAt">
    /// Số hiệu pull request → thời điểm lần cuối hệ thống đọc review của nó
    /// (<c>RepoPullRequests.SyncedAt</c>). Pull request mà GitHub báo <c>updated_at</c> cũ hơn mốc
    /// đó thì KHÔNG đọc lại review — đây là chỗ tốn hạn mức nhất của cả module, một lượt gọi cho
    /// mỗi pull request ở MỖI lần đồng bộ.
    /// </param>
    /// <param name="cancellationToken">Token huỷ.</param>
    Task<GitHubActivityResult<GitHubPullRequestRecord>> ListPullRequestsAsync(
        string owner,
        string name,
        int maxPullRequests,
        IReadOnlyDictionary<int, DateTime> reviewsReadAt,
        CancellationToken cancellationToken);
}

/// <summary>
/// Kết quả một lần đọc hoạt động: thành công kèm dữ liệu, hoặc KHÔNG khả dụng kèm lý do.
/// </summary>
/// <remarks>
/// Không dùng exception cho nhánh lỗi, và không dùng <c>null</c>: người gọi là
/// <c>RepositorySyncService</c>, và nó phải <b>xử lý cả hai nhánh một cách tường minh</b> — ghi
/// snapshot <c>Failed</c> kèm lý do (BR-34) hoặc ném cho người bấm nút biết (FR-ANL-01). Một
/// kiểu kết quả buộc người gọi quyết định; một <c>null</c> thì rất dễ bị bỏ qua.
/// </remarks>
/// <typeparam name="T">Kiểu bản ghi đọc về.</typeparam>
/// <param name="IsAvailable"><c>false</c> = GitHub lỗi hoặc quá hạn mức.</param>
/// <param name="Items">Dữ liệu đọc được; rỗng khi <paramref name="IsAvailable"/> là <c>false</c>.</param>
/// <param name="UnavailableReason">
/// Lý do để ghi vào <c>AnalyticsSnapshots.ErrorMessage</c>; <c>null</c> khi thành công.
/// </param>
/// <param name="HasMore">
/// Còn bản ghi chưa đọc hết vì chạm chặn trên. Người gọi phải dời con trỏ đồng bộ tới bản ghi
/// MỚI NHẤT đã xử lý chứ không tới hiện tại, nếu không phần chưa đọc sẽ không bao giờ được đọc.
/// </param>
public sealed record GitHubActivityResult<T>(
    bool IsAvailable,
    IReadOnlyList<T> Items,
    string? UnavailableReason = null,
    bool HasMore = false)
{
    /// <summary>Đọc được.</summary>
    public static GitHubActivityResult<T> Ok(IReadOnlyList<T> items, bool hasMore = false) =>
        new(true, items, null, hasMore);

    /// <summary>Không đọc được — kèm lý do để ghi lại, không ném.</summary>
    public static GitHubActivityResult<T> Unavailable(string reason) => new(false, [], reason);
}

/// <summary>Một commit đọc từ GitHub — ánh xạ sang <c>RepoCommits</c> và <c>RepoCommitFiles</c>.</summary>
/// <param name="Sha">SHA-1 đầy đủ, 40 ký tự.</param>
/// <param name="AuthorLogin">GitHub username; <c>null</c> khi commit không gắn tài khoản nào.</param>
/// <param name="AuthorEmail">Email trong commit.</param>
/// <param name="CommittedAt">Thời điểm commit, UTC.</param>
/// <param name="Additions">Số dòng thêm.</param>
/// <param name="Deletions">Số dòng xoá.</param>
/// <param name="IsMerge">Commit có nhiều hơn một cha — bị loại khỏi metric đóng góp (FR-ANL-03).</param>
/// <param name="Message">Dòng đầu của message.</param>
/// <param name="Paths">Đường dẫn commit chạm vào; rỗng khi không đọc được danh sách file.</param>
public sealed record GitHubCommitRecord(
    string Sha,
    string? AuthorLogin,
    string? AuthorEmail,
    DateTime CommittedAt,
    int Additions,
    int Deletions,
    bool IsMerge,
    string? Message,
    IReadOnlyList<string> Paths);

/// <summary>Một pull request đọc từ GitHub — ánh xạ sang <c>RepoPullRequests</c>.</summary>
/// <param name="Number">Số hiệu trên GitHub.</param>
/// <param name="Title">Tiêu đề.</param>
/// <param name="AuthorLogin">GitHub username của người mở.</param>
/// <param name="State">Một giá trị của <c>PullRequestStates</c>.</param>
/// <param name="ReviewCount">
/// Số review — tử số của <c>pr_review_ratio</c>. <c>null</c> = không đọc lại lần này vì pull
/// request không đổi kể từ lần đồng bộ trước; người gọi GIỮ giá trị đã lưu.
/// </param>
/// <param name="CommentCount">Số bình luận.</param>
/// <param name="CreatedAt">Thời điểm mở, UTC.</param>
/// <param name="MergedAt">Thời điểm merge, UTC; <c>null</c> nếu chưa merge.</param>
/// <param name="ClosedAt">Thời điểm đóng, UTC; <c>null</c> nếu còn mở.</param>
public sealed record GitHubPullRequestRecord(
    int Number,
    string Title,
    string? AuthorLogin,
    string State,
    int? ReviewCount,
    int CommentCount,
    DateTime CreatedAt,
    DateTime? MergedAt,
    DateTime? ClosedAt);
