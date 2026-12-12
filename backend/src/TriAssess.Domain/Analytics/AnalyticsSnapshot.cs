using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Analytics;

/// <summary>
/// Một lần chụp số đo tại MỘT commit. Khoá nghiệp vụ: <see cref="RepositoryId"/> +
/// <see cref="CommitSha"/> + <see cref="CollectedAt"/> — Database Design §10.4.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-ANL-02, FR-ANL-03, FR-TRI-01 · Quy tắc: BR-19 (bộ đã niêm phong không đổi),
/// BR-34 (công cụ lỗi thì quan sát là <c>Unavailable</c>, không phải trượt), NFR-10.
/// </para>
/// <para>
/// <b>Vì sao snapshot tồn tại thay vì tính metric lúc đọc.</b> FR-ANL-02 chụp số đo TẠI thời điểm
/// niêm phong và ghi lại <see cref="ToolVersions"/>. Tính lại lúc đọc sẽ cho một con số khác sau
/// mỗi commit mới, nên quyết định của một mốc đã đóng không còn giải thích được bằng số liệu mà
/// hội đồng đã thấy — đúng thứ BR-19 tồn tại để ngăn. Dashboard của FR-ANL-03 thì ngược lại: nó
/// đọc số liệu SỐNG, vì mục đích của nó là hình thành (formative).
/// </para>
/// <para>
/// <see cref="SubmissionId"/> là <c>null</c> với snapshot chụp theo yêu cầu, và có giá trị với
/// snapshot chụp lúc niêm phong. Phân biệt bằng một cột chứ không bằng hai bảng vì
/// <c>MetricValues</c> treo vào cả hai loại theo đúng một cách.
/// </para>
/// <para>
/// <see cref="CollectedAt"/> nằm TRONG khoá nghiệp vụ: chụp lại cùng một commit là việc hợp lệ
/// (SonarQube lỗi lần đầu, nhóm yêu cầu chụp lại), và mỗi lần chụp là một bản ghi riêng phải còn
/// truy được. Nếu khoá chỉ gồm repository + commit thì lần chụp sau sẽ ghi đè lần chụp mà hội
/// đồng đã đọc.
/// </para>
/// </remarks>
public class AnalyticsSnapshot
{
    public int Id { get; set; }

    public int RepositoryId { get; set; }

    /// <summary>
    /// Bộ minh chứng mà snapshot này chụp cùng (FR-ANL-02); <c>null</c> = chụp theo yêu cầu.
    /// </summary>
    public int? SubmissionId { get; set; }

    /// <summary>Commit mà số đo được tính tại đó; 40 ký tự hex.</summary>
    public string CommitSha { get; set; } = null!;

    /// <summary><see cref="AnalyticsSnapshotStatuses"/>.</summary>
    public string Status { get; set; } = AnalyticsSnapshotStatuses.Running;

    /// <summary>
    /// JSON phiên bản công cụ — yêu cầu tường minh của FR-ANL-02 (<i>"records the tool versions"</i>).
    /// </summary>
    /// <remarks>
    /// Phiên bản công cụ là điều kiện để tái lập một con số: SonarQube đổi quy tắc giữa hai phiên
    /// bản thì cùng một commit cho hai kết quả, và không có cột này thì không ai biết vì sao.
    /// </remarks>
    public string? ToolVersions { get; set; }

    /// <summary>BẮT BUỘC khi <see cref="Status"/> là <c>Failed</c>.</summary>
    public string? ErrorMessage { get; set; }

    public DateTime CollectedAt { get; set; }

    public TeamRepository Repository { get; set; } = null!;
    public Submission? Submission { get; set; }

    public ICollection<MetricValue> Values { get; set; } = new List<MetricValue>();

    /// <summary>Snapshot dùng được cho trụ Industry — chỉ bản đã chụp xong.</summary>
    public bool IsUsable => Status == AnalyticsSnapshotStatuses.Succeeded;

    /// <summary>Snapshot chụp lúc niêm phong, không phải chụp theo yêu cầu (FR-ANL-02).</summary>
    public bool IsSealingSnapshot => SubmissionId is not null;
}

/// <summary>
/// Ba trạng thái của một lần chụp — Database Design §10.4.
/// </summary>
/// <remarks>
/// <para>
/// Chủ sở hữu chuyển trạng thái: <b>FR-ANL-02</b>. Không FR nào khác đổi cột này (SRS §3.1.5).
/// </para>
/// <para>
/// <b><see cref="Failed"/> không phải lỗi hệ thống.</b> BR-34 và NFR-10: GitHub hay SonarQube lỗi
/// thì snapshot ở <see cref="Failed"/>, quan sát Industry của các nhận định liên quan thành
/// <c>Unavailable</c>, và niêm phong cũng như quyết định KHÔNG bị chặn. Một snapshot
/// <see cref="Failed"/> vẫn là bản ghi có ích: nó nói rõ vì sao nhận định thiếu bằng chứng.
/// </para>
/// </remarks>
public static class AnalyticsSnapshotStatuses
{
    /// <summary>Đang thu số liệu.</summary>
    public const string Running = "Running";

    /// <summary>Đã chụp xong — giá trị dùng được cho TRI-2.</summary>
    public const string Succeeded = "Succeeded";

    /// <summary>Công cụ lỗi. Xem phần ghi chú của lớp: KHÔNG chặn niêm phong (BR-34).</summary>
    public const string Failed = "Failed";

    public static readonly IReadOnlyList<string> All = [Running, Succeeded, Failed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Giá trị của MỘT metric cho cả nhóm hoặc cho một sinh viên trong một snapshot. Khoá nghiệp vụ:
/// <see cref="SnapshotId"/> + <see cref="MetricKey"/> + <see cref="StudentId"/> —
/// Database Design §10.5.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-ANL-02, FR-ANL-03, FR-TRI-01 · Quy tắc: BR-31 (dashboard dựng trên các dòng này bị
/// che với hội đồng tới <c>JudgmentLockedAt</c>).
/// </para>
/// <para>
/// <see cref="StudentId"/> là <c>null</c> cho metric phạm vi <c>Team</c>, và vì <c>NULL</c> được
/// unique index của SQL Server coi là MỘT giá trị, khoá nghiệp vụ vẫn chặn được hai dòng cấp nhóm
/// của cùng một metric — cùng cơ chế với <c>ClaimObservations.StudentId</c>.
/// </para>
/// <para>
/// <b>Không có dòng nào mang nghĩa "không đo được".</b> Metric thiếu nguồn thì KHÔNG có dòng, chứ
/// không phải một dòng giá trị 0: "chưa có phủ test" và "phủ test 0%" dẫn tới hai phán định khác
/// nhau của hội đồng, và BR-34 đòi phân biệt chúng. Trạng thái <c>Unavailable</c> sống ở
/// <c>ClaimObservations</c> — nơi một nguồn nói về một nhận định.
/// </para>
/// </remarks>
public class MetricValue
{
    public int Id { get; set; }

    public int SnapshotId { get; set; }

    /// <summary><c>MetricDefinitions.Key</c>.</summary>
    public string MetricKey { get; set; } = null!;

    /// <summary><c>Students.UserId</c>; <c>null</c> với metric phạm vi <c>Team</c>.</summary>
    public int? StudentId { get; set; }

    public decimal Value { get; set; }

    public AnalyticsSnapshot Snapshot { get; set; } = null!;
    public MetricDefinition Metric { get; set; } = null!;
    public Student? Student { get; set; }
}
