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
/// Gọi một nhà cung cấp nói giao thức <c>chat/completions</c> của OpenAI — hiện thực thứ hai của
/// <see cref="IAiAssessmentClient"/> (FR-AI-02).
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-AI-02, FR-AI-03 · Quy tắc: BR-34 · NFR-10 (timeout) · NFR-26 (dữ liệu đã được lọc
/// TRƯỚC khi tới đây).
/// </para>
/// <para>
/// <b>Một lớp cho NHIỀU nhà cung cấp, không phải một lớp cho OpenRouter.</b> OpenRouter, Groq,
/// DeepSeek, Together, endpoint tương thích OpenAI của Google, và cả Ollama chạy ở máy đều nhận
/// đúng một hình dạng body và trả đúng một hình dạng response. Viết mỗi nhà cung cấp một lớp là
/// chép lại cùng một đoạn code sáu lần để rồi năm bản bị bỏ quên khi sửa; thay vào đó
/// <c>Ai:BaseUrl</c> quyết định gửi đi đâu, <c>Ai:Model</c> quyết định hỏi model nào, và đổi nhà
/// cung cấp là sửa <c>appsettings</c> chứ không phải sửa code.
/// </para>
/// <para>
/// <b>Khác Anthropic ở ba chỗ, và chỉ ba chỗ:</b> xác thực bằng <c>Authorization: Bearer</c> thay
/// vì <c>x-api-key</c>; prompt hệ thống là một tin nhắn <c>role: "system"</c> thay vì một field
/// riêng; và câu trả lời nằm ở <c>choices[0].message.content</c> thay vì mảng <c>content</c>.
/// Prompt và phần phân tích kết quả dùng chung với
/// <see cref="ClaudeAiAssessmentClient"/> qua <see cref="AiPromptTexts"/> và
/// <see cref="AiResponseParser"/>, nên hai nhà cung cấp luôn được hỏi cùng một câu hỏi.
/// </para>
/// <para>
/// <b>Lớp này KHÔNG BAO GIỜ ném</b> — hợp đồng của <see cref="IAiAssessmentClient"/>; xem ghi chú
/// của <see cref="ClaudeAiAssessmentClient"/>.
/// </para>
/// <para>
/// <b>Một cái bẫy riêng của nhóm nhà cung cấp này:</b> nhiều cổng trung gian trả <c>200 OK</c> kèm
/// một đối tượng <c>error</c> thay vì một mã lỗi HTTP — hết hạn mức của model miễn phí hay model
/// đang quá tải đều ra như vậy. Nhánh <c>choices</c> rỗng ở dưới xử lý đúng trường hợp đó và ghi
/// thông điệp của nhà cung cấp vào log, nếu không thì nó hiện ra thành <i>"không trả về nội dung
/// nào"</i> và không ai gỡ được.
/// </para>
/// </remarks>
public sealed class OpenAiCompatibleAiAssessmentClient : IAiAssessmentClient
{
    /// <summary>Địa chỉ mặc định khi <c>Ai:BaseUrl</c> không khai — OpenRouter.</summary>
    private const string DefaultBaseUrl = "https://openrouter.ai/api/v1/";

    private readonly HttpClient _httpClient;
    private readonly AiOptions _options;
    private readonly ILogger<OpenAiCompatibleAiAssessmentClient> _logger;
    private readonly string? _apiKey;

    /// <summary>Dựng client; chỉ cấu hình <see cref="HttpClient"/> khi đã có khoá.</summary>
    public OpenAiCompatibleAiAssessmentClient(
        HttpClient httpClient,
        IOptions<AiOptions> options,
        IConfiguration configuration,
        ILogger<OpenAiCompatibleAiAssessmentClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;

        // Khoá đọc từ configuration chứ không từ AiOptions — cùng lý do với client Claude (NFR-08).
        _apiKey = configuration[$"{AiOptions.SectionName}:ApiKey"];

        if (string.IsNullOrWhiteSpace(_apiKey)) return;

        _httpClient.BaseAddress ??= new Uri(_options.ResolveBaseUrl(DefaultBaseUrl));
        _httpClient.Timeout = TimeSpan.FromSeconds(_options.RequestTimeoutSeconds);
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _apiKey);
        _httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));

        // KHÔNG gửi HTTP-Referer / X-Title mà OpenRouter dùng để xếp hạng ứng dụng: chúng công bố
        // tên dự án và địa chỉ triển khai cho một bên thứ ba mà nghiệp vụ không cần tới, và chúng
        // hoàn toàn không bắt buộc.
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
            var payload = new OpenAiChatRequest
            {
                Model = _options.Model,
                MaxTokens = Math.Min(request.MaxTokens, _options.MaxTokensPerRun),
                Messages =
                [
                    new OpenAiChatMessage
                    {
                        Role = "system",
                        Content = AiPromptTexts.BuildSystemPrompt(),
                    },
                    new OpenAiChatMessage
                    {
                        Role = "user",
                        Content = AiPromptTexts.BuildUserPrompt(request),
                    },
                ],
            };

            using var response = await AiProviderHttp.PostWithRetryAsync(
                _httpClient, "chat/completions", payload, _options, _logger, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                // Lý do trả ra API KHÔNG mang nội dung của nhà cung cấp; log thì có.
                var providerError = await AiProviderHttp.ReadErrorBodyAsync(
                    response, cancellationToken);

                _logger.LogError(
                    "Nhà cung cấp AI ({BaseUrl}) trả về {StatusCode} cho model {Model}. "
                    + "Nhà cung cấp nói: {ProviderError}",
                    _httpClient.BaseAddress,
                    (int)response.StatusCode,
                    _options.Model,
                    providerError);

                return AiAssessmentResult.Failure(
                    $"Nhà cung cấp AI trả về lỗi {(int)response.StatusCode}. Quan sát Industry do "
                    + "AI cung cấp là \"thiếu bằng chứng\" cho lần chạy này (BR-34).");
            }

            var body = await response.Content.ReadFromJsonAsync<OpenAiChatResponse>(
                AiResponseParser.JsonOptions, cancellationToken);

            if (body is null)
            {
                return AiAssessmentResult.Failure("Nhà cung cấp AI trả về body rỗng.");
            }

            var promptTokens = body.Usage?.PromptTokens ?? 0;
            var completionTokens = body.Usage?.CompletionTokens ?? 0;

            var text = body.Choices?.FirstOrDefault()?.Message?.Content;

            if (string.IsNullOrWhiteSpace(text))
            {
                // Lỗi "200 OK kèm error" của các cổng trung gian — xem ghi chú của lớp.
                if (body.Error is not null)
                {
                    _logger.LogError(
                        "Nhà cung cấp AI trả về 200 nhưng kèm lỗi cho model {Model}: {ProviderError}",
                        _options.Model,
                        body.Error.Message);
                }

                return AiAssessmentResult.Failure(
                    "Nhà cung cấp AI không trả về nội dung nào.", promptTokens, completionTokens);
            }

            return AiResponseParser.Parse(
                text, request, promptTokens, completionTokens, _logger);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AiAssessmentResult.Failure(
                $"Nhà cung cấp AI không trả lời trong {_options.RequestTimeoutSeconds} giây "
                + "(NFR-10).");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            _logger.LogError(ex, "Lời gọi nhà cung cấp AI tương thích OpenAI đã lỗi.");

            return AiAssessmentResult.Failure(
                "Không gọi được nhà cung cấp AI. Quan sát Industry do AI cung cấp là \"thiếu bằng "
                + "chứng\" cho lần chạy này (BR-34).");
        }
    }
}

