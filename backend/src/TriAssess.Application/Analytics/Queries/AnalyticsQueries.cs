using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.Analytics.Queries;

/// <summary>
/// FR-ANL-03 · Danh mục metric kèm ĐỊNH NGHĨA CÔNG BỐ của từng cái — <c>docs/api/anl.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Mở cho mọi người đã đăng nhập, kể cả sinh viên và kể cả trước khi khoá đánh giá. Đó là có chủ
/// ý và không vi phạm BR-31: đây là <b>định nghĩa</b> của số đo (công thức, đơn vị, hướng tốt),
/// không phải <b>giá trị</b> của một nhóm. BR-31 che giá trị, không che cách tính.
/// </para>
/// <para>
/// Ngược lại, che định nghĩa sẽ phá chính mục đích của trụ Industry: một con số mà nhóm không
/// đọc được công thức thì không phản biện được, và FR-ANL-03 đòi
/// <i>"mỗi metric có một định nghĩa công bố"</i> theo ISO/IEC/IEEE 15939.
/// </para>
/// </remarks>
public sealed record ListMetricDefinitionsQuery : IRequest<IReadOnlyList<MetricDefinitionDto>>;

/// <summary>
/// FR-ANL-03 · Đọc <c>MetricDefinitions</c> và suy ra nhận định mà mỗi metric đang nuôi.
/// </summary>
/// <remarks>
/// <para>
/// <c>feedsClaimCodes</c> được suy từ <c>ClaimSources.CheckKey</c> của các khung đã
/// <c>Published</c>, chứ không lưu trong <c>MetricDefinitions</c>: cùng một metric nuôi nhận định
/// khác nhau ở hai phiên bản khung (Database Design §10.1). Chỉ lấy khung đã publish — khung
/// <c>Draft</c> là bản PM đang sửa, và nói nó "đang dùng metric này" là sai.
/// </para>
/// <para>
/// Mã nhận định được lấy DISTINCT: hai phiên bản khung cùng có nhận định <c>C4</c> dùng
/// <c>commit_share</c> thì người đọc chỉ cần biết <i>metric này nuôi C4</i>, không cần hai dòng.
/// </para>
/// </remarks>
public sealed class ListMetricDefinitionsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListMetricDefinitionsQuery, IReadOnlyList<MetricDefinitionDto>>
{
    public async Task<IReadOnlyList<MetricDefinitionDto>> Handle(
        ListMetricDefinitionsQuery request,
        CancellationToken cancellationToken)
    {
        var definitions = await db.MetricDefinitions
            .AsNoTracking()
            .OrderBy(m => m.Key)
            .ToListAsync(cancellationToken);

        var usages = await db.ClaimSources
            .AsNoTracking()
            .Where(s => s.CheckKey != null
                && s.ClaimDefinition.Framework.Status == FrameworkStatuses.Published)
            .Select(s => new { s.CheckKey, s.ClaimDefinition.Code })
            .Distinct()
            .ToListAsync(cancellationToken);

        var claimsByKey = usages
            .GroupBy(u => u.CheckKey!, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<string>)g.Select(u => u.Code).Distinct().Order().ToList(),
                StringComparer.Ordinal);

        return definitions
            .Select(m => new MetricDefinitionDto(
                m.Key,
                m.Name,
                m.Unit,
                m.Provider,
                m.Scope,
                m.HigherIsBetter,
                m.Description,
                claimsByKey.TryGetValue(m.Key, out var codes) ? codes : []))
            .ToList();
    }
}

/// <summary>
/// FR-ANL-02 · Snapshot số đo của một bộ minh chứng đã niêm phong — <c>docs/api/anl.md</c>.
/// </summary>
/// <remarks>
/// Trả snapshot MỚI NHẤT của bộ đó. Một bộ có thể có nhiều snapshot khi lần chụp đầu thất bại vì
/// công cụ lỗi rồi job thử lại (BR-34), và bản mới nhất là bản phản ánh đúng những gì hệ thống
/// biết hiện tại.
/// </remarks>
public sealed record GetAnalyticsSnapshotQuery(int SubmissionId) : IRequest<AnalyticsSnapshotDto>;

