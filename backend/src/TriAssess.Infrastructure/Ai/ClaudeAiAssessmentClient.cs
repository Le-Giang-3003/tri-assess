using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Ai;

namespace TriAssess.Infrastructure.Ai;

/// <summary>
/// Gọi Anthropic Messages API cho một lần chạy AI và phân tích kết quả theo JSON schema của
/// FR-AI-02.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-AI-02, FR-AI-03 · Quy tắc: BR-34 · NFR-10 (timeout) · NFR-26 (dữ liệu đã được lọc
/// TRƯỚC khi tới đây).
/// </para>
/// <para>
/// <b>Lớp này KHÔNG BAO GIỜ ném</b> — hợp đồng của <see cref="IAiAssessmentClient"/>. Mọi nhánh
/// lỗi trả <see cref="AiAssessmentResult.Failure"/> kèm lý do đọc được, và lý do đó thành
/// <c>AiAssessmentRuns.Error</c> rồi thành nhãn <i>thiếu bằng chứng</i> cho người dùng (BR-34).
/// Một exception lọt ra ngoài sẽ thành <c>500</c> và che mất đúng thứ BR-34 muốn hiện.
/// </para>
/// <para>
/// <b>Chưa khai <c>Ai:ApiKey</c> thì <see cref="IsConfigured"/> là <c>false</c></b> và FR-AI-01 từ
/// chối tạo run với một thông điệp nói đúng việc người vận hành phải làm. Đó là trạng thái mặc
/// định ở máy dev, và nó HỢP LỆ — cùng mẫu với <c>LoggingEmailSender</c> của SCH.
/// </para>
/// <para>
/// <b>Prompt ép model trả JSON và CHỈ JSON.</b> FR-AI-02 nói kết quả không khớp schema thì lần
/// chạy là <c>Failed</c>, nên phần phân tích ở đây cố tình nghiêm: thiếu vị trí minh chứng cũng là
/// không khớp schema, vì một câu trả lời không chỉ được vào đâu thì người xác nhận không kiểm lại
/// được (FR-AI-04).
/// </para>
/// </remarks>
public sealed class ClaudeAiAssessmentClient : IAiAssessmentClient
{
    /// <summary>Phiên bản API của nhà cung cấp — bắt buộc ở header.</summary>
    private const string AnthropicVersion = "2023-06-01";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly HttpClient _httpClient;
    private readonly AiOptions _options;
    private readonly ILogger<ClaudeAiAssessmentClient> _logger;
    private readonly string? _apiKey;

    /// <summary>Dựng client; chỉ cấu hình <see cref="HttpClient"/> khi đã có khoá.</summary>
    public ClaudeAiAssessmentClient(
        HttpClient httpClient,
        IOptions<AiOptions> options,
        IConfiguration configuration,
        ILogger<ClaudeAiAssessmentClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;

        // Khoá đọc từ configuration, KHÔNG từ AiOptions: AiOptions là lớp commit được, còn khoá là
        // secret và nó sống ở appsettings.Development.json (đã .gitignore) hoặc kho bí mật của môi
        // trường (NFR-08).
        _apiKey = configuration[$"{AiOptions.SectionName}:ApiKey"];

        if (string.IsNullOrWhiteSpace(_apiKey)) return;

        _httpClient.BaseAddress ??= new Uri("https://api.anthropic.com/");
        _httpClient.Timeout = TimeSpan.FromSeconds(_options.RequestTimeoutSeconds);
        _httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", AnthropicVersion);
        _httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
    }

    /// <inheritdoc />
    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

    /// <inheritdoc />
    public string Model => _options.Model;

    /// <inheritdoc />
    public async Task<AiAssessmentResult> RunAsync(
        AiAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            return AiAssessmentResult.Failure(
                "Hệ thống chưa được nối với nhà cung cấp LLM, nên quan sát Industry do AI cung cấp "
                + "là \"thiếu bằng chứng\" (BR-34).");
        }

