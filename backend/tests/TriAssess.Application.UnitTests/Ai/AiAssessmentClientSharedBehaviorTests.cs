using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Options;
using TriAssess.Infrastructure.Ai;

namespace TriAssess.Application.UnitTests.Ai;

/// <summary>
/// FR-AI-02, BR-34 · Một kiểm không có kết luận có căn cứ bị bỏ RIÊNG; chỉ khi KHÔNG kiểm nào dùng
/// được thì cả lần chạy mới <c>Failed</c>.
/// </summary>
/// <remarks>
/// Mỗi ca chạy trên CẢ HAI nhà cung cấp: hai client chỉ được khác cách gửi. Nếu cùng một câu trả lời
/// cho hai kết quả khác nhau thì hai lần chạy không còn so sánh được.
/// </remarks>
public sealed class AiAssessmentClientSharedBehaviorTests
{
    private static readonly AiAssessmentRequest Request = new(
        "v1",
        1000,
        [
            new AiCheckRequest("ai.srs_product_match", "TC3", "Level", "SRS khớp không?"),
            new AiCheckRequest("ai.report_language_english", "C1b", "YesNo", "Tiếng Anh?"),
        ],
        [new AiDocumentInput("Report3", "SRS_Final.docx", "nội dung")],
        ["src/Api/BookingController.cs"],
        [new AiUseCaseInput("UC-05", "Đặt lịch hẹn", 3)]);

    [Theory]
    [InlineData(AiProviders.Claude)]
    [InlineData(AiProviders.OpenAiCompatible)]
    public async Task Mot_kiem_co_minh_chung_mot_kiem_bo_ngo_thi_run_van_thanh_cong(string provider)
    {
        var result = await RunAsync(
            provider,
            Model(
                Check("ai.srs_product_match", level: "Pass", evidence: ["SRS_Final.docx"]),
                Check("ai.report_language_english", yesNo: true, evidence: [])));

        Assert.True(result.IsSuccess);
        var kept = Assert.Single(result.Checks);
        Assert.Equal("TC3", kept.ClaimCode);
    }

    [Theory]
    [InlineData(AiProviders.Claude)]
    [InlineData(AiProviders.OpenAiCompatible)]
    public async Task Minh_chung_bia_bi_bo_nhung_kiem_con_lai_giu_nguyen(string provider)
    {
        var result = await RunAsync(
            provider,
            Model(
                Check("ai.srs_product_match", level: "Pass", evidence: ["SRS_Final.docx"]),
                Check("ai.report_language_english", yesNo: true, evidence: ["Bao_cao_khac.docx"])));

        Assert.True(result.IsSuccess);
        Assert.Equal(["TC3"], result.Checks.Select(c => c.ClaimCode));
    }

    [Theory]
    [InlineData(AiProviders.Claude)]
    [InlineData(AiProviders.OpenAiCompatible)]
    public async Task Khong_kiem_nao_dung_duoc_thi_run_that_bai_kem_ma_nhan_dinh(string provider)
    {
        var result = await RunAsync(
            provider,
            Model(
                Check("ai.srs_product_match", level: null, evidence: []),
                Check("ai.report_language_english", yesNo: null, evidence: [])));

        Assert.False(result.IsSuccess);
        Assert.Contains("TC3", result.Error);
        Assert.Contains("C1b", result.Error);
    }

    [Theory]
    [InlineData(AiProviders.Claude)]
    [InlineData(AiProviders.OpenAiCompatible)]
    public async Task Output_khong_phai_json_van_that_bai(string provider)
    {
        var result = await RunAsync(provider, "không phải json");

        Assert.False(result.IsSuccess);
    }

    [Theory]
    [InlineData(AiProviders.Claude)]
    [InlineData(AiProviders.OpenAiCompatible)]
    public async Task Ti_le_use_case_co_code_do_code_tinh_chu_khong_lay_so_model_tu_dem(string provider)
    {
        var text = """
            {"checks":[{"checkKey":"ai.usecase_code_found","number":0.99,"rationale":"r","evidenceLocations":[]}],
             "useCaseMatches":[
               {"useCaseCode":"UC-05","hasCode":true,"files":["src/Api/BookingController.cs"]},
               {"useCaseCode":"UC-06","hasCode":false,"files":[]}],
             "findings":[]}
            """;

        var result = await RunAsync(provider, text, withUseCases: true);

        Assert.True(result.IsSuccess);
        Assert.Equal(0.5m, Assert.Single(result.Checks).Number);
        Assert.Equal(
            ["Found", "NotFound"],
            result.UseCaseCodeVerdicts.Select(v => v.State));
    }

    private static string Check(
        string key,
        string? level = null,
        double? number = null,
        bool? yesNo = null,
        string[]? evidence = null) =>
        JsonSerializer.Serialize(new
        {
            checkKey = key,
            level,
            number,
            yesNo,
            confidence = 0.8,
            rationale = "r",
            evidenceLocations = evidence ?? [],
        });

