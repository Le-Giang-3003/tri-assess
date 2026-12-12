using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Analytics;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Observations;

namespace TriAssess.Application.Analytics.Common;

/// <summary>
/// Tính TẤT CẢ số đo của một nhóm tại một mốc thời gian — cửa duy nhất giữa dữ liệu đã đồng bộ và
/// các phép tính thuần của <see cref="ContributionMetrics"/> (FR-ANL-02, FR-ANL-03).
/// </summary>
/// <remarks>
/// <para>
/// Service này chỉ làm hai việc: <b>nạp dữ liệu</b> và <b>gọi hàm thuần</b>. Mọi công thức sống ở
/// Domain, nơi chúng test được mà không cần database — đó là điều kiện để FR-ANL-03 giữ được lời
/// hứa <i>"tất định và tái lập được"</i>.
/// </para>
/// <para>
/// <b>Metric không đo được thì KHÔNG có dòng nào.</b> Không có nguồn phủ test thì
/// <c>line_coverage</c> vắng mặt, chứ không bằng 0 (BR-34). Hệ quả là
/// <see cref="CalculateAsync"/> trả về một danh sách <i>thưa</i>, và người đọc phải chịu được
/// việc một metric vắng mặt — đó chính là cách <c>Unavailable</c> của quan sát Industry được dẫn
/// ra sau này (FR-TRI-01).
/// </para>
/// </remarks>
public sealed class MetricCalculator(IApplicationDbContext db, CommitFactReader commitFactReader)
{
    /// <summary>
    /// Mọi số đo của một nhóm tính tới <paramref name="asOfUtc"/>.
    /// </summary>
    /// <param name="teamId">Nhóm.</param>
    /// <param name="repositoryId">Repository đang hoạt động của nhóm.</param>
    /// <param name="roundId">
    /// Mốc dùng để đọc bảng đóng góp (<c>ContributionDeclarations</c>) — bảng này khai THEO MỐC,
    /// nên metric <c>owned_path_commit_share</c> của hai mốc khác nhau dựa trên hai lời khai khác
    /// nhau. <c>null</c> = không đọc bảng đóng góp, nên metric đó không có giá trị.
    /// </param>
    /// <param name="asOfUtc">
    /// Chỉ tính trên commit tới mốc này. Snapshot lúc niêm phong truyền <c>SealedAt</c> để con số
    /// trước hội đồng không đổi theo commit đẩy lên sau (BR-19).
    /// </param>
    /// <param name="cancellationToken">Token huỷ.</param>
    public async Task<MetricCalculationResult> CalculateAsync(
        int teamId,
        int repositoryId,
        int? roundId,
        DateTime asOfUtc,
        CancellationToken cancellationToken)
    {
        var members = await commitFactReader.ReadMembersAsync(teamId, cancellationToken);
        var commits = await commitFactReader.ReadAsync(repositoryId, members, asOfUtc, cancellationToken);

        var declarations = roundId is null
            ? []
            : await db.ContributionDeclarations
                .AsNoTracking()
                .Where(c => c.TeamId == teamId && c.RoundId == roundId)
                .Select(c => new { c.StudentId, c.SharePercent, c.OwnedPaths })
                .ToListAsync(cancellationToken);

        var pullRequests = await db.RepoPullRequests
            .AsNoTracking()
            .Where(p => p.RepositoryId == repositoryId)
            .Select(p => new { p.ReviewCount })
            .ToListAsync(cancellationToken);

        var studentIds = members.Select(m => m.StudentId).ToList();

        var commitShare = ContributionMetrics.CommitSharePercent(commits, studentIds);

        var ownedPaths = declarations.ToDictionary(
            d => d.StudentId,
            d => ContributionRules.ParseOwnedPaths(d.OwnedPaths));

        var ownedPathShare = ContributionMetrics.OwnedPathCommitSharePercent(commits, ownedPaths);

        var values = new List<MetricSample>();

        foreach (var (studentId, value) in commitShare)
        {
            values.Add(new MetricSample(FrameworkCheckKeys.MetricCommitShare, studentId, value));
        }

        foreach (var (studentId, value) in ownedPathShare)
        {
            values.Add(new MetricSample(
                FrameworkCheckKeys.MetricOwnedPathCommitShare, studentId, value));
        }

        var concentration = ContributionMetrics.WeekConcentrationPercent(commits, asOfUtc);
        if (concentration is { } c)
        {
            values.Add(new MetricSample(FrameworkCheckKeys.MetricCommitWeekConcentration, null, c));
        }

        var activeWeeks = ContributionMetrics.ActiveWeeks(commits);
        if (activeWeeks is { } w)
        {
            values.Add(new MetricSample(FrameworkCheckKeys.MetricActiveWeeks, null, w));
        }

        var reviewRatio = ContributionMetrics.PullRequestReviewRatioPercent(
            pullRequests.Count, pullRequests.Count(p => p.ReviewCount > 0));

        if (reviewRatio is { } r)
        {
            values.Add(new MetricSample(FrameworkCheckKeys.MetricPrReviewRatio, null, r));
        }

        // `line_coverage` KHÔNG được tính ở đây: nguồn của nó là báo cáo Cobertura XML do CI của
        // nhóm sinh ra (SRS §4.1 interface 4), và hệ thống chưa có đường nhận file đó. Vắng mặt
        // là trạng thái ĐÚNG theo BR-34 — nhận định TC5 sẽ hiện "thiếu bằng chứng" thay vì 0%.

        return new MetricCalculationResult(
            members,
            commits,
            values,
            declarations.ToDictionary(d => d.StudentId, d => d.SharePercent),
            commitShare,
            ownedPathShare,
            pullRequests.Count,
            reviewRatio);
    }
}

