using System.Text.Json;
using System.Text.Json.Serialization;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Ai;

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
/// <b>Cố tình nghiêm.</b> FR-AI-02 nói kết quả không khớp schema thì lần chạy là <c>Failed</c>,
/// nên thiếu vị trí minh chứng cũng tính là không khớp: một câu trả lời không chỉ được vào đâu thì
/// người xác nhận không kiểm lại được (FR-AI-04).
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
        int completionTokens)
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

        foreach (var check in payload.Checks)
        {
            if (check.CheckKey is null || !requestedKeys.TryGetValue(check.CheckKey, out var asked))
            {
                // Model trả về một kiểm không ai hỏi: bỏ qua thay vì làm cả lần chạy thất bại —
                // phần hỏi đúng vẫn dùng được, và BR-34 lo phần thiếu.
                continue;
            }

            // FR-AI-02 · Thiếu vị trí minh chứng là KHÔNG khớp schema — xem ghi chú của lớp.
            var evidence = check.EvidenceLocations
                ?.Where(e => !string.IsNullOrWhiteSpace(e))
                .ToList() ?? [];

            if (evidence.Count == 0)
            {
                return AiAssessmentResult.Failure(
                    $"Kết quả của AI cho nhận định {asked.ClaimCode} không có vị trí minh chứng "
                    + "nào, nên không khớp JSON schema (FR-AI-02).",
                    promptTokens,
                    completionTokens);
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
                f.EvidenceLocations?.Where(e => !string.IsNullOrWhiteSpace(e)).ToList() ?? []))
            .ToList();

        return AiAssessmentResult.Success(checks, findings, promptTokens, completionTokens);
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
