using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Module USR qua host thật — api doc §4.1. NFR-05: mỗi nhóm endpoint có test cho cả trường hợp ĐƯỢC
/// PHÉP lẫn BỊ TỪ CHỐI theo role; và response đúng hình dạng mà frontend dựa vào.
/// </summary>
/// <remarks>
/// Collection dùng chung một database, nên test về thông báo chỉ đăng phiên bản CHỜ (tương lai) rồi
/// rút lại — đăng phiên bản hiệu lực ngay sẽ chặn mọi người dùng của các test khác.
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class UsrEndpointTests(ApiTestFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private TriAssessApiFactory Factory => fixture.Factory;

    private async Task<HttpClient> ClientFor(string email, int roleId)
    {
        var user = await Factory.CreateUserAsync(email, roleId: roleId, acknowledgePrivacyNotice: true);
        return await Factory.CreateAuthenticatedClientAsync(user.Id);
    }

    // ── Phân quyền: endpoint Admin ───────────────────────────────────────────────

    [Theory]
    [InlineData("GET", "/api/v1/users")]
    [InlineData("POST", "/api/v1/users")]
    [InlineData("GET", "/api/v1/users/1")]
    [InlineData("PUT", "/api/v1/users/1")]
    [InlineData("PUT", "/api/v1/users/1/roles/ProgramManager")]
    [InlineData("POST", "/api/v1/users/1/deactivate")]
    [InlineData("POST", "/api/v1/users/1/password/reset")]
    [InlineData("GET", "/api/v1/audit-logs?fromAt=2026-10-01T00:00:00Z&toAt=2026-10-02T00:00:00Z")]
    [InlineData("GET", "/api/v1/privacy-notice/versions")]
    [InlineData("GET", "/api/v1/privacy-notice/acknowledgements")]
    public async Task Endpoint_Admin_tu_choi_nguoi_khong_co_role_Admin_bang_FORBIDDEN_ROLE(string method, string url)
    {
        var client = await ClientFor("usr-deny-" + method + url.GetHashCode() + "@fpt.edu.vn", RoleNames.Ids.Lecturer);

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE");
    }

    [Fact]
    public async Task Admin_tra_cuu_nguoi_dung_nhan_envelope_phan_trang()
    {
        var admin = await ClientFor("usr-admin-list@fpt.edu.vn", RoleNames.Ids.Admin);

        var (items, pagination) = await (await admin.GetAsync("/api/v1/users?q=usr-admin-list&sort=-email"))
            .ReadPageAsync<JsonElement>();

        pagination.TotalItems.Should().Be(1);
        pagination.Page.Should().Be(1);
        var item = items[0];
        item.GetProperty("email").GetString().Should().Be("usr-admin-list@fpt.edu.vn");
        item.GetProperty("roles")[0].GetString().Should().Be("Admin");
        item.TryGetProperty("studentCode", out var code).Should().BeTrue("field rỗng trả null chứ không bị bỏ (§1.3)");
        code.ValueKind.Should().Be(JsonValueKind.Null);
    }

    // ── PUT /users/{id} · Admin sửa thông tin tài khoản (FR-USR-01) ─────────────

    [Fact]
    public async Task Admin_sua_email_va_ho_ten_cua_nguoi_khac_nhan_200()
    {
        var admin = await ClientFor("usr-edit-admin@fpt.edu.vn", RoleNames.Ids.Admin);
        var target = await Factory.CreateUserAsync("usr-edit-old@fpt.edu.vn", roleId: RoleNames.Ids.Admin);

        var response = await admin.PutAsJsonAsync($"/api/v1/users/{target.Id}", new
        {
            email = "usr-edit-new@fpt.edu.vn",
            fullName = "Tên Mới",
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.ReadAsync<JsonElement>();
        updated.GetProperty("email").GetString().Should().Be("usr-edit-new@fpt.edu.vn");
        updated.GetProperty("fullName").GetString().Should().Be("Tên Mới");
    }

    [Fact]
    public async Task Sua_tai_khoan_thieu_ho_ten_thi_tra_VALIDATION_FAILED()
    {
        var admin = await ClientFor("usr-edit-invalid@fpt.edu.vn", RoleNames.Ids.Admin);

        var response = await admin.PutAsJsonAsync("/api/v1/users/1", new { email = "a@fpt.edu.vn" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be("VALIDATION_FAILED");
    }

    // ── POST /users/{id}/password/reset · Admin cấp lại mật khẩu (FR-USR-01) ────

    [Fact]
    public async Task Admin_cap_lai_mat_khau_thi_nguoi_dung_dang_nhap_duoc_bang_mat_khau_moi()
    {
        var admin = await ClientFor("usr-pwreset-admin@fpt.edu.vn", RoleNames.Ids.Admin);
        var target = await Factory.CreateUserAsync("usr-pwreset@fpt.edu.vn", roleId: RoleNames.Ids.Student);

        var response = await admin.PostAsync($"/api/v1/users/{target.Id}/password/reset", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        var password = (await response.ReadAsync<JsonElement>()).GetProperty("temporaryPassword").GetString();

        var login = await Factory.CreateClient().PostAsJsonAsync(
            "/api/v1/auth/login", new { email = "usr-pwreset@fpt.edu.vn", password });
        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ── POST /users · ngoại lệ hẹp của BR-06 (FR-USR-01) ────────────────────────

    [Fact]
    public async Task Admin_tao_tai_khoan_ProgramManager_kem_ho_so_giang_vien_nhan_201()
    {
        var admin = await ClientFor("usr-create-admin@fpt.edu.vn", RoleNames.Ids.Admin);

        var response = await admin.PostAsJsonAsync("/api/v1/users", new
        {
            email = "usr-created-pm@fpt.edu.vn",
            fullName = "PM Mới",
            password = "MatKhau2026",
            role = "ProgramManager",
            lecturerCode = "GV-USR-CREATE",
            department = "SE",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.ReadAsync<JsonElement>();
        created.GetProperty("email").GetString().Should().Be("usr-created-pm@fpt.edu.vn");
        created.GetProperty("roles")[0].GetProperty("name").GetString().Should().Be("ProgramManager");
        created.GetProperty("createdAt").GetString().Should().EndWith("Z");

        // Tài khoản vừa tạo phải tra được ngay ở SCR-10 — frontend điều hướng sang chi tiết bằng id này.
        var id = created.GetProperty("id").GetInt32();
        (await admin.GetAsync($"/api/v1/users/{id}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Tao_tai_khoan_voi_email_da_ton_tai_bi_tu_choi_bang_USER_EMAIL_TAKEN()
    {
        var admin = await ClientFor("usr-create-dup@fpt.edu.vn", RoleNames.Ids.Admin);

        var response = await admin.PostAsJsonAsync("/api/v1/users", new
        {
            email = "usr-create-dup@fpt.edu.vn",
            fullName = "Trùng email",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be("USER_EMAIL_TAKEN");
    }

    [Fact]
    public async Task Tao_ProgramManager_khong_khai_ma_giang_vien_bi_tu_choi()
    {
        var admin = await ClientFor("usr-create-nolec@fpt.edu.vn", RoleNames.Ids.Admin);

        var response = await admin.PostAsJsonAsync("/api/v1/users", new
        {
            email = "usr-create-nolec-target@fpt.edu.vn",
            fullName = "Thiếu hồ sơ",
            role = "ProgramManager",
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be("PROGRAM_MANAGER_REQUIRES_LECTURER");
    }

    [Fact]
    public async Task Tao_tai_khoan_voi_role_do_import_quan_bi_tu_choi_bang_VALIDATION_FAILED()
    {
        var admin = await ClientFor("usr-create-role@fpt.edu.vn", RoleNames.Ids.Admin);

        var response = await admin.PostAsJsonAsync("/api/v1/users", new
        {
            email = "usr-create-role-target@fpt.edu.vn",
            fullName = "Sinh viên tay",
            role = "Student",
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be("VALIDATION_FAILED");
    }

    [Fact]
    public async Task Thoi_gian_doc_tu_database_luon_co_hau_to_Z()
    {
        // datetime2 không lưu Kind: thiếu converter UTC thì "createdAt" ra không có "Z" và frontend
        // hiểu thành giờ địa phương (api doc §1). Bắt được ở E2E 2026-10-21.
        var user = await Factory.CreateUserAsync("usr-utc@fpt.edu.vn", roleId: RoleNames.Ids.Admin, acknowledgePrivacyNotice: true);
        var admin = await Factory.CreateAuthenticatedClientAsync(user.Id);

        var detail = await (await admin.GetAsync($"/api/v1/users/{user.Id}")).ReadAsync<JsonElement>();

        detail.GetProperty("createdAt").GetString().Should().EndWith("Z");
        detail.GetProperty("roles")[0].GetProperty("assignedAt").GetString().Should().EndWith("Z");
        detail.GetProperty("privacyNotice").GetProperty("acknowledgedAt").GetString().Should().EndWith("Z");
    }

    [Fact]
    public async Task Sort_khong_hop_le_tra_VALIDATION_FAILED_kem_ten_field()
    {
        var admin = await ClientFor("usr-admin-sort@fpt.edu.vn", RoleNames.Ids.Admin);

        var problem = await (await admin.GetAsync("/api/v1/users?sort=password")).ReadProblemAsync();

        problem.Code.Should().Be("VALIDATION_FAILED");
        problem.Errors.Should().ContainKey("sort");
    }

    [Fact]
    public async Task Admin_cap_ProgramManager_cho_nguoi_khong_phai_giang_vien_nhan_ma_loi_rieng()
    {
        var admin = await ClientFor("usr-admin-grant@fpt.edu.vn", RoleNames.Ids.Admin);
        var target = await Factory.CreateUserAsync("usr-grant-target@fpt.edu.vn", roleId: RoleNames.Ids.Student);

        var problem = await (await admin.PutAsync($"/api/v1/users/{target.Id}/roles/ProgramManager", null))
            .ReadProblemAsync();

        problem.Status.Should().Be(400);
        problem.Code.Should().Be("PROGRAM_MANAGER_REQUIRES_LECTURER");
        problem.Source.Should().Be("BusinessRule");
    }

    [Fact]
    public async Task Vo_hieu_hoa_xong_thi_request_ke_tiep_cua_nguoi_do_bi_chan_ngay()
    {
        var admin = await ClientFor("usr-admin-deact@fpt.edu.vn", RoleNames.Ids.Admin);
        var target = await Factory.CreateUserAsync(
            "usr-deact-target@fpt.edu.vn", roleId: RoleNames.Ids.Lecturer, acknowledgePrivacyNotice: true);
        var targetClient = await Factory.CreateAuthenticatedClientAsync(target.Id);

        var result = await (await admin.PostAsync($"/api/v1/users/{target.Id}/deactivate", null))
            .ReadAsync<JsonElement>();

        result.GetProperty("isActive").GetBoolean().Should().BeFalse();
        result.GetProperty("revokedSessionCount").GetInt32().Should().BeGreaterThan(0);
        result.GetProperty("activeAssignments").GetProperty("teams").GetArrayLength().Should().Be(0);

        var blocked = await targetClient.GetAsync("/api/v1/auth/me");
        (await blocked.ReadProblemAsync()).Code.Should().Be("ACCOUNT_INACTIVE");
    }

    // ── GitHub username: Student +self ───────────────────────────────────────────

    [Fact]
    public async Task Giang_vien_khai_GitHub_username_thi_bi_FORBIDDEN_ROLE()
    {
        var lecturer = await ClientFor("usr-gh-lecturer@fpt.edu.vn", RoleNames.Ids.Lecturer);

        var response = await lecturer.PutAsJsonAsync("/api/v1/me/github-username", new { gitHubUsername = "abc" });

        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE");
    }

    [Fact]
    public async Task Sinh_vien_khai_username_luu_chu_thuong_va_nguoi_sau_bi_GITHUB_USERNAME_TAKEN()
    {
        var first = await Factory.CreateUserAsync("usr-gh-first@fpt.edu.vn", roleId: RoleNames.Ids.Student, acknowledgePrivacyNotice: true);
        var second = await Factory.CreateUserAsync("usr-gh-second@fpt.edu.vn", roleId: RoleNames.Ids.Student, acknowledgePrivacyNotice: true);
        await Factory.AddStudentProfileAsync(first.Id);
        await Factory.AddStudentProfileAsync(second.Id);

        var firstClient = await Factory.CreateAuthenticatedClientAsync(first.Id);
        var secondClient = await Factory.CreateAuthenticatedClientAsync(second.Id);

        var saved = await (await firstClient.PutAsJsonAsync("/api/v1/me/github-username", new { gitHubUsername = "Usr-GH-Taken" }))
            .ReadAsync<JsonElement>();
        saved.GetProperty("gitHubUsername").GetString().Should().Be("usr-gh-taken");

        var problem = await (await secondClient.PutAsJsonAsync("/api/v1/me/github-username", new { gitHubUsername = "usr-gh-taken" }))
            .ReadProblemAsync();
        problem.Code.Should().Be("GITHUB_USERNAME_TAKEN");
        problem.Detail.Should().NotContain("usr-gh-first", "không nói ai đang giữ username");
    }

    // ── Audit log ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Audit_log_thieu_khoang_thoi_gian_tra_VALIDATION_FAILED()
    {
        var admin = await ClientFor("usr-admin-audit@fpt.edu.vn", RoleNames.Ids.Admin);

        var problem = await (await admin.GetAsync("/api/v1/audit-logs")).ReadProblemAsync();

        problem.Code.Should().Be("VALIDATION_FAILED");
        problem.Errors.Should().ContainKeys("fromAt", "toAt");
    }

    [Fact]
    public async Task Audit_log_tra_gia_tri_cu_moi_dang_object()
    {
        var admin = await ClientFor("usr-admin-audit2@fpt.edu.vn", RoleNames.Ids.Admin);
        var target = await Factory.CreateUserAsync("usr-audit-target@fpt.edu.vn", roleId: RoleNames.Ids.Lecturer);
        await admin.PostAsync($"/api/v1/users/{target.Id}/deactivate", null);

        var from = DateTime.UtcNow.AddMinutes(-5).ToString("O");
        var to = DateTime.UtcNow.AddMinutes(5).ToString("O");
        var (entries, _) = await (await admin.GetAsync(
                $"/api/v1/audit-logs?fromAt={Uri.EscapeDataString(from)}&toAt={Uri.EscapeDataString(to)}&entityType=User&entityId={target.Id}&action=Update"))
            .ReadPageAsync<JsonElement>();

        var entry = entries[0];
        entry.GetProperty("newValues").ValueKind.Should().Be(JsonValueKind.Object);
        entry.GetProperty("newValues").GetProperty("IsActive").GetBoolean().Should().BeFalse();
        entry.GetProperty("user").GetProperty("email").GetString().Should().Be("usr-admin-audit2@fpt.edu.vn");
    }

    // ── Thông báo xử lý dữ liệu: phía Admin ──────────────────────────────────────

    [Fact]
    public async Task Admin_dang_phien_ban_cho_nguoi_dung_thay_upcoming_va_rut_lai_duoc()
    {
        var admin = await ClientFor("usr-admin-notice@fpt.edu.vn", RoleNames.Ids.Admin);
        var effectiveAt = DateTimeOffset.UtcNow.AddDays(7);

        var publish = await admin.PostAsJsonAsync("/api/v1/privacy-notice/versions", new
        {
            dataCollected = "Dữ liệu", purposes = "Mục đích", retention = "Một năm",
            llmDisclosure = "Nhà cung cấp X", contact = "Phòng SE", effectiveAt,
        });
        publish.StatusCode.Should().Be(HttpStatusCode.Created);
        var pending = await publish.ReadAsync<JsonElement>();
        pending.GetProperty("status").GetString().Should().Be("Pending");
        var version = pending.GetProperty("version").GetInt32();

        try
        {
            var current = await (await admin.GetAsync("/api/v1/privacy-notice/current")).ReadAsync<JsonElement>();
            current.GetProperty("acknowledgementRequired").GetBoolean().Should().BeFalse("phiên bản chờ không chặn");
            current.GetProperty("upcoming").GetProperty("version").GetInt32().Should().Be(version);
            current.GetProperty("upcoming").GetProperty("acknowledged").GetBoolean().Should().BeFalse();

            var second = await admin.PostAsJsonAsync("/api/v1/privacy-notice/versions", new
            {
                dataCollected = "a", purposes = "b", retention = "c", llmDisclosure = "d", contact = "e",
                effectiveAt = effectiveAt.AddDays(1),
            });
            (await second.ReadProblemAsync()).Code.Should().Be("PRIVACY_NOTICE_PENDING_EXISTS");
        }
        finally
        {
            var withdraw = await (await admin.PostAsync($"/api/v1/privacy-notice/versions/{version}/withdraw", null))
                .ReadAsync<JsonElement>();
            withdraw.GetProperty("status").GetString().Should().Be("Withdrawn");
        }
    }

    [Fact]
    public async Task Admin_xem_ai_chua_xac_nhan_phien_ban_hien_hanh()
    {
        var admin = await ClientFor("usr-admin-acks@fpt.edu.vn", RoleNames.Ids.Admin);
        await Factory.CreateUserAsync("usr-not-acked@fpt.edu.vn", roleId: RoleNames.Ids.Student, acknowledgePrivacyNotice: false);

        var list = await (await admin.GetAsync("/api/v1/privacy-notice/acknowledgements?q=usr-not-acked"))
            .ReadAsync<JsonElement>();

        list.GetProperty("version").GetInt32().Should().Be(TriAssessApiFactory.PrivacyNoticeVersion);
        list.GetProperty("items")[0].GetProperty("acknowledgedAt").ValueKind.Should().Be(JsonValueKind.Null);
        list.GetProperty("notAcknowledgedCount").GetInt32().Should().BeGreaterThan(0);
    }
}
