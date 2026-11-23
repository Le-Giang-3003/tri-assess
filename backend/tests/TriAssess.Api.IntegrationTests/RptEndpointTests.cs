using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Domain.Identity;
using TriAssess.Domain.SystemConfig;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// FR-RPT-01…05 · Module RPT qua host thật — <c>docs/api/rpt.md</c>.
/// </summary>
/// <remarks>
/// <c>NFR-05</c>: cả case được phép lẫn bị từ chối cho từng role. Ba endpoint của PM
/// (<c>/rounds/{id}/progress</c>, hai <c>/reports/*</c>) chỉ có lớp 1 — xem ghi chú handler về việc
/// tại sao chúng không có assignment guard.
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class RptEndpointTests(ApiTestFixture fixture)
{
    private TriAssessApiFactory Factory => fixture.Factory;

    private async Task<HttpClient> ClientFor(string email, int roleId)
    {
        var user = await Factory.CreateUserAsync(email, roleId: roleId, acknowledgePrivacyNotice: true);
        return await Factory.CreateAuthenticatedClientAsync(user.Id);
    }

    // ── NFR-05 lớp 1: deny ───────────────────────────────────────────────────────

    [Theory]
    [InlineData(RoleNames.Ids.Student)]
    [InlineData(RoleNames.Ids.Lecturer)]
    [InlineData(RoleNames.Ids.Admin)]
    public async Task Dashboard_tien_do_tu_choi_moi_vai_tru_PM(int roleId)
    {
        var client = await ClientFor($"rpt-prog-deny-{roleId}@fpt.edu.vn", roleId);

        var response = await client.GetAsync("/api/v1/rounds/1/progress");

        // SCR-27 trong bảng Screen Authorization chỉ có MỘT dấu X, ở cột Program Manager.
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE");
    }

    [Theory]
    [InlineData("POST", "/api/v1/reports/round-summary")]
    [InlineData("GET", "/api/v1/reports/round-summary")]
    [InlineData("GET", "/api/v1/reports/round-summary/1")]
    [InlineData("GET", "/api/v1/reports/round-summary/1/file")]
    [InlineData("POST", "/api/v1/reports/research-dataset")]
    [InlineData("GET", "/api/v1/reports/research-dataset")]
    [InlineData("GET", "/api/v1/reports/research-dataset/1")]
    [InlineData("GET", "/api/v1/reports/research-dataset/1/file")]
    public async Task Hai_lan_xuat_tu_choi_Admin(string method, string url)
    {
        var admin = await ClientFor(
            $"rpt-exp-deny-{method}{url.GetHashCode()}@fpt.edu.vn", RoleNames.Ids.Admin);

        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST") request.Content = JsonContent.Create(new { roundId = 1, format = "Xlsx" });

        var response = await admin.SendAsync(request);

        // Khác FR-USR-06 (chỉ Admin): hai lần xuất của RPT thuộc PM, vì khung đánh giá và vòng đời
        // mốc do PM sở hữu.
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE");
    }

    [Theory]
    [InlineData(RoleNames.Ids.Lecturer)]
    [InlineData(RoleNames.Ids.ProgramManager)]
    [InlineData(RoleNames.Ids.Admin)]
    public async Task Ket_qua_cua_toi_chi_danh_cho_sinh_vien(int roleId)
    {
        var client = await ClientFor($"rpt-res-deny-{roleId}@fpt.edu.vn", roleId);

        var response = await client.GetAsync("/api/v1/me/results");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE");
    }

    [Fact]
    public async Task Thong_bao_tu_choi_nguoi_chua_dang_nhap()
    {
        var anonymous = Factory.CreateClient();

        var response = await anonymous.GetAsync("/api/v1/me/notifications");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── NFR-05 lớp 1: allow ──────────────────────────────────────────────────────

    [Theory]
    [InlineData(RoleNames.Ids.Student)]
    [InlineData(RoleNames.Ids.Lecturer)]
    [InlineData(RoleNames.Ids.ProgramManager)]
    [InlineData(RoleNames.Ids.Admin)]
    public async Task Moi_vai_doc_duoc_thong_bao_cua_chinh_minh(int roleId)
    {
        var client = await ClientFor($"rpt-notif-allow-{roleId}@fpt.edu.vn", roleId);

        var response = await client.GetAsync("/api/v1/me/notifications");

        // 11 sự kiện của FR-RPT-04 đi tới cả bốn vai, nên `[Authorize]` trần là đúng mức.
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var envelope = await response.ReadEnvelopeAsync<List<NotificationResponse>>();
        envelope.Success.Should().BeTrue();
    }

    [Fact]
    public async Task So_thong_bao_chua_doc_bat_dau_tu_0()
    {
        var client = await ClientFor("rpt-unread-0@fpt.edu.vn", RoleNames.Ids.Student);

        var response = await client.GetAsync("/api/v1/me/notifications/unread-count");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.ReadEnvelopeAsync<UnreadCountResponse>()).Data!.Unread.Should().Be(0);
    }

    [Fact]
    public async Task Sinh_vien_khong_co_nhom_thay_mang_ket_qua_rong()
    {
        var client = await ClientFor("rpt-res-empty@fpt.edu.vn", RoleNames.Ids.Student);

        var response = await client.GetAsync("/api/v1/me/results");

        // "Chưa có kết quả" là một câu trả lời hợp lệ, không phải 404.
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.ReadEnvelopeAsync<List<object>>()).Data.Should().BeEmpty();
    }

    [Fact]
    public async Task PM_xem_dashboard_cua_moc_khong_ton_tai_tra_404()
    {
        var pm = await ClientFor("rpt-prog-404@fpt.edu.vn", RoleNames.Ids.ProgramManager);

        var response = await pm.GetAsync("/api/v1/rounds/999999/progress");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemAsync()).Code.Should().Be("NOT_FOUND");
    }

    // ── Hợp đồng lỗi ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Dinh_dang_la_bi_tu_choi_VALIDATION_FAILED()
    {
        var pm = await ClientFor("rpt-fmt-invalid@fpt.edu.vn", RoleNames.Ids.ProgramManager);

        var response = await pm.PostAsJsonAsync(
            "/api/v1/reports/research-dataset", new { format = "Pdf" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be("VALIDATION_FAILED");
    }

    [Fact]
    public async Task Ky_khong_ton_tai_tra_404_khi_xuat_bo_du_lieu()
    {
        var pm = await ClientFor("rpt-term-404@fpt.edu.vn", RoleNames.Ids.ProgramManager);

        var response = await pm.PostAsJsonAsync(
            "/api/v1/reports/research-dataset", new { termId = 999999, format = "Xlsx" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemAsync()).Code.Should().Be("NOT_FOUND");
    }

    [Fact]
    public async Task Danh_dau_thong_bao_khong_ton_tai_tra_404()
    {
        var client = await ClientFor("rpt-notif-404@fpt.edu.vn", RoleNames.Ids.Student);

        var response = await client.PostAsync("/api/v1/me/notifications/999999/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemAsync()).Code.Should().Be("NOT_FOUND");
    }

    [Fact]
    public async Task Mot_id_cua_loai_bao_cao_khac_tra_404()
    {
        var pm = await ClientFor("rpt-crosstype@fpt.edu.vn", RoleNames.Ids.ProgramManager);

        // Dựng một dòng thuộc loại ResearchDataset rồi gọi nó qua endpoint của RoundSummary.
        var reportId = await SeedReportAsync(
            GeneratedReportTypes.ResearchDataset, """{"termId":null,"roundId":null,"format":"Xlsx"}""");

        var response = await pm.GetAsync($"/api/v1/reports/round-summary/{reportId}");

        // Hai lần xuất có mức nhạy cảm khác nhau; một id không được đi qua endpoint của loại kia.
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Tai_file_cua_lan_xuat_chua_xong_tra_409()
    {
        var pm = await ClientFor("rpt-notready@fpt.edu.vn", RoleNames.Ids.ProgramManager);

        var reportId = await SeedReportAsync(
            GeneratedReportTypes.RoundSummary, """{"roundId":1,"format":"Xlsx"}""");

        var response = await pm.GetAsync($"/api/v1/reports/round-summary/{reportId}/file");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be("REPORT_NOT_READY");
    }

    /// <summary>Một dòng <c>GeneratedReports</c> ở <c>Queued</c>, không chạy job.</summary>
    private async Task<int> SeedReportAsync(string reportType, string parameters)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var report = new GeneratedReport
        {
            ReportType = reportType,
            Status = GeneratedReportStatuses.Queued,
            Parameters = parameters,
            CreatedAt = DateTime.UtcNow,
        };

        db.GeneratedReports.Add(report);
        await db.SaveChangesAsync();

        return report.Id;
    }

    private sealed record NotificationResponse(
        int Id, string Type, string Title, string? Body, string? LinkUrl, bool IsRead);

    private sealed record UnreadCountResponse(int Unread);
}