    private static string Model(params string[] checks) =>
        $$"""{"checks":[{{string.Join(",", checks)}}],"findings":[]}""";

    [Theory]
    [InlineData(AiProviders.Claude, HttpStatusCode.TooManyRequests)]
    [InlineData(AiProviders.OpenAiCompatible, HttpStatusCode.TooManyRequests)]
    [InlineData(AiProviders.Claude, HttpStatusCode.ServiceUnavailable)]
    [InlineData(AiProviders.OpenAiCompatible, HttpStatusCode.ServiceUnavailable)]
    public async Task Loi_tam_thoi_thi_thu_lai_roi_thanh_cong(string provider, HttpStatusCode firstStatus)
    {
        var handler = new StubHandler(
            Body(provider, Model(Check("ai.srs_product_match", level: "Pass", evidence: ["SRS_Final.docx"]))),
            firstStatus);

        var result = await Client(provider, handler).RunAsync(Request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, handler.RequestBodies.Count);
    }

    [Theory]
    [InlineData(AiProviders.Claude)]
    [InlineData(AiProviders.OpenAiCompatible)]
    public async Task Loi_400_thi_khong_thu_lai(string provider)
    {
        var handler = new StubHandler(Body(provider, "{}"), HttpStatusCode.BadRequest);

        var result = await Client(provider, handler).RunAsync(Request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Single(handler.RequestBodies);
    }

    [Theory]
    [InlineData(AiProviders.Claude)]
    [InlineData(AiProviders.OpenAiCompatible)]
    public async Task Prompt_hoi_tung_use_case_va_kem_goi_y_file(string provider)
    {
        var handler = new StubHandler(Body(provider, "{}"));
        var request = Request with
        {
            CodeHints = [new AiUseCaseCodeHint("UC-05", ["src/Api/BookingController.cs"])],
        };

        await Client(provider, handler).RunAsync(request, CancellationToken.None);

        var sent = Assert.Single(handler.RequestBodies);
        Assert.Contains("useCaseMatches", sent);
        Assert.Contains("UC-05: src/Api/BookingController.cs", sent);
    }

    /// <summary>Gọi client thật với một HTTP handler trả sẵn câu trả lời cho trước.</summary>
    private static Task<AiAssessmentResult> RunAsync(
        string provider,
        string modelText,
        bool withUseCases = false)
    {
        var request = withUseCases
            ? new AiAssessmentRequest(
                "v1",
                1000,
                [new AiCheckRequest("ai.usecase_code_found", "B1", "Number", "q")],
                [],
                ["src/Api/BookingController.cs"],
                [new AiUseCaseInput("UC-05", "Đặt lịch", 3), new AiUseCaseInput("UC-06", "Thanh toán", 3)])
            : Request;

        return Client(provider, new StubHandler(Body(provider, modelText)))
            .RunAsync(request, CancellationToken.None);
    }

    /// <summary>Bọc cùng một câu trả lời theo hình dạng response của từng nhà cung cấp.</summary>
    private static string Body(string provider, string modelText) =>
        provider == AiProviders.Claude
            ? JsonSerializer.Serialize(new
            {
                content = new[] { new { type = "text", text = modelText } },
                usage = new { input_tokens = 10, output_tokens = 5 },
            })
            : JsonSerializer.Serialize(new
            {
                choices = new[] { new { message = new { content = modelText } } },
                usage = new { prompt_tokens = 10, completion_tokens = 5 },
            });

    private static IAiAssessmentClient Client(string provider, StubHandler handler)
    {
        var http = new HttpClient(handler);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Ai:ApiKey"] = "test-key" })
            .Build();

        // Chờ 0 giây giữa hai lần thử để test không ngủ thật.
        var options = Options.Create(new AiOptions
        {
            Provider = provider,
            BaseUrl = "http://localhost/",
            RetryBaseDelaySeconds = 0,
        });

        return provider == AiProviders.Claude
            ? new ClaudeAiAssessmentClient(
                http, options, configuration, NullLogger<ClaudeAiAssessmentClient>.Instance)
            : new OpenAiCompatibleAiAssessmentClient(
                http, options, configuration, NullLogger<OpenAiCompatibleAiAssessmentClient>.Instance);
    }

    /// <summary>Trả <paramref name="firstStatus"/> ở lần gọi đầu, <c>200</c> ở các lần sau.</summary>
    private sealed class StubHandler(string body, HttpStatusCode firstStatus = HttpStatusCode.OK)
        : HttpMessageHandler
    {
        internal List<string> RequestBodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestBodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));

            return new HttpResponseMessage(RequestBodies.Count == 1 ? firstStatus : HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }
    }
}
