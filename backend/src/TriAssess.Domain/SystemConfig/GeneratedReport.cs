using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.SystemConfig;

/// <summary>
/// File hệ thống sinh ra, và JOB xuất bất đồng bộ sinh ra nó — Database Design §11.8.
/// </summary>
/// <remarks>
/// Phục vụ: FR-USR-06 (báo cáo phân quyền) và về sau FR-OBS-08, FR-TRI-09, FR-TRI-13, FR-RPT-02,
/// FR-RPT-05. Dòng được tạo ở <c>Queued</c> TRƯỚC khi file tồn tại, nên <c>FileName</c> và
/// <c>StorageKey</c> chỉ có khi <c>Succeeded</c> (CHECK ở database).
/// </remarks>
public class GeneratedReport
{
    public int Id { get; set; }

    /// <summary>Một giá trị của <see cref="GeneratedReportTypes"/>.</summary>
    public string ReportType { get; set; } = null!;

    /// <summary>Một giá trị của <see cref="GeneratedReportStatuses"/>.</summary>
    public string Status { get; set; } = GeneratedReportStatuses.Queued;

    /// <summary>JSON bộ lọc của lần xuất — đủ để biết file này nói về phạm vi nào.</summary>
    public string? Parameters { get; set; }

    public int? TeamId { get; set; }
    public int? RoundId { get; set; }

    public string? FileName { get; set; }
    public string? StorageKey { get; set; }
    public string? ErrorMessage { get; set; }

    /// <summary><c>null</c> khi job tự sinh.</summary>
    public int? GeneratedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Team? Team { get; set; }
    public AssessmentRound? Round { get; set; }
    public User? GeneratedByUser { get; set; }
}

/// <summary>Giá trị cho <see cref="GeneratedReport.ReportType"/> — Database Design §11.8.</summary>
public static class GeneratedReportTypes
{
    public const string EvidenceDossier = "EvidenceDossier";
    public const string Minutes = "Minutes";
    public const string RevisionRequests = "RevisionRequests";
    public const string RoundSummary = "RoundSummary";
    public const string ResearchDataset = "ResearchDataset";
    public const string PermissionReport = "PermissionReport";
    public const string ScoreSheet = "ScoreSheet";

    // Khai đủ bảy loại ngay để CHECK constraint không phải đổi mỗi lần một module mới dùng bảng.
    public static readonly IReadOnlyList<string> All =
    [
        EvidenceDossier, Minutes, RevisionRequests, RoundSummary, ResearchDataset, PermissionReport, ScoreSheet,
    ];
}

/// <summary>Giá trị cho <see cref="GeneratedReport.Status"/>.</summary>
public static class GeneratedReportStatuses
{
    public const string Queued = "Queued";
    public const string Running = "Running";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";

    public static readonly IReadOnlyList<string> All = [Queued, Running, Succeeded, Failed];
}
