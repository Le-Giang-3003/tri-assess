namespace TriAssess.Application.Registration.Common;

// Hình dạng ĐẦU RA của module REG — api doc §4.3. Chúng sống ở `Common/` vì mỗi DTO được dùng
// bởi nhiều thao tác: một phiên bản phiếu trả về giống nhau ở list, create, submit, approve và
// baseline (CLAUDE.md §2.1). Entity KHÔNG BAO GIỜ ra response (CLAUDE.md §2.3).

/// <summary>Một phiên bản phiếu đăng ký, dạng rút gọn cho danh sách — api doc §4.3.</summary>
public sealed record RegistrationVersionDto
{
    public required int Id { get; init; }
    public required int TeamId { get; init; }

    /// <summary><c>1.0</c>, <c>1.1</c>, …</summary>
    public required string VersionLabel { get; init; }

    /// <summary>Thứ tự trong chuỗi phiên bản; v1.0 là 1.</summary>
    public required int Sequence { get; init; }

    /// <summary><c>Draft</c> · <c>Submitted</c> · <c>Approved</c> · <c>Baseline</c>.</summary>
    public required string Status { get; init; }

    /// <summary><c>null</c> tới khi leader gửi (FR-REG-03).</summary>
    public required string? FileName { get; init; }

    /// <summary>SHA-256 của file đã gửi (NFR-12). <c>null</c> khi chưa gửi.</summary>
    public required string? Sha256 { get; init; }

    public required DateTime? SubmittedAt { get; init; }
    public required int? ApprovedByLecturerId { get; init; }
    public required DateTime? ApprovedAt { get; init; }

    /// <summary>Nhận xét của GVHD khi trả lại (FR-REG-04). Nhóm đọc field này để biết phải sửa gì.</summary>
    public required string? ReturnComment { get; init; }

    public required DateTime? BaselineAt { get; init; }

    /// <summary>Số tính năng khai trong phiên bản này.</summary>
    public required int FeatureCount { get; init; }

    /// <summary>Số dòng Record of Changes.</summary>
    public required int ChangeCount { get; init; }

    /// <summary>
    /// <c>true</c> = leader còn sửa được. Frontend dùng field này để bật/tắt form thay vì đoán
    /// theo <see cref="Status"/>, vì v1.0 ở <c>Approved</c> và bản bị trả lại ở <c>Draft</c> đều
    /// là trường hợp dễ đoán sai (BR-25).
    /// </summary>
    public required bool IsEditable { get; init; }

    public required DateTime CreatedAt { get; init; }
}

/// <summary>Một phiên bản phiếu kèm tính năng và Record of Changes — api doc §4.3.</summary>
public sealed record RegistrationVersionDetailDto
{
    public required RegistrationVersionDto Version { get; init; }

    public required IReadOnlyList<RegisteredFeatureDto> Features { get; init; }

    public required IReadOnlyList<RegistrationFormChangeDto> Changes { get; init; }
}

/// <summary>Một tính năng trong một phiên bản phiếu — api doc §4.3, FR-REG-02.</summary>
public sealed record RegisteredFeatureDto
{
    public required int Id { get; init; }

    /// <summary>Ví dụ <c>FR-07</c>.</summary>
    public required string Code { get; init; }

    public required string Title { get; init; }
    public required string ActorName { get; init; }

    /// <summary><c>Must</c> · <c>Should</c> · <c>Nice</c>.</summary>
    public required string Priority { get; init; }

    public required bool IsOutOfScope { get; init; }
}

/// <summary>Một dòng Record of Changes — api doc §4.3, FR-REG-02.</summary>
public sealed record RegistrationFormChangeDto
{
    public required int Id { get; init; }
    public required int Sequence { get; init; }

    /// <summary><c>Added</c> · <c>Modified</c> · <c>Deleted</c>.</summary>
    public required string ChangeType { get; init; }

    public required string Description { get; init; }

    /// <summary>Mục cần xử lý của Review 1 đã gây ra thay đổi; <c>null</c> khi căn cứ là chữ.</summary>
    public required int? ReasonActionItemId { get; init; }

    public required string? Reference { get; init; }
}

/// <summary>Một use case trong sổ use case của nhóm — api doc §4.3, FR-REG-06.</summary>
public sealed record UseCaseDto
{
    public required int Id { get; init; }
    public required int TeamId { get; init; }

    /// <summary>Ví dụ <c>UC-12</c>.</summary>
    public required string Code { get; init; }

    public required string Name { get; init; }

    /// <summary><c>null</c> = nhóm chưa gắn tính năng.</summary>
    public required int? FeatureId { get; init; }

    /// <summary>Mã tính năng, để frontend không phải tra thêm một lần.</summary>
    public required string? FeatureCode { get; init; }

