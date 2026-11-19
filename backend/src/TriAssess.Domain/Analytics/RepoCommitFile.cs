namespace TriAssess.Domain.Analytics;

/// <summary>
/// Một đường dẫn mà MỘT commit chạm vào. Khoá chính GHÉP <see cref="RepositoryId"/> +
/// <see cref="Sha"/> + <see cref="Path"/>.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-ANL-01 (đồng bộ), FR-ANL-03 (metric <c>owned_path_commit_share</c>) · Nuôi nhận
/// định <c>A1</c>.
/// </para>
/// <para>
/// <b>Bảng này KHÔNG có trong Report 4 §2.3 bản nộp Review 2, và nó được thêm vì thiếu nó thì
/// nhận định A1 không tính được.</b> A1 là <i>"mỗi thành viên chứng minh được phần mình làm"</i>,
/// và cách hệ thống kiểm nó là đối chiếu các mẫu glob mà sinh viên khai ở bảng đóng góp
/// (<c>ContributionDeclarations.OwnedPaths</c>, FR-OBS-02) với các đường dẫn mà commit của chính
/// người đó chạm tới. <c>RepoCommits</c> theo đặc tả chỉ có <c>Additions</c> và
/// <c>Deletions</c> — hai con số đó không nói commit sửa file nào, nên không có cách nào trả lời
/// câu hỏi của A1 từ dữ liệu đã lưu. Report 4 §2.3 đã được cập nhật kèm migration
/// <c>AnlAnalyticsSchema</c> (checklist §5 #11).
/// </para>
/// <para>
/// <b>Vì sao lưu thay vì gọi GitHub lúc tính.</b> Danh sách file của một commit chỉ lấy được bằng
/// một lời gọi API cho TỪNG commit; một nhóm có vài trăm commit thì snapshot sẽ mất vài phút và
/// đụng hạn mức của GitHub (FR-ANL-01 <i>"aware of rate limits"</i>). Lưu một lần lúc đồng bộ
/// tăng dần là cách duy nhất để FR-ANL-02 chụp được số đo trong thời gian của NFR-01.
/// </para>
/// <para>
/// Không có cột <c>Id</c> và không có cột nào khác: bảng này là một tập quan hệ thuần
/// (commit, đường dẫn). Thêm <c>Additions</c> theo từng file sẽ hữu ích cho metric sau này nhưng
/// hiện chưa nhận định nào cần, nên không lưu — mỗi cột thừa là một cột phải đồng bộ lại.
/// </para>
/// </remarks>
public class RepoCommitFile
{
    public int RepositoryId { get; set; }

    /// <summary>SHA của commit; cùng khoá với <see cref="RepoCommit.Sha"/>.</summary>
    public string Sha { get; set; } = null!;

    /// <summary>
    /// Đường dẫn tương đối tính từ gốc repository, dùng dấu <c>/</c> như GitHub trả về.
    /// </summary>
    /// <remarks>
    /// Đường dẫn dài hơn giới hạn cột bị BỎ QUA lúc đồng bộ chứ không bị cắt: một đường dẫn bị
    /// cắt sẽ khớp sai mẫu glob, và khớp sai còn tệ hơn thiếu dữ liệu vì nó gán công của người
    /// này cho người khác.
    /// </remarks>
    public string Path { get; set; } = null!;

    public RepoCommit Commit { get; set; } = null!;
}
