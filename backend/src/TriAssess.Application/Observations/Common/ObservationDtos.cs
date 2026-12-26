using TriAssess.Application.Frameworks.Common;
using TriAssess.Application.Registration.Common;

namespace TriAssess.Application.Observations.Common;

// ── FR-OBS-01, 04 · Ô ghi nhận của một nhận định ─────────────────────────────────

/// <summary>
/// MỘT Ô trên màn hình ghi nhận: một nhận định (× một sinh viên nếu nhận định là
/// <c>Individual</c>), kèm giá trị hiện có nếu đã ghi.
/// </summary>
/// <remarks>
/// <para>
/// Ô được trả về CẢ KHI chưa có quan sát nào — lúc đó <see cref="Status"/> là <c>null</c>. Lý do:
/// màn hình của FR-OBS-01 và FR-OBS-04 là một biểu mẫu do KHUNG quyết định, không do dữ liệu đã
/// ghi quyết định; nếu chỉ trả các dòng đã có thì người ghi không biết mình còn thiếu nhận định
/// nào.
/// </para>
/// <para>
/// Ba field giá trị <see cref="Level"/>, <see cref="YesNo"/>, <see cref="Number"/> là MỘT giá trị
/// hiện ba cách theo <see cref="ValueType"/> — đúng một trong ba có giá trị. Server vẫn lưu một
/// số duy nhất (<c>ClaimValueCoding</c>); ba field này chỉ để frontend không phải tự giải mã
/// thang số, và để một lần đổi thang không thành breaking change của API.
/// </para>
/// </remarks>
public sealed record ClaimObservationSlotDto
{
    public required int ClaimDefinitionId { get; init; }
    public required string ClaimCode { get; init; }
    public required string Title { get; init; }
    public required string Category { get; init; }
    public required string ValueType { get; init; }
    public required string Scope { get; init; }
    public required string? Comparator { get; init; }
    public required decimal? Threshold { get; init; }

    /// <summary>Người ghi nên nhìn vào đâu — <c>ClaimSources.InputHint</c> của trụ đang ghi.</summary>
    public required string? InputHint { get; init; }

    /// <summary>Tiêu chuẩn mà nhận định neo vào — FR-FWK-03 đòi hiện trên màn ghi nhận. Rỗng khi không có.</summary>
    public required IReadOnlyList<ClaimStandardRefDto> StandardRefs { get; init; }

    /// <summary><c>null</c> với nhận định <c>Team</c>.</summary>
    public required int? StudentId { get; init; }

    public required string? StudentName { get; init; }

    /// <summary><c>null</c> = chưa ghi nhận gì.</summary>
    public required string? Status { get; init; }

    public required decimal? Value { get; init; }
    public required string? Level { get; init; }
    public required bool? YesNo { get; init; }
    public required decimal? Number { get; init; }
    public required string? Note { get; init; }
    public required string? EvidenceRefs { get; init; }
    public required DateTime? RecordedAt { get; init; }
    public required int? RecordedByUserId { get; init; }
    public required DateTime? ConfirmedAt { get; init; }

    /// <summary>
    /// Giá trị tại <c>JudgmentLockedAt</c> — chỉ trụ External, và chỉ sau khi đã khoá (BR-31).
    /// </summary>
    public required decimal? InitialValue { get; init; }

    /// <summary><c>0</c> khi ô còn trống. Gửi lại qua <c>If-Match</c> khi sửa.</summary>
    public required int RowVersion { get; init; }
}

/// <summary>Giá trị mà người ghi gửi lên cho MỘT ô (FR-OBS-01, FR-OBS-04).</summary>
/// <param name="ClaimDefinitionId">Nhận định của ô.</param>
/// <param name="StudentId">Bắt buộc với nhận định <c>Individual</c>, phải bỏ trống với <c>Team</c>.</param>
/// <param name="Level">Với nhận định <c>Level</c>.</param>
/// <param name="YesNo">Với nhận định <c>YesNo</c>.</param>
/// <param name="Number">Với nhận định <c>Number</c>.</param>
/// <param name="Unavailable">
/// <c>true</c> = trụ này không có số liệu (BR-34). Khi đó ba field giá trị phải bỏ trống.
/// </param>
/// <param name="Note">Bắt buộc khi sửa một quan sát External đã khoá (FR-OBS-04).</param>
/// <param name="EvidenceRefs">JSON: file, dòng, mục tài liệu, commit SHA.</param>
public sealed record ManualJudgmentInput(
    int ClaimDefinitionId,
    int? StudentId,
    string? Level,
    bool? YesNo,
    decimal? Number,
    bool Unavailable,
    string? Note,
    string? EvidenceRefs);