        try
        {
            var payload = new AnthropicRequest
            {
                Model = _options.Model,
                MaxTokens = Math.Min(request.MaxTokens, _options.MaxTokensPerRun),
                System = BuildSystemPrompt(),
                Messages =
                [
                    new AnthropicMessage { Role = "user", Content = BuildUserPrompt(request) },
                ],
            };

            using var response = await _httpClient.PostAsJsonAsync(
                "v1/messages", payload, JsonOptions, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                // KHÔNG đưa nội dung response của nhà cung cấp vào lý do: nó có thể chứa phần
                // prompt đã gửi, và lý do này được trả ra API của chính hệ thống.
                _logger.LogError(
                    "Nhà cung cấp AI trả về {StatusCode} cho một lần chạy.",
                    (int)response.StatusCode);

                return AiAssessmentResult.Failure(
                    $"Nhà cung cấp AI trả về lỗi {(int)response.StatusCode}. Quan sát Industry do "
                    + "AI cung cấp là \"thiếu bằng chứng\" cho lần chạy này (BR-34).");
            }

            var body = await response.Content.ReadFromJsonAsync<AnthropicResponse>(
                JsonOptions, cancellationToken);

            if (body is null)
            {
                return AiAssessmentResult.Failure("Nhà cung cấp AI trả về body rỗng.");
            }

            var promptTokens = body.Usage?.InputTokens ?? 0;
            var completionTokens = body.Usage?.OutputTokens ?? 0;

            var text = string.Concat(
                body.Content?.Where(c => c.Type == "text").Select(c => c.Text) ?? []);

            if (string.IsNullOrWhiteSpace(text))
            {
                return AiAssessmentResult.Failure(
                    "Nhà cung cấp AI không trả về nội dung nào.", promptTokens, completionTokens);
            }

            return Parse(text, request, promptTokens, completionTokens);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Timeout của HttpClient cũng ném TaskCanceledException — phân biệt bằng token để
            // không báo "timeout" khi chính hệ thống đang dừng.
            return AiAssessmentResult.Failure(
                $"Nhà cung cấp AI không trả lời trong {_options.RequestTimeoutSeconds} giây "
                + "(NFR-10).");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            _logger.LogError(ex, "Lời gọi nhà cung cấp AI đã lỗi.");

            return AiAssessmentResult.Failure(
                "Không gọi được nhà cung cấp AI. Quan sát Industry do AI cung cấp là \"thiếu bằng "
                + "chứng\" cho lần chạy này (BR-34).");
        }
    }

    /// <summary>
    /// Phân tích JSON model trả về; KHÔNG khớp schema thì lần chạy là <c>Failed</c> (FR-AI-02).
    /// </summary>
    /// <remarks>
    /// Model được yêu cầu trả JSON thuần, nhưng nó có thể bọc trong khối markdown — hàm này cắt
    /// phần bọc trước khi phân tích. Mọi hình dạng khác bị coi là không khớp schema.
    /// </remarks>
    private static AiAssessmentResult Parse(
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
    private static string? ExtractJson(string text)
    {
        var trimmed = text.Trim();

        var start = trimmed.IndexOf('{');
        var end = trimmed.LastIndexOf('}');

        return start >= 0 && end > start ? trimmed[start..(end + 1)] : null;
    }

    /// <summary>
    /// Phần hướng dẫn cố định: AI đánh giá SẢN PHẨM, không đánh giá người (BR-22), và chỉ đối chiếu
    /// với danh sách đã cho.
    /// </summary>
    private static string BuildSystemPrompt() =>
        """
        Bạn là công cụ kiểm tra tính nhất quán giữa tài liệu và mã nguồn của một đồ án tốt nghiệp.

        Nguyên tắc bắt buộc:
        1. Chỉ đánh giá SẢN PHẨM (tài liệu, use case, cấu trúc mã nguồn). Không bao giờ đánh giá,
           so sánh hay nhận xét về bất kỳ cá nhân nào.
        2. Chỉ dùng dữ liệu được cung cấp trong tin nhắn. Không suy đoán về nội dung không có ở đó.
        3. Mỗi câu trả lời PHẢI có ít nhất một vị trí minh chứng (tên tài liệu, mã use case, hoặc
           đường dẫn file trong danh sách đã cho).
        4. Nếu dữ liệu không đủ để kết luận, hãy nói rõ trong `rationale` và để giá trị trống —
           đừng đoán.

        Trả về DUY NHẤT một đối tượng JSON, không kèm giải thích ngoài JSON:
        {
          "checks": [
            {
              "checkKey": "<khoá kiểm được hỏi>",
              "level": "Pass|NeedsRevision|Fail hoặc null",
              "yesNo": true|false|null,
              "number": <số hoặc null>,
              "confidence": <0..1 hoặc null>,
              "rationale": "<lý do ngắn>",
              "evidenceLocations": ["<vị trí 1>"]
            }
          ],
          "findings": [
            {
              "findingType": "DocCodeInconsistency|Risk|Recommendation",
              "severity": "Low|Medium|High",
              "claimCode": "<mã nhận định hoặc null>",
              "title": "<tiêu đề ngắn>",
              "detail": "<nội dung>",
              "evidenceLocations": ["<vị trí 1>"]
            }
          ]
        }
        """;

    /// <summary>Phần dữ liệu của một lần chạy, đã được lọc dữ liệu cá nhân từ trước (NFR-26).</summary>
    private static string BuildUserPrompt(AiAssessmentRequest request)
    {
        var checks = string.Join(
            Environment.NewLine,
            request.Checks.Select(c =>
                $"- checkKey `{c.CheckKey}` (nhận định {c.ClaimCode}, kiểu giá trị {c.ValueType}): "
                + c.Question));

        var documents = request.Documents.Count == 0
            ? "(không có tài liệu nào trong bộ đã niêm phong)"
            : string.Join(
                Environment.NewLine,
                request.Documents.Select(d =>
                    $"- [{d.ArtifactTypeCode}] {d.FileName}"
                    + (d.Excerpt is null ? " (chưa trích được nội dung)" : $": {d.Excerpt}")));

        var useCases = request.RegisteredUseCases.Count == 0
            ? "(nhóm chưa đăng ký use case nào)"
            : string.Join(
                Environment.NewLine,
                request.RegisteredUseCases.Select(u =>
                    $"- {u.Code}: {u.Name} ({u.TransactionCount?.ToString() ?? "?"} transaction)"));

        var code = request.CodeInventory.Count == 0
            ? "(chưa đồng bộ được mã nguồn của nhóm)"
            : string.Join(Environment.NewLine, request.CodeInventory.Select(p => $"- {p}"));

        return $"""
                ## Các kiểm cần trả lời

                {checks}

                ## Tài liệu đã niêm phong

                {documents}

                ## Use case đã đăng ký

                {useCases}

                ## Đường dẫn file trong mã nguồn (đã trích sẵn; chỉ đối chiếu với danh sách này)

                {code}
                """;
    }
}

