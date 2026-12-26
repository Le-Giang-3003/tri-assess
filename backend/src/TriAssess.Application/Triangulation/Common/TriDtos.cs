using TriAssess.Application.Frameworks.Common;

namespace TriAssess.Application.Triangulation.Common;

/// <summary>
/// MỘT Ô của ma trận truy vết: một nhận định × một nguồn — <c>docs/api/tri.md</c>, FR-TRI-03.
/// </summary>
/// <remarks>
/// Ô là đơn vị mà NFR-14 đặt yêu cầu <i>"mở minh chứng trong tối đa ba lần bấm"</i>, nên nó mang
/// sẵn mọi thứ cần để mở: giá trị, ai ghi, lúc nào, và tham chiếu minh chứng. Bắt client gọi thêm
/// một endpoint cho mỗi ô sẽ làm một ma trận 25 nhận định × 3 nguồn thành 75 request.
/// </remarks>
public sealed class TriangulationCellDto
{
    /// <summary><c>Internal</c> · <c>External</c> · <c>Industry</c>.</summary>
    public string Source { get; init; } = null!;

    /// <summary><c>Manual</c> · <c>Derived</c>.</summary>
    public string? Origin { get; init; }

    /// <summary>
    /// <c>Declared</c> · <c>Confirmed</c> · <c>Recorded</c> · <c>Unavailable</c>; <c>null</c> khi
    /// chưa ai ghi và cũng chưa có công cụ nào chạy.
    /// </summary>
    public string? Status { get; init; }

    /// <summary>Giá trị trên thang chung; <c>null</c> ở <c>Unavailable</c>.</summary>
    public decimal? Value { get; init; }

    /// <summary>Mức, chỉ với nhận định <c>Level</c>.</summary>
    public string? Level { get; init; }

    public bool? YesNo { get; init; }

    public decimal? Number { get; init; }

    /// <summary>CHỈ trụ <c>External</c>: giá trị tại lúc khoá đánh giá — dữ liệu RQ2.</summary>
    public decimal? InitialValue { get; init; }

    public string? Note { get; init; }

    /// <summary>JSON: file, dòng, mục tài liệu, commit mà người ghi dựa vào (NFR-14).</summary>
    public string? EvidenceRefs { get; init; }

    public int? RecordedByUserId { get; init; }

    public DateTime? RecordedAt { get; init; }

    /// <summary>Lần chạy AI đã sinh ô này; <c>null</c> với ô không phải của AI.</summary>
    public int? AiRunId { get; init; }

    /// <summary>Snapshot Analytics đã sinh ô này.</summary>
    public int? SnapshotId { get; init; }

    /// <summary>
    /// Nguồn gốc của giá trị (NFR-14); <c>null</c> khi ô bị che hoặc chưa ai ghi.
    /// </summary>
    public CellProvenanceDto? Provenance { get; init; }

    /// <summary>
    /// <c>true</c> khi ô bị CHE — trụ Industry vì lượt chưa khoá đánh giá (BR-31), trụ Internal vì
    /// người đọc là PM không phụ trách nhóm (SCR-35). Mọi field giá trị là <c>null</c>.
    /// </summary>
    /// <remarks>
    /// Trả ô bị che ra thay vì bỏ hẳn khỏi danh sách: hội đồng phải thấy rằng có một trụ Industry
    /// và nó sẽ hiện sau khi khoá. Bỏ hẳn sẽ làm họ tưởng nhận định chỉ có hai nguồn.
    /// </remarks>
    public bool Masked { get; init; }
}

/// <summary>Ai hoặc cái gì đã sinh ra giá trị của một ô — NFR-14, <c>docs/api/tri.md</c>.</summary>
public sealed class CellProvenanceDto
{
    /// <summary>Người ghi; <c>null</c> với ô dẫn xuất.</summary>
    public string? RecordedByName { get; init; }

    /// <summary>Khoá phép đo hoặc phép kiểm của khung; <c>null</c> với ô ghi tay.</summary>
    public string? CheckKey { get; init; }

    public string? AiRationale { get; init; }

    /// <summary>File, dòng, mục tài liệu hoặc commit mà AI dựa vào; rỗng với ô không phải của AI.</summary>
    public IReadOnlyList<string> AiEvidenceLocations { get; init; } = [];

