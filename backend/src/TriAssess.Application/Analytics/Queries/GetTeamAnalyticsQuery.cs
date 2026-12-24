using MediatR;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Analytics.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Analytics;

namespace TriAssess.Application.Analytics.Queries;

/// <summary>
/// FR-ANL-03 · Dashboard số liệu repository của một nhóm — <c>docs/api/anl.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Bốn thứ FR-ANL-03 liệt kê: phân bố commit theo tuần của từng sinh viên, tỉ lệ đóng góp KHAI so
/// với THẬT, tỉ lệ pull request có review, và đường chất lượng / độ phủ.
/// </para>
/// <para>
/// <paramref name="RoundId"/> là TUỲ CHỌN và chỉ dùng để đọc bảng đóng góp đã khai: bảng đó khai
/// theo mốc (FR-OBS-02), nên không truyền mốc thì cột <i>"khai"</i> và cột <i>"lệch"</i> trống,
/// còn mọi số đo từ GitHub vẫn đầy đủ. Không bắt buộc vì GVHD mở dashboard giữa kỳ, lúc chưa có
/// mốc nào đang mở để chọn.
/// </para>
/// </remarks>
public sealed record GetTeamAnalyticsQuery(int TeamId, int? RoundId) : IRequest<TeamAnalyticsDto>;

