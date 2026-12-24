namespace TriAssess.Application.Analytics.Common;

// ── FR-ANL-03 · Định nghĩa công bố của metric ────────────────────────────────────

/// <summary>
/// Định nghĩa công bố của một số đo (ISO/IEC/IEEE 15939) — FR-ANL-03.
/// </summary>
/// <remarks>
/// <see cref="FeedsClaimCodes"/> được SUY RA từ <c>ClaimSources.CheckKey</c> chứ không lưu trong
/// <c>MetricDefinitions</c>: cùng một metric nuôi nhận định khác nhau ở hai phiên bản khung khác
/// nhau (Database Design §10.1).
/// </remarks>
/// <param name="Key">Khoá metric, cũng là <c>ClaimSources.CheckKey</c>.</param>
/// <param name="Name">Tên hiển thị.</param>
/// <param name="Unit">Đơn vị; <c>null</c> = không đơn vị.</param>
/// <param name="Provider"><c>GitHub</c> · <c>SonarQube</c> · <c>Coverage</c>.</param>
/// <param name="Scope"><c>Team</c> · <c>Individual</c>.</param>
/// <param name="HigherIsBetter">Hướng tốt.</param>
/// <param name="Description">Công thức tính, viết cho người đọc.</param>
/// <param name="FeedsClaimCodes">Mã nhận định đang dùng metric này, theo các khung đã publish.</param>
public sealed record MetricDefinitionDto(
    string Key,
    string Name,
    string? Unit,
    string Provider,
    string Scope,
    bool HigherIsBetter,
    string Description,
    IReadOnlyList<string> FeedsClaimCodes);

// ── FR-ANL-01 · Đồng bộ theo yêu cầu ────────────────────────────────────────────

/// <summary>
/// Kết quả một lần đồng bộ (FR-ANL-01).
/// </summary>
/// <remarks>
/// Trả cả bốn con số chứ không chỉ "thành công": người bấm đồng bộ cần biết lần này có gì MỚI,
/// và một lần đồng bộ hợp lệ trả về 0 commit mới là chuyện bình thường, không phải lỗi.
/// </remarks>
/// <param name="RepositoryId">Repository đã đồng bộ.</param>
/// <param name="FullName"><c>owner/name</c>.</param>
/// <param name="NewCommitCount">Số commit lần này mới thêm.</param>
/// <param name="NewCommitFileCount">Số dòng đường dẫn file mới thêm.</param>
/// <param name="PullRequestCount">Số pull request đã ghi hoặc cập nhật.</param>
/// <param name="SyncedAt">Mốc đồng bộ mới của repository.</param>
/// <param name="UnavailableReason">
/// <c>null</c> khi đồng bộ xong. Có giá trị khi job NỀN gặp lỗi nhà cung cấp — đường theo yêu cầu
/// thì ném <c>ANALYTICS_PROVIDER_UNAVAILABLE</c> thay vì trả field này (BR-34, NFR-10).
/// </param>
public sealed record RepositorySyncResultDto(
    int RepositoryId,
    string FullName,
    int NewCommitCount,
    int NewCommitFileCount,
    int PullRequestCount,
    DateTime? SyncedAt,
    string? UnavailableReason);

/// <summary>Kết quả một lần chạy job đồng bộ nền 6 giờ (FR-ANL-01).</summary>
/// <param name="RepositoriesExamined">Số repository đến hạn đồng bộ.</param>
/// <param name="RepositoriesSynced">Số repository đồng bộ xong.</param>
/// <param name="RepositoriesUnavailable">Số repository gặp lỗi nhà cung cấp — KHÔNG phải lỗi job.</param>
/// <param name="NewCommitCount">Tổng commit mới của lần chạy.</param>
public sealed record RepositorySyncRunResultDto(
    int RepositoriesExamined,
    int RepositoriesSynced,
    int RepositoriesUnavailable,
    int NewCommitCount);

// ── FR-ANL-02 · Snapshot lúc niêm phong ─────────────────────────────────────────

/// <summary>
/// Một lần chụp số đo tại một commit, kèm phiên bản công cụ (FR-ANL-02).
/// </summary>
/// <remarks>
/// <see cref="ToolVersions"/> là phần làm snapshot TÁI LẬP ĐƯỢC: cùng commit nhưng khác phiên bản
/// SonarQube thì cho hai con số, và không có cột này thì không ai giải thích được vì sao.
/// </remarks>
public sealed record AnalyticsSnapshotDto
{
    public required int SnapshotId { get; init; }
    public required int RepositoryId { get; init; }
    public required int TeamId { get; init; }

