using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Domain.SystemConfig;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// FR-USR-05 [v1.1] · Đồng ý tham gia nghiên cứu qua host thật — <c>POST /privacy-notice/acknowledge</c>
/// và <c>PUT /me/research-consent</c>.
/// </summary>
/// <remarks>
/// Khoá lại: lựa chọn nghiên cứu KHÔNG mở hay đóng màn chặn BR-38 · endpoint đổi ý vẫn nằm SAU
/// màn chặn · trạng thái hiện ra ở <c>/auth/me</c> để frontend điền sẵn · mỗi lần đổi ý để lại
/// vết ở <c>AuditLogs</c> (NFR-13).
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class ResearchConsentEndpointTests(ApiTestFixture fixture)
{
    private TriAssessApiFactory Factory => fixture.Factory;

    [Fact]
    public async Task Khong_co_token_thi_doi_y_tra_401()
    {
        var response = await Factory.CreateClient()
            .PutAsJsonAsync("/api/v1/me/research-consent", new { researchConsent = true });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemAsync()).Code.Should().Be("UNAUTHENTICATED");
    }

    [Fact]
    public async Task Chua_xac_nhan_thong_bao_thi_doi_y_bi_man_chan_tra_403()
    {
        var user = await Factory.CreateUserAsync("consent-gated@fpt.edu.vn", acknowledgePrivacyNotice: false);
        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var response = await client.PutAsJsonAsync("/api/v1/me/research-consent", new { researchConsent = true });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be("PRIVACY_NOTICE_REQUIRED");
    }

    [Fact]
    public async Task Xac_nhan_kem_dong_y_roi_rut_lai_thi_me_phan_anh_dung_va_co_vet_audit()
    {
        var user = await Factory.CreateUserAsync("consent-flow@fpt.edu.vn", acknowledgePrivacyNotice: false);
        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var acknowledge = await client.PostAsJsonAsync(
            "/api/v1/privacy-notice/acknowledge",
            new { version = TriAssessApiFactory.PrivacyNoticeVersion, researchConsent = true });
        acknowledge.StatusCode.Should().Be(HttpStatusCode.Created);

        (await (await client.GetAsync("/api/v1/auth/me")).ReadAsync<MeResponse>())
            .PrivacyNotice.ResearchConsent.Should().BeTrue();

        var withdraw = await client.PutAsJsonAsync("/api/v1/me/research-consent", new { researchConsent = false });
        var result = await withdraw.ReadAsync<ResearchConsentBody>();
        result.ResearchConsent.Should().BeFalse();
        result.Version.Should().Be(TriAssessApiFactory.PrivacyNoticeVersion);

        var me = await (await client.GetAsync("/api/v1/auth/me")).ReadAsync<MeResponse>();
        me.PrivacyNotice.ResearchConsent.Should().BeFalse();
        me.PrivacyNotice.AcknowledgementRequired.Should().BeFalse("rút đồng ý nghiên cứu KHÔNG đóng lại màn chặn");

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var audited = await db.AuditLogs.AsNoTracking().AnyAsync(a =>
            a.UserId == user.Id
            && a.EntityType == nameof(PrivacyNoticeAcknowledgement)
            && a.Action == "Update");
        audited.Should().BeTrue("mỗi lần đổi ý phải để lại vết (NFR-13)");
    }

    [Fact]
    public async Task Thieu_researchConsent_thi_tra_400_VALIDATION_FAILED()
    {
        var user = await Factory.CreateUserAsync("consent-empty@fpt.edu.vn", acknowledgePrivacyNotice: true);
        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var response = await client.PutAsJsonAsync("/api/v1/me/research-consent", new { });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("VALIDATION_FAILED");
        problem.Errors.Should().ContainKey("researchConsent");
    }

    private sealed record ResearchConsentBody(string Version, bool ResearchConsent);

    private sealed record MeResponse(PrivacyNoticeState PrivacyNotice);

    private sealed record PrivacyNoticeState(bool AcknowledgementRequired, bool ResearchConsent);
}