/// <summary>Một số đo đã tính: khoá metric, sinh viên (nếu có) và giá trị.</summary>
/// <param name="MetricKey"><c>MetricDefinitions.Key</c>.</param>
/// <param name="StudentId"><c>null</c> = số đo của cả nhóm.</param>
/// <param name="Value">Giá trị.</param>
public sealed record MetricSample(string MetricKey, int? StudentId, decimal Value);

/// <summary>
/// Kết quả một lần tính: các số đo cần lưu, cộng với dữ liệu trung gian mà dashboard và cảnh báo
/// sớm dùng lại.
/// </summary>
/// <remarks>
/// Trả cả dữ liệu trung gian chứ không chỉ <see cref="Values"/>, để dashboard (FR-ANL-03) và
/// cảnh báo sớm (FR-ANL-04) không phải nạp và tính lại. Nếu chúng tính lại thì ba đường sẽ lệch
/// nhau — đúng thứ gom phép tính vào một service để tránh.
/// </remarks>
/// <param name="Members">Thành viên nhóm, theo thứ tự mã sinh viên.</param>
/// <param name="Commits">Commit đã ghép với sinh viên.</param>
/// <param name="Values">Các số đo cần lưu vào <c>MetricValues</c>.</param>
/// <param name="DeclaredSharePercent">Tỉ lệ KHAI theo từng sinh viên; thiếu người chưa khai.</param>
/// <param name="CommitSharePercent">Tỉ lệ commit THẬT theo từng sinh viên.</param>
/// <param name="OwnedPathCommitSharePercent">Tỉ lệ commit trong vùng đã khai, theo từng sinh viên.</param>
/// <param name="PullRequestCount">Tổng pull request đã đồng bộ.</param>
/// <param name="PullRequestReviewRatioPercent">Tỉ lệ pull request có review; <c>null</c> khi chưa có cái nào.</param>
public sealed record MetricCalculationResult(
    IReadOnlyList<TeamMemberIdentity> Members,
    IReadOnlyList<CommitFact> Commits,
    IReadOnlyList<MetricSample> Values,
    IReadOnlyDictionary<int, decimal> DeclaredSharePercent,
    IReadOnlyDictionary<int, decimal> CommitSharePercent,
    IReadOnlyDictionary<int, decimal> OwnedPathCommitSharePercent,
    int PullRequestCount,
    decimal? PullRequestReviewRatioPercent);
