namespace TriAssess.Application.Evidence.Common;

/// <summary>Một tag tài liệu — FR-EVD-06.</summary>
public sealed record ArtifactTypeDto
{
    /// <summary>Khoá chính tự nhiên, ví dụ <c>Report3</c>.</summary>
    public required string Code { get; init; }

    public required string Name { get; init; }
    public required int SortOrder { get; init; }

    /// <summary>Tag tắt không chọn được khi tải lên, nhưng tài liệu cũ vẫn giữ nhãn.</summary>
    public required bool IsActive { get; init; }
}

/// <summary>
/// Một phiên bản tài liệu đã tải lên — FR-EVD-02.
/// </summary>
/// <remarks>
/// <see cref="IsLatestOfTag"/> và <see cref="IsFinal"/> là hai nhãn KHÁC NHAU mà FR-EVD-02 đòi:
/// <i>Latest</i> là bản mới nhất của tag đó ngay lúc này, <i>Final</i> là bản sẽ được chấm — tức
/// bản mới nhất tại thời điểm niêm phong. Trước khi niêm phong hai nhãn trùng nhau; sau đó chúng
/// có thể khác, và đó chính là thông tin hội đồng cần.
/// </remarks>
public sealed record SubmissionArtifactDto
{
    public required int Id { get; init; }
    public required string ArtifactTypeCode { get; init; }
    public required string ArtifactTypeName { get; init; }

    /// <summary>Hệ thống gán, từ 1 (BR-17).</summary>
    public required int Version { get; init; }

    public required string? FileName { get; init; }

    /// <summary>Tên hệ thống sinh khi tải xuống — <c>{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}</c>.</summary>
    public required string DownloadFileName { get; init; }

    public required string? ExternalUrl { get; init; }
    public required string? ContentType { get; init; }
    public required long? SizeBytes { get; init; }

    /// <summary>SHA-256 hex. Hiện cho hội đồng để họ đối chiếu được bản mình đang xem (NFR-12).</summary>
    public required string? Sha256 { get; init; }

    public required string? ChangeNote { get; init; }
    public required int UploadedByStudentId { get; init; }
    public required string UploadedByFullName { get; init; }
    public required DateTime CreatedAt { get; init; }

    /// <summary>Bản mới nhất của tag này.</summary>
    public required bool IsLatestOfTag { get; init; }

    /// <summary><c>true</c> = bản sẽ được chấm (mới nhất tại lúc niêm phong).</summary>
    public required bool IsFinal { get; init; }

    /// <summary><c>false</c> = tài liệu là liên kết ngoài, không có file để tải xuống.</summary>
    public required bool HasFile { get; init; }
}

/// <summary>
/// Bộ minh chứng của một nhóm ở một mốc — FR-EVD-02, FR-EVD-04.
/// </summary>
public sealed record SubmissionDto
{
    public required int Id { get; init; }
    public required int TeamId { get; init; }
    public required string ProjectCode { get; init; }
    public required int RoundId { get; init; }
    public required string RoundName { get; init; }
    public required string MilestoneType { get; init; }

    /// <summary><c>Draft</c> · <c>Finalized</c> · <c>Sealed</c>.</summary>
    public required string Status { get; init; }

    /// <summary>Hạn nộp (BR-18). <c>null</c> = lịch chưa áp dụng nên chưa có hạn.</summary>
    public required DateTime? LockAt { get; init; }

    /// <summary>Còn tải lên được không — frontend dùng field này để khoá nút, đừng tự suy ra.</summary>
    public required bool CanUpload { get; init; }

    public required DateTime? FinalizedAt { get; init; }
    public required int? FinalizedByStudentId { get; init; }
    public required DateTime? SealedAt { get; init; }

    /// <summary>Job niêm phong tự chốt vì leader chưa finalize (FR-EVD-05).</summary>
    public required bool IsAutoFinalized { get; init; }

    /// <summary>
    /// Niêm phong khi thiếu tag bắt buộc hoặc chưa nộp gì (FR-EVD-05 [v1.1]). <b>Không phải một
    /// trạng thái</b>: nhóm VẪN giữ lượt review.
    /// </summary>
    public required bool IsIncomplete { get; init; }

    /// <summary>HEAD nhánh mặc định, chụp TẠI LÚC NIÊM PHONG (BR-18). <c>null</c> nếu GitHub lỗi.</summary>
    public required string? CommitSha { get; init; }

    public required string? Note { get; init; }

    /// <summary>Concurrency token — gửi lại qua <c>If-Match</c> khi huỷ finalize.</summary>
    public required int RowVersion { get; init; }

    /// <summary>
    /// Tag BẮT BUỘC của mốc mà nhóm còn thiếu (FR-EVD-04 [v1.1]). Cảnh báo, <b>không chặn</b>
    /// finalize.
    /// </summary>
    public required IReadOnlyList<string> MissingRequiredTags { get; init; }

    /// <summary>Tag bắt buộc của mốc, để frontend vẽ checklist.</summary>
    public required IReadOnlyList<string> RequiredTags { get; init; }

    public required IReadOnlyList<SubmissionArtifactDto> Artifacts { get; init; }
}

/// <summary>Repository mã nguồn của một nhóm — FR-EVD-07.</summary>
public sealed record TeamRepositoryDto
{
    public required int Id { get; init; }
    public required int TeamId { get; init; }

    /// <summary>Hiện chỉ <c>GitHub</c>.</summary>
    public required string Provider { get; init; }

    public required string Owner { get; init; }
    public required string Name { get; init; }

    /// <summary><c>owner/name</c> — dạng để hiển thị và để dựng URL.</summary>
    public required string FullName { get; init; }

    /// <summary>Nhánh mà niêm phong lấy HEAD từ đó (BR-18).</summary>
    public required string DefaultBranch { get; init; }

    public required bool IsActive { get; init; }

    /// <summary>Mốc đồng bộ của FR-ANL-01; <c>null</c> = chưa đồng bộ lần nào.</summary>
    public required DateTime? LastSyncedAt { get; init; }

    public required int RegisteredByStudentId { get; init; }
    public required DateTime CreatedAt { get; init; }
}

/// <summary>
/// Kết quả một lần chạy job niêm phong — FR-EVD-05. Không có endpoint người dùng; kiểu này tồn tại
/// để job ghi log đọc được và để test nghiệm thu được tính idempotent (NFR-09).
/// </summary>
public sealed record SealingRunResultDto
{
    /// <summary>Số bộ minh chứng được chuyển sang <c>Sealed</c> trong lần chạy này.</summary>
    public required int SealedCount { get; init; }

    /// <summary>Trong số đó, bao nhiêu bộ bị chốt từ <c>Draft</c> vì leader chưa finalize.</summary>
    public required int AutoFinalizedCount { get; init; }

    /// <summary>Trong số đó, bao nhiêu bộ thiếu tag bắt buộc hoặc chưa nộp gì.</summary>
    public required int IncompleteCount { get; init; }

    /// <summary>Số bộ lấy được HEAD SHA. Phần còn lại là GitHub lỗi — KHÔNG chặn niêm phong.</summary>
    public required int CommitShaCapturedCount { get; init; }

    /// <summary>Số bộ bỏ qua vì lượt review đã <c>Cancelled</c>.</summary>
    public required int SkippedCancelledCount { get; init; }
}
