using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// FR-USR-06 · Báo cáo phân quyền qua host thật — <c>docs/api/usr.md</c>. NFR-05: cả case được phép
/// lẫn bị từ chối cho từng role; luồng 202 → poll → tải file; mỗi lần tải ghi <c>Export</c>.
/// </summary>
[Collection(ApiTestCollection.Name)]
public sealed class UsrPermissionReportEndpointTests(ApiTestFixture fixture)
{
    private TriAssessApiFactory Factory => fixture.Factory;

    private async Task<HttpClient> ClientFor(string email, int roleId)
    {
        var user = await Factory.CreateUserAsync(email, roleId: roleId, acknowledgePrivacyNotice: true);
        return await Factory.CreateAuthenticatedClientAsync(user.Id);
    }

    [Theory]
    [InlineData("POST", "/api/v1/reports/permission")]
    [InlineData("GET", "/api/v1/reports/permission")]
    [InlineData("GET", "/api/v1/reports/permission/1")]
    [InlineData("GET", "/api/v1/reports/permission/1/file")]
    public async Task Xuat_file_chi_danh_cho_Admin_PM_bi_tu_choi_FORBIDDEN_ROLE(string method, string url)
    {
        var pm = await ClientFor($"upr-pm-{method}{url.GetHashCode()}@fpt.edu.vn", RoleNames.Ids.ProgramManager);

        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST") request.Content = JsonContent.Create(new { format = "Xlsx" });

        var response = await pm.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE");
    }

    [Theory]
    [InlineData(RoleNames.Ids.Lecturer)]
    [InlineData(RoleNames.Ids.Student)]
    public async Task Muc_xung_dot_tu_choi_nguoi_khong_phai_Admin_hay_PM(int roleId)
    {
        var client = await ClientFor($"upr-conf-deny-{roleId}@fpt.edu.vn", roleId);

        var response = await client.GetAsync("/api/v1/reports/permission/conflicts?termId=1");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE");
    }

    [Fact]
    public async Task PM_xem_duoc_muc_xung_dot_cua_mot_ky()
    {
        var pm = await ClientFor("upr-conf-pm@fpt.edu.vn", RoleNames.Ids.ProgramManager);
        var term = await Factory.CreateTermAsync("UPR01");

        var response = await pm.GetAsync($"/api/v1/reports/permission/conflicts?termId={term.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.ReadAsync<JsonElement>()).ValueKind.Should().Be(JsonValueKind.Array);
    }

    [Fact]
    public async Task Muc_xung_dot_khong_co_pham_vi_tra_VALIDATION_FAILED()
    {
        var admin = await ClientFor("upr-conf-noscope@fpt.edu.vn", RoleNames.Ids.Admin);

        var problem = await (await admin.GetAsync("/api/v1/reports/permission/conflicts")).ReadProblemAsync();

        problem.Code.Should().Be("VALIDATION_FAILED");
    }

    [Fact]
    public async Task Muc_xung_dot_cua_moc_khong_ton_tai_tra_NOT_FOUND()
    {
        var admin = await ClientFor("upr-conf-404@fpt.edu.vn", RoleNames.Ids.Admin);

        var response = await admin.GetAsync("/api/v1/reports/permission/conflicts?roundId=999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Dinh_dang_khong_hop_le_tra_VALIDATION_FAILED_kem_field_format()
    {
        var admin = await ClientFor("upr-badformat@fpt.edu.vn", RoleNames.Ids.Admin);

        var problem = await (await admin.PostAsJsonAsync("/api/v1/reports/permission", new { format = "Pdf" }))
            .ReadProblemAsync();

        problem.Code.Should().Be("VALIDATION_FAILED");
        problem.Errors.Should().ContainKey("format");
    }

    [Fact]
    public async Task Admin_xuat_poll_roi_tai_file_va_moi_lan_tai_ghi_audit_Export()
    {
        var admin = await ClientFor("upr-flow@fpt.edu.vn", RoleNames.Ids.Admin);
        var term = await Factory.CreateTermAsync("UPR02");

        var accepted = await admin.PostAsJsonAsync(
            "/api/v1/reports/permission", new { termId = term.Id, format = "Xlsx" });

        accepted.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var queued = await accepted.ReadAsync<JsonElement>();
        queued.GetProperty("status").GetString().Should().Be(GeneratedReportStatuses.Queued);
        queued.GetProperty("generatedByEmail").GetString().Should().Be("upr-flow@fpt.edu.vn");
        var id = queued.GetProperty("id").GetInt32();

        // Chưa chạy job: tải file bị chặn với mã riêng, không phải 404.
        var early = await admin.GetAsync($"/api/v1/reports/permission/{id}/file");
        early.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await early.ReadProblemAsync()).Code.Should().Be("REPORT_NOT_READY");

        await Factory.RunPendingJobsAsync();

        var polled = await (await admin.GetAsync($"/api/v1/reports/permission/{id}")).ReadAsync<JsonElement>();
        polled.GetProperty("status").GetString().Should().Be(GeneratedReportStatuses.Succeeded);
        polled.GetProperty("fileName").GetString().Should().EndWith(".xlsx");
        polled.GetProperty("termId").GetInt32().Should().Be(term.Id);

        var file = await admin.GetAsync($"/api/v1/reports/permission/{id}/file");
        file.StatusCode.Should().Be(HttpStatusCode.OK);
        file.Content.Headers.ContentType!.MediaType.Should().Be(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        (await file.Content.ReadAsByteArrayAsync()).Should().NotBeEmpty();

        var (items, _) = await (await admin.GetAsync("/api/v1/reports/permission?pageSize=200"))
            .ReadPageAsync<JsonElement>();
        items.Should().Contain(i => i.GetProperty("id").GetInt32() == id);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await db.AuditLogs.AsNoTracking().AnyAsync(a =>
                a.Action == AuditActions.Export
                && a.EntityType == nameof(GeneratedReport)
                && a.EntityId == id.ToString()))
            .Should().BeTrue("dữ liệu phân quyền rời hệ thống ở lần tải, nên lần tải phải để lại vết");
    }

    [Fact]
    public async Task Id_khong_ton_tai_tra_NOT_FOUND()
    {
        var admin = await ClientFor("upr-404@fpt.edu.vn", RoleNames.Ids.Admin);

        (await admin.GetAsync("/api/v1/reports/permission/999999")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await admin.GetAsync("/api/v1/reports/permission/999999/file")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
