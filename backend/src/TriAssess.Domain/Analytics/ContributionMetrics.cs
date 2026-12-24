using System.Globalization;

namespace TriAssess.Domain.Analytics;

/// <summary>
/// Một commit đã được GHÉP với sinh viên — đầu vào thuần của mọi phép tính metric.
/// </summary>
/// <remarks>
/// <para>
/// Việc ghép <c>AuthorLogin</c> → <c>Students.GitHubUsername</c> xảy ra ở Application vì nó cần
/// truy vấn; Domain chỉ nhận kết quả. Nhờ vậy mọi phép tính dưới đây là hàm thuần và test được
/// mà không cần database (NFR-17).
/// </para>
/// <para>
/// <see cref="StudentId"/> là <c>null</c> khi commit không ghép được với thành viên nào — tác giả
/// chưa khai GitHub username, hoặc commit do một người ngoài nhóm đẩy lên. Commit đó VẪN nằm
/// trong mẫu số của <c>commit_share</c>: nó là công việc thật trên sản phẩm, và loại nó ra sẽ làm
/// tổng tỉ lệ của nhóm vượt 100 và che mất chuyện có người ngoài đóng góp.
/// </para>
/// </remarks>
/// <param name="Sha">SHA của commit — danh tính để đếm không trùng.</param>
/// <param name="StudentId"><c>Students.UserId</c> đã ghép, hoặc <c>null</c>.</param>
/// <param name="CommittedAt">Thời điểm commit, UTC.</param>
/// <param name="IsMerge">Commit merge — bị loại khỏi mọi metric đóng góp (FR-ANL-03).</param>
/// <param name="Paths">Các đường dẫn commit chạm vào; rỗng khi chưa đồng bộ được danh sách file.</param>
public sealed record CommitFact(
    string Sha,
    int? StudentId,
    DateTime CommittedAt,
    bool IsMerge,
    IReadOnlyList<string> Paths);

/// <summary>
/// Sáu phép tính của Analytics Engine, viết thành hàm thuần (FR-ANL-03).
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao cả bộ nằm ở Domain.</b> FR-ANL-03 mở đầu bằng một câu ràng buộc thiết kế:
/// <i>"Analytics Engine là tất định và không dùng AI, nhờ vậy nó đứng được như bằng chứng trước
/// hội đồng"</i>. Tất định nghĩa là cùng đầu vào cho cùng kết quả, mãi mãi — kể cả khi chạy lại
/// sau một kỳ. Hàm thuần không đọc database, không đọc đồng hồ, không đọc cấu hình là cách duy
/// nhất bảo đảm điều đó, và cũng là cách để bộ test chứng minh được nó.
/// </para>
/// <para>
/// <b>Mọi hàm trả <c>null</c> khi không có dữ liệu, không trả <c>0</c>.</b> BR-34 phân biệt
/// <i>"chưa đo được"</i> với <i>"đo được và bằng 0"</i>: nhóm chưa dùng pull request nào và nhóm
/// dùng mà không ai review dẫn tới hai câu hỏi khác nhau của hội đồng. <c>MetricValues</c> không
/// có dòng nào mang nghĩa "không đo được" — thiếu dữ liệu thì KHÔNG ghi dòng nào.
/// </para>
/// <para>
/// <b>Không hàm nào kết luận đạt hay không đạt</b> (BR-08). Ngưỡng đạt nằm ở
/// <c>ClaimSources.PassThreshold</c> và do PM cấu hình (NFR-21); ở đây chỉ có số đo.
/// </para>
/// </remarks>
public static class ContributionMetrics
{
    /// <summary>Số chữ số thập phân của mọi metric — đúng bằng <c>decimal(18,4)</c> của cột.</summary>
    /// <remarks>
    /// Làm tròn ở Domain chứ không để database làm: hai nơi làm tròn khác nhau thì con số trong
    /// response và con số đã lưu lệch nhau, và hội đồng sẽ thấy hai giá trị cho cùng một metric.
    /// </remarks>
    public const int ValueDecimals = 4;

    /// <summary>Commit tính vào metric đóng góp: KHÔNG phải merge (FR-ANL-03).</summary>
    public static IReadOnlyList<CommitFact> Contributing(IEnumerable<CommitFact> commits) =>
        commits.Where(c => !c.IsMerge).ToList();

