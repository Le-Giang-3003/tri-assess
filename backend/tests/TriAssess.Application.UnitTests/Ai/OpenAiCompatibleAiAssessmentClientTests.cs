using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;
using TriAssess.Infrastructure.Ai;

namespace TriAssess.Application.UnitTests.Ai;

/// <summary>
/// FR-AI-02 · Hiện thực <c>IAiAssessmentClient</c> cho mọi nhà cung cấp nói giao thức
/// <c>chat/completions</c> của OpenAI (OpenRouter, Groq, DeepSeek, Ollama…).
/// </summary>
/// <remarks>
/// <para>
/// <b>Hợp đồng được nghiệm thu ở đây là "không bao giờ ném"</b> — giống
/// <c>DocumentTextExtractorTests</c>. Một nhà cung cấp lỗi, quá tải hay trả rác phải thành một
/// <c>AiAssessmentResult.Failure</c> đọc được, không thành <c>500</c> cho người vừa bấm nút
/// (BR-34).
/// </para>
/// <para>
/// <b>Hai ca ở đây là bẫy thật, không phải ca giả định:</b> địa chỉ gốc thiếu dấu <c>/</c> cuối
/// (lời gọi âm thầm đi sai đường dẫn), và <c>200 OK</c> kèm một đối tượng <c>error</c> (các cổng
/// trung gian báo hết hạn mức kiểu đó).
/// </para>
/// </remarks>
public sealed class OpenAiCompatibleAiAssessmentClientTests
{
    private static readonly AiAssessmentRequest Request = new(
        PromptVersion: "v1",
        MaxTokens: 4000,
        Checks:
        [
            new AiCheckRequest("ai.report_language_english", "C1b", "YesNo", "Báo cáo viết bằng tiếng Anh?"),
        ],
        Documents: [new AiDocumentInput("Report3", "Report3.docx", "Nội dung đã lọc.")],
        CodeInventory: ["src/Program.cs"],
        RegisteredUseCases: [new AiUseCaseInput("UC-01", "Đăng nhập", 3)]);

    // ── Đường thành công ─────────────────────────────────────────────────────────