/// <summary>Bộ đánh giá Internal của một nhóm ở một mốc (FR-OBS-01).</summary>
public sealed record InternalJudgmentSetDto
{
    public required int RoundId { get; init; }
    public required int TeamId { get; init; }

    /// <summary>Đã niêm phong nên chỉ đọc (BR-40).</summary>
    public required bool IsReadOnly { get; init; }

    public required DateTime? SealedAt { get; init; }

    public required IReadOnlyList<ClaimObservationSlotDto> Claims { get; init; }
}

/// <summary>Bộ đánh giá External của một lượt review (FR-OBS-04).</summary>
public sealed record ExternalJudgmentSetDto
{
    public required int ReviewSessionId { get; init; }
    public required int RoundId { get; init; }
    public required int TeamId { get; init; }
    public required string SessionStatus { get; init; }
    public required DateTime? JudgmentLockedAt { get; init; }

    /// <summary>
    /// Bằng chứng trụ Industry đã được hiện chưa (BR-31). <c>false</c> thì
    /// <see cref="IndustryEvidence"/> là <c>null</c>, KHÔNG phải mảng rỗng — hai thứ đó khác nhau:
    /// rỗng nghĩa là công cụ chưa tìm thấy gì, <c>null</c> nghĩa là chưa tới lúc bạn được xem.
    /// </summary>
    public required bool IsIndustryVisible { get; init; }

    public required IReadOnlyList<ClaimObservationSlotDto> Claims { get; init; }

    public required IReadOnlyList<IndustryObservationDto>? IndustryEvidence { get; init; }
}

/// <summary>Một quan sát của trụ Industry, chỉ trả sau <c>JudgmentLockedAt</c> (BR-31).</summary>
public sealed record IndustryObservationDto(
    int ClaimDefinitionId,
    string ClaimCode,
    int? StudentId,
    string Status,
    decimal? Value,
    string? Level,
    string? EvidenceRefs,
    DateTime RecordedAt);

// ── FR-OBS-02 · Bảng đóng góp ────────────────────────────────────────────────────

/// <summary>Bảng đóng góp của một nhóm ở một mốc (FR-OBS-02).</summary>
public sealed record ContributionSetDto
{
    public required int RoundId { get; init; }
    public required int TeamId { get; init; }
    public required decimal TotalSharePercent { get; init; }

    /// <summary>GVHD đã xác nhận cả bảng chưa (FR-OBS-01).</summary>
    public required bool IsConfirmed { get; init; }

    public required DateTime? SupervisorConfirmedAt { get; init; }

    public required IReadOnlyList<ContributionRowDto> Rows { get; init; }
}

/// <summary>Một dòng của bảng đóng góp.</summary>
public sealed record ContributionRowDto(
    int StudentId,
    string StudentName,
    string? StudentCode,
    string RoleTitle,
    string? DevelopmentWork,
    string? DocumentationWork,
    IReadOnlyList<string> OwnedPaths,
    decimal ManHours,
    decimal SharePercent,
    string? Note);

/// <summary>Một dòng bảng đóng góp mà leader gửi lên.</summary>
/// <param name="OwnedPaths">Mẫu glob, MỖI DÒNG MỘT MẪU.</param>
public sealed record ContributionInput(
    int StudentId,
    string RoleTitle,
    string? DevelopmentWork,
    string? DocumentationWork,
    string? OwnedPaths,
    decimal ManHours,
    decimal SharePercent,
    string? Note);

// ── FR-OBS-03 · Điểm OGA ─────────────────────────────────────────────────────────

/// <summary>Điểm OGA của cả nhóm, kèm cảnh báo của BR-36 (FR-OBS-03).</summary>
public sealed record OgaScoreSetDto
{
    public required int TeamId { get; init; }
    public required IReadOnlyList<OgaPartRefDto> Components { get; init; }
    public required IReadOnlyList<StudentOgaDto> Students { get; init; }
    public required OgaLockDto Lock { get; init; }
}

/// <summary>Một phần OGA của kỳ — trọng số và điểm sàn do PM cấu hình (FR-ACD-07).</summary>
public sealed record OgaPartRefDto(byte ReportNo, string Name, decimal WeightPercent, decimal MinPartScore);

/// <summary>Điểm OGA của một sinh viên.</summary>
/// <param name="CurrentOga">OGA hiện tại theo BR-36; <c>null</c> khi chưa chấm phần nào.</param>
/// <param name="PartsBelowMinimum">Các phần dưới điểm sàn — CẢNH BÁO của FR-OBS-03.</param>
public sealed record StudentOgaDto(
    int StudentId,
    string StudentName,
    string? StudentCode,
    IReadOnlyList<OgaPartScoreDto> Parts,
    decimal? CurrentOga,
    IReadOnlyList<byte> PartsBelowMinimum);