/// <summary>Body của <c>POST /v1/messages</c>.</summary>
internal sealed class AnthropicRequest
{
    [JsonPropertyName("model")]
    public string Model { get; init; } = null!;

    [JsonPropertyName("max_tokens")]
    public int MaxTokens { get; init; }

    [JsonPropertyName("system")]
    public string? System { get; init; }

    [JsonPropertyName("messages")]
    public IReadOnlyList<AnthropicMessage> Messages { get; init; } = [];
}

/// <summary>Một tin nhắn trong hội thoại.</summary>
internal sealed class AnthropicMessage
{
    [JsonPropertyName("role")]
    public string Role { get; init; } = null!;

    [JsonPropertyName("content")]
    public string Content { get; init; } = null!;
}

/// <summary>Response của <c>POST /v1/messages</c> — chỉ phần lớp này dùng.</summary>
internal sealed class AnthropicResponse
{
    [JsonPropertyName("content")]
    public IReadOnlyList<AnthropicContentBlock>? Content { get; init; }

    [JsonPropertyName("usage")]
    public AnthropicUsage? Usage { get; init; }
}

/// <summary>Một khối nội dung của response.</summary>
internal sealed class AnthropicContentBlock
{
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("text")]
    public string? Text { get; init; }
}

/// <summary>Số token đã dùng — nuôi hạn mức của NFR-27.</summary>
internal sealed class AnthropicUsage
{
    [JsonPropertyName("input_tokens")]
    public int InputTokens { get; init; }

    [JsonPropertyName("output_tokens")]
    public int OutputTokens { get; init; }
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