    /// <summary>Commit mà số đo của snapshot được tính tại đó.</summary>
    public string? CommitSha { get; init; }
}

/// <summary>
/// MỘT DÒNG của ma trận truy vết: một nhận định (× một sinh viên nếu là nhận định cá nhân) cùng
/// các ô nguồn và kết quả đã gộp — <c>docs/api/tri.md</c>, FR-TRI-02, FR-TRI-03.
/// </summary>
public sealed class TriangulationRowDto
{
    public int ClaimDefinitionId { get; init; }

    public string ClaimCode { get; init; } = null!;

    public string Title { get; init; } = null!;

    /// <summary><c>Condition</c> · <c>Criterion</c>.</summary>
    public string Category { get; init; } = null!;

    /// <summary><c>Level</c> · <c>YesNo</c> · <c>Number</c>.</summary>
    public string ValueType { get; init; } = null!;

    /// <summary><c>Team</c> · <c>Individual</c> — nhận định được chấm ở cấp nào.</summary>
    public string Scope { get; init; } = null!;

    /// <summary>Mức trần của nhận định áp lên nhóm hay lên sinh viên (BR-35).</summary>
    public string ConsequenceScope { get; init; } = null!;

    public string? Comparator { get; init; }

    public decimal? Threshold { get; init; }

    public decimal Tolerance { get; init; }

    public bool IsCritical { get; init; }

    /// <summary>Trụ BẮT BUỘC phải có giá trị (FR-TRI-02 bước 2).</summary>
    public IReadOnlyList<string> RequiredSources { get; init; } = [];

    /// <summary><c>Students.UserId</c>; <c>null</c> = dòng của cả nhóm.</summary>
    public int? StudentId { get; init; }

    public string? StudentName { get; init; }

    /// <summary>Kết quả đã gộp; <c>null</c> khi chưa tính lần nào.</summary>
    public ClaimResultDto? Result { get; init; }

    /// <summary>Một ô cho mỗi trụ mà khung khai cho nhận định này.</summary>
    public IReadOnlyList<TriangulationCellDto> Cells { get; init; } = [];
}

/// <summary>Kết quả đã gộp của một nhận định — <c>docs/api/tri.md</c>, FR-TRI-02.</summary>
public sealed class ClaimResultDto
{
    public int Id { get; init; }

    public int ClaimDefinitionId { get; init; }

    public string ClaimCode { get; init; } = null!;

    public int? StudentId { get; init; }

    /// <summary>
    /// <c>Pending</c> · <c>SingleSource</c> · <c>Consistent</c> · <c>Conflict</c> ·
    /// <c>Resolved</c>.
    /// </summary>
    public string Status { get; init; } = null!;

    public int SourceCount { get; init; }

    public decimal? Spread { get; init; }

    public decimal? FinalValue { get; init; }

    /// <summary>Trụ đã cho giá trị cuối (BR-33), hoặc <c>Council</c> khi hội đồng chốt.</summary>
    public string? FinalValueSource { get; init; }

    /// <summary><c>Met</c> · <c>NeedsRevision</c> · <c>NotMet</c>.</summary>
    public string? Verdict { get; init; }

    /// <summary>Mức trần mà nhận định này áp (FR-TRI-05).</summary>
    public string? Ceiling { get; init; }

    /// <summary>Nhãn <i>thiếu bằng chứng</i> của BR-34 — khác với "chưa ai ghi".</summary>
    public bool InsufficientEvidence { get; init; }

    public string? ResolutionNote { get; init; }

    public int? ResolvedByLecturerId { get; init; }

    public DateTime? ResolvedAt { get; init; }

    /// <summary>Phiên bản thuật toán đã tính (FR-TRI-02).</summary>
    public string AlgorithmVersion { get; init; } = null!;

    public DateTime ComputedAt { get; init; }

    /// <summary>Gửi lại qua <c>If-Match</c> khi chốt xung đột.</summary>
    public int RowVersion { get; init; }
}

