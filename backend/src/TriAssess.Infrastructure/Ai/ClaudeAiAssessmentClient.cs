using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.AiAssessment.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;
using TriAssess.Domain.Ai;
using TriAssess.Domain.Framework;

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

        _httpClient.BaseAddress ??= new Uri(_options.BaseUrl);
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

            using var response = await PostWithRetryAsync(payload, cancellationToken);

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
    /// Gửi request; gặp 429 hoặc 5xx tạm thời thì chờ rồi thử lại (NFR-10: lỗi nhà cung cấp là
    /// "thiếu bằng chứng", nhưng một lỗi chờ vài giây là hết thì không đáng làm mất cả lần chạy).
    /// </summary>
    /// <remarks>
    /// Tôn trọng <c>Retry-After</c> khi có, nhưng chặn ở <c>RetryMaxDelaySeconds</c>. Trả về response
    /// CUỐI (kể cả khi vẫn là lỗi) để chỗ gọi báo đúng mã. Chỉ thử lại các mã chờ-là-hết: 429, 502, 503,
    /// 504 — không thử lại 400/401/403 vì thử lại không đổi được kết quả.
    /// </remarks>
    private async Task<HttpResponseMessage> PostWithRetryAsync(
        AnthropicRequest payload,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            var response = await _httpClient.PostAsJsonAsync(
                "v1/messages", payload, JsonOptions, cancellationToken);

            if (!IsRetryable(response.StatusCode) || attempt >= _options.MaxRetries) return response;

            var delay = RetryDelay(response, attempt);

            _logger.LogWarning(
                "Nhà cung cấp AI trả {StatusCode}; thử lại lần {Attempt}/{Max} sau {Delay}s.",
                (int)response.StatusCode, attempt + 1, _options.MaxRetries, (int)delay.TotalSeconds);

            response.Dispose();
            await Task.Delay(delay, cancellationToken);
        }
    }

    private static bool IsRetryable(HttpStatusCode status) =>
        status is HttpStatusCode.TooManyRequests
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;

    private TimeSpan RetryDelay(HttpResponseMessage response, int attempt)
    {
        var exponential = TimeSpan.FromSeconds(_options.RetryBaseDelaySeconds * Math.Pow(2, attempt));
        var asked = response.Headers.RetryAfter?.Delta ?? TimeSpan.Zero;
        var cap = TimeSpan.FromSeconds(_options.RetryMaxDelaySeconds);

        var wanted = asked > exponential ? asked : exponential;

        return wanted > cap ? cap : wanted;
    }

    /// <summary>
    /// Phân tích JSON model trả về; KHÔNG khớp schema thì lần chạy là <c>Failed</c> (FR-AI-02).
    /// </summary>
    /// <remarks>
    /// Model được yêu cầu trả JSON thuần, nhưng nó có thể bọc trong khối markdown — hàm này cắt
    /// phần bọc trước khi phân tích. Mọi hình dạng khác bị coi là không khớp schema.
    /// </remarks>
    private AiAssessmentResult Parse(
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
            _logger.LogWarning(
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
        3. Mỗi câu trả lời CÓ KẾT LUẬN PHẢI có ít nhất một vị trí minh chứng. Chép NGUYÊN VĂN từ dữ
           liệu đã cho: tên file tài liệu, mã use case (ví dụ UC-05), hoặc đường dẫn file trong danh
           sách. Không dịch, không viết tắt, không tự đặt tên mục.
        4. Nếu dữ liệu không đủ để kết luận, đặt level, yesNo và number là null, evidenceLocations là
           [], và nói rõ lý do trong `rationale` — đừng đoán và đừng bịa minh chứng. Câu trả lời
           "không đủ dữ liệu" là câu trả lời hợp lệ.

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
          "useCaseMatches": [
            {
              "useCaseCode": "<mã use case, chép nguyên văn>",
              "hasCode": true|false|null,
              "files": ["<đường dẫn file trong danh sách>"]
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

        var hints = request.CodeHints is { Count: > 0 }
            ? string.Join(
                Environment.NewLine,
                request.CodeHints.Select(h =>
                    $"- {h.UseCaseCode}: "
                    + (h.Files.Count == 0
                        ? "(chưa có file nào trùng từ khoá)"
                        : string.Join(", ", h.Files))))
            : "(không có)";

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

                ## Gợi ý file ứng viên cho từng use case (so khớp từ khoá, chỉ để tham khảo)

                Danh sách này chỉ trùng TỪ, không hiểu nghĩa: tên use case tiếng Việt thường không có
                từ chung với tên file tiếng Anh. "Chưa có file nào trùng từ khoá" KHÔNG có nghĩa là
                use case chưa có code — hãy tự đối chiếu theo nghĩa trên danh sách đầy đủ bên dưới.

                {hints}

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
