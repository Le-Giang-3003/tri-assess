using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Framework;

namespace TriAssess.Infrastructure.Ai;

/// <summary>
/// Phân tích câu trả lời của model theo JSON schema của FR-AI-02 — dùng chung cho MỌI nhà cung cấp.
/// </summary>
/// <remarks>
/// <para>
/// <b>Vì sao dùng chung.</b> Hai nhà cung cấp khác nhau ở cách GỬI (header, hình dạng body,
/// endpoint) chứ không khác ở cách ĐỌC: cả hai đều được yêu cầu trả đúng một JSON schema. Nếu mỗi
/// client tự phân tích thì cùng một câu trả lời sẽ cho hai kết quả khác nhau khi một bên được sửa
/// mà bên kia bị quên — và kết quả của hai lần chạy không còn so sánh được, trong khi
/// <c>AiAssessmentRun.IsReusableFor</c> giả định là so sánh được.
/// </para>
/// <para>
/// <b>Cố tình nghiêm, nhưng nghiêm theo TỪNG kiểm.</b> Output không phải JSON đúng schema thì cả lần
/// chạy <c>Failed</c> (FR-AI-02). Một kiểm không có minh chứng kiểm lại được thì chỉ kiểm đó bị bỏ
/// (BR-34, FR-AI-04); lần chạy chỉ <c>Failed</c> khi không còn kiểm nào dùng được.
/// </para>
/// </remarks>
internal static class AiResponseParser
{
    /// <summary>Tuỳ chọn đọc JSON — model không bảo đảm đúng hoa thường của tên field.</summary>
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    /// Phân tích JSON model trả về; KHÔNG khớp schema thì lần chạy là <c>Failed</c> (FR-AI-02).
    /// </summary>
    /// <remarks>
    /// Model được yêu cầu trả JSON thuần, nhưng nó có thể bọc trong khối markdown — hàm này cắt
    /// phần bọc trước khi phân tích. Mọi hình dạng khác bị coi là không khớp schema.
    /// </remarks>
    internal static AiAssessmentResult Parse(
        string text,
        AiAssessmentRequest request,
        int promptTokens,
        int completionTokens,
        ILogger logger)
    {
        var json = ExtractJson(text);

        if (json is null)
        {
            return AiAssessmentResult.Failure(
                "Kết quả của AI không phải JSON nên không khớp JSON schema (FR-AI-02).",
                promptTokens,
                completionTokens);
        }

        AiResponsePayload? payload;

        try
        {
            payload = JsonSerializer.Deserialize<AiResponsePayload>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return AiAssessmentResult.Failure(
                "Kết quả của AI không khớp JSON schema của FR-AI-02.",
                promptTokens,
                completionTokens);
        }

        if (payload?.Checks is null)
        {
            return AiAssessmentResult.Failure(
                "Kết quả của AI thiếu mảng `checks` nên không khớp JSON schema (FR-AI-02).",
                promptTokens,
                completionTokens);
        }

        var requestedKeys = request.Checks.ToDictionary(c => c.CheckKey, StringComparer.Ordinal);
        var checks = new List<AiCheckOutcome>();
        var skipped = new List<string>();
        IReadOnlyList<AiUseCaseCodeVerdict> verdicts = [];

        foreach (var check in payload.Checks)
        {
            if (check.CheckKey is null || !requestedKeys.TryGetValue(check.CheckKey, out var asked))
            {
                // Model trả về một kiểm không ai hỏi: bỏ qua thay vì làm cả lần chạy thất bại —
                // phần hỏi đúng vẫn dùng được, và BR-34 lo phần thiếu.
                continue;
            }

            // Kiểm "use case có code": model chỉ phán TỪNG use case (`useCaseMatches`), còn tỉ lệ do
            // code tính và mỗi "có code" phải kèm một file có thật — xem UseCaseCodeResolver.
            if (asked.CheckKey == FrameworkCheckKeys.AiUseCaseCodeFound)
            {
                var resolution = UseCaseCodeResolver.Resolve(
                    (payload.UseCaseMatches ?? []).Select(m => new UseCaseCodeResolver.RawMatch(
                        m.UseCaseCode,
                        m.HasCode,
                        m.Files?.Where(e => !string.IsNullOrWhiteSpace(e)).ToList() ?? [])),
                    request);

                if (resolution.Ratio is null)
                {
                    skipped.Add(asked.ClaimCode);
                    continue;
                }

                verdicts = resolution.Verdicts;
                checks.Add(new AiCheckOutcome(
                    asked.CheckKey,
                    asked.ClaimCode,
                    null,
                    null,
                    resolution.Ratio,
                    check.Confidence,
                    check.Rationale,
                    resolution.Evidence));

                continue;
            }

            // Một kiểm KHÔNG có kết luận có căn cứ thì bị bỏ RIÊNG, không làm cả run thất bại: các
            // kiểm còn lại vẫn dùng được, và BR-34 biến phần thiếu thành "thiếu bằng chứng". Ba
            // nguyên nhân đều dẫn tới đó: model từ chối kết luận (hợp lệ), kết luận mà không trích
            // dẫn, hoặc trích dẫn thứ không có trong dữ liệu đã gửi — cả hai sau là thứ người xác
            // nhận không kiểm lại được (FR-AI-04).
            var cited = check.EvidenceLocations
                ?.Where(e => !string.IsNullOrWhiteSpace(e))
                .ToList() ?? [];

            var evidence = AiEvidenceVerifier.KeepVerified(cited, request);

            if (evidence.Count == 0)
            {
                skipped.Add(asked.ClaimCode);
                continue;
            }

            checks.Add(new AiCheckOutcome(
                asked.CheckKey,
                asked.ClaimCode,
                check.Level,
                check.YesNo,
                check.Number,
                check.Confidence,
                check.Rationale,
                evidence));
        }

        var findings = (payload.Findings ?? [])
            .Where(f => !string.IsNullOrWhiteSpace(f.Title) && !string.IsNullOrWhiteSpace(f.Detail))
            .Select(f => new AiFindingOutcome(
                f.FindingType ?? AiFindingTypes.Risk,
                f.Severity ?? AiFindingSeverities.Medium,
                f.ClaimCode,
                f.Title!,
                f.Detail!,
                // Nhận xét không làm cả run thất bại: chỉ bỏ vị trí không có thật.
                AiEvidenceVerifier.KeepVerified(
                    f.EvidenceLocations?.Where(e => !string.IsNullOrWhiteSpace(e)) ?? [],
                    request)))
            .ToList();

        if (skipped.Count > 0)
        {
            // Output thô của model KHÔNG được lưu ở đâu cả, nên đây là dấu vết duy nhất để biết vì
            // sao một kiểm bị bỏ. Đã đi qua Scrub ở đầu vào; cắt ngắn để log không phình.
            logger.LogWarning(
                "AI bị bỏ {Count} kiểm vì không có minh chứng kiểm được: {Claims}. Output (cắt ngắn): {Output}",
                skipped.Count,
                string.Join(", ", skipped),
                text.Length > 2_000 ? text[..2_000] : text);
        }

        if (checks.Count == 0)
        {
            return AiAssessmentResult.Failure(
                "AI không đưa ra kết luận có minh chứng kiểm được cho kiểm nào "
                + $"({string.Join(", ", skipped)}), nên mọi quan sát là \"thiếu bằng chứng\" (BR-34).",
                promptTokens,
                completionTokens,
                skipped);
        }

        return AiAssessmentResult.Success(
            checks, findings, promptTokens, completionTokens, verdicts, skipped);
    }