/// <summary>
/// Ma trận truy vết của một lượt review — <c>docs/api/tri.md</c>, FR-TRI-03.
/// </summary>
public sealed class TriangulationMatrixDto
{
    public int ReviewSessionId { get; init; }

    public int TeamId { get; init; }

    public string TeamCode { get; init; } = null!;

    public int RoundId { get; init; }

    public string RoundName { get; init; } = null!;

    /// <summary><c>None</c> · <c>ClaimCeiling</c> · <c>ScoreMatrix</c>.</summary>
    public string OutcomeMode { get; init; } = null!;

    public DateTime? JudgmentLockedAt { get; init; }

    /// <summary><c>true</c> khi cột Industry bị che với người gọi (BR-31).</summary>
    public bool IndustryMasked { get; init; }

    /// <summary><c>true</c> khi cột Internal bị che với người gọi: PM không phụ trách nhóm (SCR-35).</summary>
    public bool InternalMasked { get; init; }

    /// <summary>Phiên bản thuật toán của lần tính gần nhất.</summary>
    public string AlgorithmVersion { get; init; } = null!;

    /// <summary>Số ô đang xung đột — giao diện tô sáng chúng (FR-TRI-03).</summary>
    public int ConflictCount { get; init; }

    public int PendingCount { get; init; }

    public IReadOnlyList<TriangulationRowDto> Rows { get; init; } = [];
}

/// <summary>
/// Kết luận GỢI Ý của nhóm và của từng sinh viên — <c>docs/api/tri.md</c>, FR-TRI-05.
/// </summary>
public sealed class SuggestedOutcomeDto
{
    public int ReviewSessionId { get; init; }

    public int TeamId { get; init; }

    public int RoundId { get; init; }

    /// <summary>
    /// Mức trần thấp nhất của các nhận định cấp nhóm; <c>null</c> = không nhận định nào hạ kết
    /// luận, tức gợi ý là <c>Pass</c>.
    /// </summary>
    public string? TeamOutcome { get; init; }

    /// <summary>Nhận định gây ra <see cref="TeamOutcome"/>.</summary>
    public IReadOnlyList<string> TeamReasonClaimCodes { get; init; } = [];

    public IReadOnlyList<StudentSuggestedOutcomeDto> Students { get; init; } = [];

    /// <summary>
    /// Nhận định BẮT BUỘC còn <c>Pending</c> hoặc <c>Conflict</c> — chặn gửi duyệt ở mốc ràng buộc
    /// (BR-32), chỉ cảnh báo ở Review 1 và Review 2.
    /// </summary>
    public IReadOnlyList<string> UnsettledMandatoryClaimCodes { get; init; } = [];

    /// <summary>
    /// <c>true</c> ở mốc ràng buộc: còn nhận định chưa chốt thì KHÔNG gửi duyệt được. <c>false</c>
    /// ở Review 1 và Review 2: chỉ là cảnh báo để hội đồng xác nhận (FR-TRI-04).
    /// </summary>
    public bool UnsettledBlocksApproval { get; init; }
}

/// <summary>Kết luận gợi ý của MỘT sinh viên — đã áp BR-35.</summary>
public sealed class StudentSuggestedOutcomeDto
{
    public int StudentId { get; init; }

    public string FullName { get; init; } = null!;

    public string? StudentCode { get; init; }

    /// <summary>Cái XẤU HƠN giữa kết luận nhóm và mức trần riêng của sinh viên (BR-35).</summary>
    public string? Outcome { get; init; }

    public IReadOnlyList<string> ReasonClaimCodes { get; init; } = [];
}

/// <summary>Quyết định của một mốc — <c>docs/api/tri.md</c>, FR-TRI-06…09.</summary>
public sealed class DecisionDto
{
    public int Id { get; init; }

    public int TeamId { get; init; }

    public int RoundId { get; init; }

    public int FrameworkId { get; init; }

    public int FrameworkVersion { get; init; }

    /// <summary><c>Draft</c> · <c>PendingApproval</c> · <c>Approved</c> · <c>Published</c>.</summary>
    public string Status { get; init; } = null!;

    public string? Minutes { get; init; }

    /// <summary>Hệ thống tính (FR-TRI-05); người KHÔNG sửa được.</summary>
    public string? SuggestedOutcome { get; init; }

