using TriAssess.Domain.Evidence;

namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi của module EVD (FR-EVD-01…08). Mỗi nguyên nhân một mã riêng (CLAUDE.md §3.2) — danh sách
/// đầy đủ ở <c>docs/api/evd.md</c>.
/// </summary>
public static class EvidenceErrors
{
    // ── FR-EVD-06 · Tag tài liệu ─────────────────────────────────────────────────

    /// <summary>409 · Mã tag đã có.</summary>
    public static ConflictException ArtifactTypeCodeTaken(string code) => new(
        $"Đã có tag mang mã {code}. Tag chỉ được vô hiệu hoá, không xoá — bật lại tag cũ nếu đó là "
        + "thứ bạn cần (FR-EVD-06).",
        ErrorCodes.ArtifactTypeCodeTaken,
        "Mã tag đã tồn tại",
        new Dictionary<string, object?> { ["artifactTypeCode"] = code });

    // ── FR-EVD-01, 04, 08 · Vòng đời bộ minh chứng ───────────────────────────────

    /// <summary>
    /// 409 · Nhóm chưa có bộ minh chứng nào vì mốc chưa công bố lịch.
    /// </summary>
    /// <remarks>
    /// Bộ minh chứng được tạo khi lịch được áp dụng (FR-SCH-06) — đó là lúc <c>LockAt</c> tính
    /// được. Trước đó nhóm chưa biết hạn nộp, nên cho tải lên là đặt họ vào tình thế không biết
    /// mình còn bao lâu.
    /// </remarks>
    public static ConflictException SubmissionWindowNotOpen(string roundStatus) => new(
        $"Mốc đang ở {roundStatus} nên nhóm chưa có bộ minh chứng. Bộ minh chứng và hạn nộp được tạo "
        + "khi Program Manager công bố lịch review (FR-SCH-10).",
        ErrorCodes.SubmissionWindowNotOpen,
        "Cửa sổ nộp chưa mở",
        new Dictionary<string, object?> { ["roundStatus"] = roundStatus });

    /// <summary>423 · Đã niêm phong — CHỈ ĐỌC (BR-19).</summary>
    public static LockedException SubmissionSealed(DateTime sealedAt) => new(
        ErrorCodes.SubmissionSealed,
        "Bộ minh chứng đã niêm phong",
        $"Bộ minh chứng đã được niêm phong lúc {sealedAt:yyyy-MM-dd HH:mm} UTC và không bao giờ đổi "
        + "nữa (BR-19). Hội đồng chấm trên đúng bản này.",
        new Dictionary<string, object?> { ["sealedAt"] = sealedAt });

    /// <summary>423 · Quá <c>LockAt</c> (BR-18).</summary>
    public static LockedException SubmissionLockPassed(DateTime lockAt) => new(
        ErrorCodes.SubmissionLockPassed,
        "Đã quá hạn nộp",
        $"Hạn nộp của nhóm là {lockAt:yyyy-MM-dd HH:mm} UTC (BR-18). Sau mốc đó bộ minh chứng chờ "
        + "được niêm phong và không nhận thay đổi nào.",
        new Dictionary<string, object?> { ["lockAt"] = lockAt });

    /// <summary>409 · Đã finalize nên không nhận tài liệu mới; huỷ finalize trước (FR-EVD-08).</summary>
    public static ConflictException SubmissionNotDraft(string status) => new(
        $"Bộ minh chứng đang ở {status} nên không nhận tài liệu mới. Huỷ finalize để tiếp tục tải lên "
        + "(FR-EVD-08).",
        ErrorCodes.SubmissionNotDraft,
        "Bộ minh chứng đã chốt",
        new Dictionary<string, object?> { ["submissionStatus"] = status });

    /// <summary>409 · Finalize hoặc huỷ finalize ở trạng thái không cho phép.</summary>
    public static ConflictException SubmissionStateConflict(string status, string expected) => new(
        $"Thao tác này cần bộ minh chứng ở {expected}; hiện nó ở {status}.",
        ErrorCodes.SubmissionStateConflict,
        "Trạng thái bộ minh chứng không cho phép",
        new Dictionary<string, object?>
        {
            ["submissionStatus"] = status,
            ["expectedStatus"] = expected,
        });

    /// <summary>400 · Chưa có tài liệu nào thì không có gì để chốt.</summary>
    public static BusinessRuleException SubmissionEmpty() => new(
        "Nhóm chưa tải lên tài liệu nào nên không có gì để finalize (FR-EVD-04). Bộ minh chứng chưa "
        + "nộp gì vẫn được job niêm phong xử lý tại hạn, và khi đó nó bị đánh dấu thiếu.",
        ErrorCodes.SubmissionEmpty,
        "Bộ minh chứng rỗng");

    // ── FR-EVD-01, 03 · File ─────────────────────────────────────────────────────

    /// <summary>400 · Không có file cũng không có liên kết ngoài.</summary>
    public static BadRequestException ArtifactContentRequired() => new(
        ErrorCodes.ArtifactContentRequired,
        "Thiếu nội dung tài liệu",
        "Gửi một file ở field `file`, hoặc một liên kết ở `externalUrl` (ví dụ video demo).");

