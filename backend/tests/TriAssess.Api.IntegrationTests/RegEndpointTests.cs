using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Registration;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Module REG qua HOST THẬT — api doc §4.3 (FR-REG-01…10).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ nghiệm thu <c>NFR-05</c> cho REG</b>, và REG là module đầu tiên mà cả BA luật
/// phân quyền cùng tồn tại trên một tập dữ liệu: đọc (thành viên / GVHD / PM), ghi của nhóm (chỉ
/// LEADER — BR-05), ghi của GVHD (chỉ GVHD CỦA CHÍNH NHÓM ĐÓ — BR-01). Mỗi luật được test cả
/// nhánh ĐƯỢC PHÉP lẫn nhánh BỊ TỪ CHỐI, và hai lớp phải trả hai mã lỗi khác nhau —
/// <c>FORBIDDEN_ROLE</c> ở pipeline, <c>FORBIDDEN_ASSIGNMENT</c> ở handler.
/// </para>
/// <para>
/// Mỗi test dựng dữ liệu riêng với hậu tố riêng: cả collection dùng chung một host (xem
/// <see cref="ApiTestFixture"/>), nên hai test đụng cùng một nhóm sẽ phụ thuộc thứ tự chạy.
/// </para>
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class RegEndpointTests(ApiTestFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private TriAssessApiFactory Factory => fixture.Factory;

    /// <summary>Client đã đăng nhập, đã xác nhận thông báo xử lý dữ liệu (BR-38).</summary>
    private async Task<(HttpClient Client, int UserId)> ActorAsync(string email, int roleId)
    {
        var user = await Factory.CreateUserAsync(email, roleId: roleId, acknowledgePrivacyNotice: true);
        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user.Id);
    }

    /// <summary>
    /// Một nhóm đầy đủ vai: kỳ có hạn chốt baseline, leader, một thành viên thường, và GVHD.
    /// </summary>
    private async Task<RegScenario> ScenarioAsync(string suffix, bool baselineDeadlinePassed = false)
    {
        var term = await Factory.CreateTermAsync($"R{suffix}");

        await Factory.SetBaselineDeadlineAsync(
            term.Id,
            baselineDeadlinePassed ? DateTime.UtcNow.AddDays(-1) : DateTime.UtcNow.AddDays(7));

        var (leaderClient, leaderId) = await ActorAsync(
            $"reg-leader-{suffix}@fpt.edu.vn", RoleNames.Ids.Student);
        await Factory.AddStudentProfileAsync(leaderId);

        var (memberClient, memberId) = await ActorAsync(
            $"reg-member-{suffix}@fpt.edu.vn", RoleNames.Ids.Student);
        await Factory.AddStudentProfileAsync(memberId);

        var (supervisorClient, supervisorId) = await ActorAsync(
            $"reg-gvhd-{suffix}@fpt.edu.vn", RoleNames.Ids.Lecturer);
        await Factory.AddLecturerProfileAsync(supervisorId);

        var team = await Factory.CreateTeamAsync(term.Id, $"FA26{suffix}", leaderId);
        await Factory.AddTeamMemberAsync(team.Id, memberId);
        await Factory.AddTeamSupervisorAsync(team.Id, supervisorId);

        return new RegScenario(
            term.Id, team.Id, leaderClient, leaderId, memberClient, supervisorClient, supervisorId);
    }

    private sealed record RegScenario(
        int TermId,
        int TeamId,
        HttpClient Leader,
        int LeaderId,
        HttpClient Member,
        HttpClient Supervisor,
        int SupervisorId);

    // ── FR-REG-01 · Nạp phiếu v1.0 ──────────────────────────────────────────────

    [Fact]
    public async Task GVHD_nap_phieu_v1_tra_201_envelope_va_SHA256()
    {
        var scenario = await ScenarioAsync("N01");

        var response = await scenario.Supervisor.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions/v1",
            TriAssessApiFactory.RegistrationFormUpload(featureCodes: ["FR-01", "FR-02"]));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull("201 phải kèm header Location");

        var raw = await response.Content.ReadFromJsonAsync<JsonElement>(Json);

        raw.GetProperty("success").GetBoolean().Should().BeTrue();

        var version = raw.GetProperty("data").GetProperty("version");
        version.GetProperty("versionLabel").GetString().Should().Be("1.0");
        version.GetProperty("status").GetString().Should().Be(RegistrationVersionStatuses.Approved);
        version.GetProperty("isEditable").GetBoolean().Should().BeFalse("BR-25: v1.0 bất biến");
        version.GetProperty("sha256").GetString().Should().MatchRegex("^[0-9a-f]{64}$");

        raw.GetProperty("data").GetProperty("features").GetArrayLength().Should().Be(2);
    }

    [Fact]
    public async Task Sinh_vien_nap_phieu_v1_thi_bi_403_FORBIDDEN_ROLE()
    {
        var scenario = await ScenarioAsync("N02");

        var response = await scenario.Leader.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions/v1",
            TriAssessApiFactory.RegistrationFormUpload(featureCodes: "FR-01"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(
            "FORBIDDEN_ROLE",
            "lớp 1 chặn ở pipeline: phiếu gốc do PM hoặc GVHD nạp, không do nhóm");
    }

    [Fact]
    public async Task GVHD_cua_nhom_khac_nap_phieu_v1_thi_bi_403_FORBIDDEN_ASSIGNMENT()
    {
        var scenario = await ScenarioAsync("N03");

        var (outsider, outsiderId) = await ActorAsync("reg-gv-ngoai-N03@fpt.edu.vn", RoleNames.Ids.Lecturer);
        await Factory.AddLecturerProfileAsync(outsiderId);

        var response = await outsider.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions/v1",
            TriAssessApiFactory.RegistrationFormUpload(featureCodes: "FR-01"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(
            "FORBIDDEN_ASSIGNMENT",
            "đúng role Lecturer nhưng sai phân công — lớp 2 của NFR-05 có mã lỗi RIÊNG");
    }

    [Fact]
    public async Task Nap_phieu_v1_khong_kem_file_thi_bi_400_REGISTRATION_FILE_REQUIRED()
    {
        var scenario = await ScenarioAsync("N04");

        var form = new MultipartFormDataContent();
        form.Add(new StringContent("FR-01"), "features[0].code");
        form.Add(new StringContent("Tính năng"), "features[0].title");
        form.Add(new StringContent("Student"), "features[0].actorName");

        var response = await scenario.Supervisor.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions/v1", form);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be("REGISTRATION_FILE_REQUIRED");
    }

    [Fact]
    public async Task Nap_phieu_v1_chi_co_file_tra_201_nhung_chua_chot_baseline_duoc()
    {
        var scenario = await ScenarioAsync("N05");

        var response = await scenario.Supervisor.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions/v1",
            TriAssessApiFactory.RegistrationFormUpload());

        response.StatusCode.Should().Be(HttpStatusCode.Created, "GVHD chỉ nạp file, nhóm khai tính năng sau");

        var data = (await response.Content.ReadFromJsonAsync<JsonElement>(Json)).GetProperty("data");
        data.GetProperty("features").GetArrayLength().Should().Be(0);

        var baseline = await scenario.Supervisor.PostAsync(
            $"/api/v1/registration-versions/{data.GetProperty("version").GetProperty("id").GetInt32()}/baseline",
            content: null);

        baseline.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await baseline.ReadProblemAsync()).Code.Should().Be("REGISTRATION_FEATURES_REQUIRED");
    }

    // ── FR-REG-02 · Phiên bản mới và Record of Changes ──────────────────────────

    [Fact]
    public async Task Leader_tao_phien_ban_moi_roi_sua_tinh_nang_va_Record_of_Changes()
    {
        var scenario = await ScenarioAsync("C01");
        await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: ["FR-01", "FR-02"]);

        var created = await scenario.Leader.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions", content: null);

        created.StatusCode.Should().Be(HttpStatusCode.Created);

        var draft = await created.ReadAsync<JsonElement>();
        var versionId = draft.GetProperty("version").GetProperty("id").GetInt32();

        draft.GetProperty("version").GetProperty("versionLabel").GetString().Should().Be("1.1");
        draft.GetProperty("features").GetArrayLength().Should().Be(
            2, "tiêu chí chấp nhận của FR-REG-02: tính năng được CHÉP từ bản trước");

        var patched = await scenario.Leader.PatchAsJsonAsync(
            $"/api/v1/registration-versions/{versionId}",
            new
            {
                features = new[]
                {
                    new { code = "FR-01", title = "Thu hẹp", actorName = "Student", priority = "Should", isOutOfScope = false },
                },
                changes = new[]
                {
                    new { changeType = "Modified", description = "Thu hẹp FR-01", reference = "Biên bản Review 1 mục 3" },
                },
            });

        patched.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await patched.ReadAsync<JsonElement>();
        updated.GetProperty("features").GetArrayLength().Should().Be(1, "FR-02 bị bỏ khỏi tập");
        updated.GetProperty("changes").GetArrayLength().Should().Be(1);
    }

    [Fact]
    public async Task Thanh_vien_khong_phai_leader_tao_phien_ban_thi_bi_403_FORBIDDEN_ASSIGNMENT()
    {
        var scenario = await ScenarioAsync("C02");
        await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");

        var response = await scenario.Member.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(
            "FORBIDDEN_ASSIGNMENT",
            "role Student là đủ cho lớp 1; BR-05 chặn ở lớp 2 vì người gọi không phải leader");
    }

    [Fact]
    public async Task Sua_ban_v1_thi_bi_423_va_sua_ban_da_gui_thi_bi_409_hai_ma_khac_nhau()
    {
        var scenario = await ScenarioAsync("C03");

        var v1 = await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");

        var immutable = await scenario.Leader.PatchAsJsonAsync(
            $"/api/v1/registration-versions/{v1.Id}", new { });

        immutable.StatusCode.Should().Be(HttpStatusCode.Locked);
        (await immutable.ReadProblemAsync()).Code.Should().Be(
            "REGISTRATION_INITIAL_VERSION_IMMUTABLE");

        var submitted = await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId,
            scenario.SupervisorId,
            sequence: 2,
            status: RegistrationVersionStatuses.Submitted);

        var notDraft = await scenario.Leader.PatchAsJsonAsync(
            $"/api/v1/registration-versions/{submitted.Id}", new { });

        notDraft.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await notDraft.ReadProblemAsync()).Code.Should().Be(
            "REGISTRATION_VERSION_NOT_DRAFT",
            "hai lý do không sửa được có hai mã riêng: v1.0 là vĩnh viễn, bản đã gửi là tạm thời");
    }

    [Fact]
    public async Task Dong_Record_of_Changes_thieu_can_cu_thi_bi_400_ma_rieng()
    {
        var scenario = await ScenarioAsync("C04");
        await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");

        var draft = await (await scenario.Leader.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions", content: null))
            .ReadAsync<JsonElement>();

        var versionId = draft.GetProperty("version").GetProperty("id").GetInt32();

        var response = await scenario.Leader.PatchAsJsonAsync(
            $"/api/v1/registration-versions/{versionId}",
            new { changes = new[] { new { changeType = "Added", description = "Không có căn cứ" } } });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(
            "REGISTRATION_CHANGE_REASON_REQUIRED",
            "không gộp vào VALIDATION_FAILED: Hội đồng 1.1 hỏi đúng câu \"góp ý nào dẫn tới thay đổi nào\"");
    }

    /// <summary>
    /// FR-REG-02 · <c>reasonActionItemId</c> phải dẫn về một mục cần xử lý THẬT của CHÍNH nhóm này.
    /// </summary>
    /// <remarks>
    /// Khoá ngoại tới <c>ActionItems</c> (thêm cùng module TRI) chỉ chặn id không tồn tại; phép
    /// kiểm "của nhóm nào" nằm ở tầng Application vì <c>ActionItems</c> chỉ biết quyết định, còn
    /// quyết định mới biết nhóm.
    /// </remarks>
    [Fact]
    public async Task Can_cu_tro_toi_muc_can_xu_ly_khong_ton_tai_thi_bi_400_ma_rieng()
    {
        var scenario = await ScenarioAsync("C05");
        await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");

        var draft = await (await scenario.Leader.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions", content: null))
            .ReadAsync<JsonElement>();

        var versionId = draft.GetProperty("version").GetProperty("id").GetInt32();

        var response = await scenario.Leader.PatchAsJsonAsync(
            $"/api/v1/registration-versions/{versionId}",
            new
            {
                changes = new[]
                {
                    new
                    {
                        changeType = "Modified",
                        description = "Thu hẹp FR-01",
                        reasonActionItemId = 999_999,
                    },
                },
            });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(
            "REGISTRATION_CHANGE_REASON_NOT_FOUND",
            "dòng CÓ căn cứ, nhưng căn cứ đó không dẫn về được — khác REGISTRATION_CHANGE_REASON_REQUIRED");
    }

    [Fact]
    public async Task Can_cu_tro_toi_muc_can_xu_ly_that_cua_nhom_thi_duoc_nhan()
    {
        var scenario = await ScenarioAsync("C06");
        await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");

        var actionItemId = await Factory.CreateActionItemAsync(
            scenario.TermId, scenario.TeamId, scenario.SupervisorId);

        var draft = await (await scenario.Leader.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions", content: null))
            .ReadAsync<JsonElement>();

        var versionId = draft.GetProperty("version").GetProperty("id").GetInt32();

        var response = await scenario.Leader.PatchAsJsonAsync(
            $"/api/v1/registration-versions/{versionId}",
            new
            {
                changes = new[]
                {
                    new
                    {
                        changeType = "Modified",
                        description = "Thu hẹp FR-01 theo góp ý Review 1",
                        reasonActionItemId = actionItemId,
                    },
                },
            });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var detail = await response.ReadAsync<JsonElement>();
        var change = detail.GetProperty("changes").EnumerateArray().Single();

        change.GetProperty("reasonActionItemId").GetInt32().Should().Be(
            actionItemId, "đây là chuỗi truy vết mà Hội đồng 1.1 đối chiếu");
    }

    // ── FR-REG-03, 04, 05 · Gửi, duyệt, chốt baseline ──────────────────────────

    [Fact]
    public async Task Luong_day_du_gui_duyet_roi_chot_baseline()
    {
        var scenario = await ScenarioAsync("F01");
        await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");

        var draft = await (await scenario.Leader.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions", content: null))
            .ReadAsync<JsonElement>();

        var versionId = draft.GetProperty("version").GetProperty("id").GetInt32();

        await scenario.Leader.PatchAsJsonAsync(
            $"/api/v1/registration-versions/{versionId}",
            new
            {
                changes = new[]
                {
                    new { changeType = "Modified", description = "Thu hẹp FR-01", reference = "Review 1" },
                },
            });

        var submitted = await scenario.Leader.PostAsync(
            $"/api/v1/registration-versions/{versionId}/submit",
            FormFile("phieu-v11.docx", "noi dung v1.1"));

        submitted.StatusCode.Should().Be(HttpStatusCode.OK);

        var submittedVersion = await submitted.ReadAsync<JsonElement>();
        submittedVersion.GetProperty("status").GetString().Should().Be(
            RegistrationVersionStatuses.Submitted);
        submittedVersion.GetProperty("sha256").GetString().Should().MatchRegex("^[0-9a-f]{64}$");

        var approved = await scenario.Supervisor.PostAsync(
            $"/api/v1/registration-versions/{versionId}/approve", content: null);

        approved.StatusCode.Should().Be(HttpStatusCode.OK);
        (await approved.ReadAsync<JsonElement>()).GetProperty("status").GetString()
            .Should().Be(RegistrationVersionStatuses.Approved);

        var baselined = await scenario.Supervisor.PostAsync(
            $"/api/v1/registration-versions/{versionId}/baseline", content: null);

        baselined.StatusCode.Should().Be(HttpStatusCode.OK);

        var baseline = await baselined.ReadAsync<JsonElement>();
        baseline.GetProperty("status").GetString().Should().Be(RegistrationVersionStatuses.Baseline);
        baseline.GetProperty("baselineAt").GetString().Should().EndWith("Z", "thời gian là UTC");

        // Sau baseline, nhóm KHÔNG tạo được phiên bản nào nữa (BR-25).
        var blocked = await scenario.Leader.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions", content: null);

        blocked.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await blocked.ReadProblemAsync()).Code.Should().Be("REGISTRATION_BASELINE_EXISTS");
    }

    [Fact]
    public async Task Tra_lai_khong_kem_nhan_xet_thi_bi_400_ma_rieng()
    {
        var scenario = await ScenarioAsync("F02");
        await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");

        var submitted = await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId,
            scenario.SupervisorId,
            sequence: 2,
            status: RegistrationVersionStatuses.Submitted);

        var response = await scenario.Supervisor.PostAsJsonAsync(
            $"/api/v1/registration-versions/{submitted.Id}/return", new { comment = "" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(
            "REGISTRATION_RETURN_COMMENT_REQUIRED");

        var returned = await scenario.Supervisor.PostAsJsonAsync(
            $"/api/v1/registration-versions/{submitted.Id}/return",
            new { comment = "Thiếu Record of Changes cho FR-02" });

        returned.StatusCode.Should().Be(HttpStatusCode.OK);

        var version = await returned.ReadAsync<JsonElement>();
        version.GetProperty("status").GetString().Should().Be(RegistrationVersionStatuses.Draft);
        version.GetProperty("returnComment").GetString().Should().Be(
            "Thiếu Record of Changes cho FR-02");
        version.GetProperty("isEditable").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Chot_baseline_sau_han_cua_ky_thi_bi_400_BASELINE_DEADLINE_PASSED()
    {
        var scenario = await ScenarioAsync("F03", baselineDeadlinePassed: true);

        var approved = await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");

        var response = await scenario.Supervisor.PostAsync(
            $"/api/v1/registration-versions/{approved.Id}/baseline", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be("BASELINE_DEADLINE_PASSED");
    }

    [Fact]
    public async Task Leader_khong_duyet_duoc_phien_ban_cua_chinh_nhom_minh()
    {
        var scenario = await ScenarioAsync("F04");
        await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");

        var submitted = await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId,
            scenario.SupervisorId,
            sequence: 2,
            status: RegistrationVersionStatuses.Submitted);

        var response = await scenario.Leader.PostAsync(
            $"/api/v1/registration-versions/{submitted.Id}/approve", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(
            "FORBIDDEN_ROLE", "duyệt là việc của giảng viên — lớp 1 đã chặn");
    }

    // ── FR-REG-01…05 · Đọc ─────────────────────────────────────────────────────

    [Fact]
    public async Task Thanh_vien_va_GVHD_doc_duoc_danh_sach_phien_ban_nguoi_ngoai_thi_khong()
    {
        var scenario = await ScenarioAsync("R01");
        await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");

        var path = $"/api/v1/teams/{scenario.TeamId}/registration-versions";

        foreach (var client in new[] { scenario.Leader, scenario.Member, scenario.Supervisor })
        {
            var allowed = await client.GetAsync(path);
            allowed.StatusCode.Should().Be(HttpStatusCode.OK);
            (await allowed.ReadAsync<List<JsonElement>>()).Should().ContainSingle();
        }

        var (pm, _) = await ActorAsync("reg-pm-R01@fpt.edu.vn", RoleNames.Ids.ProgramManager);
        (await pm.GetAsync(path)).StatusCode.Should().Be(
            HttpStatusCode.OK, "PM điều phối cả kỳ và phải thấy nhóm nào chưa chốt baseline");

        var (outsider, outsiderId) = await ActorAsync(
            "reg-sv-ngoai-R01@fpt.edu.vn", RoleNames.Ids.Student);
        await Factory.AddStudentProfileAsync(outsiderId);

        var denied = await outsider.GetAsync(path);
        denied.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await denied.ReadProblemAsync()).Code.Should().Be(
            "FORBIDDEN_ASSIGNMENT", "nội dung phiếu đăng ký là dữ liệu riêng của nhóm");
    }

    [Fact]
    public async Task Nguoi_xem_duoc_phieu_thi_tai_duoc_dung_file_da_gui()
    {
        var scenario = await ScenarioAsync("T01");
        await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");

        var draft = await (await scenario.Leader.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/registration-versions", content: null))
            .ReadAsync<JsonElement>();
        var path = $"/api/v1/registration-versions/{draft.GetProperty("version").GetProperty("id").GetInt32()}";

        var tooEarly = await scenario.Supervisor.GetAsync($"{path}/file");
        tooEarly.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await tooEarly.ReadProblemAsync()).Code.Should().Be(
            "REGISTRATION_VERSION_HAS_NO_FILE", "bản nháp chưa gửi lần nào thì chưa có file");

        (await scenario.Leader.PatchAsJsonAsync(path, new
        {
            changes = new[]
            {
                new { changeType = "Modified", description = "Thu hẹp FR-01", reference = "Review 1" },
            },
        })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await scenario.Leader.PostAsync(
            $"{path}/submit", FormFile("Phiếu đăng ký v1.1.docx", "noi dung v1.1")))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var (pm, _) = await ActorAsync("reg-pm-T01@fpt.edu.vn", RoleNames.Ids.ProgramManager);

        foreach (var client in new[] { scenario.Supervisor, scenario.Leader, scenario.Member, pm })
        {
            var file = await client.GetAsync($"{path}/file");

            file.StatusCode.Should().Be(HttpStatusCode.OK);
            file.Content.Headers.ContentType!.MediaType.Should().Be(
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
            file.Content.Headers.ContentDisposition!.FileNameStar.Should().Be("Phiếu đăng ký v1.1.docx");
            (await file.Content.ReadAsStringAsync()).Should().Be("noi dung v1.1");
        }
    }

    [Fact]
    public async Task Nguoi_ngoai_nhom_khong_tai_duoc_file_phieu()
    {
        var scenario = await ScenarioAsync("T02");
        var version = await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId, scenario.SupervisorId, featureCodes: "FR-01");
        var path = $"/api/v1/registration-versions/{version.Id}/file";

        var (student, studentId) = await ActorAsync(
            "reg-sv-ngoai-T02@fpt.edu.vn", RoleNames.Ids.Student);
        await Factory.AddStudentProfileAsync(studentId);

        var (lecturer, lecturerId) = await ActorAsync(
            "reg-gv-ngoai-T02@fpt.edu.vn", RoleNames.Ids.Lecturer);
        await Factory.AddLecturerProfileAsync(lecturerId);

        foreach (var outsider in new[] { student, lecturer })
        {
            var denied = await outsider.GetAsync(path);
            denied.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await denied.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ASSIGNMENT");
        }

        (await Factory.CreateClient().GetAsync(path)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await scenario.Supervisor.GetAsync("/api/v1/registration-versions/999999/file"))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── FR-REG-06, 07 · Sổ use case ────────────────────────────────────────────

    [Fact]
    public async Task Leader_khai_use_case_roi_GVHD_xac_nhan_va_doi_trang_thai_xoa_xac_nhan()
    {
        var scenario = await ScenarioAsync("U01");

        var baseline = await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId,
            scenario.SupervisorId,
            status: RegistrationVersionStatuses.Baseline,
            featureCodes: "FR-01");

        var featureId = await Factory.GetFeatureIdAsync(baseline.Id, "FR-01");

        var created = await scenario.Leader.PostAsJsonAsync(
            $"/api/v1/teams/{scenario.TeamId}/use-cases",
            new
            {
                code = "uc-01",
                name = "Đăng nhập bằng Google",
                featureId,
                registeredInReport3 = true,
                transactionCount = 4,
                teamStatus = UseCaseTeamStatuses.InProgress,
            });

        created.StatusCode.Should().Be(HttpStatusCode.Created);

        var useCase = await created.ReadAsync<JsonElement>();
        var useCaseId = useCase.GetProperty("id").GetInt32();

        useCase.GetProperty("code").GetString().Should().Be("UC-01", "mã được chuẩn hoá chữ hoa");
        useCase.GetProperty("featureCode").GetString().Should().Be("FR-01");
        useCase.GetProperty("isCompleted").GetBoolean().Should().BeFalse("BR-33: chưa demo");

        var confirmed = await scenario.Supervisor.PostAsJsonAsync(
            $"/api/v1/teams/{scenario.TeamId}/use-cases/confirm", new { });

        confirmed.StatusCode.Should().Be(HttpStatusCode.OK);
        (await confirmed.ReadAsync<List<JsonElement>>()).Should().ContainSingle()
            .Which.GetProperty("supervisorConfirmedAt").GetString().Should().NotBeNull();

        var changed = await scenario.Leader.PatchAsJsonAsync(
            $"/api/v1/use-cases/{useCaseId}",
            new { teamStatus = UseCaseTeamStatuses.Completed });

        changed.StatusCode.Should().Be(HttpStatusCode.OK);

        var after = await changed.ReadAsync<JsonElement>();
        after.GetProperty("supervisorConfirmedAt").ValueKind.Should().Be(
            JsonValueKind.Null,
            "tiêu chí chấp nhận của FR-REG-07: đổi trạng thái thì xác nhận bị xoá");
        after.GetProperty("isClaimedButNotVerified").GetBoolean().Should().BeTrue(
            "nhóm khai xong nhưng demo chưa xác nhận (BR-33)");
    }

    [Fact]
    public async Task Bo_use_case_ma_khong_ghi_chu_thi_bi_400_ma_rieng()
    {
        var scenario = await ScenarioAsync("U02");

        var response = await scenario.Leader.PostAsJsonAsync(
            $"/api/v1/teams/{scenario.TeamId}/use-cases",
            new
            {
                code = "UC-01",
                name = "Use case bị bỏ",
                transactionCount = 3,
                teamStatus = UseCaseTeamStatuses.Dropped,
            });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be("USE_CASE_CHANGE_NOTE_REQUIRED");
    }

    [Fact]
    public async Task GVHD_khong_khai_duoc_use_case_va_leader_khong_xac_nhan_duoc()
    {
        var scenario = await ScenarioAsync("U03");

        var bySupervisor = await scenario.Supervisor.PostAsJsonAsync(
            $"/api/v1/teams/{scenario.TeamId}/use-cases",
            new { code = "UC-01", name = "Thử", transactionCount = 3 });

        bySupervisor.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await bySupervisor.ReadProblemAsync()).Code.Should().Be(
            "FORBIDDEN_ROLE", "sổ use case là lời khai của NHÓM; GVHD xác nhận chứ không viết thay");

        var byLeader = await scenario.Leader.PostAsJsonAsync(
            $"/api/v1/teams/{scenario.TeamId}/use-cases/confirm", new { });

        byLeader.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await byLeader.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE");
    }

    [Fact]
    public async Task Danh_sach_use_case_mac_dinh_che_use_case_da_bo()
    {
        var scenario = await ScenarioAsync("U04");
        await Factory.CreateUseCaseAsync(scenario.TeamId, "UC-01");
        await Factory.CreateUseCaseAsync(scenario.TeamId, "UC-02");

        await scenario.Leader.PatchAsJsonAsync(
            $"/api/v1/use-cases/{(await Factory.GetUseCaseIdAsync(scenario.TeamId, "UC-02"))}",
            new { teamStatus = UseCaseTeamStatuses.Dropped, changeNote = "Gộp vào UC-01" });

        var hidden = await scenario.Leader.GetAsync($"/api/v1/teams/{scenario.TeamId}/use-cases");
        (await hidden.ReadAsync<List<JsonElement>>()).Should().ContainSingle();

        var all = await scenario.Leader.GetAsync(
            $"/api/v1/teams/{scenario.TeamId}/use-cases?includeDropped=true");
        (await all.ReadAsync<List<JsonElement>>()).Should().HaveCount(
            2, "hồ sơ minh chứng cần thấy cả use case đã bỏ (FR-REG-06)");
    }

    // ── FR-REG-08, 09 · Demo workflow ──────────────────────────────────────────

    [Fact]
    public async Task Leader_dang_ky_workflow_va_danh_sach_tra_kem_blocker_cua_BR26()
    {
        var scenario = await ScenarioAsync("W01");
        var useCase = await Factory.CreateUseCaseAsync(scenario.TeamId, "UC-01");

        var created = await scenario.Leader.PostAsJsonAsync(
            $"/api/v1/teams/{scenario.TeamId}/demo-workflows",
            new
            {
                code = "wf01",
                title = "Đăng nhập và xem lịch",
                actors = "Student, Lecturer",
                expectedResult = "Thấy lịch của mình",
                hasExceptionBranch = true,
                durationMinutes = 8,
                useCaseIds = new[] { useCase.Id },
            });

        created.StatusCode.Should().Be(HttpStatusCode.Created);

        var workflow = await created.ReadAsync<JsonElement>();
        workflow.GetProperty("code").GetString().Should().Be("WF01");
        workflow.GetProperty("useCases").GetArrayLength().Should().Be(1);

        var list = await scenario.Leader.GetAsync($"/api/v1/teams/{scenario.TeamId}/demo-workflows");
        var set = await list.ReadAsync<JsonElement>();

        set.GetProperty("minWorkflows").GetInt32().Should().Be(DemoWorkflowRules.MinWorkflows);
        set.GetProperty("frozenAt").ValueKind.Should().Be(JsonValueKind.Null);
        set.GetProperty("freezeBlockers").GetArrayLength().Should().Be(
            1, "còn thiếu số lượng — màn hình của leader phải thấy ngay thay vì chờ lệnh chốt");
    }

    [Fact]
    public async Task Chot_danh_sach_khi_chua_du_dieu_kien_thi_bi_400_kem_blocker()
    {
        var scenario = await ScenarioAsync("W02");
        var useCase = await Factory.CreateUseCaseAsync(scenario.TeamId, "UC-01");
        await Factory.CreateDemoWorkflowAsync(
            scenario.TeamId, "WF01", hasExceptionBranch: true, useCaseIds: useCase.Id);

        var response = await scenario.Supervisor.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/demo-workflows/freeze", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(
            "DEMO_WORKFLOWS_NOT_READY_TO_FREEZE");
    }

    [Fact]
    public async Task Chot_danh_sach_roi_leader_bi_423_con_GVHD_sua_duoc_kem_ghi_chu()
    {
        var scenario = await ScenarioAsync("W03");
        var useCase = await Factory.CreateUseCaseAsync(scenario.TeamId, "UC-01");

        for (var index = 1; index <= DemoWorkflowRules.MinWorkflows; index++)
        {
            await Factory.CreateDemoWorkflowAsync(
                scenario.TeamId,
                $"WF{index:D2}",
                hasExceptionBranch: index == 1,
                useCaseIds: useCase.Id);
        }

        var frozen = await scenario.Supervisor.PostAsync(
            $"/api/v1/teams/{scenario.TeamId}/demo-workflows/freeze", content: null);

        frozen.StatusCode.Should().Be(HttpStatusCode.OK);

        var set = await frozen.ReadAsync<JsonElement>();
        set.GetProperty("frozenAt").GetString().Should().NotBeNull();

        var workflowId = set.GetProperty("workflows")[0].GetProperty("id").GetInt32();

        var byLeader = await scenario.Leader.PatchAsJsonAsync(
            $"/api/v1/demo-workflows/{workflowId}", new { title = "Leader đổi" });

        byLeader.StatusCode.Should().Be(HttpStatusCode.Locked);
        (await byLeader.ReadProblemAsync()).Code.Should().Be(
            "DEMO_WORKFLOWS_FROZEN", "423 chứ không 403: leader vẫn là leader, chỉ danh sách đã đóng");

        var withoutNote = await scenario.Supervisor.PatchAsJsonAsync(
            $"/api/v1/demo-workflows/{workflowId}", new { title = "GVHD đổi" });

        withoutNote.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await withoutNote.ReadProblemAsync()).Code.Should().Be(
            "DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED");

        var withNote = await scenario.Supervisor.PatchAsJsonAsync(
            $"/api/v1/demo-workflows/{workflowId}",
            new { title = "GVHD đổi", changeNote = "Phản biện yêu cầu nói rõ bước xác thực" });

        withNote.StatusCode.Should().Be(HttpStatusCode.OK);
        (await withNote.ReadAsync<JsonElement>()).GetProperty("title").GetString()
            .Should().Be("GVHD đổi");
    }

    [Fact]
    public async Task Leader_xoa_workflow_chua_chot_tra_204()
    {
        var scenario = await ScenarioAsync("W04");
        var useCase = await Factory.CreateUseCaseAsync(scenario.TeamId, "UC-01");
        var workflow = await Factory.CreateDemoWorkflowAsync(
            scenario.TeamId, "WF01", useCaseIds: useCase.Id);

        var response = await scenario.Leader.DeleteAsync($"/api/v1/demo-workflows/{workflow.Id}");

        response.StatusCode.Should().Be(
            HttpStatusCode.NoContent, "204 không có body nên không có envelope (api doc §1.4a)");

        var list = await scenario.Leader.GetAsync($"/api/v1/teams/{scenario.TeamId}/demo-workflows");
        (await list.ReadAsync<JsonElement>()).GetProperty("workflows").GetArrayLength()
            .Should().Be(0);
    }

    // ── FR-REG-10 · Ma trận truy vết ───────────────────────────────────────────

    [Fact]
    public async Task Ma_tran_truy_vet_noi_tinh_nang_qua_use_case_den_workflow()
    {
        var scenario = await ScenarioAsync("M01");

        var baseline = await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId,
            scenario.SupervisorId,
            status: RegistrationVersionStatuses.Baseline,
            featureCodes: ["FR-01", "FR-02"]);

        var featureId = await Factory.GetFeatureIdAsync(baseline.Id, "FR-01");

        var passed = await Factory.CreateUseCaseAsync(
            scenario.TeamId, "UC-01", featureId,
            UseCaseTeamStatuses.Completed, UseCaseDemoResults.Passed);

        await Factory.CreateDemoWorkflowAsync(
            scenario.TeamId, "WF01", frozenAt: DateTime.UtcNow, useCaseIds: passed.Id);

        var response = await scenario.Supervisor.GetAsync(
            $"/api/v1/teams/{scenario.TeamId}/traceability-matrix");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var matrix = await response.ReadAsync<JsonElement>();

        matrix.GetProperty("baselineVersionLabel").GetString().Should().Be("1.0");

        var summary = matrix.GetProperty("summary");
        summary.GetProperty("inScopeFeatureCount").GetInt32().Should().Be(2);
        summary.GetProperty("featuresWithoutCompletedUseCase").GetInt32().Should().Be(
            1, "FR-02 chưa có use case nào — cột trung tâm của FR-REG-10");
        summary.GetProperty("completedUseCaseCount").GetInt32().Should().Be(1);
        summary.GetProperty("frozenWorkflowCount").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task Xuat_ma_tran_tra_file_xlsx_khong_boc_envelope()
    {
        var scenario = await ScenarioAsync("M02");
        await Factory.CreateRegistrationVersionAsync(
            scenario.TeamId,
            scenario.SupervisorId,
            status: RegistrationVersionStatuses.Baseline,
            featureCodes: "FR-01");

        var response = await scenario.Leader.GetAsync(
            $"/api/v1/teams/{scenario.TeamId}/traceability-matrix/export");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        var bytes = await response.Content.ReadAsByteArrayAsync();

        bytes.Should().NotBeEmpty();
        bytes.Take(2).Should().Equal(
            new byte[] { 0x50, 0x4B },
            "xlsx là một file ZIP, nên nó bắt đầu bằng PK — và nó KHÔNG bị bọc envelope JSON, "
            + "vì bọc sẽ buộc client giải base64 trước khi mở được (api doc §1.4a)");
    }

    [Fact]
    public async Task Nguoi_ngoai_nhom_khong_xuat_duoc_ma_tran()
    {
        var scenario = await ScenarioAsync("M03");

        var (outsider, outsiderId) = await ActorAsync(
            "reg-sv-ngoai-M03@fpt.edu.vn", RoleNames.Ids.Student);
        await Factory.AddStudentProfileAsync(outsiderId);

        var response = await outsider.GetAsync(
            $"/api/v1/teams/{scenario.TeamId}/traceability-matrix/export");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ASSIGNMENT");
    }

    // ── Hợp đồng chung ─────────────────────────────────────────────────────────

    [Fact]
    public async Task Request_chua_dang_nhap_bi_401_tren_moi_endpoint_cua_REG()
    {
        var anonymous = Factory.CreateClient();

        var response = await anonymous.GetAsync("/api/v1/teams/1/registration-versions");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Nhom_khong_ton_tai_thi_tra_404_chu_khong_403()
    {
        var (pm, _) = await ActorAsync("reg-pm-404@fpt.edu.vn", RoleNames.Ids.ProgramManager);

        var response = await pm.GetAsync("/api/v1/teams/999999/registration-versions");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemAsync()).Code.Should().Be("NOT_FOUND");
    }

    /// <summary>Body <c>multipart</c> chỉ có một file — dùng cho <c>submit</c> của FR-REG-03.</summary>
    private static MultipartFormDataContent FormFile(string fileName, string content)
    {
        var file = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(content));
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
            "application/octet-stream");

        return new MultipartFormDataContent { { file, "file", fileName } };
    }
}
