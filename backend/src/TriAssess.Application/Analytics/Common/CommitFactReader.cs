using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Analytics;

namespace TriAssess.Application.Analytics.Common;

/// <summary>
/// Đọc commit đã đồng bộ của một nhóm và GHÉP từng commit với thành viên của nhóm —
/// bước nối duy nhất giữa dữ liệu GitHub và danh sách sinh viên (FR-ANL-03).
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao việc ghép sống ở MỘT service.</b> Ba chỗ cần đúng cùng một phép ghép: snapshot lúc
/// niêm phong (FR-ANL-02), dashboard (FR-ANL-03) và cảnh báo sớm (FR-ANL-04). Ghép lại ở từng
/// chỗ là bảo đảm ba chỗ sẽ cho ba con số khác nhau về cùng một người — và vì đó là con số đi
/// vào nhận định <c>C4</c>, chênh lệch sẽ lộ ra giữa buổi hội đồng.
/// </para>
/// <para>
/// <b>Ghép theo GitHub username, không theo email.</b> <c>Students.GitHubUsername</c> là thứ
/// sinh viên tự khai và Admin gỡ được khi bị chiếm (FR-USR-04); email trong commit thì ai cũng
/// đặt được bằng <c>git config</c>, nên nó không chứng minh được gì. <c>AuthorEmail</c> vẫn được
/// lưu để người đọc đối chiếu bằng mắt, nhưng KHÔNG dùng để ghép tự động.
/// </para>
/// <para>
/// So sánh username KHÔNG phân biệt chữ hoa chữ thường: GitHub coi
/// <c>LeGiang</c> và <c>legiang</c> là một tài khoản, nên ghép phân biệt hoa thường sẽ làm mất
/// commit của chính người đã khai đúng.
/// </para>
/// </remarks>
public sealed class CommitFactReader(IApplicationDbContext db)
{
    /// <summary>
    /// Mọi commit đã đồng bộ của repository, kèm đường dẫn và sinh viên đã ghép.
    /// </summary>
    /// <param name="repositoryId">Repository của nhóm.</param>
    /// <param name="members">Thành viên nhóm và GitHub username họ đã khai.</param>
    /// <param name="untilUtc">
    /// Chỉ lấy commit tới mốc này — <c>null</c> = lấy hết. Snapshot lúc niêm phong truyền
    /// <c>SealedAt</c> vào đây để con số không đổi theo commit đẩy lên sau (BR-19).
    /// </param>
    /// <param name="cancellationToken">Token huỷ.</param>
    public async Task<IReadOnlyList<CommitFact>> ReadAsync(
        int repositoryId,
        IReadOnlyCollection<TeamMemberIdentity> members,
        DateTime? untilUtc,
        CancellationToken cancellationToken)
    {
        var commits = await db.RepoCommits
            .AsNoTracking()
            .Where(c => c.RepositoryId == repositoryId)
            .Where(c => untilUtc == null || c.CommittedAt <= untilUtc)
            .Select(c => new
            {
                c.Sha,
                c.AuthorLogin,
                c.CommittedAt,
                c.IsMerge,
            })
            .ToListAsync(cancellationToken);

        if (commits.Count == 0) return [];

        // Một truy vấn cho TOÀN BỘ đường dẫn thay vì một truy vấn cho mỗi commit: một kỳ có vài
        // nghìn commit, và N+1 ở đây sẽ phá ngưỡng p95 của NFR-01 ngay trên dashboard.
        var pathsByCommit = (await db.RepoCommitFiles
                .AsNoTracking()
                .Where(f => f.RepositoryId == repositoryId)
                .Select(f => new { f.Sha, f.Path })
                .ToListAsync(cancellationToken))
            .GroupBy(f => f.Sha, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<string>)g.Select(f => f.Path).ToList(),
                StringComparer.OrdinalIgnoreCase);

        var studentIdByLogin = members
            .Where(m => !string.IsNullOrWhiteSpace(m.GitHubUsername))
            .GroupBy(m => m.GitHubUsername!, StringComparer.OrdinalIgnoreCase)

            // Hai sinh viên khai cùng một username là chuyện không được xảy ra — unique index có
            // điều kiện trên `Students.GitHubUsername` chặn nó (FR-USR-04). Lấy người đầu là lưới
            // an toàn cho dữ liệu nhập tay từ trước khi có index đó, chứ không phải một luật.
            .ToDictionary(g => g.Key, g => g.First().StudentId, StringComparer.OrdinalIgnoreCase);

        return commits
            .Select(c => new CommitFact(
                c.Sha,
                c.AuthorLogin is not null && studentIdByLogin.TryGetValue(c.AuthorLogin, out var id)
                    ? id
                    : null,
                c.CommittedAt,
                c.IsMerge,
                pathsByCommit.TryGetValue(c.Sha, out var paths) ? paths : []))
            .ToList();
    }

    /// <summary>
    /// Thành viên của một nhóm cùng GitHub username đã khai, theo thứ tự mã sinh viên.
    /// </summary>
    /// <remarks>
    /// Sắp theo <c>StudentCode</c> để mọi màn hình và mọi bản xuất liệt kê thành viên theo cùng
    /// một thứ tự — thứ tự database trả về không có bảo đảm nào.
    /// </remarks>
    public async Task<IReadOnlyList<TeamMemberIdentity>> ReadMembersAsync(
        int teamId,
        CancellationToken cancellationToken) =>
        await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.TeamId == teamId)
            .OrderBy(m => m.Student.StudentCode)
            .Select(m => new TeamMemberIdentity(
                m.StudentId,
                m.Student.User.FullName,
                m.Student.StudentCode,
                m.Student.GitHubUsername,
                m.IsLeader))
            .ToListAsync(cancellationToken);
}

/// <summary>Một thành viên nhóm, đủ thông tin để ghép commit và để hiện lên dashboard.</summary>
/// <param name="StudentId"><c>Students.UserId</c>.</param>
/// <param name="FullName">Họ tên.</param>
/// <param name="StudentCode">Mã sinh viên.</param>
/// <param name="GitHubUsername"><c>null</c> = chưa khai, nên commit của người này không ghép được.</param>
/// <param name="IsLeader">Leader của nhóm (BR-05).</param>
public sealed record TeamMemberIdentity(
    int StudentId,
    string FullName,
    string StudentCode,
    string? GitHubUsername,
    bool IsLeader);