    public IReadOnlyList<string> SuggestedOutcomeClaimCodes { get; init; } = [];

    /// <summary>Hội đồng chọn — không tốt hơn gợi ý (BR-28).</summary>
    public string? FinalOutcome { get; init; }

    /// <summary>Kết luận đang CÓ HIỆU LỰC; job FR-TRI-10 hạ nó xuống <c>Redo</c> khi quá hạn sửa.</summary>
    public string? EffectiveOutcome { get; init; }

    public string? OutcomeNote { get; init; }

    public DateTime? RevisionDueAt { get; init; }

    /// <summary><c>Completed</c> · <c>Failed</c>; <c>null</c> khi job chưa chạy.</summary>
    public string? FollowUpResult { get; init; }

    public DateTime? FollowUpAt { get; init; }

    public int PreparedByLecturerId { get; init; }

    public DateTime? SubmittedForApprovalAt { get; init; }

    public DateTime? ApprovedAt { get; init; }

    public int? PublishedByLecturerId { get; init; }

    public DateTime? PublishedAt { get; init; }

    /// <summary><c>true</c> khi công bố muộn hơn hạn của mốc (BR-29).</summary>
    public bool PublishedLate { get; init; }

    public int RowVersion { get; init; }

    public IReadOnlyList<DecisionStudentOutcomeDto> StudentOutcomes { get; init; } = [];

    public IReadOnlyList<DecisionApprovalDto> Approvals { get; init; } = [];

    public IReadOnlyList<ActionItemDto> ActionItems { get; init; } = [];

    /// <summary>
    /// Số thành viên hội đồng của lượt — mẫu số của BR-09 (<c>Approved</c> khi MỌI người ký).
    /// </summary>
    public int CouncilMemberCount { get; init; }
}

/// <summary>Kết luận của một sinh viên trong một quyết định — BR-35.</summary>
public sealed class DecisionStudentOutcomeDto
{
    public int StudentId { get; init; }

    public string FullName { get; init; } = null!;

    public string? StudentCode { get; init; }

    public string? SuggestedOutcome { get; init; }

    public string? FinalOutcome { get; init; }

    public string? EffectiveOutcome { get; init; }

    public string? OutcomeNote { get; init; }

    public IReadOnlyList<string> ReasonClaimCodes { get; init; } = [];

    /// <summary>CHỈ mốc ma trận điểm (FR-TRI-13).</summary>
    public decimal? TotalScore { get; init; }

    public string? ScoreFormulaVersion { get; init; }
}

/// <summary>Chữ ký của một thành viên hội đồng — BR-09.</summary>
public sealed class DecisionApprovalDto
{
    public int LecturerId { get; init; }

    public string FullName { get; init; } = null!;

    /// <summary><c>Chair</c> · <c>Reviewer</c> · <c>Secretary</c> tại lúc ký.</summary>
    public string CouncilRole { get; init; } = null!;

    /// <summary><c>Approved</c> · <c>Rejected</c>.</summary>
    public string Decision { get; init; } = null!;

    public string? Comment { get; init; }

    public DateTime SignedAt { get; init; }
}

/// <summary>Một mục cần xử lý — <c>docs/api/tri.md</c>, FR-TRI-07, 11, 12.</summary>
public sealed class ActionItemDto
{
    public int Id { get; init; }

    public int DecisionId { get; init; }

    public string Code { get; init; } = null!;

    /// <summary><c>Mandatory</c> · <c>Recommended</c> — chỉ <c>Mandatory</c> quyết định BR-30.</summary>
    public string Priority { get; init; } = null!;

    public int? ClaimDefinitionId { get; init; }

    public string? ClaimCode { get; init; }

    public string Title { get; init; } = null!;

    public string? Description { get; init; }

    /// <summary>Hạn THỰC TẾ: hạn riêng của mục, nếu không thì hạn sửa của quyết định.</summary>
    public DateTime? DueAt { get; init; }

    /// <summary><c>Open</c> · <c>Submitted</c> · <c>Verified</c> · <c>Rejected</c>.</summary>
    public string Status { get; init; } = null!;

    public string? Response { get; init; }

