using System.Net;
using System.Net.Http.Json;
using TriAssess.Api.IntegrationTests.TestKit;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Hợp đồng HTTP của module AUTH: hình dạng response thành công, và mã lỗi đúng cho từng nguyên
/// nhân — theo <c>docs/api/auth.md</c>.
/// </summary>
[Collection(ApiTestCollection.Name)]
public sealed class AuthEndpointTests(ApiTestFixture fixture)
{
    private TriAssessApiFactory Factory => fixture.Factory;

    // ── NFR-06 · GET /auth/password-policy ────────────────────────────────────

    private sealed record PasswordPolicyResponse(int MinLength);

    [Fact]
    public async Task Password_policy_khong_can_dang_nhap_va_tra_dung_nguong_cau_hinh()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/v1/auth/password-policy");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.ReadAsync<PasswordPolicyResponse>()).MinLength.Should().Be(10);
    }

    // ── FR-AUTH-01 · GET /auth/google/start ───────────────────────────────────

    [Fact]
    public async Task Google_start_voi_redirectUri_duoc_phep_thi_tra_url_authorize_va_state()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(
            "/api/v1/auth/google/start?redirectUri="
            + Uri.EscapeDataString(TriAssessApiFactory.AllowedRedirectUri));

        var body = await response.ReadAsync<GoogleStartResponse>();

        body.State.Should().NotBeNullOrEmpty();
        body.ExpiresAt.Should().BeAfter(DateTime.UtcNow);

        body.AuthorizationUrl.Should().StartWith("https://accounts.google.com/o/oauth2/v2/auth");
        body.AuthorizationUrl.Should().Contain("response_type=code");
        body.AuthorizationUrl.Should().Contain("code_challenge_method=S256",
            "luồng phải dùng PKCE (FR-AUTH-01)");
        body.AuthorizationUrl.Should().Contain($"state={body.State}");
        body.AuthorizationUrl.Should().NotContain("client_secret",
            "client secret KHÔNG BAO GIỜ ra client (NFR-08)");
    }

    [Fact]
    public async Task Google_start_voi_redirectUri_khong_duoc_phep_thi_400_REDIRECT_URI_NOT_ALLOWED()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(
            "/api/v1/auth/google/start?redirectUri="
            + Uri.EscapeDataString("https://ke-tan-cong.example.com/callback"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be("REDIRECT_URI_NOT_ALLOWED");
    }

    [Fact]
    public async Task Google_start_thieu_redirectUri_thi_400_VALIDATION_FAILED_kem_ten_field()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/v1/auth/google/start");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("VALIDATION_FAILED");
        problem.Source.Should().Be("Validation");
        problem.Errors.Should().ContainKey("redirectUri");
    }

    [Fact]
    public async Task State_chi_dung_duoc_mot_lan()
    {
        var client = Factory.CreateClient();

        var start = await (await client.GetAsync(
            "/api/v1/auth/google/start?redirectUri="
            + Uri.EscapeDataString(TriAssessApiFactory.AllowedRedirectUri)))
            .ReadAsync<GoogleStartResponse>();

        var callbackBody = new
        {
            code = "code-gia",
            state = start.State,
            redirectUri = TriAssessApiFactory.AllowedRedirectUri,
        };

        // Lần đầu: state hợp lệ nên đi tiếp tới bước đổi code với Google và thất bại ở ĐÓ
        // (không có mạng trong test), chứ không thất bại vì state.
        var first = await client.PostAsJsonAsync("/api/v1/auth/google/callback", callbackBody);
        var firstProblem = await first.ReadProblemAsync();
        firstProblem.Code.Should().BeOneOf("GOOGLE_EXCHANGE_FAILED", "DEPENDENCY_UNAVAILABLE");

        // Lần hai: state đã bị tiêu thụ.
        var second = await client.PostAsJsonAsync("/api/v1/auth/google/callback", callbackBody);
        (await second.ReadProblemAsync()).Code.Should().Be("INVALID_STATE");
    }

    [Fact]
    public async Task Callback_voi_state_la_thi_400_INVALID_STATE()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/google/callback", new
        {
            code = "code-gia",
            state = "state-chua-bao-gio-ton-tai",
            redirectUri = TriAssessApiFactory.AllowedRedirectUri,
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be("INVALID_STATE");
    }

    [Fact]
    public async Task Callback_voi_redirectUri_khac_buoc_start_thi_400_INVALID_STATE()
    {
        var client = Factory.CreateClient();

        var start = await (await client.GetAsync(
            "/api/v1/auth/google/start?redirectUri="
            + Uri.EscapeDataString(TriAssessApiFactory.AllowedRedirectUri)))
            .ReadAsync<GoogleStartResponse>();

        var response = await client.PostAsJsonAsync("/api/v1/auth/google/callback", new
        {
            code = "code-gia",
            state = start.State,
            redirectUri = "http://localhost:5173/mot-route-khac",
        });

        (await response.ReadProblemAsync()).Code.Should().Be("INVALID_STATE");
    }

    // ── FR-AUTH-04 · POST /auth/login ─────────────────────────────────────────

    [Fact]
    public async Task Login_dung_mat_khau_thi_tra_phien_dung_hinh_dang_hop_dong()
    {
        var user = await Factory.CreateUserAsync(
            "login-ok@fpt.edu.vn", password: "MatKhau12345", acknowledgePrivacyNotice: true);

        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "login-ok@fpt.edu.vn",
            password = "MatKhau12345",
        });

        var session = await response.ReadAsync<AuthSessionResponse>();

        session.TokenType.Should().Be("Bearer");
        session.ExpiresIn.Should().Be(900, "FR-AUTH-02: access token sống 15 phút");
        session.AccessToken.Should().NotBeNullOrEmpty();
        session.RefreshToken.Should().NotBeNullOrEmpty();
        session.AccessTokenExpiresAt.Should().BeAfter(DateTime.UtcNow);
        session.RefreshTokenExpiresAt.Should().BeAfter(DateTime.UtcNow.AddDays(6));
        session.User.Email.Should().Be("login-ok@fpt.edu.vn");
        session.User.Id.Should().Be(user.Id);
        session.User.IsFirstSignIn.Should().BeFalse();
        session.PrivacyNotice.AcknowledgementRequired.Should().BeFalse();
    }

    [Fact]
    public async Task Access_token_tu_login_dung_duoc_ngay_cho_endpoint_can_xac_thuc()
    {
        await Factory.CreateUserAsync(
            "login-then-me@fpt.edu.vn", password: "MatKhau12345", acknowledgePrivacyNotice: true);

        var client = Factory.CreateClient();

        var session = await (await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "login-then-me@fpt.edu.vn",
            password = "MatKhau12345",
        })).ReadAsync<AuthSessionResponse>();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session.AccessToken);

        var me = await client.GetAsync("/api/v1/auth/me");

        me.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("khong-ton-tai@fpt.edu.vn", "MatKhau12345")]
    [InlineData("login-wrong@fpt.edu.vn", "MatKhauSai9999")]
    public async Task Login_that_bai_thi_luon_tra_401_INVALID_CREDENTIALS(string email, string password)
    {
        await Factory.CreateUserAsync("login-wrong@fpt.edu.vn", password: "MatKhau12345");

        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("INVALID_CREDENTIALS");
        problem.Title.Should().Be("Email hoặc mật khẩu không đúng",
            "FR-AUTH-04: thông điệp không được tiết lộ email có tồn tại hay không");

        // Lý do nội bộ CHỈ ra log, không bao giờ ra response.
        problem.Detail.Should().BeNull();
    }

    [Fact]
    public async Task Sai_du_nam_lan_thi_tra_423_ACCOUNT_LOCKED_kem_lockoutEndAt()
    {
        await Factory.CreateUserAsync("login-lockout@fpt.edu.vn", password: "MatKhau12345");

        var client = Factory.CreateClient();
        var saiBody = new { email = "login-lockout@fpt.edu.vn", password = "SaiHetRoi999" };

        HttpResponseMessage? last = null;
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            last = await client.PostAsJsonAsync("/api/v1/auth/login", saiBody);
        }

        last!.StatusCode.Should().Be(HttpStatusCode.Locked);

        var problem = await last.ReadProblemAsync();
        problem.Code.Should().Be("ACCOUNT_LOCKED");
        problem.LockoutEndAt.Should().NotBeNull("frontend cần mốc này để đếm ngược");
        problem.LockoutEndAt.Should().BeAfter(DateTime.UtcNow);

        // Mật khẩu ĐÚNG cũng bị từ chối trong thời gian khoá.
        var dungNhungBiKhoa = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "login-lockout@fpt.edu.vn",
            password = "MatKhau12345",
        });

        dungNhungBiKhoa.StatusCode.Should().Be(HttpStatusCode.Locked);
    }

    [Fact]
    public async Task Login_thieu_field_thi_400_VALIDATION_FAILED_kem_tung_field()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login", new { email = "khong-phai-email", password = "" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("VALIDATION_FAILED");
        problem.Errors.Should().ContainKey("email");
        problem.Errors.Should().ContainKey("password");
        problem.Errors!["email"].Should().Contain("email không đúng định dạng.");
    }

    [Fact]
    public async Task Body_khong_phai_JSON_hop_le_thi_cung_tra_dung_envelope_loi()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(
            "/api/v1/auth/login",
            new StringContent("{ day khong phai json }", System.Text.Encoding.UTF8, "application/json"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("VALIDATION_FAILED",
            "lỗi model binding phải đi qua CÙNG envelope với mọi lỗi khác");
        problem.Errors.Should().NotBeEmpty();
    }

    // ── FR-AUTH-02 · POST /auth/refresh ───────────────────────────────────────

    [Fact]
    public async Task Refresh_hop_le_thi_xoay_vong_token_va_token_cu_het_dung_duoc()
    {
        await Factory.CreateUserAsync(
            "refresh-ok@fpt.edu.vn", password: "MatKhau12345", acknowledgePrivacyNotice: true);

        var client = Factory.CreateClient();

        var session = await (await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "refresh-ok@fpt.edu.vn",
            password = "MatKhau12345",
        })).ReadAsync<AuthSessionResponse>();

        var refreshed = await (await client.PostAsJsonAsync(
            "/api/v1/auth/refresh", new { refreshToken = session.RefreshToken }))
            .ReadAsync<AuthSessionResponse>();

        refreshed.RefreshToken.Should().NotBe(session.RefreshToken, "token phải được xoay vòng");

        // Dùng lại token cũ → phát hiện dùng lại, thu hồi cả chuỗi.
        var reuse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh", new { refreshToken = session.RefreshToken });

        reuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await reuse.ReadProblemAsync()).Code.Should().Be("REFRESH_TOKEN_REUSED");

        // Và token mới cũng bị thu hồi theo.
        var afterChainRevoke = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh", new { refreshToken = refreshed.RefreshToken });

        afterChainRevoke.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_token_la_thi_401_REFRESH_TOKEN_INVALID()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh", new { refreshToken = "token-chua-bao-gio-ton-tai" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemAsync()).Code.Should().Be("REFRESH_TOKEN_INVALID");
    }

    // ── FR-AUTH-06 · POST /auth/logout ────────────────────────────────────────

    [Fact]
    public async Task Logout_thu_hoi_refresh_token_va_la_idempotent()
    {
        await Factory.CreateUserAsync(
            "logout@fpt.edu.vn", password: "MatKhau12345", acknowledgePrivacyNotice: true);

        var client = Factory.CreateClient();

        var session = await (await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "logout@fpt.edu.vn",
            password = "MatKhau12345",
        })).ReadAsync<AuthSessionResponse>();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session.AccessToken);

        var first = await client.PostAsJsonAsync(
            "/api/v1/auth/logout", new { refreshToken = session.RefreshToken });
        first.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var second = await client.PostAsJsonAsync(
            "/api/v1/auth/logout", new { refreshToken = session.RefreshToken });
        second.StatusCode.Should().Be(HttpStatusCode.NoContent, "đăng xuất phải idempotent");

        // Refresh token đã bị thu hồi.
        var refreshAfterLogout = await Factory.CreateClient().PostAsJsonAsync(
            "/api/v1/auth/refresh", new { refreshToken = session.RefreshToken });

        refreshAfterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── FR-AUTH-03 · POST /auth/password ──────────────────────────────────────

    [Fact]
    public async Task Dat_mat_khau_lan_dau_khong_can_currentPassword()
    {
        var user = await Factory.CreateUserAsync(
            "set-password@fpt.edu.vn", password: null, acknowledgePrivacyNotice: true);

        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/password", new { newPassword = "MatKhauMoi123" });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Và đăng nhập được bằng mật khẩu vừa đặt.
        var login = await Factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "set-password@fpt.edu.vn",
            password = "MatKhauMoi123",
        });

        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Doi_mat_khau_ma_thieu_currentPassword_thi_400_CURRENT_PASSWORD_REQUIRED()
    {
        var user = await Factory.CreateUserAsync(
            "change-password@fpt.edu.vn", password: "MatKhau12345", acknowledgePrivacyNotice: true);

        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/password", new { newPassword = "MatKhauMoi123" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be("CURRENT_PASSWORD_REQUIRED");
    }

    [Fact]
    public async Task Mat_khau_moi_khong_dat_chinh_sach_thi_bao_dung_tung_ly_do()
    {
        var user = await Factory.CreateUserAsync(
            "weak-password@fpt.edu.vn", acknowledgePrivacyNotice: true);

        var client = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/password", new { newPassword = "ngan" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("VALIDATION_FAILED");
        problem.Errors.Should().ContainKey("newPassword");
        problem.Errors!["newPassword"].Should().Contain("Mật khẩu phải có ít nhất 10 ký tự.");
        problem.Errors["newPassword"].Should().Contain("Mật khẩu phải có cả chữ và số.");
    }

    // ── FR-AUTH-05 · POST /auth/password/forgot ───────────────────────────────

    [Theory]
    [InlineData("forgot-exists@fpt.edu.vn")]
    [InlineData("forgot-khong-ton-tai@fpt.edu.vn")]
    public async Task Forgot_password_luon_tra_202_bat_ke_email_co_ton_tai_hay_khong(string email)
    {
        await Factory.CreateUserAsync("forgot-exists@fpt.edu.vn", password: "MatKhau12345");

        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/password/forgot", new { email });

        response.StatusCode.Should().Be(HttpStatusCode.Accepted,
            "FR-AUTH-05: không được phân biệt email tồn tại qua status hay thông điệp");

        var body = await response.ReadAsync<MessageResponseBody>();
        body.Message.Should().Be("Nếu email tồn tại và đã có mật khẩu, một liên kết đặt lại đã được gửi.");
    }

    [Fact]
    public async Task Reset_password_voi_token_la_thi_400_RESET_TOKEN_INVALID()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/password/reset", new
        {
            token = "token-khong-ton-tai",
            newPassword = "MatKhauMoi123",
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be("RESET_TOKEN_INVALID");
    }

    // ── Health (NFR-28) ───────────────────────────────────────────────────────

    [Fact]
    public async Task Health_endpoint_tra_200_khong_can_xac_thuc()
    {
        var response = await Factory.CreateClient().GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ── DTO đọc response ──────────────────────────────────────────────────────

    private sealed record GoogleStartResponse(string AuthorizationUrl, string State, DateTime ExpiresAt);

    private sealed record AuthSessionResponse(
        string AccessToken,
        string TokenType,
        int ExpiresIn,
        DateTime AccessTokenExpiresAt,
        string RefreshToken,
        DateTime RefreshTokenExpiresAt,
        UserSummary User,
        PrivacyNoticeState PrivacyNotice);

    private sealed record UserSummary(int Id, string Email, string FullName, bool IsFirstSignIn);

    private sealed record PrivacyNoticeState(
        int CurrentVersion, int? AcknowledgedVersion, bool AcknowledgementRequired);

    private sealed record MessageResponseBody(string Message);
}