/// <summary>
/// FR-ANL-03 · Kiểm quyền ba lớp rồi dựng dashboard từ dữ liệu SỐNG.
/// </summary>
/// <remarks>
/// <para>Quy tắc: NFR-05 (ba lớp) · BR-31 (hội đồng chờ khoá đánh giá) · BR-34 · BR-40.
/// Lỗi: NOT_FOUND · FORBIDDEN_ROLE · FORBIDDEN_ASSIGNMENT · FORBIDDEN_BEFORE_JUDGMENT_LOCK.</para>
/// <para>
/// <b>Nhóm chưa khai repository KHÔNG phải lỗi</b>: dashboard trả về với
/// <c>repositoryFullName = null</c> và mọi số đếm bằng 0. Đó là trạng thái mà nhóm phải nhìn
/// thấy để biết mình còn thiếu bước gì (FR-EVD-07), và một mã lỗi ở đây sẽ làm màn hình trống
/// trơn thay vì nói ra điều đó.
/// </para>
/// <para>
/// Dashboard đọc số liệu tới THỜI ĐIỂM HIỆN TẠI, không tới lúc niêm phong: mục đích của nó là
/// hình thành. Bản đóng băng cho hội đồng là snapshot của FR-ANL-02.
/// </para>
/// </remarks>
public sealed class GetTeamAnalyticsQueryHandler(
    IApplicationDbContext db,
    AnalyticsAccess access,
    MetricCalculator metricCalculator,
    CommitFactReader commitFactReader,
    IDateTimeProvider clock)
    : IRequestHandler<GetTeamAnalyticsQuery, TeamAnalyticsDto>
{
    public async Task<TeamAnalyticsDto> Handle(
        GetTeamAnalyticsQuery request,
        CancellationToken cancellationToken)
    {
        var team = await access.RequireTeamAsync(request.TeamId, cancellationToken);
        await access.EnsureCanReadTeamAnalyticsAsync(team.Id, cancellationToken);

        var repository = await db.TeamRepositories
            .AsNoTracking()
            .Where(r => r.TeamId == team.Id && r.IsActive)
            .Select(r => new { r.Id, r.Owner, r.Name, r.LastSyncedAt })
            .FirstOrDefaultAsync(cancellationToken);

        if (repository is null) return await EmptyDashboardAsync(team.Id, team.ProjectCode, cancellationToken);

        var result = await metricCalculator.CalculateAsync(
            team.Id, repository.Id, request.RoundId, clock.UtcNow, cancellationToken);

        var weeklyByStudent = ContributionMetrics
            .WeeklyCommitCountsByStudent(result.Commits)
            .GroupBy(w => w.StudentId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<WeeklyCommitDto>)g
                    .Select(w => new WeeklyCommitDto(w.IsoWeek, w.WeekStart, w.CommitCount))
                    .ToList());

        var commitCountByStudent = result.Commits
            .Where(c => !c.IsMerge && c.StudentId is not null)
            .GroupBy(c => c.StudentId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        var students = result.Members
            .Select(m => BuildStudentRow(m, result, weeklyByStudent, commitCountByStudent))
            .ToList();

        return new TeamAnalyticsDto
        {
            TeamId = team.Id,
            ProjectCode = team.ProjectCode,
            RepositoryFullName = $"{repository.Owner}/{repository.Name}",
            LastSyncedAt = repository.LastSyncedAt,
            ContributingCommitCount = result.Commits.Count(c => !c.IsMerge),
            MergeCommitCount = result.Commits.Count(c => c.IsMerge),
            WeeklyCommits = ContributionMetrics
                .WeeklyCommitCounts(result.Commits)
                .Select(w => new WeeklyCommitDto(w.IsoWeek, w.WeekStart, w.CommitCount))
                .ToList(),
            Students = students,
            PullRequestReviewRatioPercent = result.PullRequestReviewRatioPercent,
            PullRequestCount = result.PullRequestCount,
            QualityTrend = await ReadQualityTrendAsync(repository.Id, cancellationToken),
        };
    }

    /// <summary>
    /// Một dòng của bảng đóng góp trên dashboard.
    /// </summary>
    /// <remarks>
    /// <c>deltaPercent</c> chỉ có giá trị khi có CẢ HAI phía. Thiếu một phía thì <c>null</c>, chứ
    /// không lấy phía còn lại làm chênh lệch: một người chưa khai mà commit 30% không phải "lệch
    /// 30%" — họ chỉ chưa khai, và hai việc đó dẫn tới hai câu hỏi khác nhau của GVHD (BR-34).
    /// </remarks>
    private static StudentContributionDto BuildStudentRow(
        TeamMemberIdentity member,
        MetricCalculationResult result,
        IReadOnlyDictionary<int, IReadOnlyList<WeeklyCommitDto>> weeklyByStudent,
        IReadOnlyDictionary<int, int> commitCountByStudent)
    {
        var declared = result.DeclaredSharePercent.TryGetValue(member.StudentId, out var d)
            ? d
            : (decimal?)null;

        var actual = result.CommitSharePercent.TryGetValue(member.StudentId, out var a)
            ? a
            : (decimal?)null;

        var owned = result.OwnedPathCommitSharePercent.TryGetValue(member.StudentId, out var o)
            ? o
            : (decimal?)null;

        return new StudentContributionDto(
            member.StudentId,
            member.FullName,
            member.StudentCode,
            member.GitHubUsername,
            declared,
            actual,
            declared is not null && actual is not null ? declared - actual : null,
            owned,
            commitCountByStudent.TryGetValue(member.StudentId, out var n) ? n : 0,
            weeklyByStudent.TryGetValue(member.StudentId, out var weeks) ? weeks : []);
    }

    /// <summary>
    /// Dashboard của một nhóm chưa khai repository — xem phần ghi chú của handler.
    /// </summary>
    private async Task<TeamAnalyticsDto> EmptyDashboardAsync(
        int teamId,
        string projectCode,
        CancellationToken cancellationToken)
    {
        var members = await commitFactReader.ReadMembersAsync(teamId, cancellationToken);

        return new TeamAnalyticsDto
        {
            TeamId = teamId,
            ProjectCode = projectCode,
            RepositoryFullName = null,
            LastSyncedAt = null,
            ContributingCommitCount = 0,
            MergeCommitCount = 0,
            WeeklyCommits = [],

            // Vẫn trả danh sách thành viên: màn hình phải hiện "ai cũng chưa có số liệu" thay vì
            // một bảng rỗng, và cột `gitHubUsername` cho nhóm thấy ai còn chưa khai.
            Students = members
                .Select(m => new StudentContributionDto(
                    m.StudentId, m.FullName, m.StudentCode, m.GitHubUsername,
                    null, null, null, null, 0, []))
                .ToList(),
            PullRequestReviewRatioPercent = null,
            PullRequestCount = 0,
            QualityTrend = [],
        };
    }

    /// <summary>
    /// Đường chất lượng / độ phủ, lấy từ các snapshot đã chụp XONG.
    /// </summary>
    /// <remarks>
    /// Chỉ lấy snapshot <c>Succeeded</c>: một snapshot <c>Failed</c> không có số đo nào, và đưa
    /// nó vào đường biểu đồ sẽ tạo một điểm 0 không có thật (BR-34). Lý do thất bại vẫn đọc được
    /// qua endpoint snapshot của FR-ANL-02.
    /// </remarks>
    private async Task<IReadOnlyList<QualityTrendPointDto>> ReadQualityTrendAsync(
        int repositoryId,
        CancellationToken cancellationToken)
    {
        var providers = AnalyticsQueryDefaults.QualityProviders;

        var snapshotIds = await db.AnalyticsSnapshots
            .AsNoTracking()
            .Where(a => a.RepositoryId == repositoryId
                && a.Status == AnalyticsSnapshotStatuses.Succeeded)
            .OrderByDescending(a => a.CollectedAt)
            .Take(AnalyticsQueryDefaults.QualityTrendSnapshotLimit)
            .Select(a => a.Id)
            .ToListAsync(cancellationToken);

        if (snapshotIds.Count == 0) return [];

        return await db.MetricValues
            .AsNoTracking()
            .Where(v => snapshotIds.Contains(v.SnapshotId) && providers.Contains(v.Metric.Provider))
            .OrderBy(v => v.Snapshot.CollectedAt)
            .ThenBy(v => v.MetricKey)
            .Select(v => new QualityTrendPointDto(
                v.Snapshot.CollectedAt,
                v.Snapshot.CommitSha,
                v.MetricKey,
                v.Value,
                v.Metric.Unit))
            .ToListAsync(cancellationToken);
    }
}
