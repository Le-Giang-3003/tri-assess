using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Errors;
using TriAssess.Infrastructure.Identity;

namespace TriAssess.Application.UnitTests.Auth;

/// <summary>
/// FR-AUTH-01 · Phân loại lỗi của token endpoint Google: lỗi của người dùng (400) hay lỗi cấu hình
/// phía server (503).
/// </summary>
/// <remarks>
/// RFC 6749 §5.2: 401 chỉ xảy ra khi Google không xác thực được CLIENT (<c>invalid_client</c>) —
/// ClientSecret sai. Trả 400 "thử đăng nhập lại" thì người dùng thử mãi không được và người vận
/// hành không thấy lỗi ở mức Error.
/// </remarks>
public sealed class GoogleOAuthClientTests
{
    private static GoogleOAuthClient Client(HttpStatusCode tokenEndpointStatus) => new(
        new HttpClient(new StubHandler(tokenEndpointStatus)),
        Options.Create(new GoogleOptions
        {
            ClientId = "client-id",
            ClientSecret = "client-secret",
            AllowedRedirectUris = ["http://localhost:5173/auth/callback"],
        }),
        NullLogger<GoogleOAuthClient>.Instance);

    [Fact]
    public async Task Token_endpoint_tra_401_invalid_client_la_loi_cau_hinh_503()
    {
        var act = () => Client(HttpStatusCode.Unauthorized)
            .ExchangeCodeAsync("code", "http://localhost:5173/auth/callback", "verifier", default);

        var error = (await act.Should().ThrowAsync<ExternalServiceException>()).Which;
        error.StatusCode.Should().Be(503);
        error.Code.Should().Be(ErrorCodes.DependencyUnavailable);
    }

    [Fact]
    public async Task Token_endpoint_tra_400_invalid_grant_la_loi_cua_nguoi_dung_400()
    {
        var act = () => Client(HttpStatusCode.BadRequest)
            .ExchangeCodeAsync("code-da-dung", "http://localhost:5173/auth/callback", "verifier", default);

        var error = (await act.Should().ThrowAsync<BadRequestException>()).Which;
        error.Code.Should().Be(ErrorCodes.GoogleExchangeFailed);
    }

    private sealed class StubHandler(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent("""{"error":"stub"}"""),
            });
    }
}
