using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;

namespace TriAssess.Infrastructure.Ai;

/// <summary>
/// Gọi Anthropic Messages API cho một lần chạy AI — một trong hai hiện thực của
/// <see cref="IAiAssessmentClient"/> (FR-AI-02).
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-AI-02, FR-AI-03 · Quy tắc: BR-34 · NFR-10 (timeout) · NFR-26 (dữ liệu đã được lọc
/// TRƯỚC khi tới đây).
/// </para>
/// <para>
/// <b>Chọn bằng <c>Ai:Provider = "Claude"</c></b> (mặc định). Hiện thực còn lại là
/// <see cref="OpenAiCompatibleAiAssessmentClient"/>. Lớp này chỉ lo phần RIÊNG của Anthropic:
/// header <c>x-api-key</c> + <c>anthropic-version</c>, body có <c>system</c> là field riêng, và
/// response trả mảng <c>content</c>. Prompt và phần phân tích kết quả là <b>dùng chung</b>
/// (<see cref="AiPromptTexts"/>, <see cref="AiResponseParser"/>), nên đổi nhà cung cấp không đổi
/// câu hỏi cũng không đổi cách đọc câu trả lời.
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
/// </remarks>
public sealed class ClaudeAiAssessmentClient : IAiAssessmentClient
{
    /// <summary>Phiên bản API của nhà cung cấp — bắt buộc ở header.</summary>
    private const string AnthropicVersion = "2023-06-01";

    /// <summary>Địa chỉ mặc định khi <c>Ai:BaseUrl</c> không khai.</summary>
    private const string DefaultBaseUrl = "https://api.anthropic.com/";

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

        _httpClient.BaseAddress ??= new Uri(_options.ResolveBaseUrl(DefaultBaseUrl));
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
                System = AiPromptTexts.BuildSystemPrompt(),
                Messages =
                [
                    new AnthropicMessage
                    {
                        Role = "user",
                        Content = AiPromptTexts.BuildUserPrompt(request),
                    },
                ],
            };

            using var response = await AiProviderHttp.PostWithRetryAsync(
                _httpClient, "v1/messages", payload, _options, _logger, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                // KHÔNG đưa nội dung response của nhà cung cấp vào lý do: nó có thể chứa phần
                // prompt đã gửi, và lý do này được trả ra API của chính hệ thống. Vào log thì có —
                // xem AiProviderHttp.ReadErrorBodyAsync.
                var providerError = await AiProviderHttp.ReadErrorBodyAsync(
                    response, cancellationToken);

                _logger.LogError(
                    "Nhà cung cấp AI (Claude) trả về {StatusCode}. Nhà cung cấp nói: {ProviderError}",
                    (int)response.StatusCode,
                    providerError);

                return AiAssessmentResult.Failure(
                    $"Nhà cung cấp AI trả về lỗi {(int)response.StatusCode}. Quan sát Industry do "
                    + "AI cung cấp là \"thiếu bằng chứng\" cho lần chạy này (BR-34).");
            }

            var body = await response.Content.ReadFromJsonAsync<AnthropicResponse>(
                AiResponseParser.JsonOptions, cancellationToken);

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

            return AiResponseParser.Parse(
                text, request, promptTokens, completionTokens, _logger);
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
            _logger.LogError(ex, "Lời gọi nhà cung cấp AI (Claude) đã lỗi.");

            return AiAssessmentResult.Failure(
                "Không gọi được nhà cung cấp AI. Quan sát Industry do AI cung cấp là \"thiếu bằng "
                + "chứng\" cho lần chạy này (BR-34).");
        }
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