/// <summary>Body của <c>POST chat/completions</c>.</summary>
internal sealed class OpenAiChatRequest
{
    [JsonPropertyName("model")]
    public string Model { get; init; } = null!;

    [JsonPropertyName("max_tokens")]
    public int MaxTokens { get; init; }

    [JsonPropertyName("messages")]
    public IReadOnlyList<OpenAiChatMessage> Messages { get; init; } = [];
}

/// <summary>Một tin nhắn trong hội thoại.</summary>
internal sealed class OpenAiChatMessage
{
    [JsonPropertyName("role")]
    public string Role { get; init; } = null!;

    [JsonPropertyName("content")]
    public string? Content { get; init; }
}

/// <summary>Response của <c>POST chat/completions</c> — chỉ phần lớp này dùng.</summary>
internal sealed class OpenAiChatResponse
{
    [JsonPropertyName("choices")]
    public IReadOnlyList<OpenAiChatChoice>? Choices { get; init; }

    [JsonPropertyName("usage")]
    public OpenAiUsage? Usage { get; init; }

    /// <summary>Chỉ có khi nhà cung cấp báo lỗi bằng body thay vì bằng mã HTTP.</summary>
    [JsonPropertyName("error")]
    public OpenAiError? Error { get; init; }
}

/// <summary>Một phương án trả lời.</summary>
internal sealed class OpenAiChatChoice
{
    [JsonPropertyName("message")]
    public OpenAiChatMessage? Message { get; init; }
}

/// <summary>Số token đã dùng — nuôi hạn mức của NFR-27.</summary>
internal sealed class OpenAiUsage
{
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; init; }

    [JsonPropertyName("completion_tokens")]
    public int CompletionTokens { get; init; }
}

/// <summary>Lỗi nhà cung cấp trả trong body của một response <c>200</c>.</summary>
internal sealed class OpenAiError
{
    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("code")]
    public JsonElement Code { get; init; }
}
