using System.Net;
using System.Net.Http.Json;
using TriAssess.Api.IntegrationTests.TestKit;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Hạn mức theo IP của <c>/auth/login</c> (api doc §3.5) và <c>/auth/password/forgot</c> (§3.7).
/// </summary>
/// <remarks>
/// Dựng host RIÊNG với ngưỡng rất thấp, không dùng host chung của collection: mọi request của
/// TestServer chung một "IP", nên dùng chung host thì test này làm test khác bị 429.
/// </remarks>
public sealed class RateLimitingTests : IAsyncLifetime
{
    private const int LoginLimit = 3;
    private const int ForgotLimit = 2;

    private readonly TriAssessApiFactory _factory = new(new Dictionary<string, string?>
    {
        ["Auth:LoginRequestsPerMinutePerIp"] = LoginLimit.ToString(),
        ["Auth:PasswordResetRequestsPerHourPerIp"] = ForgotLimit.ToString(),
    });

    public Task InitializeAsync() => _factory.InitializeAsync();

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Login_vuot_han_muc_theo_IP_thi_429_RATE_LIMITED_kem_Retry_After()
    {
        var client = _factory.CreateClient();
        var body = new { email = "khong-ton-tai@fpt.edu.vn", password = "SaiMatKhau123" };

        for (var i = 0; i < LoginLimit; i++)
        {
            (await client.PostAsJsonAsync("/api/v1/auth/login", body))
                .StatusCode.Should().Be(HttpStatusCode.Unauthorized, "trong hạn mức thì vẫn xử lý bình thường");
        }

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", body);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter.Should().NotBeNull("frontend cần biết khi nào thử lại");

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("RATE_LIMITED");
        problem.Source.Should().Be("RateLimit");
    }

    [Fact]
    public async Task Forgot_password_vuot_han_muc_theo_IP_thi_429_nhu_nhau_bat_ke_email()
    {
        // Hạn mức theo IP được phép trả 429 vì nó áp NHƯ NHAU cho email có thật và email bịa —
        // khác hạn mức theo email, vốn phải im lặng để không lộ email tồn tại.
        var client = _factory.CreateClient();

        for (var i = 0; i < ForgotLimit; i++)
        {
            (await client.PostAsJsonAsync("/api/v1/auth/password/forgot", new { email = $"bia-{i}@fpt.edu.vn" }))
                .StatusCode.Should().Be(HttpStatusCode.Accepted);
        }

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/password/forgot", new { email = "bia-khac@fpt.edu.vn" });

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await response.ReadProblemAsync()).Code.Should().Be("RATE_LIMITED");
    }

    [Fact]
    public async Task Endpoint_khac_khong_bi_han_muc_cua_login()
    {
        var client = _factory.CreateClient();
        var body = new { email = "khong-ton-tai@fpt.edu.vn", password = "SaiMatKhau123" };

        for (var i = 0; i <= LoginLimit; i++)
        {
            await client.PostAsJsonAsync("/api/v1/auth/login", body);
        }

        (await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = "token-la" }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized, "refresh không chịu hạn mức của login");
    }
}