    public required bool RegisteredInReport3 { get; init; }
    public required int TransactionCount { get; init; }

    /// <summary>Nguồn <b>Internal</b>: <c>NotStarted</c> · <c>InProgress</c> · <c>Completed</c> · <c>Dropped</c>.</summary>
    public required string TeamStatus { get; init; }

    public required string? ChangeNote { get; init; }

    /// <summary><c>null</c> = GVHD chưa xác nhận, hoặc xác nhận đã bị xoá vì trạng thái đổi (FR-REG-07).</summary>
    public required DateTime? SupervisorConfirmedAt { get; init; }

    /// <summary>Nguồn <b>External</b>: <c>NotDemoed</c> · <c>Passed</c> · <c>Failed</c>.</summary>
    public required string DemoResult { get; init; }

    public required bool? DemoTransactionsVerified { get; init; }

    /// <summary>Nguồn <b>Industry</b>: <c>Unknown</c> · <c>Found</c> · <c>NotFound</c>.</summary>
    public required string AiCodeEvidence { get; init; }

    /// <summary>
    /// Kết luận của BR-33 — hoàn thành CHỈ KHI demo đạt. Trả sẵn để frontend và báo cáo không tự
    /// suy ra, vì suy ra ở mỗi chỗ một kiểu là đúng thứ BR-33 được viết ra để tránh.
    /// </summary>
    public required bool IsCompleted { get; init; }

    /// <summary>Nhóm khai hoàn thành nhưng demo chưa xác nhận (BR-33).</summary>
    public required bool IsClaimedButNotVerified { get; init; }

    /// <summary>Nhóm khai hoàn thành nhưng demo thấy KHÔNG chạy (BR-33).</summary>
    public required bool IsContradictedByDemo { get; init; }

    /// <summary>Số workflow đã chốt bao phủ use case này.</summary>
    public required int WorkflowCount { get; init; }
}

/// <summary>Một demo workflow — api doc §4.3, FR-REG-08.</summary>
public sealed record DemoWorkflowDto
{
    public required int Id { get; init; }
    public required int TeamId { get; init; }

    /// <summary><c>WF01</c> …</summary>
    public required string Code { get; init; }

    public required string Title { get; init; }
    public required string Actors { get; init; }
    public required string? Preconditions { get; init; }
    public required string ExpectedResult { get; init; }
    public required bool HasExceptionBranch { get; init; }
    public required int DurationMinutes { get; init; }
    public required int? PresenterStudentId { get; init; }
    public required int SortOrder { get; init; }

    /// <summary><c>null</c> = chưa chốt (FR-REG-09).</summary>
    public required DateTime? FrozenAt { get; init; }

    /// <summary><c>NotDemoed</c> · <c>Passed</c> · <c>Failed</c>.</summary>
    public required string DemoResult { get; init; }

    public required string? DemoNote { get; init; }

    /// <summary>Use case mà workflow này bao phủ.</summary>
    public required IReadOnlyList<WorkflowUseCaseDto> UseCases { get; init; }
}

/// <summary>Một use case được một workflow bao phủ — api doc §4.3.</summary>
public sealed record WorkflowUseCaseDto
{
    public required int Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
}

/// <summary>
/// Danh sách demo workflow của một nhóm, kèm TRẠNG THÁI CHỐT và lý do chưa chốt được — api doc
/// §4.3, FR-REG-08 và FR-REG-09.
/// </summary>
/// <remarks>
/// Hai phần đi cùng nhau vì BR-26 là luật về CẢ TẬP, không về từng workflow: màn hình của leader
/// phải thấy ngay "còn thiếu một workflow và chưa có nhánh ngoại lệ nào" thay vì chờ nhận lỗi
/// lúc GVHD bấm chốt.
/// </remarks>
public sealed record DemoWorkflowSetDto
{
    public required int TeamId { get; init; }

    public required IReadOnlyList<DemoWorkflowDto> Workflows { get; init; }

    /// <summary><c>null</c> = danh sách chưa chốt.</summary>
    public required DateTime? FrozenAt { get; init; }

    /// <summary>Số workflow tối thiểu khi chốt (BR-26).</summary>
    public required int MinWorkflows { get; init; }

    /// <summary>Số workflow tối đa khi chốt (BR-26).</summary>
    public required int MaxWorkflows { get; init; }

    /// <summary>
    /// Những điều kiện của BR-26 còn thiếu. Rỗng nghĩa là chốt được ngay. Cùng ý tưởng với
    /// <c>blockers</c> của FR-ACD-08: liệt kê thứ còn thiếu, không chỉ nói "không được".
    /// </summary>
    public required IReadOnlyList<string> FreezeBlockers { get; init; }

