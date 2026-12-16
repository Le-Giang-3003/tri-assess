using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TriAssess.Application.AiAssessment.Common;

/// <summary>
/// FR-AI-02 · Phần "trích cấu trúc code XÁC ĐỊNH" của SRS §3.10.1: lọc rác khỏi danh sách đường
/// dẫn, xếp thứ tự theo độ liên quan, và tìm file ứng viên cho từng use case.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-22 (chỉ nhìn cấu trúc sản phẩm, không nhìn ai viết) · BR-34 (không đoán).
/// </para>
/// <para>
/// <b>Vì sao cần.</b> Danh sách trước đây cắt cứng ở 2.000 đường dẫn sau khi sắp theo bảng chữ cái,
/// nên một repository có <c>node_modules/</c> hay <c>bin/</c> bị commit nhầm dùng hết chỗ cho rác
/// và model chỉ thấy thứ vô nghĩa — một lỗi im lặng vì kết luận vẫn ra, chỉ là sai.
/// </para>
/// <para>
/// <b>So khớp theo TỪ KHOÁ chỉ là gợi ý, không phải kết luận.</b> Tên use case tiếng Việt và tên
/// file tiếng Anh không có từ chung (<i>"Đặt lịch hẹn"</i> ↔ <c>AppointmentService.cs</c>), nên
/// "không có file ứng viên" KHÔNG có nghĩa là không có code — việc bắc cầu hai ngôn ngữ là phần
/// model làm được mà từ khoá thì không. Vì vậy phần gợi ý được đưa kèm CHỨ KHÔNG thay danh sách
/// đầy đủ, và lời dẫn trong prompt nói rõ giới hạn đó.
/// </para>
/// </remarks>
public static partial class CodeInventory
{
    /// <summary>Thư mục sinh ra bởi công cụ build hoặc gói phụ thuộc — không phải mã của nhóm.</summary>
    // shortcut: danh sách cố định, đủ cho .NET/Node/Java/Python phổ biến; thêm khi gặp stack khác.
    private static readonly HashSet<string> NoiseDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "node_modules", "bin", "obj", "dist", "build", "out", "target", ".git", ".vs", ".idea",
        ".vscode", "vendor", "packages", "__pycache__", ".next", ".nuxt", "coverage", "wwwroot",
        ".gradle", "venv", ".venv",
    };

    /// <summary>Đuôi file không mang logic: ảnh, font, nhị phân, khoá phiên bản, map.</summary>
    private static readonly HashSet<string> NoiseExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".svg", ".ico", ".webp", ".woff", ".woff2", ".ttf",
        ".eot", ".dll", ".exe", ".pdb", ".so", ".class", ".jar", ".map", ".lock", ".pdf",
        ".zip", ".mp4", ".mp3",
    };

    private static readonly HashSet<string> NoiseFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "package-lock.json", "yarn.lock", "pnpm-lock.yaml", "composer.lock", "gradlew",
        "gradlew.bat", ".gitignore", ".gitattributes",
    };

    /// <summary>Từ nối vô nghĩa khi so khớp, cả tiếng Anh lẫn tiếng Việt (đã bỏ dấu).</summary>
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "use", "case", "the", "and", "for", "with", "from", "into", "cua", "cho", "cac", "mot",
        "nhung", "khi", "voi", "trong", "den", "tu", "va", "la", "co", "duoc", "src", "main",
        "app", "index", "test", "tests", "spec",

        // Động từ CHUNG của use case (en + vi không dấu): trùng "view" giữa "View invoice" và
        // ScheduleViewController không nói gì về hoá đơn. Đo được: không loại chúng thì hai use case
        // chưa có code bị tính là có, chỉ vì cùng chữ "view".
        "view", "manage", "create", "update", "delete", "get", "list", "add", "edit", "show",
        "send", "make", "generate", "export", "upload", "download",
        "xem", "quan", "tao", "gui", "them", "sua", "xoa", "xuat",
    };

    /// <summary>File này có phải rác không phải mã của nhóm.</summary>
    public static bool IsNoise(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return true;

        var normalised = path.Replace('\\', '/');
        var segments = normalised.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0) return true;

        // Mọi đoạn TRỪ đoạn cuối là thư mục.
        for (var i = 0; i < segments.Length - 1; i++)
        {
            if (NoiseDirectories.Contains(segments[i])) return true;
        }

        var fileName = segments[^1];

        return NoiseFileNames.Contains(fileName)
            || NoiseExtensions.Contains(Path.GetExtension(fileName))
            || fileName.EndsWith(".min.js", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Tách văn bản thành từ khoá: bỏ dấu tiếng Việt, tách camelCase / snake / kebab / đường dẫn,
    /// bỏ từ nối, cắt số nhiều. Hàm thuần nên unit test gọi trực tiếp.
    /// </summary>
    public static IReadOnlyList<string> Tokens(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];

        var unaccented = RemoveDiacritics(text);
        var spaced = CamelBoundary().Replace(unaccented, "$1 $2");

        return NonAlphanumeric()
            .Split(spaced.ToLowerInvariant())
            .Select(Stem)
            .Where(t => t.Length >= 3 && !StopWords.Contains(t))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Giữ tối đa <paramref name="cap"/> đường dẫn: bỏ rác, đưa file có từ khoá trùng với use case
    /// lên đầu, rồi lấp phần còn lại theo bảng chữ cái. Kết quả xác định.
    /// </summary>
    /// <remarks>
    /// Chỉ SẮP LẠI trước khi cắt — không bao giờ loại một file vì nó "không liên quan", vì liên
    /// quan hay không là việc của model, và một use case tên tiếng Việt không có từ chung nào.
    /// </remarks>
    public static IReadOnlyList<string> Select(
        IEnumerable<string> paths,
        IReadOnlyCollection<string> useCaseNames,
        int cap)
    {
        var useful = paths
            .Where(p => !IsNoise(p))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToList();

        if (useful.Count <= cap) return useful;

        var wanted = useCaseNames
            .SelectMany(Tokens)
            .ToHashSet(StringComparer.Ordinal);

        var relevant = useful.Where(p => Tokens(p).Any(wanted.Contains)).ToList();
        var relevantSet = relevant.ToHashSet(StringComparer.Ordinal);

        return relevant
            .Concat(useful.Where(p => !relevantSet.Contains(p)))
            .Take(cap)
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// File ứng viên cho một use case: những file có ít nhất một từ khoá trùng. Xếp theo số từ
    /// khoá trùng giảm dần rồi theo bảng chữ cái, cắt ở <paramref name="max"/>.
    /// </summary>
    public static IReadOnlyList<string> CandidatesFor(
        string useCaseName,
        IEnumerable<string> paths,
        int max)
    {
        var wanted = Tokens(useCaseName).ToHashSet(StringComparer.Ordinal);

        if (wanted.Count == 0) return [];

        return paths
            .Select(p => (Path: p, Hits: Tokens(p).Count(wanted.Contains)))
            .Where(x => x.Hits > 0)
            .OrderByDescending(x => x.Hits)
            .ThenBy(x => x.Path, StringComparer.Ordinal)
            .Take(max)
            .Select(x => x.Path)
            .ToList();
    }

    /// <summary>Cắt số nhiều và đuôi thông dụng để <i>booking</i> và <i>bookings</i> trùng nhau.</summary>
    private static string Stem(string token)
    {
        // Số nhiều TRƯỚC, đuôi -ing SAU: bookings → booking → book, nên cả hai dạng trùng nhau.
        if (token.Length > 4 && token.EndsWith("ies", StringComparison.Ordinal))
        {
            token = token[..^3] + "y";
        }
        else if (token.Length > 3 && token.EndsWith('s') && !token.EndsWith("ss", StringComparison.Ordinal))
        {
            token = token[..^1];
        }

        return token.Length > 5 && token.EndsWith("ing", StringComparison.Ordinal) ? token[..^3] : token;
    }

    private static string RemoveDiacritics(string text)
    {
        // `đ` không có dạng phân rã trong Unicode nên NormalizationForm.FormD không bỏ được nó.
        var replaced = text.Replace('đ', 'd').Replace('Đ', 'D');
        var decomposed = replaced.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) builder.Append(c);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    [GeneratedRegex(@"([a-z0-9])([A-Z])", RegexOptions.CultureInvariant)]
    private static partial Regex CamelBoundary();

    [GeneratedRegex(@"[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex NonAlphanumeric();
}