    /// <summary>Cắt phần bọc markdown nếu có; <c>null</c> khi không tìm thấy JSON nào.</summary>
    internal static string? ExtractJson(string text)
    {
        var trimmed = text.Trim();

        var start = trimmed.IndexOf('{');
        var end = trimmed.LastIndexOf('}');

        return start >= 0 && end > start ? trimmed[start..(end + 1)] : null;
    }
}

/// <summary>JSON schema của FR-AI-02 mà model phải trả về.</summary>
internal sealed class AiResponsePayload
{
    public IReadOnlyList<AiCheckPayload>? Checks { get; init; }

    public IReadOnlyList<AiFindingPayload>? Findings { get; init; }

    /// <summary>Phán TỪNG use case của kiểm <c>ai.usecase_code_found</c>.</summary>
    public IReadOnlyList<AiUseCaseMatchPayload>? UseCaseMatches { get; init; }
}

/// <summary>Câu trả lời của AI cho MỘT use case.</summary>
internal sealed class AiUseCaseMatchPayload
{
    public string? UseCaseCode { get; init; }

    public bool? HasCode { get; init; }

    public IReadOnlyList<string>? Files { get; init; }
}

/// <summary>Một câu trả lời của AI trong JSON.</summary>
internal sealed class AiCheckPayload
{
    public string? CheckKey { get; init; }

    public string? Level { get; init; }

    public bool? YesNo { get; init; }

    public decimal? Number { get; init; }

    public decimal? Confidence { get; init; }

    public string? Rationale { get; init; }

    public IReadOnlyList<string>? EvidenceLocations { get; init; }
}

/// <summary>Một nhận xét của AI trong JSON.</summary>
internal sealed class AiFindingPayload
{
    public string? FindingType { get; init; }

    public string? Severity { get; init; }

    public string? ClaimCode { get; init; }

    public string? Title { get; init; }

    public string? Detail { get; init; }

    public IReadOnlyList<string>? EvidenceLocations { get; init; }
}
