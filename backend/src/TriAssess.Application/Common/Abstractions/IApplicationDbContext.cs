using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Observations;
using TriAssess.Domain.Registration;
using TriAssess.Domain.SystemConfig;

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

    // ── Bảng của module khác mà ACD phải đọc hoặc trỏ tới ─────────────────────

    /// <summary>EVD · Tag tài liệu. ACD chỉ ĐỌC để khai tài liệu bắt buộc của mốc (FR-ACD-04).</summary>
    DbSet<ArtifactType> ArtifactTypes { get; }

    /// <summary>OBS · Bảy phần OGA của một kỳ. Chủ sở hữu là PM qua FR-ACD-07.</summary>
    DbSet<OgaComponent> OgaComponents { get; }

    /// <summary>OBS · Điểm OGA. ACD chỉ ĐẾM, để biết đã khoá cấu hình OGA của kỳ chưa (FR-ACD-07).</summary>
    DbSet<OgaScore> OgaScores { get; }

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
