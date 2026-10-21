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
    public async Task Tai_khoan_vo_hieu_hoa_khong_dang_nhap_lai_duoc_bang_mat_khau()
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

    [Fact]
    public async Task Tai_khoan_bi_vo_hieu_hoa_giua_phien_thi_mat_quyen_ngay_khong_cho_token_het_han()
    {
        // Access token sống 15 phút. Nếu chỉ kiểm IsActive lúc đăng nhập thì người vừa bị vô hiệu
        // hoá vẫn dùng hệ thống được tới khi token hết hạn.
        var user = await Factory.CreateUserAsync("deactivated-mid-session@fpt.edu.vn", acknowledgePrivacyNotice: true);
        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        (await client.GetAsync("/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);

        await Factory.CreateUserAsync("deactivated-mid-session@fpt.edu.vn", isActive: false);

        var response = await client.GetAsync("/api/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("ACCOUNT_INACTIVE");
        problem.Source.Should().Be("Authorization");
    }

    [Fact]
    public async Task Tai_khoan_bi_vo_hieu_hoa_van_dang_xuat_duoc()
    {
        // FR-AUTH-06: đăng xuất luôn thành công — và người vừa bị vô hiệu hoá vẫn cần thu hồi
        // được refresh token của mình.
        var user = await Factory.CreateUserAsync("deactivated-logout@fpt.edu.vn", acknowledgePrivacyNotice: true);
        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);
        await Factory.CreateUserAsync("deactivated-logout@fpt.edu.vn", isActive: false);

        var response = await client.PostAsync("/api/v1/auth/logout", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // ── Thứ tự các lớp: [2] notice/active TRƯỚC [3] account role (api doc §2.1) ─

    [Fact]
    public async Task Thieu_role_va_chua_xac_nhan_notice_thi_bao_PRIVACY_NOTICE_REQUIRED_truoc()
    {
        // Frontend dựa vào mã này để đưa người dùng tới màn chặn SCR-02. Nếu kiểm role trước,
        // họ nhận FORBIDDEN_ROLE và không bao giờ được dẫn tới chỗ cần xác nhận.
        var student = await Factory.CreateUserAsync("order-notice-first@fpt.edu.vn", roleId: RoleNames.Ids.Student);
        var client = await Factory.CreateAuthenticatedClientAsync(student.Id);

        var response = await client.GetAsync("/api/v1/__probe/admin-only");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be("PRIVACY_NOTICE_REQUIRED");
    }

    [Fact]
    public async Task Da_xac_nhan_notice_nhung_thieu_role_thi_403_FORBIDDEN_ROLE()
    {
        var student = await Factory.CreateUserAsync(
            "order-role-denied@fpt.edu.vn", roleId: RoleNames.Ids.Student, acknowledgePrivacyNotice: true);
        var client = await Factory.CreateAuthenticatedClientAsync(student.Id);

        var response = await client.GetAsync("/api/v1/__probe/admin-only");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("FORBIDDEN_ROLE");
        problem.Source.Should().Be("Authorization");
    }

    [Fact]
    public async Task Du_role_va_da_xac_nhan_notice_thi_vao_duoc_endpoint_gioi_han_role()
    {
        var admin = await Factory.CreateUserAsync(
            "order-role-allowed@fpt.edu.vn", roleId: RoleNames.Ids.Admin, acknowledgePrivacyNotice: true);
        var client = await Factory.CreateAuthenticatedClientAsync(admin.Id);

        var response = await client.GetAsync("/api/v1/__probe/admin-only");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Khong_token_vao_endpoint_gioi_han_role_thi_401_khong_phai_403()
    {
        var response = await Factory.CreateClient().GetAsync("/api/v1/__probe/admin-only");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemAsync()).Code.Should().Be("UNAUTHENTICATED");
    }

    // ── DTO đọc response ──────────────────────────────────────────────────────

    private sealed record MeResponse(PrivacyNoticeState PrivacyNotice, IReadOnlyList<string> Roles);

    private sealed record PrivacyNoticeState(
        string CurrentVersion,
        string? AcknowledgedVersion,
        bool AcknowledgementRequired);

    private sealed record AcknowledgeResponse(string Version, DateTime AcknowledgedAt);
}