/// <summary>
/// FR-ANL-02 · Kiểm quyền theo nhóm của bộ minh chứng rồi đọc snapshot mới nhất.
/// </summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 (ba lớp) · BR-31 (hội đồng chờ khoá đánh giá) · BR-34.
/// Lỗi: ANALYTICS_SNAPSHOT_NOT_AVAILABLE · NOT_FOUND · FORBIDDEN_ROLE ·
/// FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// <para>
/// Snapshot <c>Failed</c> VẪN được trả về, kèm <c>errorMessage</c>. Nó là bản ghi có ích chứ
/// không phải lỗi: nó nói chính xác vì sao nhận định liên quan hiện "thiếu bằng chứng", và không
/// trả nó sẽ để người đọc đoán.
/// </para>
/// </remarks>
public sealed class GetAnalyticsSnapshotQueryHandler(
    IApplicationDbContext db,
    AnalyticsAccess access)
    : IRequestHandler<GetAnalyticsSnapshotQuery, AnalyticsSnapshotDto>
{
    public async Task<AnalyticsSnapshotDto> Handle(
        GetAnalyticsSnapshotQuery request,
        CancellationToken cancellationToken)
    {
        var submission = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Id == request.SubmissionId)
            .Select(s => new { s.Id, s.TeamId, s.Status })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("bộ minh chứng", request.SubmissionId);

        await access.EnsureCanReadTeamAnalyticsAsync(submission.TeamId, cancellationToken);

        var snapshot = await db.AnalyticsSnapshots
            .AsNoTracking()
            .Where(a => a.SubmissionId == submission.Id)
            .OrderByDescending(a => a.CollectedAt)
            .ThenByDescending(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw AnalyticsErrors.SnapshotNotAvailable(submission.Id, submission.Status);

        var values = await db.MetricValues
            .AsNoTracking()
            .Where(v => v.SnapshotId == snapshot.Id)
            .OrderBy(v => v.MetricKey)
            .ThenBy(v => v.StudentId)
            .Select(v => new MetricValueDto(
                v.MetricKey,
                v.StudentId,
                v.Student == null ? null : v.Student.User.FullName,
                v.Value,
                v.Metric.Unit))
            .ToListAsync(cancellationToken);

        return new AnalyticsSnapshotDto
        {
            SnapshotId = snapshot.Id,
            RepositoryId = snapshot.RepositoryId,
            TeamId = submission.TeamId,
            SubmissionId = snapshot.SubmissionId,
            CommitSha = snapshot.CommitSha,
            Status = snapshot.Status,
            CollectedAt = snapshot.CollectedAt,
            ToolVersions = ParseToolVersions(snapshot.ToolVersions),
            ErrorMessage = snapshot.ErrorMessage,
            Values = values,
        };
    }

    /// <summary>
    /// Giải mã <c>ToolVersions</c>.
    /// </summary>
    /// <remarks>
    /// JSON hỏng trả <c>null</c> thay vì ném: cột này là thông tin BỔ TRỢ, và một bản ghi cũ có
    /// định dạng khác không được làm cả endpoint đổ — số đo trong snapshot vẫn đọc được và vẫn là
    /// thứ hội đồng cần.
    /// </remarks>
    private static IReadOnlyDictionary<string, string>? ParseToolVersions(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>
/// Hằng số dùng chung bởi các query của ANL.
/// </summary>
/// <remarks>
/// Ở một chỗ vì dashboard (FR-ANL-03) và snapshot (FR-ANL-02) phải hiểu cùng một tập metric là
/// "metric chất lượng": thêm một metric chất lượng mà chỉ sửa một bên sẽ làm hai màn hình nói hai
/// chuyện khác nhau.
/// </remarks>
public static class AnalyticsQueryDefaults
{
    /// <summary>Số snapshot gần nhất lấy để dựng đường chất lượng của dashboard.</summary>
    public const int QualityTrendSnapshotLimit = 20;

    /// <summary>
    /// Provider được coi là nguồn CHẤT LƯỢNG MÃ và ĐỘ PHỦ, phân biệt với nguồn đóng góp
    /// (<c>GitHub</c>).
    /// </summary>
    /// <remarks>
    /// Lọc theo provider chứ không theo danh sách khoá metric: SonarQube chưa được nối (SRS §4.1
    /// interface 3) nên hiện chỉ <c>Coverage</c> có dữ liệu, nhưng khi nó được nối thì metric mới
    /// của nó tự động vào đường này mà không ai phải sửa một danh sách thứ hai.
    /// </remarks>
    public static readonly IReadOnlyList<string> QualityProviders =
    [
        MetricProviders.SonarQube,
        MetricProviders.Coverage,
    ];
}
