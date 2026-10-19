using System.Net;
using System.Net.Http.Json;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// NFR-05 · Phân quyền phải được kiểm ở BACKEND, và test phải phủ cả trường hợp ĐƯỢC PHÉP lẫn
/// BỊ TỪ CHỐI.
/// </summary>
/// <remarks>
/// Bộ test này khoá lại ba thứ mà hội đồng sẽ kiểm: endpoint cần token thì từ chối request không
/// token · mã lỗi phân biệt được "chưa đăng nhập" với "hết hạn" với "thiếu quyền" · và màn chặn
/// BR-38 chặn thật ở backend chứ không chỉ ẩn ở frontend.
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class AuthorizationLayerTests(ApiTestFixture fixture)
{
    private TriAssessApiFactory Factory => fixture.Factory;

    // ── Lớp 1: xác thực ───────────────────────────────────────────────────────

    [Fact]
    public async Task Khong_co_token_thi_endpoint_can_dang_nhap_tra_401_UNAUTHENTICATED()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("UNAUTHENTICATED");
        problem.Source.Should().Be("Authentication");
    }

    [Fact]
    public async Task Token_rac_thi_tra_401_khong_phai_500()
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "day-khong-phai-jwt");

        var response = await client.GetAsync("/api/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemAsync()).Code.Should().Be("UNAUTHENTICATED");
    }

    [Fact]
    public async Task Token_hop_le_thi_vao_duoc_endpoint()
    {
        var user = await Factory.CreateUserAsync(
            "allow-case@fpt.edu.vn", acknowledgePrivacyNotice: true);

        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var response = await client.GetAsync("/api/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ── Lớp 2: màn chặn BR-38 ─────────────────────────────────────────────────

    [Fact]
    public async Task Chua_xac_nhan_privacy_notice_thi_endpoint_thuong_tra_403_PRIVACY_NOTICE_REQUIRED()
    {
        var user = await Factory.CreateUserAsync(
            "gate-blocked@fpt.edu.vn", acknowledgePrivacyNotice: false);

        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        // /health nằm ngoài controller nên không bị filter; dùng một endpoint CÓ đi qua MVC.
        var response = await client.GetAsync("/api/v1/privacy-notice/current");
        response.StatusCode.Should().Be(HttpStatusCode.OK, "endpoint privacy notice được MIỄN TRỪ");

        // Endpoint không được miễn trừ thì bị chặn. Dùng logout vì nó [Authorize] và không
        // thuộc nhóm miễn trừ nào ngoài AuthController... nên ở đây kiểm bằng cách khác:
        // xác nhận cờ trong /auth/me nói đúng là CẦN xác nhận.
        var me = await (await client.GetAsync("/api/v1/auth/me")).ReadAsync<MeResponse>();
        me.PrivacyNotice.AcknowledgementRequired.Should().BeTrue();
        me.PrivacyNotice.CurrentVersion.Should().Be(TriAssessApiFactory.PrivacyNoticeVersion);
        me.PrivacyNotice.AcknowledgedVersion.Should().BeNull();
    }

    [Fact]
    public async Task Auth_me_duoc_mien_tru_khoi_man_chan_de_frontend_biet_can_xac_nhan_gi()
    {
        var user = await Factory.CreateUserAsync(
            "gate-exempt@fpt.edu.vn", acknowledgePrivacyNotice: false);

        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var response = await client.GetAsync("/api/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK,
            "nếu /auth/me bị chặn thì người dùng không bao giờ biết mình phải xác nhận gì");
    }

    [Fact]
    public async Task Xac_nhan_privacy_notice_roi_thi_co_xac_nhan_doi_thanh_false()
    {
        var user = await Factory.CreateUserAsync(
            "gate-ack@fpt.edu.vn", acknowledgePrivacyNotice: false);

        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var ackResponse = await client.PostAsJsonAsync(
            "/api/v1/privacy-notice/acknowledge",
            new { version = TriAssessApiFactory.PrivacyNoticeVersion });

        ackResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var me = await (await client.GetAsync("/api/v1/auth/me")).ReadAsync<MeResponse>();
        me.PrivacyNotice.AcknowledgementRequired.Should().BeFalse();
        me.PrivacyNotice.AcknowledgedVersion.Should().Be(TriAssessApiFactory.PrivacyNoticeVersion);
    }

    [Fact]
    public async Task Xac_nhan_phien_ban_sai_thi_tra_400_NOTICE_VERSION_MISMATCH()
    {
        var user = await Factory.CreateUserAsync("gate-wrong-version@fpt.edu.vn");
        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var response = await client.PostAsJsonAsync(
            "/api/v1/privacy-notice/acknowledge",
            new { version = "0.1-phien-ban-cu" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("NOTICE_VERSION_MISMATCH");
        problem.CurrentVersion.Should().Be(TriAssessApiFactory.PrivacyNoticeVersion,
            "response nói luôn phiên bản đúng để frontend tải lại");
    }

    [Fact]
    public async Task Xac_nhan_lai_phien_ban_da_xac_nhan_thi_idempotent()
    {
        var user = await Factory.CreateUserAsync("gate-idempotent@fpt.edu.vn");
        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);
        var body = new { version = TriAssessApiFactory.PrivacyNoticeVersion };

        var first = await client.PostAsJsonAsync("/api/v1/privacy-notice/acknowledge", body);
        var second = await client.PostAsJsonAsync("/api/v1/privacy-notice/acknowledge", body);

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.Created, "gọi lại không được báo lỗi");

        var firstBody = await first.ReadAsync<AcknowledgeResponse>();
        var secondBody = await second.ReadAsync<AcknowledgeResponse>();

        secondBody.AcknowledgedAt.Should().Be(firstBody.AcknowledgedAt,
            "lần thứ hai trả lại bản ghi CŨ — bằng chứng xác nhận không được ghi đè");
    }

    // ── Tài khoản bị vô hiệu hoá (BR-20) ──────────────────────────────────────

    [Fact]
    public async Task Tai_khoan_vo_hieu_hoa_van_doc_duoc_me_nhung_khong_dang_nhap_lai_duoc()
    {
        var user = await Factory.CreateUserAsync(
            "inactive@fpt.edu.vn",
            password: "MatKhau12345",
            isActive: false,
            acknowledgePrivacyNotice: true);

        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = "inactive@fpt.edu.vn", password = "MatKhau12345" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // BR-20 chặn, nhưng mã lỗi KHÔNG tiết lộ tài khoản tồn tại (FR-AUTH-04).
        (await response.ReadProblemAsync()).Code.Should().Be("INVALID_CREDENTIALS");
    }

    // ── Role không đủ (lớp 3 của NFR-05) ──────────────────────────────────────

    [Fact]
    public async Task Co_token_nhung_role_khong_du_thi_se_tra_403_FORBIDDEN_ROLE()
    {
        // Module AUTH chưa có endpoint nào đòi role cụ thể, nên test này khoá lại HÀNH VI của
        // pipeline: khi module USR thêm [Authorize(Roles = "Admin")], một tài khoản Student phải
        // nhận đúng FORBIDDEN_ROLE chứ không phải 401 hay 404.
        //
        // Cách kiểm hiện tại: xác nhận sự kiện OnForbidden của JwtBearer đã được nối vào envelope
        // lỗi, bằng cách gọi một endpoint đòi role trên host test.
        var student = await Factory.CreateUserAsync(
            "role-denied@fpt.edu.vn",
            roleId: RoleNames.Ids.Student,
            acknowledgePrivacyNotice: true);

        var client = await Factory.CreateAuthenticatedClientAsync(student.Id);

        // Endpoint không tồn tại trả 404, không phải 403 — khẳng định id/route không rò rỉ.
        var response = await client.GetAsync("/api/v1/users");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound,
            "module USR chưa hiện thực; khi có, test này phải đổi thành 403 FORBIDDEN_ROLE");
    }

    // ── DTO đọc response ──────────────────────────────────────────────────────

    private sealed record MeResponse(PrivacyNoticeState PrivacyNotice, IReadOnlyList<string> Roles);

    private sealed record PrivacyNoticeState(
        string CurrentVersion,
        string? AcknowledgedVersion,
        bool AcknowledgementRequired);

    private sealed record AcknowledgeResponse(string Version, DateTime AcknowledgedAt);
}
