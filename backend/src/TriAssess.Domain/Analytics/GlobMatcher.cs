using System.Text;
using System.Text.RegularExpressions;

namespace TriAssess.Domain.Analytics;

/// <summary>
/// Khớp một đường dẫn với mẫu glob mà sinh viên khai ở bảng đóng góp
/// (<c>ContributionDeclarations.OwnedPaths</c>, FR-OBS-02) — nền của metric
/// <c>owned_path_commit_share</c> và nhận định <c>A1</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao viết tay thay vì dùng một thư viện.</b> Domain không tham chiếu package nào
/// (CLAUDE.md §2). Và tập cú pháp cần hỗ trợ rất nhỏ: sinh viên khai những mẫu như
/// <c>backend/src/Scheduling/**</c> hoặc <c>*.sql</c>, không khai <c>{a,b}</c> hay lớp ký tự.
/// </para>
/// <para>
/// <b>Ba ký tự đặc biệt, và sự khác nhau giữa <c>*</c> và <c>**</c> là chỗ phải đúng:</b>
/// </para>
/// <list type="table">
/// <item><term><c>?</c></term><description>một ký tự, KHÔNG phải <c>/</c>.</description></item>
/// <item>
/// <term><c>*</c></term>
/// <description>
/// không hoặc nhiều ký tự trong MỘT đoạn đường dẫn — không vượt qua <c>/</c>. Nhờ vậy
/// <c>src/*.cs</c> không khớp <c>src/a/b.cs</c>, đúng như người khai mong đợi.
/// </description>
/// </item>
/// <item>
/// <term><c>**</c></term>
/// <description>
/// không hoặc nhiều đoạn, VƯỢT QUA <c>/</c>. <c>a/**</c> khớp cả <c>a/b.cs</c> và
/// <c>a/b/c/d.cs</c>, và khớp cả chính <c>a</c> — vì người khai phụ trách một thư mục thì họ
/// phụ trách mọi thứ bên dưới nó.
/// </description>
/// </item>
/// </list>
/// <para>
/// <b>Mẫu không có ký tự đặc biệt nào được coi là TIỀN TỐ thư mục.</b> Người khai
/// <c>backend/src/Scheduling</c> rõ ràng muốn nói cả thư mục đó, không phải một file trùng tên
/// không có phần mở rộng. Yêu cầu họ nhớ viết <c>/**</c> là cách chắc chắn để A1 không có bằng
/// chứng chỉ vì một lỗi cú pháp mà không ai báo.
/// </para>
/// <para>
/// Ở Domain vì đây là một phép tính thuần và vì <b>hai chỗ phải cho cùng câu trả lời</b>: metric
/// <c>owned_path_commit_share</c> lúc chụp snapshot (FR-ANL-02) và phần
/// <i>"tỉ lệ khai so với commit thật"</i> của hồ sơ minh chứng (FR-OBS-08). Hai cách khớp khác
/// nhau sẽ cho hội đồng hai con số khác nhau về cùng một người.
/// </para>
/// </remarks>
public static class GlobMatcher
{
    /// <summary>
    /// Giới hạn độ dài mẫu đưa vào biên dịch regex.
    /// </summary>
    /// <remarks>
    /// Không phải ngưỡng nghiệp vụ (NFR-21) mà là một chặn tài nguyên: mẫu đến từ textarea của
    /// người dùng, và một mẫu dài bất thường chỉ có thể là dữ liệu rác hoặc một lần thử làm
    /// chậm hệ thống. Mẫu dài hơn thì không khớp gì, chứ không ném.
    /// </remarks>
    public const int MaxPatternLength = 400;

    /// <summary>
    /// Thời gian tối đa cho một lần khớp — lưới an toàn của regex sinh từ dữ liệu người dùng.
    /// </summary>
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// <paramref name="path"/> có khớp ÍT NHẤT MỘT mẫu trong <paramref name="patterns"/> không.
    /// Không có mẫu nào thì <c>false</c> — "chưa khai" không phải "khai tất cả".
    /// </summary>
    public static bool MatchesAny(string? path, IReadOnlyCollection<string> patterns)
    {
        if (string.IsNullOrWhiteSpace(path) || patterns.Count == 0) return false;

        foreach (var pattern in patterns)
        {
            if (Matches(path, pattern)) return true;
        }

        return false;
    }

    /// <summary>Một đường dẫn có khớp MỘT mẫu glob không.</summary>
    public static bool Matches(string? path, string? pattern)
    {
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(pattern)) return false;
        if (pattern.Length > MaxPatternLength) return false;

        var normalizedPath = Normalize(path);
        var normalizedPattern = Normalize(pattern);

        // Mẫu không có ký tự đặc biệt: coi là tiền tố thư mục — xem phần ghi chú của lớp.
        if (!HasWildcard(normalizedPattern))
        {
            return normalizedPath.Equals(normalizedPattern, StringComparison.OrdinalIgnoreCase)
                || normalizedPath.StartsWith(normalizedPattern + "/", StringComparison.OrdinalIgnoreCase);
        }

        try
        {
            return Regex.IsMatch(
                normalizedPath,
                ToRegexPattern(normalizedPattern),
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                MatchTimeout);
        }
        catch (RegexMatchTimeoutException)
        {
            // Hết thời gian thì coi như KHÔNG khớp: metric thiếu một commit còn hơn gán sai công
            // của một người, và snapshot vẫn chạy xong (NFR-10).
            return false;
        }
    }

    /// <summary>
    /// Bỏ dấu <c>/</c> đầu và cuối, và đổi <c>\</c> thành <c>/</c>.
    /// </summary>
    /// <remarks>
    /// Người khai gõ tay trên Windows thường dùng <c>\</c>, còn GitHub luôn trả <c>/</c>. Chuẩn
    /// hoá ở đây chứ không ở chỗ ghi, vì dữ liệu đã khai của các kỳ trước không sửa lại được.
    /// </remarks>
    private static string Normalize(string value) =>
        value.Replace('\\', '/').Trim().Trim('/');

    private static bool HasWildcard(string pattern) =>
        pattern.Contains('*', StringComparison.Ordinal)
        || pattern.Contains('?', StringComparison.Ordinal);

    /// <summary>
    /// Dịch glob sang regex. Mọi ký tự khác <c>*</c> và <c>?</c> đều được escape, nên không có
    /// ký tự nào của người dùng lọt vào regex với nghĩa đặc biệt.
    /// </summary>
    private static string ToRegexPattern(string pattern)
    {
        var builder = new StringBuilder("^");

        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];

            switch (c)
            {
                case '?':
                    builder.Append("[^/]");
                    break;

                case '*' when i + 1 < pattern.Length && pattern[i + 1] == '*':
                    i++;

                    // `a/**` phải khớp cả chính `a`, nên dấu `/` đứng trước `**` được gộp vào phần
                    // tuỳ chọn thay vì bắt buộc.
                    if (builder.Length > 1 && builder[^1] == '/')
                    {
                        builder.Length--;
                        builder.Append("(?:/.*)?");
                    }
                    else
                    {
                        builder.Append(".*");
                    }

                    // `**/` đã được phần trên phủ; bỏ dấu `/` ngay sau để không đòi hai dấu.
                    if (i + 1 < pattern.Length && pattern[i + 1] == '/') i++;

                    break;

                case '*':
                    builder.Append("[^/]*");
                    break;

                default:
                    builder.Append(Regex.Escape(c.ToString()));
                    break;
            }
        }

        return builder.Append('$').ToString();
    }
}
