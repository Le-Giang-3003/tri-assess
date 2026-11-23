using TriAssess.Domain.Evidence;

namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi của module ANL (FR-ANL-01…04). Mỗi nguyên nhân một mã riêng (CLAUDE.md §3.2) — danh sách
/// đầy đủ ở <c>docs/api/anl.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Danh sách này ngắn có chủ ý.</b> NFR-10 và BR-34 đặt một luật ngược với phần còn lại của hệ
/// thống cho module này: <i>lỗi của GitHub, SonarQube hay nguồn phủ test KHÔNG được chặn niêm
/// phong hay quyết định, và nhận định liên quan hiện là "thiếu bằng chứng"</i>. Vì vậy phần lớn
/// tình huống hỏng của ANL <b>không ném exception nào</b> — chúng ghi một snapshot <c>Failed</c>
/// kèm lý do và để trụ Industry ở <c>Unavailable</c>.
/// </para>
/// <para>
/// Chỉ còn đúng bốn chỗ ném, và cả bốn đều là <b>đường do người bấm</b>: người vừa bấm một nút
/// phải biết nút đó không chạy, chứ không đứng chờ một con số không bao giờ tới.
/// </para>
/// </remarks>
public static class AnalyticsErrors
{
    /// <summary>
    /// 409 · Nhóm chưa khai repository đang hoạt động (FR-EVD-07 là tiền đề của FR-ANL-01).
    /// </summary>
    public static ConflictException RepositoryNotRegistered(int teamId) => new(
        "Nhóm chưa khai repository mã nguồn đang hoạt động, nên chưa có gì để đồng bộ. Leader khai "
        + "repository ở màn hình minh chứng (FR-EVD-07); sau đó mọi commit và pull request sẽ được "
        + "đồng bộ mỗi 6 giờ.",
        ErrorCodes.RepositoryNotRegistered,
        "Nhóm chưa khai repository",
        new Dictionary<string, object?> { ["teamId"] = teamId });

    /// <summary>
    /// 503 · GitHub lỗi hoặc quá hạn mức nên lần đồng bộ THEO YÊU CẦU không chạy được.
    /// </summary>
    /// <remarks>
    /// Chỉ đường theo yêu cầu dùng mã này — xem phần ghi chú của lớp. Mã riêng thay vì
    /// <c>DEPENDENCY_UNAVAILABLE</c> vì frontend phải hiện một thông điệp khác: số liệu cũ vẫn
    /// dùng được, chỉ là chưa mới (BR-34).
    /// </remarks>
    public static ExternalServiceException ProviderUnavailable(string provider) => new(
        provider,
        $"{provider} hiện không phản hồi nên lần đồng bộ này không chạy được. Số liệu đã đồng bộ "
        + "trước đó vẫn dùng được và vẫn hiện trên dashboard; lần đồng bộ nền kế tiếp sẽ thử lại "
        + "(NFR-10).",
        code: ErrorCodes.AnalyticsProviderUnavailable);

    /// <summary>
    /// 429 · Lần đồng bộ theo yêu cầu trước còn quá gần (FR-ANL-01 <i>"aware of rate limits"</i>).
    /// </summary>
    /// <remarks>
    /// Hạn mức này bảo vệ hạn mức của GITHUB, không phải của TriAssess: GitHub cho một số lời gọi
    /// giới hạn mỗi giờ cho cả hệ thống, và một kỳ 60 nhóm bấm đồng bộ liên tục sẽ tiêu hết trong
    /// vài phút — rồi job nền của mọi nhóm khác đều hỏng.
    /// </remarks>
    public static RateLimitedException SyncTooSoon(DateTime lastSyncedAt, TimeSpan retryAfter) => new(
        retryAfter,
        $"Nhóm vừa đồng bộ lúc {lastSyncedAt:yyyy-MM-dd HH:mm} UTC. Chờ "
        + $"{(int)retryAfter.TotalMinutes} phút rồi thử lại, hoặc đợi lần đồng bộ nền kế tiếp — "
        + "hạn mức này để hạn mức API của GitHub không bị một nhóm dùng hết (FR-ANL-01).",
        ErrorCodes.RepositorySyncTooSoon,
        "Vừa đồng bộ xong");

    /// <summary>
    /// 409 · Bộ minh chứng chưa niêm phong nên chưa có snapshot nào của nó (FR-ANL-02).
    /// </summary>
    /// <remarks>
    /// Khác <c>DOSSIER_NOT_AVAILABLE</c> của FR-OBS-08 dù cùng nguyên nhân gốc: hai endpoint khác
    /// nhau, hai thứ người dùng đang chờ khác nhau, nên hai thông điệp. Gộp lại sẽ cho frontend
    /// một mã mà nó không biết nên hiện gì.
    /// </remarks>
    public static ConflictException SnapshotNotAvailable(int submissionId, string submissionStatus) => new(
        submissionStatus == SubmissionStatuses.Sealed
            ? "Bộ minh chứng đã niêm phong nhưng snapshot số đo chưa chụp xong. Việc chụp chạy nền "
              + "ngay sau khi niêm phong (FR-ANL-02); thử lại sau ít phút."
            : $"Bộ minh chứng đang ở {submissionStatus}. Snapshot số đo được chụp TẠI thời điểm "
              + "niêm phong để con số trước hội đồng không đổi theo từng commit mới (FR-ANL-02, "
              + "BR-19).",
        ErrorCodes.AnalyticsSnapshotNotAvailable,
        "Chưa có snapshot số đo",
        new Dictionary<string, object?>
        {
            ["submissionId"] = submissionId,
            ["submissionStatus"] = submissionStatus,
        });
}
