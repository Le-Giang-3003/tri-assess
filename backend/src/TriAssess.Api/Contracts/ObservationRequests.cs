using TriAssess.Application.Observations.Common;

namespace TriAssess.Api.Contracts;

/// <summary>
/// Body của hai endpoint ghi đánh giá ghi tay — <c>PUT …/internal-judgments</c> (FR-OBS-01) và
/// <c>PUT /review-sessions/{id}/external-judgments</c> (FR-OBS-04).
/// </summary>
/// <remarks>
/// <para>
/// Record ở đây chỉ mô tả JSON; mọi quy tắc nghiệp vụ nằm ở validator và handler của tầng
/// Application. Chúng tồn tại riêng với command để client không gửi được field mà nó không có
/// quyền đặt — <c>roundId</c>, <c>teamId</c> và <c>reviewSessionId</c> luôn lấy từ ĐƯỜNG DẪN,
/// không từ body (CLAUDE.md §2.3).
/// </para>
/// <para>
/// Danh sách để <c>null</c> được và được hiểu là RỖNG: biểu mẫu ghi nhận có nhiều phần, và
/// frontend gửi phần nào người dùng vừa sửa. Bắt buộc gửi cả danh sách rỗng chỉ tạo boilerplate
/// mà không chặn lỗi nào.
/// </para>
/// </remarks>
public sealed record ReplaceJudgmentsRequest(IReadOnlyList<ManualJudgmentInput>? Claims);

/// <summary>Body của <c>PUT /rounds/{roundId}/teams/{teamId}/contributions</c> (FR-OBS-02).</summary>
public sealed record ReplaceContributionsRequest(IReadOnlyList<ContributionInput>? Rows);

/// <summary>Body của <c>PUT /teams/{teamId}/oga-scores</c> (FR-OBS-03).</summary>
public sealed record ReplaceOgaScoresRequest(IReadOnlyList<OgaScoreInput>? Scores);

/// <summary>Body của <c>PUT /review-sessions/{id}/demo-results</c> (FR-OBS-05).</summary>
/// <param name="DemoBuildSha">
/// SHA mà bản demo hiển thị. Bỏ trống thì giá trị cũ được giữ — hội đồng ghi nó một lần đầu buổi,
/// rồi còn gửi kết quả từng workflow nhiều lần sau đó.
/// </param>
/// <param name="Workflows">Kết quả demo theo workflow.</param>
/// <param name="UseCases">Kết quả demo theo use case.</param>
public sealed record ReplaceDemoResultsRequest(
    string? DemoBuildSha,
    IReadOnlyList<WorkflowDemoInput>? Workflows,
    IReadOnlyList<UseCaseDemoInput>? UseCases);

/// <summary>
/// Body của <c>POST</c> và <c>PATCH</c> trên <c>/review-sessions/{id}/demo-issues</c> (FR-OBS-06).
/// </summary>
public sealed record DemoIssueRequest(
    string? Severity,
    string? Title,
    string? StepsToReproduce,
    string? ScreenshotStorageKey,
    int? WorkflowId);

/// <summary>Body của <c>PUT /review-sessions/{id}/attendance</c> (FR-OBS-07).</summary>
public sealed record ReplaceAttendanceRequest(IReadOnlyList<AttendanceInput>? Rows);

/// <summary>
/// Body của <c>POST /review-sessions/{id}/minutes</c> và <c>PATCH /minutes/{id}</c> (FR-OBS-11).
/// </summary>
/// <remarks>
/// <c>rowVersion</c> KHÔNG ở đây: nó đến từ header <c>If-Match</c>, vì nó là điều kiện của request
/// chứ không phải dữ liệu của tài nguyên (<c>docs/api/README.md</c>).
/// </remarks>
public sealed record MinuteEntryRequest(string? Content);