/// <summary>Điểm của một phần OGA.</summary>
public sealed record OgaPartScoreDto(
    byte ReportNo,
    decimal? Score,
    bool IsBelowMinimum,
    bool IsLocked);

/// <summary>
/// Phần nào của OGA đã khoá, và vì buổi nào (SRS §5.4 #9).
/// </summary>
/// <param name="LockedReportNumbers">Các phần không sửa được nữa.</param>
public sealed record OgaLockDto(
    DateTime? EligibilityCommitteeStartedAt,
    DateTime? DefenseCommitteeStartedAt,
    IReadOnlyList<byte> LockedReportNumbers);

/// <summary>Một điểm OGA mà GVHD gửi lên.</summary>
public sealed record OgaScoreInput(int StudentId, byte ReportNo, decimal Score);

// ── FR-OBS-05 · Kết quả demo ─────────────────────────────────────────────────────

/// <summary>Kết quả demo của một lượt review (FR-OBS-05).</summary>
public sealed record DemoResultSetDto
{
    public required int ReviewSessionId { get; init; }
    public required int TeamId { get; init; }

    /// <summary>SHA mà bản demo hiển thị; <c>null</c> = hội đồng chưa ghi.</summary>
    public required string? DemoBuildSha { get; init; }

    /// <summary>Commit đã niêm phong cùng bộ minh chứng (FR-EVD-05).</summary>
    public required string? SealedCommitSha { get; init; }

    /// <summary>
    /// Bản demo chạy KHÁC commit đã niêm phong — cảnh báo của BR-42. <c>null</c> khi chưa đủ dữ
    /// liệu để so (thiếu một trong hai SHA).
    /// </summary>
    public required bool? IsCommitMismatch { get; init; }

    /// <summary>
    /// Ba use case <c>Completed</c> mà hệ thống đề xuất kiểm transaction (FR-OBS-05). Danh sách
    /// này CỐ ĐỊNH cho một lượt — xem <c>DemoTransactionCheck</c> để biết vì sao.
    /// </summary>
    public required IReadOnlyList<int> TransactionCheckUseCaseIds { get; init; }

    public required IReadOnlyList<WorkflowDemoResultDto> Workflows { get; init; }
    public required IReadOnlyList<UseCaseDemoResultDto> UseCases { get; init; }
}

/// <summary>Kết quả demo của một workflow.</summary>
public sealed record WorkflowDemoResultDto(
    int WorkflowId,
    string Code,
    string Title,
    string DemoResult,
    string? DemoNote);

/// <summary>Kết quả demo của một use case, kèm phán định của BR-33.</summary>
/// <param name="TeamStatus">Trụ Internal — lời khai của nhóm.</param>
/// <param name="DemoResult">Trụ External — thứ hội đồng thấy.</param>
/// <param name="IsCompleted">Theo BR-33: chỉ <c>true</c> khi demo ĐẠT, bất kể nhóm khai gì.</param>
/// <param name="IsContradictedByDemo">Nhóm khai xong nhưng demo không đạt — dòng cần đọc trước tiên.</param>
public sealed record UseCaseDemoResultDto(
    int UseCaseId,
    string Code,
    string Name,
    string TeamStatus,
    string DemoResult,
    bool? DemoTransactionsVerified,
    int TransactionCount,
    bool IsSelectedForTransactionCheck,
    bool IsCompleted,
    bool IsContradictedByDemo);

/// <summary>Kết quả demo của một workflow mà hội đồng gửi lên.</summary>
public sealed record WorkflowDemoInput(int WorkflowId, string DemoResult, string? DemoNote);

/// <summary>Kết quả demo của một use case mà hội đồng gửi lên.</summary>
public sealed record UseCaseDemoInput(int UseCaseId, string DemoResult, bool? DemoTransactionsVerified);

// ── FR-OBS-06 · Lỗi demo ─────────────────────────────────────────────────────────

/// <summary>Danh sách lỗi demo của một lượt, kèm số đếm nuôi <c>B3</c> và <c>B4</c>.</summary>
public sealed record DemoIssueSetDto
{
    public required int ReviewSessionId { get; init; }
    public required int MinorCount { get; init; }
    public required int LogicErrorCount { get; init; }
    public required int ShowStopperCount { get; init; }
    public required IReadOnlyList<DemoIssueDto> Items { get; init; }
}

