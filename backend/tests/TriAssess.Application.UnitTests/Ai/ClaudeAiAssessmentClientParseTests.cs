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
public sealed class ClaudeAiAssessmentClientParseTests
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

    [Fact]
    public async Task Mot_kiem_co_minh_chung_mot_kiem_bo_ngo_thi_run_van_thanh_cong()
    {
        var result = await RunAsync(
            Model(
                Check("ai.srs_product_match", level: "Pass", evidence: ["SRS_Final.docx"]),
                Check("ai.report_language_english", yesNo: true, evidence: [])));

        Assert.True(result.IsSuccess);
        var kept = Assert.Single(result.Checks);
        Assert.Equal("TC3", kept.ClaimCode);
    }

    [Fact]
    public async Task Minh_chung_bia_bi_bo_nhung_kiem_con_lai_giu_nguyen()
    {
        var result = await RunAsync(
            Model(
                Check("ai.srs_product_match", level: "Pass", evidence: ["SRS_Final.docx"]),
                Check("ai.report_language_english", yesNo: true, evidence: ["Bao_cao_khac.docx"])));

        Assert.True(result.IsSuccess);
        Assert.Equal(["TC3"], result.Checks.Select(c => c.ClaimCode));
    }

    [Fact]
    public async Task Khong_kiem_nao_dung_duoc_thi_run_that_bai_kem_ma_nhan_dinh()
    {
        var result = await RunAsync(
            Model(
                Check("ai.srs_product_match", level: null, evidence: []),
                Check("ai.report_language_english", yesNo: null, evidence: [])));

        Assert.False(result.IsSuccess);
        Assert.Contains("TC3", result.Error);
        Assert.Contains("C1b", result.Error);
    }

    [Fact]
    public async Task Output_khong_phai_json_van_that_bai()
    {
        var result = await RunAsync("không phải json");

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Ti_le_use_case_co_code_do_code_tinh_chu_khong_lay_so_model_tu_dem()
    {
        var text = """
            {"checks":[{"checkKey":"ai.usecase_code_found","number":0.99,"rationale":"r","evidenceLocations":[]}],
             "useCaseMatches":[
               {"useCaseCode":"UC-05","hasCode":true,"files":["src/Api/BookingController.cs"]},
               {"useCaseCode":"UC-06","hasCode":false,"files":[]}],
             "findings":[]}
            """;

        var result = await RunAsync(text, withUseCases: true);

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

    /// <summary>Gọi client thật với một HTTP handler trả sẵn body cho trước.</summary>
    private static Task<AiAssessmentResult> RunAsync(string modelText, bool withUseCases = false)
    {
        var body = JsonSerializer.Serialize(new
        {
            content = new[] { new { type = "text", text = modelText } },
            usage = new { input_tokens = 10, output_tokens = 5 },
        });

        var http = new HttpClient(new StubHandler(body));
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Ai:ApiKey"] = "test-key" })
            .Build();

        var client = new ClaudeAiAssessmentClient(
            http,
            Options.Create(new AiOptions { BaseUrl = "http://localhost/" }),
            configuration,
            NullLogger<ClaudeAiAssessmentClient>.Instance);

        var request = withUseCases
            ? new AiAssessmentRequest(
                "v1",
                1000,
                [new AiCheckRequest("ai.usecase_code_found", "B1", "Number", "q")],
                [],
                ["src/Api/BookingController.cs"],
                [new AiUseCaseInput("UC-05", "Đặt lịch", 3), new AiUseCaseInput("UC-06", "Thanh toán", 3)])
            : Request;

        return client.RunAsync(request, CancellationToken.None);
    }

    private sealed class StubHandler(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
    }
}
