using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Registration;
using TriAssess.Domain.Scheduling;
using TriAssess.Domain.SystemConfig;
using TriAssess.Domain.Triangulation;

namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Cửa duy nhất để Application nói chuyện với database. Handler nhận interface này,
/// không nhận <c>ApplicationDbContext</c> — nhờ vậy Application không biết EF provider nào
/// đang chạy, và test thay được bằng SQLite in-memory.
/// </summary>
/// <remarks>
/// Không bọc thêm <c>IUserRepository</c> hay specification pattern: với dự án cỡ này chúng là
/// lớp vỏ rỗng, và interface này đã đủ để test (CLAUDE.md §2.4).
/// </remarks>
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<PasswordResetToken> PasswordResetTokens { get; }
    DbSet<Student> Students { get; }
    DbSet<Lecturer> Lecturers { get; }
    DbSet<SystemSetting> SystemSettings { get; }
    DbSet<PrivacyNoticeAcknowledgement> PrivacyNoticeAcknowledgements { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<PrivacyNoticeVersion> PrivacyNoticeVersions { get; }

    /// <summary>File do job xuất sinh ra (FR-USR-06 và các báo cáo về sau).</summary>
    DbSet<GeneratedReport> GeneratedReports { get; }

    /// <summary>Thông báo trong ứng dụng — <c>FR-RPT-04</c>, <c>FR-ANL-04</c>.</summary>
    DbSet<Notification> Notifications { get; }

    // ── ACD — Thiết lập học vụ ────────────────────────────────────────────────
    DbSet<Term> Terms { get; }
    DbSet<ImportBatch> ImportBatches { get; }
    DbSet<Team> Teams { get; }
    DbSet<TeamMember> TeamMembers { get; }
    DbSet<TeamSupervisor> TeamSupervisors { get; }
    DbSet<AssessmentRound> AssessmentRounds { get; }
    DbSet<RoundCouncilRole> RoundCouncilRoles { get; }
    DbSet<RoundRequiredArtifactType> RoundRequiredArtifactTypes { get; }
    DbSet<TermClone> TermClones { get; }

    // ── REG — Phạm vi và truy vết ─────────────────────────────────────────────
    DbSet<RegistrationFormVersion> RegistrationFormVersions { get; }
    DbSet<RegistrationFormChange> RegistrationFormChanges { get; }
    DbSet<RegisteredFeature> RegisteredFeatures { get; }
    DbSet<UseCase> UseCases { get; }
    DbSet<DemoWorkflow> DemoWorkflows { get; }
    DbSet<DemoWorkflowUseCase> DemoWorkflowUseCases { get; }

    // ── FWK — Khung đánh giá ───────────────────────────────────────────────────

    /// <summary>
    /// Khung đánh giá — phiên bản bất biến của bộ nhận định cho một loại mốc. ACD chỉ ĐỌC bảng
    /// này để kiểm <c>Published</c> + cùng loại mốc (FR-ACD-04); chủ sở hữu là FWK.
    /// </summary>
    DbSet<AssessmentFramework> AssessmentFrameworks { get; }

    /// <summary>Bộ nhận định của một khung (FR-FWK-01).</summary>
    DbSet<ClaimDefinition> ClaimDefinitions { get; }

    /// <summary>Trụ nào xác minh một nhận định và trụ Industry đo nó thế nào (FR-FWK-02).</summary>
    DbSet<ClaimSource> ClaimSources { get; }

    /// <summary>Neo nhận định vào tiêu chuẩn — "standards reference register" (FR-FWK-03).</summary>
    DbSet<ClaimStandardRef> ClaimStandardRefs { get; }

    /// <summary>Ma trận điểm của khung <c>DefenseCommittee</c> (FR-FWK-01 [v1.1]).</summary>
    DbSet<ScoreComponent> ScoreComponents { get; }

    // ── SCH — Xếp lịch ─────────────────────────────────────────────────────────

    /// <summary>Khuôn giờ của một ngày review; Admin quản lý (FR-SCH-01, BR-10).</summary>
    DbSet<DailySlotTemplate> DailySlotTemplates { get; }

    /// <summary>Slot cụ thể của một mốc, sinh từ khuôn (FR-SCH-02).</summary>
    DbSet<TimeSlot> TimeSlots { get; }

    /// <summary>Phòng review; chỉ vô hiệu hoá, không xoá (FR-SCH-08, BR-16).</summary>
    DbSet<Room> Rooms { get; }

    /// <summary>Lịch rảnh của giảng viên, không giới hạn số slot (FR-SCH-03, BR-03).</summary>
    DbSet<LecturerAvailability> LecturerAvailabilities { get; }

    /// <summary>Lịch rảnh của nhóm, đúng <c>RequiredTeamSlots</c> dòng (FR-SCH-04, BR-04).</summary>
    DbSet<TeamAvailability> TeamAvailabilities { get; }

    /// <summary>Mỗi lần chạy thuật toán xếp lịch, cả hai pha (FR-SCH-05, 06, 09).</summary>
    DbSet<ScheduleRun> ScheduleRuns { get; }

    /// <summary>Hội đồng của một mốc (FR-SCH-05, FR-SCH-07).</summary>
    DbSet<Council> Councils { get; }

    /// <summary>
    /// Thành viên hội đồng — bảng mà <see cref="IAssignmentGuard"/> đọc để trả lời lớp 2 của
    /// NFR-05 cho mọi endpoint của OBS và TRI (BR-01, BR-02, BR-09, BR-12).
    /// </summary>
    DbSet<CouncilMember> CouncilMembers { get; }

    /// <summary>Một hội đồng chiếm một slot tại một phòng (FR-SCH-05, FR-SCH-09, BR-11, BR-16).</summary>
    DbSet<CouncilSlot> CouncilSlots { get; }

    /// <summary>
    /// Lượt review của một nhóm — bản ghi trung tâm mà quan sát, biên bản, điểm danh, điểm bảo vệ
    /// và quyết định đều treo vào (FR-SCH-05, 07, 12, FR-OBS-04, 10, 11, FR-TRI-13, BR-31).
    /// </summary>
    DbSet<ReviewSession> ReviewSessions { get; }

    /// <summary>
    /// EVD · Bộ minh chứng của một nhóm ở một mốc. SCH chỉ ghi <c>LockAt</c> — tiêu chí chấp nhận
    /// của FR-SCH-06, 07 và 12 (BR-18). Các đường ghi khác thuộc FR-EVD-01, 04, 05, 08.
    /// </summary>
    DbSet<Submission> Submissions { get; }

    // ── EVD — Minh chứng ───────────────────────────────────────────────────────

    /// <summary>Một phiên bản tài liệu đã tải lên; bảng CHỈ THÊM (FR-EVD-01…03, BR-17).</summary>
    DbSet<SubmissionArtifact> SubmissionArtifacts { get; }

    /// <summary>Repository mã nguồn của nhóm; mỗi nhóm một bản đang hoạt động (FR-EVD-07).</summary>
    DbSet<TeamRepository> TeamRepositories { get; }

    // ── OBS — Ghi nhận của các nguồn ───────────────────────────────────────────

    /// <summary>
    /// Một trụ nói gì về một nhận định — bảng mà cả mô hình ba trụ đứng trên (FR-OBS-01,
    /// FR-OBS-04, FR-TRI-01, BR-07, BR-31, BR-34, BR-40).
    /// </summary>
    DbSet<ClaimObservation> ClaimObservations { get; }

    /// <summary>Bảng đóng góp nhóm khai theo mốc; nuôi <c>C4</c>, <c>A1</c> (FR-OBS-02).</summary>
    DbSet<ContributionDeclaration> ContributionDeclarations { get; }

    /// <summary>Lỗi hội đồng ghi trong buổi demo; nuôi <c>B3</c>, <c>B4</c> (FR-OBS-06).</summary>
    DbSet<DemoIssue> DemoIssues { get; }

    /// <summary>Điểm danh buổi review; nuôi <c>C5</c> và là điều kiện đóng buổi (FR-OBS-07).</summary>
    DbSet<AttendanceRecord> AttendanceRecords { get; }

    /// <summary>Dòng biên bản gắn với người viết (FR-OBS-11, FR-TRI-06).</summary>
    DbSet<SessionMinuteEntry> SessionMinuteEntries { get; }

    /// <summary>
    /// Điểm OGA của từng sinh viên (FR-OBS-03, BR-36). ACD chỉ ĐẾM, để biết đã khoá cấu hình OGA
    /// của kỳ chưa (FR-ACD-07).
    /// </summary>
    DbSet<OgaScore> OgaScores { get; }

    // ── ANL — Analytics Engine ─────────────────────────────────────────────────

    /// <summary>
    /// Định nghĩa công bố của từng số đo — công thức, đơn vị, hướng tốt (FR-ANL-03). Lookup seed
    /// bằng <c>HasData</c>; không endpoint nào ghi vào bảng này.
    /// </summary>
    DbSet<MetricDefinition> MetricDefinitions { get; }

    /// <summary>Commit đã đồng bộ từ repository của nhóm (FR-ANL-01).</summary>
    DbSet<RepoCommit> RepoCommits { get; }

    /// <summary>
    /// Đường dẫn mà mỗi commit chạm vào — nền của metric <c>owned_path_commit_share</c> và nhận
    /// định <c>A1</c> (FR-ANL-01, FR-ANL-03).
    /// </summary>
    DbSet<RepoCommitFile> RepoCommitFiles { get; }

    /// <summary>Pull request đã đồng bộ; nuôi <c>pr_review_ratio</c> (FR-ANL-01).</summary>
    DbSet<RepoPullRequest> RepoPullRequests { get; }

    /// <summary>Lần chụp số đo tại một commit, kèm phiên bản công cụ (FR-ANL-02).</summary>
    DbSet<AnalyticsSnapshot> AnalyticsSnapshots { get; }

    /// <summary>
    /// Giá trị một số đo cho nhóm hoặc cho một sinh viên trong một snapshot (FR-ANL-02,
    /// FR-TRI-01). Dashboard dựng trên bảng này bị che với hội đồng tới <c>JudgmentLockedAt</c>
    /// (BR-31).
    /// </summary>
    DbSet<MetricValue> MetricValues { get; }

    // ── AI — AI Assessment ─────────────────────────────────────────────────────

    /// <summary>
    /// Một lần chạy AI trên một bộ minh chứng đã niêm phong (FR-AI-01, BR-14).
    /// </summary>
    DbSet<AiAssessmentRun> AiAssessmentRuns { get; }

    /// <summary>
    /// Câu trả lời THÔ của AI cho một nhận định (FR-AI-02). KHÔNG phải quan sát Industry —
    /// quan sát mà TRI-2 đọc là một dòng <see cref="ClaimObservations"/> trỏ về đây.
    /// </summary>
    DbSet<AiClaimResult> AiClaimResults { get; }

    /// <summary>Nhận xét của AI, mỗi dòng chờ người xác nhận hoặc bỏ qua (FR-AI-03, FR-AI-04).</summary>
    DbSet<AiFinding> AiFindings { get; }

    // ── TRI — Triangulation & Decision ─────────────────────────────────────────

    /// <summary>
    /// Kết quả đã gộp của một nhận định (FR-TRI-02). Được TÍNH LẠI từ
    /// <see cref="ClaimObservations"/>, không phải một nguồn dữ liệu thứ hai.
    /// </summary>
    DbSet<ClaimResult> ClaimResults { get; }

    /// <summary>Quyết định của một mốc cho một nhóm (FR-TRI-06…09).</summary>
    DbSet<MilestoneDecision> MilestoneDecisions { get; }

    /// <summary>Chữ ký của từng thành viên hội đồng; xoá sạch khi từ chối hoặc sửa (BR-09).</summary>
    DbSet<DecisionApproval> DecisionApprovals { get; }

    /// <summary>Kết luận của từng sinh viên trong một quyết định (BR-35).</summary>
    DbSet<DecisionStudentOutcome> DecisionStudentOutcomes { get; }

    /// <summary>Mục nhóm phải xử lý sau quyết định (FR-TRI-07, 11, 12); job FR-TRI-10 đọc nó.</summary>
    DbSet<ActionItem> ActionItems { get; }

    /// <summary>Điểm THÔ của từng thành viên hội đồng ở mốc ma trận điểm (FR-TRI-13).</summary>
    DbSet<DefenseScore> DefenseScores { get; }

    /// <summary>Điểm đã gộp, chụp vào quyết định để bảng điểm đã công bố không đổi (FR-TRI-13).</summary>
    DbSet<DefenseScoreAggregate> DefenseScoreAggregates { get; }

    /// <summary>Hạng mục trượt mang sang Council 2 kèm chuỗi minh chứng (FR-TRI-14).</summary>
    DbSet<MilestoneCarryOver> MilestoneCarryOvers { get; }

    // ── Bảng của module khác mà ACD phải đọc hoặc trỏ tới ─────────────────────

    /// <summary>EVD · Tag tài liệu. ACD chỉ ĐỌC để khai tài liệu bắt buộc của mốc (FR-ACD-04).</summary>
    DbSet<ArtifactType> ArtifactTypes { get; }

    /// <summary>OBS · Bảy phần OGA của một kỳ. Chủ sở hữu là PM qua FR-ACD-07.</summary>
    DbSet<OgaComponent> OgaComponents { get; }

    /// <summary>
    /// Cần để bỏ các thay đổi đang chờ sau một lần <c>SaveChangesAsync</c> thất bại vì xung đột
    /// đồng thời — nếu không, lần lưu kế tiếp sẽ ghi lại đúng những thay đổi vừa bị từ chối.
    /// </summary>
    ChangeTracker ChangeTracker { get; }

    /// <summary>
    /// Lưu thay đổi. Audit log và các cột <c>CreatedAt</c> / <c>UpdatedAt</c> do interceptor
    /// của Infrastructure tự xử lý, handler không gán tay (NFR-13).
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Chạy <paramref name="operation"/> trong MỘT transaction tường minh ở mức cô lập
    /// <paramref name="isolationLevel"/> — cho thao tác <i>kiểm rồi ghi</i> mà ràng buộc database
    /// không tự chặn được, ví dụ "luôn còn một Admin hoạt động" (CLAUDE.md §2.5).
    /// </summary>
    /// <remarks>
    /// Một lần <c>SaveChangesAsync</c> đơn lẻ đã là một transaction — chỉ dùng hàm này khi lần
    /// ĐỌC để kiểm cũng phải nằm trong transaction. Bị chọn làm nạn nhân deadlock (hai transaction
    /// <c>Serializable</c> tranh nhau) thì <paramref name="operation"/> được CHẠY LẠI với change
    /// tracker đã xoá sạch — nên operation phải tự đọc trong nó mọi entity nó sửa (CLAUDE.md bẫy #9).
    /// Hết số lần thử lại thì ném <c>ConflictException</c> → <c>409 CONFLICT</c>.
    /// </remarks>
    Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        System.Data.IsolationLevel isolationLevel,
        CancellationToken cancellationToken);
}