    [Fact]
    public async Task Tra_loi_dung_schema_thi_duoc_phan_tich_va_dem_token()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.OK, """
            {
              "choices": [ { "message": { "role": "assistant", "content":
                "{\"checks\":[{\"checkKey\":\"ai.report_language_english\",\"yesNo\":true,\"rationale\":\"Toàn bộ tiếng Anh.\",\"evidenceLocations\":[\"Report3.docx\"]}],\"findings\":[]}"
              } } ],
              "usage": { "prompt_tokens": 1200, "completion_tokens": 80 }
            }
            """);

        var result = await Client(handler).RunAsync(Request, default);

        Assert.True(result.IsSuccess);
        Assert.Equal(1200, result.PromptTokens);
        Assert.Equal(80, result.CompletionTokens);

        var check = Assert.Single(result.Checks);
        Assert.Equal("ai.report_language_english", check.CheckKey);
        Assert.Equal("C1b", check.ClaimCode);
        Assert.True(check.YesNo);
        Assert.Equal("Report3.docx", Assert.Single(check.EvidenceLocations));
    }

    [Fact]
    public async Task Goi_dung_duong_dan_chat_completions_voi_Bearer()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.OK, EmptyChecksBody);

        await Client(handler, baseUrl: "https://openrouter.ai/api/v1/").RunAsync(Request, default);

        Assert.Equal(
            "https://openrouter.ai/api/v1/chat/completions",
            handler.LastRequestUri?.ToString());
        Assert.Equal("Bearer", handler.LastAuthorizationScheme);
    }

    [Fact]
    public async Task BaseUrl_thieu_dau_gach_cuoi_van_goi_dung_duong_dan()
    {
        // Uri BỎ đoạn cuối của base khi base không kết thúc bằng '/', nên thiếu nó thì lời gọi đi
        // tới /api/chat/completions và nhà cung cấp trả 404 — một lỗi mà nhìn config không thấy.
        var handler = FakeHandler.Returning(HttpStatusCode.OK, EmptyChecksBody);

        await Client(handler, baseUrl: "https://openrouter.ai/api/v1").RunAsync(Request, default);

        Assert.Equal(
            "https://openrouter.ai/api/v1/chat/completions",
            handler.LastRequestUri?.ToString());
    }

    // ── Đường lỗi: phải là Failure, không phải exception ──────────────────────────

    [Fact]
    public async Task Nha_cung_cap_tra_400_thi_la_Failure_va_ly_do_khong_lo_noi_dung()
    {
        var handler = FakeHandler.Returning(
            HttpStatusCode.BadRequest,
            """{"error":{"message":"Your credit balance is too low."}}""");

        var result = await Client(handler).RunAsync(Request, default);

        Assert.False(result.IsSuccess);
        Assert.Contains("400", result.Error);

        // Lý do đi vào response của FR-AI-01 nên nó KHÔNG được mang nội dung nhà cung cấp trả về:
        // response đó có thể chứa lại phần prompt đã gửi.
        Assert.DoesNotContain("credit balance", result.Error);
    }

    [Fact]
    public async Task Tra_200_kem_doi_tuong_error_thi_la_Failure_chu_khong_phai_thanh_cong()
    {
        // Cổng trung gian báo hết hạn mức model miễn phí theo kiểu này.
        var handler = FakeHandler.Returning(
            HttpStatusCode.OK,
            """{"error":{"message":"Rate limit exceeded","code":429}}""");

        var result = await Client(handler).RunAsync(Request, default);

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Tra_loi_khong_phai_JSON_thi_la_Failure_theo_FR_AI_02()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.OK, """
            {
              "choices": [ { "message": { "content": "Xin lỗi, tôi không chắc." } } ],
              "usage": { "prompt_tokens": 10, "completion_tokens": 5 }
            }
            """);

        var result = await Client(handler).RunAsync(Request, default);

        Assert.False(result.IsSuccess);
        Assert.Equal(10, result.PromptTokens);
    }

    [Fact]
    public async Task Mang_tin_khong_khop_thi_khong_bao_gio_nem()
    {
        var handler = FakeHandler.Throwing(new HttpRequestException("DNS hỏng"));

        var result = await Client(handler).RunAsync(Request, default);

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Chua_khai_ApiKey_thi_IsConfigured_false_va_khong_goi_mang()
    {
        var handler = FakeHandler.Throwing(new InvalidOperationException("không được gọi"));
        var client = Client(handler, apiKey: "");

        Assert.False(client.IsConfigured);

        var result = await client.RunAsync(Request, default);

        Assert.False(result.IsSuccess);
    }

    // ── Dựng đối tượng ───────────────────────────────────────────────────────────

    private const string EmptyChecksBody = """
        { "choices": [ { "message": { "content": "{\"checks\":[],\"findings\":[]}" } } ],
          "usage": { "prompt_tokens": 1, "completion_tokens": 1 } }
        """;

    private static OpenAiCompatibleAiAssessmentClient Client(
        FakeHandler handler,
        string? baseUrl = null,
        string apiKey = "test-key") =>
        new(
            new HttpClient(handler),
            Options.Create(new AiOptions
            {
                Provider = AiProviders.OpenAiCompatible,
                BaseUrl = baseUrl,
                Model = "test/model:free",
                MaxTokensPerRun = 8000,
            }),
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Ai:ApiKey"] = apiKey })
                .Build(),
            NullLogger<OpenAiCompatibleAiAssessmentClient>.Instance);

    /// <summary>Handler giả: trả một response cố định, hoặc ném, và nhớ lại request cuối.</summary>
    private sealed class FakeHandler : HttpMessageHandler
    {
        private HttpStatusCode _status;
        private string _body = string.Empty;
        private Exception? _throw;

        internal Uri? LastRequestUri { get; private set; }

        internal string? LastAuthorizationScheme { get; private set; }

        internal static FakeHandler Returning(HttpStatusCode status, string body) =>
            new() { _status = status, _body = body };

        internal static FakeHandler Throwing(Exception ex) => new() { _throw = ex };

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            LastAuthorizationScheme = request.Headers.Authorization?.Scheme;

            if (_throw is not null) throw _throw;

            return Task.FromResult(new HttpResponseMessage(_status)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json"),
            });
        }
    }
}