    /// <summary>
    /// Main actor của baseline mà chưa workflow nào có. BR-26 nói CẢNH BÁO, không chặn — nên nó
    /// nằm riêng ở đây chứ không nằm trong <see cref="FreezeBlockers"/>.
    /// </summary>
    public required IReadOnlyList<string> UncoveredActors { get; init; }
}

/// <summary>
/// Ma trận truy vết của một nhóm: tính năng baseline → use case → workflow → kết quả demo —
/// api doc §4.3, FR-REG-10.
/// </summary>
public sealed record TraceabilityMatrixDto
{
    public required int TeamId { get; init; }
    public required string ProjectCode { get; init; }

    /// <summary><c>null</c> = nhóm chưa chốt baseline, nên ma trận dựng trên bản mới nhất.</summary>
    public required string? BaselineVersionLabel { get; init; }

    /// <summary>
    /// Phiên bản phiếu mà ma trận này dựa vào. Khi chưa có baseline thì đây là bản mới nhất, và
    /// <see cref="BaselineVersionLabel"/> là <c>null</c> — ma trận vẫn dùng được để nhóm tự soi,
    /// chỉ không phải căn cứ chính thức.
    /// </summary>
    public required string? SourceVersionLabel { get; init; }

    public required DateTime GeneratedAt { get; init; }

    public required IReadOnlyList<TraceabilityFeatureDto> Features { get; init; }

    /// <summary>
    /// Use case CHƯA gắn vào tính năng nào. Nêu riêng vì chúng là lỗ hổng của chuỗi truy vết: có
    /// thứ nhóm đang làm mà không ai biết nó thuộc lời hứa nào.
    /// </summary>
    public required IReadOnlyList<TraceabilityUseCaseDto> UnlinkedUseCases { get; init; }

    public required TraceabilitySummaryDto Summary { get; init; }
}

/// <summary>Một tính năng trong ma trận truy vết — FR-REG-10.</summary>
public sealed record TraceabilityFeatureDto
{
    public required int FeatureId { get; init; }
    public required string Code { get; init; }
    public required string Title { get; init; }
    public required string ActorName { get; init; }
    public required string Priority { get; init; }
    public required bool IsOutOfScope { get; init; }

    public required IReadOnlyList<TraceabilityUseCaseDto> UseCases { get; init; }

    /// <summary>
    /// Có ít nhất một use case HOÀN THÀNH (BR-33: demo đạt). Đây chính là cột mà FR-REG-10 yêu
    /// cầu: tính năng baseline <b>chưa có use case hoàn thành</b>.
    /// </summary>
    public required bool HasCompletedUseCase { get; init; }
}

/// <summary>Một use case trong ma trận truy vết — FR-REG-10.</summary>
public sealed record TraceabilityUseCaseDto
{
    public required int UseCaseId { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required string TeamStatus { get; init; }
    public required string DemoResult { get; init; }
    public required string AiCodeEvidence { get; init; }
    public required bool IsCompleted { get; init; }
    public required bool IsClaimedButNotVerified { get; init; }
    public required bool IsContradictedByDemo { get; init; }
    public required DateTime? SupervisorConfirmedAt { get; init; }

    public required IReadOnlyList<TraceabilityWorkflowDto> Workflows { get; init; }
}

/// <summary>Một workflow trong ma trận truy vết — FR-REG-10.</summary>
public sealed record TraceabilityWorkflowDto
{
    public required int WorkflowId { get; init; }
    public required string Code { get; init; }
    public required string Title { get; init; }
    public required string DemoResult { get; init; }
    public required DateTime? FrozenAt { get; init; }
}

/// <summary>Phần tổng hợp của ma trận truy vết — FR-REG-10.</summary>
public sealed record TraceabilitySummaryDto
{
    public required int FeatureCount { get; init; }

    /// <summary>Tính năng KHÔNG bị khai ngoài phạm vi — mẫu số của mọi con số dưới đây.</summary>
    public required int InScopeFeatureCount { get; init; }

    /// <summary>Tính năng trong phạm vi mà chưa có use case nào.</summary>
    public required int FeaturesWithoutUseCase { get; init; }

    /// <summary>Tính năng trong phạm vi mà chưa có use case HOÀN THÀNH (FR-REG-10).</summary>
    public required int FeaturesWithoutCompletedUseCase { get; init; }

    public required int UseCaseCount { get; init; }
    public required int CompletedUseCaseCount { get; init; }

    /// <summary>Nhóm khai hoàn thành nhưng demo chưa xác nhận (BR-33).</summary>
    public required int ClaimedButNotVerifiedCount { get; init; }

    public required int WorkflowCount { get; init; }
    public required int FrozenWorkflowCount { get; init; }
}
