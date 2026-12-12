using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Infrastructure.Evidence;
using TriAssess.Infrastructure.GitHub;

namespace TriAssess.Application.UnitTests.Evidence;

/// <summary>
/// FR-EVD-07 · Kiểm quyền truy cập repository — phân biệt HẾT HẠN MỨC với KHÔNG CÓ QUYỀN.
/// </summary>
/// <remarks>
/// GitHub trả <c>403</c> cho cả hai. Gộp chúng lại thì một nhóm khai đúng một repository công
/// khai vẫn nhận <c>REPOSITORY_NOT_ACCESSIBLE</c> và đi sửa quyền trên một repository không có
/// vấn đề gì — đúng tình huống đã gặp khi chưa cấu hình token (hạn mức 60 lượt/giờ).
/// </remarks>
public sealed class GitHubRepositoryClientTests
{
    private static readonly DateTime Now = new(2026, 12, 12, 8, 0, 0, DateTimeKind.Utc);

    private sealed class StubHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(respond());
        }
    }

    private static (GitHubRepositoryClient Client, StubHandler Handler, GitHubRateLimitGate Gate)
        Build(Func<HttpResponseMessage> respond)
    {
        var handler = new StubHandler(respond);
        var options = Options.Create(new GitHubOptions { RetryCount = 0 });

        var gate = new GitHubRateLimitGate(
            new FakeClock(Now), options, NullLogger<GitHubRateLimitGate>.Instance);

        var client = new GitHubRepositoryClient(
            new HttpClient(handler),
            options,
            gate,
            NullLogger<GitHubRepositoryClient>.Instance);

        return (client, handler, gate);
    }

    private static HttpResponseMessage RateLimited()
    {
        var response = new HttpResponseMessage(HttpStatusCode.Forbidden);
        response.Headers.Add("x-ratelimit-remaining", "0");
        response.Headers.Add(
            "x-ratelimit-reset", new DateTimeOffset(Now.AddMinutes(20)).ToUnixTimeSeconds().ToString());

        return response;
    }

    [Fact]
    public async Task Het_han_muc_tra_Unavailable_chu_khong_phai_NotAccessible()
    {
        var (client, _, _) = Build(RateLimited);

        var result = await client.CheckAccessAsync("Le-Giang-3003", "tri-assess", default);

        // Unavailable → DEPENDENCY_UNAVAILABLE (503) "thử lại sau", chứ không phải
        // REPOSITORY_NOT_ACCESSIBLE (400) "cấp quyền hoặc sửa đường dẫn".
        result.Status.Should().Be(GitHubAccessStatus.Unavailable);
    }

    [Fact]
    public async Task Loi_403_khong_kem_header_han_muc_van_la_NotAccessible()
    {
        var (client, _, _) = Build(() => new HttpResponseMessage(HttpStatusCode.Forbidden));

        var result = await client.CheckAccessAsync("ai-do", "repo-rieng-tu", default);

        result.Status.Should().Be(GitHubAccessStatus.NotAccessible);
    }

    [Fact]
    public async Task Dang_bi_chan_thi_KHONG_gui_them_request_nao()
    {
        var (client, handler, _) = Build(RateLimited);

        await client.CheckAccessAsync("Le-Giang-3003", "tri-assess", default);
        await client.CheckAccessAsync("Le-Giang-3003", "tri-assess", default);

        // Lời gọi thứ hai bị cổng chặn tại chỗ: gửi tiếp khi đã hết hạn mức vừa chắc chắn hỏng,
        // vừa có thể kéo dài thời gian bị chặn (secondary limit).
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task Niem_phong_khong_bi_chan_boi_loi_GitHub()
    {
        var (client, _, _) = Build(RateLimited);

        // NFR-10: HEAD không lấy được thì trả null, không ném — bộ minh chứng vẫn được chốt.
        var sha = await client.TryGetHeadCommitShaAsync("o", "n", "main", default);

        sha.Should().BeNull();
    }
}