    /// <summary><c>null</c> = snapshot chụp theo yêu cầu, không gắn bộ minh chứng nào.</summary>
    public required int? SubmissionId { get; init; }

    public required string CommitSha { get; init; }
    public required string Status { get; init; }
    public required DateTime CollectedAt { get; init; }

    /// <summary>Phiên bản từng công cụ, ví dụ <c>{"github":"rest-2022-11-28"}</c>.</summary>
    public required IReadOnlyDictionary<string, string>? ToolVersions { get; init; }

    /// <summary>Có giá trị KHI VÀ CHỈ KHI <c>Status</c> là <c>Failed</c> (BR-34).</summary>
    public required string? ErrorMessage { get; init; }

    public required IReadOnlyList<MetricValueDto> Values { get; init; }
}

/// <summary>Giá trị một số đo trong một snapshot.</summary>
/// <param name="MetricKey">Khoá metric.</param>
/// <param name="StudentId"><c>null</c> = giá trị của cả nhóm.</param>
/// <param name="StudentName"><c>null</c> = giá trị của cả nhóm.</param>
/// <param name="Value">Giá trị, 4 chữ số thập phân.</param>
/// <param name="Unit">Đơn vị, chép từ định nghĩa metric để frontend không phải join.</param>
public sealed record MetricValueDto(
    string MetricKey,
    int? StudentId,
    string? StudentName,
    decimal Value,
    string? Unit);

// ── FR-ANL-03 · Dashboard ───────────────────────────────────────────────────────

/// <summary>
/// Dashboard số liệu repository của một nhóm (FR-ANL-03).
/// </summary>
/// <remarks>
/// <para>
/// Dashboard đọc dữ liệu SỐNG, không đọc snapshot: mục đích của nó là hình thành (formative) nên
/// GVHD và nhóm phải thấy tình hình hiện tại suốt kỳ. Snapshot (FR-ANL-02) là thứ khác — nó đóng
/// băng số liệu tại lúc niêm phong để quyết định của một mốc giải thích được về sau (BR-19).
/// </para>
/// <para>
/// Thành viên hội đồng KHÔNG gọi được endpoint này khi lượt của nhóm chưa khoá đánh giá: họ nhận
/// <c>403 FORBIDDEN_BEFORE_JUDGMENT_LOCK</c> (BR-31), chứ không nhận một dashboard rỗng.
/// </para>
/// </remarks>
public sealed record TeamAnalyticsDto
{
    public required int TeamId { get; init; }
    public required string ProjectCode { get; init; }

    /// <summary><c>null</c> = nhóm chưa khai repository (FR-EVD-07).</summary>
    public required string? RepositoryFullName { get; init; }

    public required DateTime? LastSyncedAt { get; init; }

    /// <summary>Tổng commit KHÔNG phải merge — mẫu số của mọi tỉ lệ đóng góp.</summary>
    public required int ContributingCommitCount { get; init; }

    /// <summary>Số commit merge, hiện riêng để nhóm thấy vì sao tổng không khớp GitHub.</summary>
    public required int MergeCommitCount { get; init; }

    /// <summary>Phân bố commit theo tuần của cả nhóm.</summary>
    public required IReadOnlyList<WeeklyCommitDto> WeeklyCommits { get; init; }

    /// <summary>Một dòng cho mỗi thành viên: khai gì, commit thật bao nhiêu, lệch bao nhiêu.</summary>
    public required IReadOnlyList<StudentContributionDto> Students { get; init; }

    /// <summary>Tỉ lệ pull request có review; <c>null</c> khi nhóm chưa có pull request nào.</summary>
    public required decimal? PullRequestReviewRatioPercent { get; init; }

    public required int PullRequestCount { get; init; }

    /// <summary>
    /// Số đo chất lượng và độ phủ, lấy từ các snapshot đã chụp xong. Rỗng khi chưa có snapshot
    /// nào — chưa đo được, không phải bằng 0 (BR-34).
    /// </summary>
    public required IReadOnlyList<QualityTrendPointDto> QualityTrend { get; init; }
}

/// <summary>Số commit không merge của một tuần ISO; <c>WeekStart</c> là thứ Hai của tuần đó.</summary>
public sealed record WeeklyCommitDto(int IsoWeek, DateOnly WeekStart, int CommitCount);

