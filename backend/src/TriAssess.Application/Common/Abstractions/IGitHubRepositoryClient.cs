namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Nói chuyện với GitHub: kiểm hệ thống có truy cập được một repository không (FR-EVD-07) và lấy
/// HEAD của nhánh mặc định lúc niêm phong (FR-EVD-05, BR-18).
/// </summary>
/// <remarks>
/// <para>
/// <b>NFR-10 là ràng buộc hình dạng của interface này</b>: <i>"mọi lời gọi ra ngoài có timeout và
/// retry; lỗi của chúng KHÔNG chặn niêm phong hay quyết định"</i>. Vì vậy
/// <see cref="TryGetHeadCommitShaAsync"/> trả <c>null</c> thay vì ném exception — job niêm phong
/// phải chạy xong dù GitHub sập, và <c>Submissions.CommitSha</c> để <c>null</c> là trạng thái hợp
/// lệ đã khai ở Database Design §7.2.
/// </para>
/// <para>
/// <see cref="CheckAccessAsync"/> thì PHÂN BIỆT ba kết quả, không gộp thành <c>bool</c>: "không
/// thấy repository" và "GitHub đang lỗi" dẫn tới hai thông điệp khác nhau cho nhóm — một bên phải
/// sửa đường dẫn hoặc cấp quyền, bên kia chỉ cần thử lại sau.
/// </para>
/// <para>
/// ⚠ Hiện thực hiện tại gọi REST API công khai của GitHub với token tuỳ chọn. GitHub App — thứ
/// FR-EVD-07 nói tới và thứ cho phép xác minh quyền trên repository riêng tư — chưa được cấu hình
/// (SRS §5.4 #11). Hợp đồng ở đây không đổi khi App lên; chỉ phần xác thực của hiện thực đổi.
/// </para>
/// </remarks>
public interface IGitHubRepositoryClient
{
    /// <summary>Hệ thống có đọc được repository này không, và nhánh mặc định của nó là gì.</summary>
    Task<GitHubAccessResult> CheckAccessAsync(string owner, string name, CancellationToken cancellationToken);

    /// <summary>
    /// HEAD của một nhánh. <c>null</c> khi không lấy được — <b>không ném exception</b>, vì lỗi
    /// GitHub không được chặn niêm phong (NFR-10, FR-EVD-05).
    /// </summary>
    Task<string?> TryGetHeadCommitShaAsync(
        string owner, string name, string branch, CancellationToken cancellationToken);
}

/// <summary>Kết quả kiểm quyền truy cập một repository.</summary>
/// <param name="Status">Ba khả năng, mỗi khả năng một thông điệp khác nhau cho người dùng.</param>
/// <param name="DefaultBranch">Nhánh mặc định; chỉ có khi <see cref="Status"/> là <c>Accessible</c>.</param>
/// <param name="IsPrivate">Repository riêng tư; chỉ có khi truy cập được.</param>
public sealed record GitHubAccessResult(
    GitHubAccessStatus Status,
    string? DefaultBranch = null,
    bool IsPrivate = false)
{
    public static GitHubAccessResult Accessible(string defaultBranch, bool isPrivate) =>
        new(GitHubAccessStatus.Accessible, defaultBranch, isPrivate);

    public static GitHubAccessResult NotAccessible { get; } = new(GitHubAccessStatus.NotAccessible);

    public static GitHubAccessResult Unavailable { get; } = new(GitHubAccessStatus.Unavailable);
}

/// <summary>Ba kết quả của việc kiểm quyền truy cập.</summary>
public enum GitHubAccessStatus
{
    /// <summary>Đọc được — repository tồn tại và hệ thống có quyền.</summary>
    Accessible,

    /// <summary>
    /// Không tồn tại, hoặc hệ thống không có quyền. GitHub trả <c>404</c> cho cả hai trường hợp
    /// với repository riêng tư, nên hai thứ đó không phân biệt được từ bên ngoài — và cũng không
    /// cần: nhóm phải làm cùng một việc là cấp quyền hoặc sửa đường dẫn.
    /// </summary>
    NotAccessible,

    /// <summary>GitHub lỗi hoặc quá hạn mức. Nhóm chỉ cần thử lại sau.</summary>
    Unavailable,
}