    /// <summary>Tài liệu nhóm đính kèm; tải bằng <c>GET /action-items/{id}/response-artifact/file</c>.</summary>
    public int? ResponseArtifactId { get; init; }

    public int? RespondedByUserId { get; init; }

    public DateTime? RespondedAt { get; init; }

    public int? VerifiedByLecturerId { get; init; }

    public DateTime? VerifiedAt { get; init; }

    public string? VerificationNote { get; init; }

    public int SortOrder { get; init; }
}

/// <summary>
/// Ma trận điểm bảo vệ của một lượt — <c>docs/api/tri.md</c>, FR-TRI-13.
/// </summary>
/// <remarks>
/// <see cref="Cells"/> đã được LỌC theo người gọi: trước khi đóng buổi, thành viên hội đồng chỉ
/// thấy điểm của chính mình; Chair thấy cả ma trận (FR-TRI-13). Việc lọc ở phía server, không ở
/// giao diện — một bộ lọc ở giao diện là một bộ lọc client bỏ qua được.
/// </remarks>
public sealed class DefenseScoreMatrixDto
{
    public int ReviewSessionId { get; init; }

    public int TeamId { get; init; }

    public int RoundId { get; init; }

    public DateTime? JudgmentLockedAt { get; init; }

    /// <summary>Vai của người gọi — quyết định họ thấy gì.</summary>
    public string CouncilRole { get; init; } = null!;

    /// <summary><c>true</c> khi người gọi thấy cả ma trận (Chair, hoặc buổi đã đóng).</summary>
    public bool SeesAllScorers { get; init; }

    public IReadOnlyList<ScoreComponentDto> Components { get; init; } = [];

    public IReadOnlyList<DefenseScoreStudentDto> Students { get; init; } = [];

    public IReadOnlyList<DefenseScoreCellDto> Cells { get; init; } = [];

    /// <summary>Số thành viên hội đồng của lượt — mẫu số của lần kiểm "đủ điểm chưa".</summary>
    public int CouncilMemberCount { get; init; }

    /// <summary>Số ô còn thiếu điểm của một thành viên (MSG-TRI-05).</summary>
    public int MissingCellCount { get; init; }
}

/// <summary>Một sinh viên trong ma trận điểm.</summary>
public sealed class DefenseScoreStudentDto
{
    public int StudentId { get; init; }

    public string FullName { get; init; } = null!;

    public string? StudentCode { get; init; }
}

/// <summary>Một ô điểm: một người chấm × một sinh viên × một thành phần.</summary>
public sealed class DefenseScoreCellDto
{
    public int Id { get; init; }

    public int ScoredByUserId { get; init; }

    public string ScoredByName { get; init; } = null!;

    /// <summary><c>null</c> = điểm của cả nhóm.</summary>
    public int? StudentId { get; init; }

    public int ScoreComponentId { get; init; }

    public decimal Score { get; init; }

    public string? Note { get; init; }

    public DateTime ScoredAt { get; init; }

    public int RowVersion { get; init; }
}

/// <summary>
/// Kết quả TỔNG HỢP của ma trận điểm — <c>docs/api/tri.md</c>, FR-TRI-13.
/// </summary>
public sealed class DefenseScoreAggregateDto
{
    public int ReviewSessionId { get; init; }

    public int TeamId { get; init; }

    /// <summary>Ngưỡng đạt của khung; <c>null</c> khi khung chưa khai (⚠ Report 3 §5.4 #3).</summary>
    public decimal? PassScoreThreshold { get; init; }

    /// <summary>Phiên bản công thức tổng hợp (FR-TRI-13).</summary>
    public string ScoreFormulaVersion { get; init; } = null!;

    public int CouncilMemberCount { get; init; }

    public int MissingCellCount { get; init; }

    public IReadOnlyList<DefenseScoreAggregateStudentDto> Students { get; init; } = [];
}

/// <summary>Điểm tổng hợp của MỘT sinh viên.</summary>
public sealed class DefenseScoreAggregateStudentDto
{
    public int StudentId { get; init; }

    public string FullName { get; init; } = null!;

    public string? StudentCode { get; init; }

    /// <summary>Tổng có trọng số trên các thành phần ĐÃ có điểm; <c>null</c> khi chưa ai chấm.</summary>
    public decimal? TotalScore { get; init; }

