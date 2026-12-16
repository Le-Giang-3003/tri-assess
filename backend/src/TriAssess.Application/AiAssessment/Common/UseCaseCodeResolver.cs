using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Registration;

namespace TriAssess.Application.AiAssessment.Common;

/// <summary>
/// FR-AI-02 · Biến câu trả lời THEO TỪNG use case của model thành kết luận đã kiểm chứng và một tỉ
/// lệ do CODE tính — model không được tự đếm.
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-22 · BR-34.
/// </para>
/// <para>
/// <b>Vì sao.</b> Đo trên cùng một đầu vào, model tự đếm "bao nhiêu trên 20 use case có code" ra
/// 0.75, 0.5 và 0.35 ở ba lần chạy (đáp án đúng 0.5): nhẩm 20 mục là việc model làm kém và không
/// ai kiểm lại được. Nên model chỉ phán TỪNG use case một, còn tỉ lệ là phép chia ở đây.
/// </para>
/// <para>
/// <b>"Có code" phải kèm một file CÓ THẬT.</b> Use case model nói có code mà không dẫn nổi một
/// đường dẫn nằm trong danh sách đã gửi thì KHÔNG phải <c>Found</c> mà là <c>Unknown</c>: không đủ
/// căn cứ để nói "có", cũng không đủ để nói "không" (BR-34). Chỉ khi model nói rõ "không có" thì mới
/// là <c>NotFound</c>.
/// </para>
/// <para>
/// Mẫu số là SỐ USE CASE ĐÃ ĐĂNG KÝ, không phải số model trả lời: use case model bỏ sót không được
/// làm tỉ lệ đẹp lên.
/// </para>
/// </remarks>
public static class UseCaseCodeResolver
{
    /// <summary>Một mục model trả về cho một use case.</summary>
    public sealed record RawMatch(string? UseCaseCode, bool? HasCode, IReadOnlyList<string> Files);

    /// <summary>Kết quả đã kiểm chứng.</summary>
    /// <param name="Verdicts">Một phần tử cho mỗi use case đã đăng ký.</param>
    /// <param name="Ratio">Tỉ lệ <c>Found</c> trên số use case đã đăng ký; <c>null</c> khi không kết luận.</param>
    /// <param name="Evidence">Các file đã kiểm chứng của những use case <c>Found</c>.</param>
    public sealed record Resolution(
        IReadOnlyList<AiUseCaseCodeVerdict> Verdicts,
        decimal? Ratio,
        IReadOnlyList<string> Evidence);

    /// <summary>Số file minh chứng tối đa giữ lại cho cả kiểm.</summary>
    public const int MaxEvidenceFiles = 20;

    public static Resolution Resolve(IEnumerable<RawMatch> raw, AiAssessmentRequest request)
    {
        var useCases = request.RegisteredUseCases;
        if (useCases.Count == 0 || request.CodeInventory.Count == 0)
        {
            return new Resolution([], null, []);
        }

        // Chỉ danh sách code mới là minh chứng hợp lệ cho "use case có code" — tên tài liệu hay mã
        // use case thì không.
        var codeOnly = request with { Documents = [], RegisteredUseCases = [] };

        var codes = useCases.Select(u => u.Code).ToList();

        // Mô hình hay chép CẢ DÒNG ("UC-01: Đăng ký tài khoản (3 transaction)") thay vì chỉ mã, nên
        // nhận ra mã ở ĐẦU chuỗi thay vì đòi khớp nguyên chuỗi — nếu không use case rơi về Unknown.
        var byCode = new Dictionary<string, RawMatch>(StringComparer.OrdinalIgnoreCase);

        foreach (var match in raw)
        {
            var code = LeadingCode(match.UseCaseCode, codes);

            if (code is not null) byCode.TryAdd(code, match);
        }

        var verdicts = new List<AiUseCaseCodeVerdict>(useCases.Count);
        var evidence = new List<string>();

        foreach (var useCase in useCases)
        {
            byCode.TryGetValue(useCase.Code, out var match);

            var state = (match?.HasCode) switch
            {
                false => AiCodeEvidenceStates.NotFound,
                true => RelevantTo(useCase.Name, AiEvidenceVerifier.KeepVerified(match!.Files, codeOnly))
                    is { Count: > 0 } verified
                    ? AddEvidence(evidence, verified)
                    : AiCodeEvidenceStates.Unknown,
                _ => AiCodeEvidenceStates.Unknown,
            };

            verdicts.Add(new AiUseCaseCodeVerdict(useCase.Code, state));
        }

        var concluded = verdicts.Any(v => v.State != AiCodeEvidenceStates.Unknown);
        var found = verdicts.Count(v => v.State == AiCodeEvidenceStates.Found);

        return new Resolution(
            verdicts,
            concluded ? Math.Round((decimal)found / useCases.Count, 4) : null,
            evidence.Distinct(StringComparer.Ordinal).Take(MaxEvidenceFiles).ToList());
    }

    /// <summary>
    /// Chỉ giữ file có từ khoá trùng với tên use case — nhưng CHỈ khi tên use case là tiếng Anh.
    /// </summary>
    /// <remarks>
    /// File "có thật" chưa đủ: đo được model dẫn <c>AppointmentBookingService.cs</c> làm bằng chứng
    /// cho use case thanh toán, kéo tỉ lệ từ 0.5 lên 0.65. Với tên tiếng Anh, từ khoá kiểm được
    /// điều đó. Tên tiếng Việt thì từ khoá không có từ chung với file tiếng Anh, nên bỏ qua phép
    /// kiểm này thay vì loại oan — giới hạn đã biết, xem <see cref="CodeInventory"/>.
    /// </remarks>
    // shortcut: "tiếng Anh" = chỉ gồm ký tự ASCII; tên tiếng Việt không dấu bị coi là tiếng Anh nên
    // bị kiểm chặt hơn (an toàn hơn là lỏng hơn). Nâng cấp khi có bộ nhận diện ngôn ngữ.
    private static IReadOnlyList<string> RelevantTo(string useCaseName, IReadOnlyList<string> files)
    {
        if (useCaseName.Any(c => c > 127)) return files;

        var wanted = CodeInventory.Tokens(useCaseName).ToHashSet(StringComparer.Ordinal);

        // Tên không còn từ khoá nào (toàn từ nối) thì không có gì để kiểm.
        if (wanted.Count == 0) return files;

        return files.Where(f => CodeInventory.Tokens(f).Any(wanted.Contains)).ToList();
    }

    /// <summary>
    /// Mã use case đứng ở ĐẦU chuỗi (đúng ranh giới, mã dài thắng mã ngắn: UC-10 không bị đọc là
    /// UC-1); <c>null</c> khi không có mã nào.
    /// </summary>
    private static string? LeadingCode(string? text, IReadOnlyList<string> codes)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var trimmed = text.Trim();

        return codes
            .Where(c => trimmed.StartsWith(c, StringComparison.OrdinalIgnoreCase)
                && (trimmed.Length == c.Length || !char.IsLetterOrDigit(trimmed[c.Length])))
            .OrderByDescending(c => c.Length)
            .FirstOrDefault();
    }

    private static string AddEvidence(List<string> evidence, IReadOnlyList<string> verified)
    {
        evidence.AddRange(verified);

        return AiCodeEvidenceStates.Found;
    }
}