/// <summary>
/// Đóng góp của một sinh viên: lời khai, số đo thật, và chênh lệch giữa hai thứ đó.
/// </summary>
/// <remarks>
/// <see cref="DeltaPercent"/> được tính SẴN ở server chứ không để frontend trừ: cùng một con số
/// phải xuất hiện giống nhau ở dashboard, ở hồ sơ minh chứng (FR-OBS-08) và ở quan sát Industry
/// của nhận định <c>C4</c>, nên nó chỉ được tính ở một chỗ.
/// </remarks>
/// <param name="StudentId"><c>Students.UserId</c>.</param>
/// <param name="StudentName">Họ tên.</param>
/// <param name="StudentCode">Mã sinh viên.</param>
/// <param name="GitHubUsername"><c>null</c> = chưa khai, nên commit của người này không ghép được.</param>
/// <param name="DeclaredSharePercent">Tỉ lệ khai ở bảng đóng góp; <c>null</c> = chưa khai.</param>
/// <param name="CommitSharePercent">Tỉ lệ commit thật; <c>null</c> = chưa đo được.</param>
/// <param name="DeltaPercent">Khai trừ thật; <c>null</c> khi thiếu một trong hai.</param>
/// <param name="OwnedPathCommitSharePercent">Tỉ lệ commit của chính người đó trong vùng họ khai (<c>A1</c>).</param>
/// <param name="CommitCount">Số commit không merge.</param>
/// <param name="WeeklyCommits">Phân bố theo tuần của riêng người này.</param>
public sealed record StudentContributionDto(
    int StudentId,
    string StudentName,
    string? StudentCode,
    string? GitHubUsername,
    decimal? DeclaredSharePercent,
    decimal? CommitSharePercent,
    decimal? DeltaPercent,
    decimal? OwnedPathCommitSharePercent,
    int CommitCount,
    IReadOnlyList<WeeklyCommitDto> WeeklyCommits);

/// <summary>Một điểm của đường chất lượng / độ phủ, lấy từ một snapshot đã chụp xong.</summary>
/// <param name="CollectedAt">Mốc chụp.</param>
/// <param name="CommitSha">Commit đo tại đó.</param>
/// <param name="MetricKey">Khoá metric.</param>
/// <param name="Value">Giá trị.</param>
/// <param name="Unit">Đơn vị.</param>
public sealed record QualityTrendPointDto(
    DateTime CollectedAt,
    string CommitSha,
    string MetricKey,
    decimal Value,
    string? Unit);

// ── FR-ANL-04 · Cảnh báo sớm ────────────────────────────────────────────────────

/// <summary>Cảnh báo sớm trước một mốc (FR-ANL-04).</summary>
/// <remarks>
/// <see cref="EvaluatedAgainstFrameworkCode"/> có mặt để người nhận biết cảnh báo dựa trên khung
/// nào: ngưỡng là dữ liệu của khung (NFR-21), nên cùng một nhóm sẽ nhận cảnh báo khác nhau ở hai
/// mốc khác nhau, và điều đó phải nhìn thấy được.
/// </remarks>
public sealed record EarlyWarningSetDto
{
    public required int TeamId { get; init; }
    public required int RoundId { get; init; }
    public required string MilestoneType { get; init; }

    /// <summary><c>null</c> khi mốc chưa gắn khung nào — lúc đó không cảnh báo nào tính được.</summary>
    public required string? EvaluatedAgainstFrameworkCode { get; init; }

    public required DateTime GeneratedAt { get; init; }

    public required IReadOnlyList<EarlyWarningDto> Warnings { get; init; }
}

/// <summary>Một cảnh báo: mã lý do, số đo được, ngưỡng đã so.</summary>
/// <param name="Key">Mã lý do — ổn định, dùng chung bởi thư và giao diện.</param>
/// <param name="Value">Số đo được.</param>
/// <param name="Threshold">Ngưỡng lấy từ khung đánh giá.</param>
/// <param name="StudentId">Sinh viên liên quan; <c>null</c> = cảnh báo cấp nhóm.</param>
/// <param name="StudentName">Họ tên sinh viên liên quan.</param>
public sealed record EarlyWarningDto(
    string Key,
    decimal Value,
    decimal Threshold,
    int? StudentId,
    string? StudentName);