    /// <summary><c>Pass</c> · <c>RetakeDefense2</c>; <c>null</c> khi chưa kết luận được.</summary>
    public string? FinalResult { get; init; }

    /// <summary>Thành phần đang dưới điểm sàn — lý do không đạt dù tổng cao.</summary>
    public IReadOnlyList<string> ComponentsBelowFloor { get; init; } = [];

    public IReadOnlyList<DefenseScoreComponentAverageDto> Components { get; init; } = [];
}

/// <summary>Trung bình của một ô (sinh viên × thành phần) trên các thành viên đã chấm.</summary>
public sealed class DefenseScoreComponentAverageDto
{
    public int ScoreComponentId { get; init; }

    public string Code { get; init; } = null!;

    public decimal WeightPercent { get; init; }

    public decimal? PassFloor { get; init; }

    public decimal? AverageScore { get; init; }

    public decimal? MinScore { get; init; }

    public decimal? MaxScore { get; init; }

    /// <summary>Số thành viên hội đồng đã chấm ô này — mẫu số của trung bình.</summary>
    public int ScorerCount { get; init; }
}

/// <summary>
/// Một hạng mục mang sang Council 2 — <c>docs/api/tri.md</c>, FR-TRI-14.
/// </summary>
public sealed class CarryOverDto
{
    public int Id { get; init; }

    public int TargetRoundId { get; init; }

    public int TeamId { get; init; }

    public string TeamCode { get; init; } = null!;

    /// <summary><c>null</c> = hạng mục của cả nhóm.</summary>
    public int? StudentId { get; init; }

    public string? StudentName { get; init; }

    /// <summary><c>Claim</c> · <c>ScoreComponent</c>.</summary>
    public string ItemKind { get; init; } = null!;

    /// <summary>Mã nhận định hoặc mã thành phần điểm.</summary>
    public string ItemCode { get; init; } = null!;

    public string Reason { get; init; } = null!;

    /// <summary><c>Pending</c> · <c>Scheduled</c> · <c>Resolved</c> · <c>Failed</c>.</summary>
    public string Status { get; init; } = null!;

    public int SourceDecisionId { get; init; }

    public int SourceRoundId { get; init; }

    /// <summary>
    /// Khung mà Council 2 đọc tiêu chí từ — của QUYẾT ĐỊNH NGUỒN, vì Council 2 không có tiêu chí
    /// riêng (FR-TRI-14).
    /// </summary>
    public int SourceFrameworkId { get; init; }

    public int SourceFrameworkVersion { get; init; }

    public int? ResolvedByDecisionId { get; init; }

    public int CreatedByUserId { get; init; }

    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Một ứng viên CHƯA chuyển sang Council 2 — <c>docs/api/tri.md</c>, FR-TRI-14.
/// </summary>
/// <remarks>
/// Tách khỏi <see cref="CarryOverDto"/> vì đây là thứ CHƯA tồn tại: nó là kết quả của một phép
/// quét trên các quyết định đã công bố, không phải một dòng trong bảng. Gộp hai thứ vào một DTO
/// sẽ cần một cột <c>Id</c> rỗng, và một <c>Id</c> rỗng là thứ client sẽ gửi lại.
/// </remarks>
public sealed class CarryOverCandidateDto
{
    public int TeamId { get; init; }

    public string TeamCode { get; init; } = null!;

    public int? StudentId { get; init; }

    public string? StudentName { get; init; }

    public string ItemKind { get; init; } = null!;

    public string ItemCode { get; init; } = null!;

    /// <summary>
    /// <c>EligibilityRetake</c> · <c>DefenseRetake</c> · <c>FailedRevisionFollowUp</c> — bộ lọc
    /// của PM (FR-TRI-14).
    /// </summary>
    public string Reason { get; init; } = null!;

    public int SourceDecisionId { get; init; }

    public int SourceRoundId { get; init; }

    public string SourceRoundName { get; init; } = null!;

    /// <summary><c>true</c> khi hạng mục này đã được chuyển sang mốc đích.</summary>
    public bool AlreadyTransferred { get; init; }
}