    /// <summary>400 · Tag đang bị vô hiệu hoá.</summary>
    public static BusinessRuleException ArtifactTypeInactive(string code) => new(
        $"Tag {code} đang bị vô hiệu hoá nên không tải lên với tag đó được (FR-EVD-06).",
        ErrorCodes.ArtifactTypeInactiveForUpload,
        "Tag đang bị vô hiệu hoá",
        new Dictionary<string, object?> { ["artifactTypeCode"] = code });

    /// <summary>415 · Loại file không nằm trong danh sách của NFR-07.</summary>
    public static AppException ArtifactExtensionNotAllowed(string extension) =>
        new UnsupportedMediaTypeException(
            $"Phần mở rộng {(string.IsNullOrEmpty(extension) ? "(không có)" : extension)} không được "
            + $"hỗ trợ. Chỉ nhận {string.Join(", ", ArtifactFileRules.AllowedExtensions)} (NFR-07).");

    /// <summary>
    /// 415 · Chữ ký file không khớp phần mở rộng (NFR-07) — mã RIÊNG, vì đây là dấu hiệu một file
    /// bị đổi tên, không phải người dùng chọn sai loại.
    /// </summary>
    public static AppException ArtifactSignatureMismatch(string extension) =>
        new UnsupportedMediaTypeException(
            $"Nội dung file không khớp phần mở rộng {extension}. Hệ thống xác định loại file bằng "
            + "chữ ký trong nội dung, không bằng tên (NFR-07).",
            ErrorCodes.ArtifactSignatureMismatch);

    /// <summary>413 · File vượt trần của NFR-07.</summary>
    public static AppException ArtifactTooLarge() =>
        new PayloadTooLargeException(
            $"File vượt trần {ArtifactFileRules.MaxFileBytes / (1024 * 1024)} MB (NFR-07).");

    /// <summary>
    /// 409 · File trên kho không còn khớp SHA-256 đã lưu (NFR-12).
    /// </summary>
    /// <remarks>
    /// Thà từ chối phục vụ còn hơn trả một file đã khác: toàn bộ giá trị của BR-19 nằm ở chỗ bản
    /// đã niêm phong là bản hội đồng xem, và không có NFR-12 thì đó chỉ là một lời hứa.
    /// </remarks>
    public static ConflictException ArtifactChecksumMismatch(int artifactId) => new(
        "Mã băm của file không còn khớp với mã băm đã lưu lúc tải lên (NFR-12). Hệ thống từ chối "
        + "phục vụ file này; hãy báo nhóm phát triển kèm traceId.",
        ErrorCodes.ArtifactChecksumMismatch,
        "File không còn nguyên vẹn",
        new Dictionary<string, object?> { ["artifactId"] = artifactId });

    /// <summary>409 · Tài liệu là liên kết ngoài, không có file.</summary>
    public static ConflictException ArtifactHasNoFile(string? externalUrl) => new(
        "Tài liệu này được khai bằng một liên kết ngoài nên hệ thống không giữ file của nó.",
        ErrorCodes.ArtifactHasNoFile,
        "Tài liệu không có file",
        new Dictionary<string, object?> { ["externalUrl"] = externalUrl });

    // ── FR-EVD-07 · Repository GitHub ────────────────────────────────────────────

    /// <summary>400 · Không tách được <c>owner/name</c>.</summary>
    public static BadRequestException RepositoryUrlInvalid(string value) => new(
        ErrorCodes.RepositoryUrlInvalid,
        "Đường dẫn repository không hợp lệ",
        $"Không đọc được chủ và tên repository từ \"{value}\". Gửi dạng `owner/name` hoặc "
        + "`https://github.com/owner/name`.");

    /// <summary>400 · Hệ thống không đọc được repository.</summary>
    public static BusinessRuleException RepositoryNotAccessible(string fullName) => new(
        $"Hệ thống không đọc được repository {fullName}. Kiểm lại đường dẫn, và nếu repository là "
        + "riêng tư thì cấp quyền cho GitHub App của hệ thống (FR-EVD-07).",
        ErrorCodes.RepositoryNotAccessible,
        "Không truy cập được repository",
        new Dictionary<string, object?> { ["repository"] = fullName });

    /// <summary>
    /// 409 · Một nhóm khác TRONG CÙNG KỲ đã khai repository này — và hệ thống KHÔNG nói là nhóm nào.
    /// </summary>
    /// <remarks>
    /// Cùng lý do với <c>GITHUB_USERNAME_TAKEN</c> của FR-USR-04: nói ra tên nhóm kia là tiết lộ
    /// dữ liệu của họ cho một người không liên quan.
    /// </remarks>
    public static ConflictException RepositoryTakenByAnotherTeam(string fullName) => new(
        $"Repository {fullName} đã được một nhóm khác trong kỳ này khai. Nếu đó là nhầm lẫn, liên "
        + "hệ Program Manager.",
        ErrorCodes.RepositoryTakenByAnotherTeam,
        "Repository đã có nhóm khác khai",
        new Dictionary<string, object?> { ["repository"] = fullName });

    /// <summary>503 · GitHub lỗi khi đang kiểm quyền. KHÔNG dùng cho đường niêm phong (NFR-10).</summary>
    public static ExternalServiceException GitHubUnavailable() => new(
        "GitHub",
        "GitHub hiện không phản hồi nên chưa kiểm được quyền truy cập repository. Hãy thử lại sau.");
}