/// <summary>Một lỗi demo.</summary>
public sealed record DemoIssueDto(
    int Id,
    int Sequence,
    string Severity,
    string Title,
    string? StepsToReproduce,
    string? ScreenshotStorageKey,
    int? WorkflowId,
    int RecordedByLecturerId,
    string RecordedByName,
    DateTime CreatedAt,
    DateTime UpdatedAt);

// ── FR-OBS-07 · Điểm danh ────────────────────────────────────────────────────────

/// <summary>Điểm danh của một lượt review (FR-OBS-07).</summary>
public sealed record AttendanceSetDto
{
    public required int ReviewSessionId { get; init; }
    public required int TeamId { get; init; }

    /// <summary>Đã điểm danh đủ thành viên chưa — điều kiện đóng buổi của FR-OBS-10.</summary>
    public required bool IsComplete { get; init; }

    public required IReadOnlyList<AttendanceRowDto> Rows { get; init; }
}

/// <summary>Một dòng điểm danh. <c>IsPresent</c> <c>null</c> = chưa điểm danh người này.</summary>
public sealed record AttendanceRowDto(
    int StudentId,
    string StudentName,
    string? StudentCode,
    bool? IsPresent,
    string? AbsenceReason,
    DateTime? RecordedAt);

/// <summary>Một dòng điểm danh gửi lên.</summary>
public sealed record AttendanceInput(int StudentId, bool IsPresent, string? AbsenceReason);

// ── FR-OBS-10 · Vòng đời lượt review ─────────────────────────────────────────────

/// <summary>Trạng thái của một lượt review sau khi mở, khoá hoặc đóng (FR-OBS-10).</summary>
public sealed record ReviewSessionStateDto
{
    public required int ReviewSessionId { get; init; }
    public required int RoundId { get; init; }
    public required int TeamId { get; init; }
    public required string Status { get; init; }
    public required DateTime? JudgmentLockedAt { get; init; }

    /// <summary>Vai hội đồng của người vừa thực hiện — hành động được quy cho người đó.</summary>
    public required string ActedByCouncilRole { get; init; }

    /// <summary>
    /// Số quan sát External được chụp <c>InitialValue</c> ở lần khoá này. <c>0</c> ở mọi thao tác
    /// khác.
    /// </summary>
    public required int SnapshotCount { get; init; }

    /// <summary>Bằng chứng Industry đã hiện chưa (BR-31).</summary>
    public required bool IsIndustryVisible { get; init; }
}

// ── FR-OBS-11 · Biên bản đồng thời ───────────────────────────────────────────────

/// <summary>Biên bản của một lượt review — danh sách DÒNG có thứ tự (FR-OBS-11).</summary>
public sealed record MinuteSetDto
{
    public required int ReviewSessionId { get; init; }

    /// <summary>Lượt đã đóng, đã huỷ, hoặc quyết định của mốc đã được duyệt nên biên bản chỉ đọc.</summary>
    public required bool IsReadOnly { get; init; }

    /// <summary>Vai hội đồng của người đang đọc — quyết định họ sửa được dòng nào.</summary>
    public required string MyCouncilRole { get; init; }

    public required IReadOnlyList<MinuteEntryDto> Entries { get; init; }
}

/// <summary>Một dòng biên bản.</summary>
/// <param name="CanEdit">Người đang đọc có sửa được dòng này không (FR-OBS-11).</param>
public sealed record MinuteEntryDto(
    int Id,
    int Sequence,
    int AuthorUserId,
    string AuthorName,
    string Content,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int? LastEditedByUserId,
    string? LastEditedByName,
    int RowVersion,
    bool CanEdit);

// ── FR-OBS-08 · Hồ sơ minh chứng ─────────────────────────────────────────────────

/// <summary>
/// Hồ sơ minh chứng của một bộ minh chứng đã niêm phong (FR-OBS-08).
/// </summary>
/// <remarks>
/// Phần Industry (<see cref="Industry"/>) bị CHE với thành viên hội đồng tới
/// <c>JudgmentLockedAt</c> (BR-31). Khi bị che thì field là <c>null</c> và
/// <see cref="IsIndustryMasked"/> là <c>true</c> — frontend hiện lý do chứ không hiện như lỗi.
/// </remarks>
public sealed record EvidenceDossierDto
{
    public required int SubmissionId { get; init; }
    public required int RoundId { get; init; }
    public required int TeamId { get; init; }
    public required string ProjectCode { get; init; }
    public required string MilestoneType { get; init; }
    public required DateTime SealedAt { get; init; }
    public required string? CommitSha { get; init; }
    public required bool IsIncomplete { get; init; }
    public required DateTime GeneratedAt { get; init; }