    /// <summary>
    /// <c>commit_share</c> · Tỉ lệ commit của từng sinh viên trên tổng commit không merge của
    /// nhóm (nuôi <c>C4</c>, <c>R2-05</c>).
    /// </summary>
    /// <remarks>
    /// Chỉ trả dòng cho sinh viên trong <paramref name="studentIds"/>, kể cả khi họ có 0 commit —
    /// <b>0% là một số đo thật và là số đo quan trọng nhất của C4</b>: một thành viên khai 25%
    /// mà commit 0% chính là chênh lệch mà nhận định đó tồn tại để phát hiện. Ngược lại, commit
    /// không ghép được với ai thì không sinh dòng nào nhưng vẫn nằm trong MẪU SỐ.
    /// </remarks>
    /// <returns>Rỗng khi nhóm chưa có commit không merge nào.</returns>
    public static IReadOnlyDictionary<int, decimal> CommitSharePercent(
        IEnumerable<CommitFact> commits,
        IReadOnlyCollection<int> studentIds)
    {
        var contributing = Contributing(commits);
        if (contributing.Count == 0) return new Dictionary<int, decimal>();

        var byStudent = contributing
            .Where(c => c.StudentId is not null)
            .GroupBy(c => c.StudentId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        return studentIds.ToDictionary(
            id => id,
            id => Percent(byStudent.TryGetValue(id, out var n) ? n : 0, contributing.Count));
    }

    /// <summary>
    /// <c>owned_path_commit_share</c> · Trong các commit chạm vào đường dẫn mà sinh viên khai phụ
    /// trách, bao nhiêu phần trăm do chính người đó viết (nuôi <c>A1</c>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Đây KHÔNG phải <c>commit_share</c> lọc theo đường dẫn. Mẫu số là <i>mọi commit chạm vào
    /// vùng người đó khai</i>, nên metric trả lời đúng câu hỏi của A1: <i>"phần anh nhận là của
    /// anh, có đúng do anh làm không"</i>. Một người khai phụ trách một module mà 90% commit của
    /// module đó do người khác viết sẽ hiện ra ở đây, trong khi <c>commit_share</c> của họ vẫn có
    /// thể đẹp.
    /// </para>
    /// <para>
    /// Sinh viên không khai mẫu nào, hoặc khai mà không commit nào chạm vùng đó, thì KHÔNG có dòng
    /// — không phải 0%. Cả hai trường hợp đều là <i>thiếu bằng chứng</i> chứ không phải
    /// <i>bằng chứng xấu</i>, và BR-34 đòi phân biệt.
    /// </para>
    /// </remarks>
    public static IReadOnlyDictionary<int, decimal> OwnedPathCommitSharePercent(
        IEnumerable<CommitFact> commits,
        IReadOnlyDictionary<int, IReadOnlyList<string>> ownedPathsByStudent)
    {
        var contributing = Contributing(commits);
        var result = new Dictionary<int, decimal>();

        foreach (var (studentId, patterns) in ownedPathsByStudent)
        {
            if (patterns.Count == 0) continue;

            var touching = contributing
                .Where(c => c.Paths.Any(p => GlobMatcher.MatchesAny(p, patterns)))
                .ToList();

            if (touching.Count == 0) continue;

            var mine = touching.Count(c => c.StudentId == studentId);

            result[studentId] = Percent(mine, touching.Count);
        }

        return result;
    }

    /// <summary>
    /// <c>commit_week_concentration</c> · Tỉ lệ commit rơi vào
    /// <see cref="MetricCatalog.MetricCommitWeekConcentrationWeeks"/> tuần cuối trước
    /// <paramref name="asOfUtc"/> (nuôi <c>TC2</c>).
    /// </summary>
    /// <remarks>
    /// Cửa sổ tính bằng NGÀY (7 × số tuần) chứ không bằng số tuần ISO, để kết quả không nhảy chỉ
    /// vì mốc chụp rơi vào thứ Hai hay Chủ nhật.
    /// </remarks>
    /// <returns><c>null</c> khi nhóm chưa có commit không merge nào.</returns>
    public static decimal? WeekConcentrationPercent(
        IEnumerable<CommitFact> commits,
        DateTime asOfUtc,
        int weeks = MetricCatalog.MetricCommitWeekConcentrationWeeks)
    {
        var contributing = Contributing(commits);
        if (contributing.Count == 0) return null;

        var windowStart = asOfUtc.AddDays(-7 * weeks);
        var inWindow = contributing.Count(c => c.CommittedAt > windowStart && c.CommittedAt <= asOfUtc);

        return Percent(inWindow, contributing.Count);
    }

    /// <summary>
    /// <c>active_weeks</c> · Số tuần ISO khác nhau có ít nhất một commit không merge (nuôi
    /// <c>TC2</c> và cảnh báo sớm của FR-ANL-04).
    /// </summary>
    /// <returns><c>null</c> khi nhóm chưa có commit không merge nào.</returns>
    public static decimal? ActiveWeeks(IEnumerable<CommitFact> commits)
    {
        var contributing = Contributing(commits);
        if (contributing.Count == 0) return null;

        return contributing
            .Select(c => IsoWeekKey(c.CommittedAt))
            .Distinct()
            .Count();
    }

    /// <summary>
    /// <c>pr_review_ratio</c> · Tỉ lệ pull request có ít nhất một review (tham khảo cho
    /// <c>TC2</c>).
    /// </summary>
    /// <returns>
    /// <c>null</c> khi nhóm chưa có pull request nào — xem phần ghi chú của lớp về <c>null</c> và
    /// <c>0</c>.
    /// </returns>
    public static decimal? PullRequestReviewRatioPercent(int totalPullRequests, int reviewedPullRequests) =>
        totalPullRequests == 0 ? null : Percent(reviewedPullRequests, totalPullRequests);

    /// <summary>
    /// Số commit không merge theo từng tuần ISO, theo thứ tự thời gian — nguồn của biểu đồ
    /// timeline trong hồ sơ minh chứng (FR-OBS-08) và dashboard (FR-ANL-03).
    /// </summary>
    public static IReadOnlyList<(int IsoWeek, DateOnly WeekStart, int CommitCount)> WeeklyCommitCounts(
        IEnumerable<CommitFact> commits) =>
        Contributing(commits)
            .GroupBy(c => IsoWeekKey(c.CommittedAt))
            .OrderBy(g => g.Key.Year)
            .ThenBy(g => g.Key.Week)
            .Select(g => (g.Key.Week, WeekStart(g.Key), g.Count()))
            .ToList();

    /// <summary>
    /// Số commit không merge theo từng tuần ISO của TỪNG sinh viên — cột
    /// <i>"phân bố commit theo tuần của từng sinh viên"</i> của dashboard (FR-ANL-03).
    /// </summary>
    public static IReadOnlyList<(int StudentId, int IsoWeek, DateOnly WeekStart, int CommitCount)>
        WeeklyCommitCountsByStudent(IEnumerable<CommitFact> commits) =>
        Contributing(commits)
            .Where(c => c.StudentId is not null)
            .GroupBy(c => (StudentId: c.StudentId!.Value, Key: IsoWeekKey(c.CommittedAt)))
            .OrderBy(g => g.Key.StudentId)
            .ThenBy(g => g.Key.Key.Year)
            .ThenBy(g => g.Key.Key.Week)
            .Select(g => (g.Key.StudentId, g.Key.Key.Week, WeekStart(g.Key.Key), g.Count()))
            .ToList();

    /// <summary>
    /// Tuần ISO của một thời điểm, kèm NĂM ISO.
    /// </summary>
    /// <remarks>
    /// Phải mang cả năm: tuần 1 của hai năm liền nhau là hai tuần khác nhau, và một kỳ học bắc
    /// qua Tết dương lịch sẽ đếm thiếu nếu chỉ dùng số tuần. Số tuần trả ra API cũng không nói
    /// được năm, nên nó luôn đi kèm <see cref="WeekStart"/>.
    /// </remarks>
    private static (int Year, int Week) IsoWeekKey(DateTime instant) =>
        (ISOWeek.GetYear(instant), ISOWeek.GetWeekOfYear(instant));

    /// <summary>Thứ Hai đầu tuần ISO — nhãn ngày của biểu đồ theo tuần.</summary>
    private static DateOnly WeekStart((int Year, int Week) key) =>
        DateOnly.FromDateTime(ISOWeek.ToDateTime(key.Year, key.Week, DayOfWeek.Monday));

    /// <summary>Phần trăm đã làm tròn tới <see cref="ValueDecimals"/> chữ số.</summary>
    private static decimal Percent(int numerator, int denominator) =>
        denominator == 0
            ? 0m
            : Math.Round(numerator * 100m / denominator, ValueDecimals, MidpointRounding.AwayFromZero);
}
