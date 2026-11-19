using TriAssess.Domain.Evidence;

namespace TriAssess.Domain.Analytics;

/// <summary>
/// Một commit đã đồng bộ từ repository của nhóm. Khoá chính GHÉP <see cref="RepositoryId"/> +
/// <see cref="Sha"/> — Database Design §10.2.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-ANL-01, FR-ANL-03 · Quy tắc: BR-08 (số liệu, không kết luận).
/// </para>
/// <para>
/// <b>Khoá chính ghép CHÍNH LÀ cách đồng bộ tăng dần trở nên idempotent</b> (FR-ANL-01): job chạy
/// lại trên một khoảng thời gian đã đồng bộ sẽ đụng khoá chính thay vì nhân đôi commit. Không có
/// cột <c>Id</c> riêng vì <c>Sha</c> đã là danh tính của một commit ở mọi hệ Git.
/// </para>
/// <para>
/// <see cref="AuthorLogin"/> KHÔNG có khoá ngoại tới <c>Students</c>, và đó là có chủ ý: commit
/// được ghép với sinh viên LÚC TRUY VẤN qua <c>Students.GitHubUsername</c>. Lý do là một commit
/// tồn tại độc lập với việc có ai khai username đó hay chưa — nhóm đồng bộ trước, thành viên khai
/// username sau, và lúc đó mọi commit cũ phải tự động được ghép đúng. Lưu khoá ngoại sẽ buộc phải
/// chạy lại cả lịch sử mỗi lần một người khai hoặc bị gỡ username (FR-USR-04).
/// </para>
/// <para>
/// <see cref="IsMerge"/> được lưu chứ không suy ra lúc tính: FR-ANL-03 yêu cầu loại commit merge
/// khỏi mọi metric đóng góp, và số cha của một commit chỉ GitHub biết — suy lại từ message là cách
/// chắc chắn sai với repository đặt tên nhánh khác thường.
/// </para>
/// </remarks>
public class RepoCommit
{
    public int RepositoryId { get; set; }

    /// <summary>SHA-1 đầy đủ, 40 ký tự hex.</summary>
    public string Sha { get; set; } = null!;

    /// <summary>
    /// GitHub username của tác giả; ghép với <c>Students.GitHubUsername</c> lúc truy vấn.
    /// <c>null</c> khi commit không gắn với tài khoản GitHub nào.
    /// </summary>
    public string? AuthorLogin { get; set; }

    /// <summary>Email trong commit; đường ghép thứ hai khi <see cref="AuthorLogin"/> trống.</summary>
    public string? AuthorEmail { get; set; }

    public DateTime CommittedAt { get; set; }

    public int Additions { get; set; }

    public int Deletions { get; set; }

    /// <summary>Commit merge — BỊ LOẠI khỏi mọi metric đóng góp (FR-ANL-03).</summary>
    public bool IsMerge { get; set; }

    public string? Message { get; set; }

    public TeamRepository Repository { get; set; } = null!;
}

/// <summary>
/// Một pull request đã đồng bộ. Khoá chính GHÉP <see cref="RepositoryId"/> +
/// <see cref="Number"/> — Database Design §10.3.
/// </summary>
/// <remarks>
/// Phục vụ: FR-ANL-01, FR-ANL-03 (metric <c>pr_review_ratio</c>). Cùng lý do khoá ghép với
/// <see cref="RepoCommit"/>: số hiệu pull request là danh tính của nó trong một repository, nên
/// đồng bộ lại không sinh dòng trùng.
/// </remarks>
public class RepoPullRequest
{
    public int RepositoryId { get; set; }

    /// <summary>Số hiệu pull request trên GitHub.</summary>
    public int Number { get; set; }

    public string Title { get; set; } = null!;

    public string? AuthorLogin { get; set; }

    /// <summary><see cref="PullRequestStates"/> — trạng thái của GitHub, không phải của TriAssess.</summary>
    public string State { get; set; } = null!;

    /// <summary>Số review; <c>0</c> = chưa ai review — mẫu số của <c>pr_review_ratio</c>.</summary>
    public int ReviewCount { get; set; }

    public int CommentCount { get; set; }

    /// <summary>Thời điểm tạo TRÊN GITHUB, không phải lúc đồng bộ.</summary>
    public DateTime CreatedAt { get; set; }

    public DateTime? MergedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    /// <summary>Lần đồng bộ cuối của chính dòng này.</summary>
    public DateTime SyncedAt { get; set; }

    public TeamRepository Repository { get; set; } = null!;

    /// <summary>Pull request đã có ít nhất một review — tử số của <c>pr_review_ratio</c>.</summary>
    public bool WasReviewed => ReviewCount > 0;
}

/// <summary>
/// Trạng thái của một pull request — Database Design §10.3.
/// </summary>
/// <remarks>
/// Đây là trạng thái CỦA GITHUB, hệ thống chỉ chép lại. Vì vậy nó không có FR làm chủ chuyển
/// trạng thái như mọi enum khác của hệ thống (SRS §3.1.5): không thao tác nào trong TriAssess đổi
/// được cột này, chỉ lần đồng bộ kế tiếp đổi.
/// </remarks>
public static class PullRequestStates
{
    public const string Open = "Open";

    public const string Merged = "Merged";

    public const string Closed = "Closed";

    public static readonly IReadOnlyList<string> All = [Open, Merged, Closed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