    /// <summary>Ma trận truy vết của nhóm, dựng lại từ FR-REG-10.</summary>
    public required TraceabilityMatrixDto Traceability { get; init; }

    public required DossierUseCaseSummaryDto UseCases { get; init; }

    /// <summary>Bảng đóng góp đã khai; tỉ lệ commit thật nằm ở <see cref="Industry"/>.</summary>
    public required IReadOnlyList<ContributionRowDto> Contributions { get; init; }

    /// <summary>Quan sát đã chốt của trụ Internal và External.</summary>
    public required IReadOnlyList<DossierObservationDto> Observations { get; init; }

    /// <summary>Điều kiện cá nhân A3, S1, S2 (FR-OBS-09, BR-39).</summary>
    public required IReadOnlyList<IndividualEligibilityDto> IndividualEligibility { get; init; }

    public required bool IsIndustryMasked { get; init; }

    /// <summary><c>null</c> khi <see cref="IsIndustryMasked"/> — xem phần ghi chú của lớp.</summary>
    public required DossierIndustryDto? Industry { get; init; }
}

/// <summary>Tỉ lệ use case của hồ sơ minh chứng, tính theo BR-33.</summary>
public sealed record DossierUseCaseSummaryDto(
    int RegisteredCount,
    int CompletedCount,
    decimal? CompletionRate,
    int MediumCompletedCount,
    int ClaimedButNotVerifiedCount);

/// <summary>Một quan sát trong hồ sơ minh chứng.</summary>
public sealed record DossierObservationDto(
    string ClaimCode,
    string Title,
    string Source,
    string Origin,
    string Status,
    int? StudentId,
    decimal? Value,
    string? Level,
    string? Note);

/// <summary>
/// Phần Industry của hồ sơ minh chứng — timeline commit, tỉ lệ commit thật, kết quả AI.
/// </summary>
/// <remarks>
/// Ba field giữa là <c>null</c> tới khi module ANL và AI hiện thực; chúng có mặt ngay từ bây giờ
/// để hợp đồng API không phải đổi khi hai module đó lên (<c>docs/api/obs.md</c>).
/// </remarks>
public sealed record DossierIndustryDto(
    IReadOnlyList<DossierObservationDto> Observations,
    IReadOnlyList<DossierCommitWeekDto>? CommitTimeline,
    IReadOnlyList<DossierCommitShareDto>? CommitShares,
    IReadOnlyList<DossierAiFindingDto>? AiFindings,
    string? UnavailableReason);

/// <summary>
/// Số commit của một tuần — nguồn của biểu đồ timeline (FR-ANL-03); <c>WeekStart</c> là thứ Hai của
/// tuần đó.
/// </summary>
public sealed record DossierCommitWeekDto(int IsoWeek, DateOnly WeekStart, int CommitCount);

/// <summary>Tỉ lệ đóng góp KHAI so với tỉ lệ commit THẬT — nuôi nhận định <c>C4</c>.</summary>
public sealed record DossierCommitShareDto(
    int StudentId,
    decimal DeclaredSharePercent,
    decimal? CommitSharePercent,
    decimal? DeltaPercent);

/// <summary>Một phát hiện của AI (FR-AI-02).</summary>
public sealed record DossierAiFindingDto(string CheckKey, string Severity, string Summary);

// ── FR-OBS-09 · Điều kiện cá nhân ────────────────────────────────────────────────

/// <summary>
/// Ba điều kiện cá nhân của một sinh viên: <c>A3</c> (không phần OGA nào dưới sàn), <c>S1</c>
/// (OGA hiện tại ≥ 5), <c>S2</c> (dự ≥ 80% buổi họp với GVHD) — FR-OBS-09, BR-39.
/// </summary>
/// <param name="ReasonCodes">
/// Mã lý do khi không đạt, để giao diện và thông báo dùng chung một bộ từ (BR-39).
/// </param>
public sealed record IndividualEligibilityDto(
    int StudentId,
    string StudentName,
    string? StudentCode,
    bool? MeetsOgaPartFloor,
    decimal? CurrentOga,
    bool? MeetsOgaAverage,
    decimal? SupervisorMeetingRate,
    bool? MeetsMeetingAttendance,
    bool IsEligible,
    IReadOnlyList<string> ReasonCodes);

/// <summary>Kết quả một lần chạy job xét điều kiện cá nhân (FR-OBS-09).</summary>
public sealed record EligibilityRunResultDto(
    int TeamsExamined,
    int StudentsExamined,
    int ObservationsWritten,
    int WarningsRaised);
