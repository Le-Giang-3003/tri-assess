using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Module FWK qua HOST THẬT — <c>docs/api/fwk.md</c> (FR-FWK-01…05, 07).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ nghiệm thu <c>NFR-05</c></b> cho module này: mỗi nhóm endpoint có cả một test
/// ĐƯỢC PHÉP và một test BỊ TỪ CHỐI. Phân quyền được kiểm ở pipeline
/// (<c>[Authorize(Roles = ...)]</c> chạy ở middleware, không phải filter), nên test gọi handler
/// trực tiếp sẽ bỏ qua đúng phần cần kiểm.
/// </para>
/// <para>
/// FWK có <b>hai lớp quyền, không ba</b>: ghi là <c>ProgramManager</c>, đọc mở thêm cho
/// <c>Lecturer</c>. Không có lớp 2 (phân công) vì một khung là cấu hình toàn hệ thống, không
/// thuộc nhóm hay mốc nào. Các test "từ chối" dùng <c>Admin</c> làm người gọi ghi: SRS 1.1
/// chuyển cấu hình nghiệp vụ sang PM, nên nếu code vô tình để Admin ghi được thì chúng đỏ.
/// </para>
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class FwkEndpointTests(ApiTestFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private TriAssessApiFactory Factory => fixture.Factory;

    /// <summary>Client đã đăng nhập, đã xác nhận thông báo xử lý dữ liệu (BR-38).</summary>
    private async Task<HttpClient> ClientFor(string email, int roleId)
    {
        var user = await Factory.CreateUserAsync(email, roleId: roleId, acknowledgePrivacyNotice: true);
        return await Factory.CreateAuthenticatedClientAsync(user.Id);
    }

    private Task<HttpClient> ProgramManagerAsync(string suffix) =>
        ClientFor($"fwk-pm-{suffix}@fpt.edu.vn", RoleNames.Ids.ProgramManager);

    private Task<HttpClient> LecturerAsync(string suffix) =>
        ClientFor($"fwk-lec-{suffix}@fpt.edu.vn", RoleNames.Ids.Lecturer);

    private Task<HttpClient> AdminAsync(string suffix) =>
        ClientFor($"fwk-adm-{suffix}@fpt.edu.vn", RoleNames.Ids.Admin);

    private Task<HttpClient> StudentAsync(string suffix) =>
        ClientFor($"fwk-stu-{suffix}@fpt.edu.vn", RoleNames.Ids.Student);

    /// <summary>Mã khung riêng cho từng test — cả collection dùng chung một host.</summary>
    private static string Code(string suffix) => $"SE-T-{suffix.ToUpperInvariant()}";

    /// <summary>Tạo một khung nháp qua HTTP và trả về id của nó.</summary>
    private static async Task<int> CreateDraftAsync(
        HttpClient client,
        string code,
        string milestoneType = MilestoneTypes.ScopeReview,
        decimal? passScoreThreshold = null)
    {
        var response = await client.PostAsJsonAsync("/api/v1/frameworks", new
        {
            code,
            milestoneType,
            name = $"Khung {code}",
            passScoreThreshold,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        return (await response.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    /// <summary>Thêm một nhận định hợp lệ (Level, một nguồn ghi tay) và trả về id của nó.</summary>
    private static async Task<int> AddClaimAsync(HttpClient client, int frameworkId, string claimCode)
    {
        var response = await client.PostAsJsonAsync($"/api/v1/frameworks/{frameworkId}/claims", new
        {
            code = claimCode,
            category = ClaimCategories.Criterion,
            title = $"Nhận định {claimCode}",
            valueType = ClaimValueTypes.Level,
            scope = ClaimScopes.Team,
            sources = new[]
            {
                new { source = ClaimSourcePillars.Internal, isRequired = true, origin = ClaimSourceOrigins.Manual },
            },
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        return (await response.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    // ── Envelope (api doc README §1.3) ──────────────────────────────────────────

    [Fact]
    public async Task Tao_khung_tra_201_kem_envelope_va_header_Location()
    {
        var pm = await ProgramManagerAsync("envelope");

        var response = await pm.PostAsJsonAsync("/api/v1/frameworks", new
        {
            code = Code("env"),
            milestoneType = MilestoneTypes.ScopeReview,
            name = "Khung kiểm envelope",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull("201 phải kèm header Location");

        var raw = await response.Content.ReadFromJsonAsync<JsonElement>(Json);

        raw.GetProperty("success").GetBoolean().Should().BeTrue();
        raw.GetProperty("data").GetProperty("code").GetString().Should().Be(Code("env"));
        raw.GetProperty("data").GetProperty("status").GetString().Should().Be(FrameworkStatuses.Draft);
        raw.GetProperty("meta").GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
        raw.GetProperty("meta").GetProperty("timestamp").GetString().Should().EndWith("Z");
    }

    [Fact]
    public async Task Danh_sach_khung_tra_data_la_mang_va_phan_trang_o_meta()
    {
        var pm = await ProgramManagerAsync("paging");
        await CreateDraftAsync(pm, Code("paging"));

        var (items, pagination) = await (await pm.GetAsync($"/api/v1/frameworks?q={Code("paging")}"))
            .ReadPageAsync<JsonElement>();

        items.Should().ContainSingle();
        items[0].GetProperty("code").GetString().Should().Be(Code("paging"));
        pagination.Page.Should().Be(1);
        pagination.TotalItems.Should().Be(1);
    }

    // ── NFR-05 lớp 1 · Ghi là ProgramManager ───────────────────────────────────

    [Fact]
    public async Task ProgramManager_tao_duoc_khung()
    {
        var pm = await ProgramManagerAsync("write-allow");

        var frameworkId = await CreateDraftAsync(pm, Code("write-allow"));

        frameworkId.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Admin_KHONG_tao_duoc_khung_vi_cau_hinh_nghiep_vu_thuoc_PM()
    {
        // SRS 1.1 chuyển FR-FWK-01…05 từ ADM sang PM; Admin chỉ vận hành kỹ thuật.
        var admin = await AdminAsync("write-deny");

        var response = await admin.PostAsJsonAsync("/api/v1/frameworks", new
        {
            code = Code("write-deny"),
            milestoneType = MilestoneTypes.ScopeReview,
            name = "Khung Admin không được tạo",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Lecturer_KHONG_tao_duoc_khung()
    {
        var lecturer = await LecturerAsync("write-deny");

        var response = await lecturer.PostAsJsonAsync("/api/v1/frameworks", new
        {
            code = Code("lec-deny"),
            milestoneType = MilestoneTypes.ScopeReview,
            name = "Khung GVHD không được tạo",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    // ── NFR-05 lớp 1 · Đọc mở thêm cho Lecturer ────────────────────────────────

    [Fact]
    public async Task Lecturer_doc_duoc_mot_khung_vi_phai_xem_duoc_bo_tieu_chi_sap_cham()
    {
        var pm = await ProgramManagerAsync("read-lec");
        var frameworkId = await CreateDraftAsync(pm, Code("read-lec"));

        var lecturer = await LecturerAsync("read-allow");
        var response = await lecturer.GetAsync($"/api/v1/frameworks/{frameworkId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.ReadAsync<JsonElement>()).GetProperty("code").GetString()
            .Should().Be(Code("read-lec"));
    }

    [Fact]
    public async Task Lecturer_doc_duoc_bo_nhan_dinh_cua_mot_khung()
    {
        var pm = await ProgramManagerAsync("read-claims");
        var frameworkId = await CreateDraftAsync(pm, Code("read-claims"));
        await AddClaimAsync(pm, frameworkId, "TC1");

        var lecturer = await LecturerAsync("read-claims");
        var response = await lecturer.GetAsync($"/api/v1/frameworks/{frameworkId}/claims");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.ReadAsync<List<JsonElement>>()).Should().ContainSingle();
    }

    [Fact]
    public async Task Lecturer_KHONG_doc_duoc_DANH_SACH_khung_vi_SCR_17_chi_cua_PM()
    {
        var lecturer = await LecturerAsync("list-deny");

        var response = await lecturer.GetAsync("/api/v1/frameworks");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Student_KHONG_doc_duoc_khung()
    {
        // SCR-17, 18, 19 đều không có Student; nội dung nhóm cần biết đến với họ qua màn hình
        // ghi nhận của module OBS.
        var pm = await ProgramManagerAsync("read-stu");
        var frameworkId = await CreateDraftAsync(pm, Code("read-stu"));

        var student = await StudentAsync("read-deny");
        var response = await student.GetAsync($"/api/v1/frameworks/{frameworkId}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Khong_dang_nhap_thi_401()
    {
        var anonymous = Factory.CreateClient();

        var response = await anonymous.GetAsync("/api/v1/frameworks");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── FR-FWK-01 · Hợp đồng mã lỗi ────────────────────────────────────────────

    [Fact]
    public async Task milestoneType_la_SecondDefense_thi_bi_VALIDATION_FAILED()
    {
        // Mốc Council 2 KHÔNG có khung riêng — nó kế thừa tiêu chí từ mốc nguồn (SRS §5.5.1).
        var pm = await ProgramManagerAsync("second-defense");

        var response = await pm.PostAsJsonAsync("/api/v1/frameworks", new
        {
            code = Code("second"),
            milestoneType = MilestoneTypes.SecondDefense,
            name = "Khung Council 2",
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.ValidationFailed);
        problem.Errors.Should().ContainKey("milestoneType");
    }

    [Fact]
    public async Task Ma_khung_trung_thi_bi_409_FRAMEWORK_CODE_VERSION_TAKEN()
    {
        var pm = await ProgramManagerAsync("dup-code");
        await CreateDraftAsync(pm, Code("dup"));

        var response = await pm.PostAsJsonAsync("/api/v1/frameworks", new
        {
            code = Code("dup"),
            milestoneType = MilestoneTypes.ScopeReview,
            name = "Khung trùng mã",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.FrameworkCodeVersionTaken);
    }

    [Fact]
    public async Task Nguong_diem_tong_o_khung_Review_thi_bi_400_rieng()
    {
        var pm = await ProgramManagerAsync("pass-score");

        var response = await pm.PostAsJsonAsync("/api/v1/frameworks", new
        {
            code = Code("passscore"),
            milestoneType = MilestoneTypes.ScopeReview,
            name = "Khung Review có ngưỡng điểm",
            passScoreThreshold = 5m,
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should()
            .Be(ErrorCodes.FrameworkPassScoreThresholdNotAllowed);
    }

    [Fact]
    public async Task Muc_tran_o_khung_Review_thi_bi_400_CLAIM_CEILING_NOT_ALLOWED()
    {
        var pm = await ProgramManagerAsync("ceiling");
        var frameworkId = await CreateDraftAsync(pm, Code("ceiling"));

        var response = await pm.PostAsJsonAsync($"/api/v1/frameworks/{frameworkId}/claims", new
        {
            code = "R1-01",
            category = ClaimCategories.Condition,
            title = "Nhận định có mức trần",
            valueType = ClaimValueTypes.YesNo,
            scope = ClaimScopes.Team,
            comparator = ClaimComparators.Gte,
            threshold = 1m,
            ceilingOnNotMet = CeilingOutcomes.Redo,
            sources = new[]
            {
                new { source = ClaimSourcePillars.Internal, isRequired = true, origin = ClaimSourceOrigins.Manual },
            },
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ClaimCeilingNotAllowed);
    }

    // ── FR-FWK-02 · CheckKey và BR-22 ──────────────────────────────────────────

    [Fact]
    public async Task CheckKey_khong_co_trong_danh_muc_thi_400_kem_knownCheckKeys()
    {
        var pm = await ProgramManagerAsync("checkkey");
        var frameworkId = await CreateDraftAsync(pm, Code("checkkey"));
        var claimId = await AddClaimAsync(pm, frameworkId, "TC1");

        var response = await pm.PutAsJsonAsync($"/api/v1/claims/{claimId}/sources", new
        {
            sources = new[]
            {
                new
                {
                    source = ClaimSourcePillars.Industry,
                    isRequired = false,
                    origin = ClaimSourceOrigins.Derived,
                    checkKey = "khong.ton.tai",
                },
            },
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var raw = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        raw.GetProperty("code").GetString().Should().Be(ErrorCodes.ClaimSourceCheckKeyUnknown);
        raw.GetProperty("knownCheckKeys").EnumerateArray().Should().NotBeEmpty(
            "frontend cần danh sách để hiện ô chọn thay vì để người dùng gõ tay");
    }

    [Fact]
    public async Task Nhan_dinh_Individual_voi_nguon_AI_thi_400_BR_22()
    {
        var pm = await ProgramManagerAsync("br22");
        var frameworkId = await CreateDraftAsync(pm, Code("br22"));

        var createResponse = await pm.PostAsJsonAsync($"/api/v1/frameworks/{frameworkId}/claims", new
        {
            code = "R1-11",
            category = ClaimCategories.Criterion,
            title = "Mọi thành viên nắm được nội dung slide",
            valueType = ClaimValueTypes.Level,
            scope = ClaimScopes.Individual,
            sources = new[]
            {
                new
                {
                    source = ClaimSourcePillars.Industry,
                    isRequired = false,
                    origin = ClaimSourceOrigins.Derived,
                    checkKey = FrameworkCheckKeys.AiSrsProductMatch,
                },
            },
        });

        createResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await createResponse.ReadProblemAsync()).Code.Should()
            .Be(ErrorCodes.ClaimSourceAiNotAllowedForIndividual);
    }

    [Fact]
    public async Task Nhan_dinh_Individual_voi_nguon_metric_thi_duoc_BR_22()
    {
        // Ranh giới của BR-22: cấm AI, không cấm Analytics. A1 của khung 1.1 chính là trường hợp này.
        var pm = await ProgramManagerAsync("br22-metric");
        var frameworkId = await CreateDraftAsync(
            pm, Code("br22metric"), MilestoneTypes.EligibilityCommittee);

        var response = await pm.PostAsJsonAsync($"/api/v1/frameworks/{frameworkId}/claims", new
        {
            code = "A1",
            category = ClaimCategories.Condition,
            title = "Tài liệu và phần mềm do chính nhóm làm",
            valueType = ClaimValueTypes.YesNo,
            scope = ClaimScopes.Individual,
            consequenceScope = ClaimConsequenceScopes.Team,
            comparator = ClaimComparators.Gte,
            threshold = 1m,
            ceilingOnNotMet = CeilingOutcomes.Redo,
            sources = new[]
            {
                new
                {
                    source = ClaimSourcePillars.Industry,
                    isRequired = false,
                    origin = ClaimSourceOrigins.Derived,
                    checkKey = FrameworkCheckKeys.MetricOwnedPathCommitShare,
                },
            },
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var claim = await response.ReadAsync<JsonElement>();
        claim.GetProperty("scope").GetString().Should().Be(ClaimScopes.Individual);
        claim.GetProperty("consequenceScope").GetString().Should().Be(ClaimConsequenceScopes.Team);
    }

    // ── FR-FWK-03 · Standards reference register ───────────────────────────────

    [Fact]
    public async Task Neo_nhan_dinh_vao_tieu_chuan_roi_doc_lai_thay_o_claim()
    {
        var pm = await ProgramManagerAsync("standard-refs");
        var frameworkId = await CreateDraftAsync(pm, Code("stdrefs"));
        var claimId = await AddClaimAsync(pm, frameworkId, "R2-12");

        var response = await pm.PutAsJsonAsync($"/api/v1/claims/{claimId}/standard-refs", new
        {
            standardRefs = new[]
            {
                new { standard = "UML 2.5.1", reference = "Toàn bộ ký hiệu", note = (string?)null },
            },
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var claim = await response.ReadAsync<JsonElement>();
        var refs = claim.GetProperty("standardRefs").EnumerateArray().ToList();
        refs.Should().ContainSingle();
        refs[0].GetProperty("standard").GetString().Should().Be("UML 2.5.1");
    }

    // ── FR-FWK-04 · Preflight và publish ───────────────────────────────────────

    [Fact]
    public async Task Preflight_liet_ke_ly_do_kem_key_va_ma_nhan_dinh()
    {
        var pm = await ProgramManagerAsync("preflight");
        var frameworkId = await CreateDraftAsync(pm, Code("preflight"));

        var response = await pm.GetAsync($"/api/v1/frameworks/{frameworkId}/publish/preflight");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.ReadAsync<JsonElement>();
        result.GetProperty("canPublish").GetBoolean().Should().BeFalse();

        var blockers = result.GetProperty("blockers").EnumerateArray().ToList();
        blockers.Should().ContainSingle();
        blockers[0].GetProperty("key").GetString().Should().Be("CLAIMS_REQUIRED");
    }

    [Fact]
    public async Task Publish_khung_du_dieu_kien_tra_Published_kem_nguoi_publish()
    {
        var pm = await ProgramManagerAsync("publish-ok");
        var frameworkId = await CreateDraftAsync(pm, Code("publishok"));
        await AddClaimAsync(pm, frameworkId, "R1-04");

        var response = await pm.PostAsync($"/api/v1/frameworks/{frameworkId}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var framework = await response.ReadAsync<JsonElement>();
        framework.GetProperty("status").GetString().Should().Be(FrameworkStatuses.Published);
        framework.GetProperty("isEditable").GetBoolean().Should().BeFalse();
        framework.GetProperty("publishedByName").GetString().Should().NotBeNullOrEmpty();
        framework.GetProperty("publishedAt").GetString().Should().EndWith("Z");
    }

    [Fact]
    public async Task Publish_khung_con_thieu_thi_400_kem_blockers()
    {
        var pm = await ProgramManagerAsync("publish-blocked");
        var frameworkId = await CreateDraftAsync(pm, Code("publishblocked"));

        var response = await pm.PostAsync($"/api/v1/frameworks/{frameworkId}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var raw = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        raw.GetProperty("code").GetString().Should().Be(ErrorCodes.FrameworkNotReadyToPublish);
        raw.GetProperty("blockers").EnumerateArray().Should().NotBeEmpty(
            "FR-FWK-04 yêu cầu liệt kê lý do, không chỉ từ chối");
    }

    [Fact]
    public async Task Khung_da_Published_thi_sua_tra_423_FRAMEWORK_NOT_EDITABLE_BR_21()
    {
        var pm = await ProgramManagerAsync("locked");
        var frameworkId = await CreateDraftAsync(pm, Code("locked"));
        await AddClaimAsync(pm, frameworkId, "R1-04");
        await pm.PostAsync($"/api/v1/frameworks/{frameworkId}/publish", null);

        var response = await pm.PatchAsJsonAsync($"/api/v1/frameworks/{frameworkId}", new
        {
            name = "Tên mới sau khi publish",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Locked);

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be(ErrorCodes.FrameworkNotEditable);
        problem.Detail.Should().Contain("BR-21");
    }

    [Fact]
    public async Task Publish_lan_hai_tra_409_FRAMEWORK_ALREADY_PUBLISHED()
    {
        var pm = await ProgramManagerAsync("publish-twice");
        var frameworkId = await CreateDraftAsync(pm, Code("publishtwice"));
        await AddClaimAsync(pm, frameworkId, "R1-04");
        await pm.PostAsync($"/api/v1/frameworks/{frameworkId}/publish", null);

        var response = await pm.PostAsync($"/api/v1/frameworks/{frameworkId}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.FrameworkAlreadyPublished);
    }

    // ── FR-FWK-01 [v1.1] · Ma trận điểm ────────────────────────────────────────

    [Fact]
    public async Task Thay_ma_tran_diem_cua_khung_DefenseCommittee()
    {
        var pm = await ProgramManagerAsync("score-matrix");
        var frameworkId = await CreateDraftAsync(
            pm, Code("scorematrix"), MilestoneTypes.DefenseCommittee, passScoreThreshold: 5m);

        var response = await pm.PutAsJsonAsync($"/api/v1/frameworks/{frameworkId}/score-components", new
        {
            components = new[]
            {
                new { code = "PRESENT", name = "Trình bày", maxScore = 10m, weightPercent = 40m, scoreScope = ScoreComponentScopes.Team, passFloor = (decimal?)4m },
                new { code = "QA", name = "Hỏi đáp", maxScore = 10m, weightPercent = 60m, scoreScope = ScoreComponentScopes.Individual, passFloor = (decimal?)null },
            },
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.ReadAsync<JsonElement>();
        result.GetProperty("totalWeightPercent").GetDecimal().Should().Be(100m);
        result.GetProperty("passScoreThreshold").GetDecimal().Should().Be(5m);
        result.GetProperty("components").EnumerateArray().Should().HaveCount(2);
    }

    [Fact]
    public async Task Tong_trong_so_khac_100_thi_400_SCORE_COMPONENT_WEIGHT_SUM_INVALID()
    {
        var pm = await ProgramManagerAsync("weight-sum");
        var frameworkId = await CreateDraftAsync(
            pm, Code("weightsum"), MilestoneTypes.DefenseCommittee);

        var response = await pm.PutAsJsonAsync($"/api/v1/frameworks/{frameworkId}/score-components", new
        {
            components = new[]
            {
                new { code = "SC1", name = "Thành phần 1", maxScore = 10m, weightPercent = 70m, scoreScope = ScoreComponentScopes.Team },
            },
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ScoreComponentWeightSumInvalid);
    }

    [Fact]
    public async Task Ma_tran_diem_o_khung_Review_thi_400_SCORE_COMPONENTS_NOT_ALLOWED()
    {
        var pm = await ProgramManagerAsync("score-not-allowed");
        var frameworkId = await CreateDraftAsync(pm, Code("scorenotallowed"));

        var response = await pm.PutAsJsonAsync($"/api/v1/frameworks/{frameworkId}/score-components", new
        {
            components = new[]
            {
                new { code = "SC1", name = "Thành phần 1", maxScore = 10m, weightPercent = 100m, scoreScope = ScoreComponentScopes.Team },
            },
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ScoreComponentsNotAllowed);
    }

    // ── FR-FWK-05 · Phiên bản mới ──────────────────────────────────────────────

    [Fact]
    public async Task Tao_phien_ban_moi_tra_201_kem_so_dong_da_sao_chep()
    {
        var pm = await ProgramManagerAsync("version");
        var frameworkId = await CreateDraftAsync(pm, Code("version"));
        await AddClaimAsync(pm, frameworkId, "R1-04");
        await pm.PostAsync($"/api/v1/frameworks/{frameworkId}/publish", null);

        var response = await pm.PostAsJsonAsync(
            $"/api/v1/frameworks/{frameworkId}/versions", new { name = "Bản 2" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.ReadAsync<JsonElement>();
        result.GetProperty("sourceFrameworkId").GetInt32().Should().Be(frameworkId);
        result.GetProperty("copiedClaimCount").GetInt32().Should().Be(1);

        var framework = result.GetProperty("framework");
        framework.GetProperty("version").GetInt32().Should().Be(2);
        framework.GetProperty("status").GetString().Should().Be(FrameworkStatuses.Draft);
        framework.GetProperty("supersedesFrameworkId").GetInt32().Should().Be(frameworkId);
        framework.GetProperty("name").GetString().Should().Be("Bản 2");
    }

    [Fact]
    public async Task Da_co_ban_Draft_cung_ma_thi_409_FRAMEWORK_DRAFT_VERSION_EXISTS()
    {
        var pm = await ProgramManagerAsync("version-dup");
        var frameworkId = await CreateDraftAsync(pm, Code("versiondup"));

        var response = await pm.PostAsJsonAsync($"/api/v1/frameworks/{frameworkId}/versions", new { });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.FrameworkDraftVersionExists);
    }

    // ── FR-FWK-07 · Lịch sử, so sánh, đã dùng ở đâu ────────────────────────────

    [Fact]
    public async Task Lich_su_tra_moi_phien_ban_kem_chuoi_ke_thua()
    {
        var pm = await ProgramManagerAsync("history");
        var frameworkId = await CreateDraftAsync(pm, Code("history"));
        await AddClaimAsync(pm, frameworkId, "R1-04");
        await pm.PostAsync($"/api/v1/frameworks/{frameworkId}/publish", null);
        await pm.PostAsJsonAsync($"/api/v1/frameworks/{frameworkId}/versions", new { });

        var response = await pm.GetAsync($"/api/v1/framework-codes/{Code("history")}/history");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var history = await response.ReadAsync<JsonElement>();
        var versions = history.GetProperty("versions").EnumerateArray().ToList();

        versions.Should().HaveCount(2);
        versions[0].GetProperty("version").GetInt32().Should().Be(1);
        versions[0].GetProperty("publishedByName").GetString().Should().NotBeNullOrEmpty();
        versions[1].GetProperty("supersedesFrameworkId").GetInt32().Should().Be(frameworkId);
    }

    [Fact]
    public async Task Lecturer_doc_duoc_lich_su_vi_SCR_19_cho_PM_SUP_CNC()
    {
        var pm = await ProgramManagerAsync("history-lec");
        await CreateDraftAsync(pm, Code("historylec"));

        var lecturer = await LecturerAsync("history-lec");
        var response = await lecturer.GetAsync($"/api/v1/framework-codes/{Code("historylec")}/history");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task So_sanh_hai_phien_ban_chi_ro_nhan_dinh_them_va_cot_doi()
    {
        var pm = await ProgramManagerAsync("diff");
        var v1Id = await CreateDraftAsync(pm, Code("diff"));
        await AddClaimAsync(pm, v1Id, "TC1");
        await pm.PostAsync($"/api/v1/frameworks/{v1Id}/publish", null);

        var versionResponse = await pm.PostAsJsonAsync($"/api/v1/frameworks/{v1Id}/versions", new { });
        var v2Id = (await versionResponse.ReadAsync<JsonElement>())
            .GetProperty("framework").GetProperty("id").GetInt32();

        await AddClaimAsync(pm, v2Id, "TC2");

        var response = await pm.GetAsync($"/api/v1/frameworks/{v2Id}/diff?against={v1Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var diff = await response.ReadAsync<JsonElement>();
        diff.GetProperty("from").GetProperty("version").GetInt32().Should().Be(1);
        diff.GetProperty("to").GetProperty("version").GetInt32().Should().Be(2);

        diff.GetProperty("addedClaims").EnumerateArray()
            .Select(c => c.GetProperty("code").GetString())
            .Should().Equal("TC2");
    }

    [Fact]
    public async Task So_sanh_khung_voi_chinh_no_thi_400()
    {
        var pm = await ProgramManagerAsync("diff-same");
        var frameworkId = await CreateDraftAsync(pm, Code("diffsame"));

        var response = await pm.GetAsync($"/api/v1/frameworks/{frameworkId}/diff?against={frameworkId}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.FrameworkDiffSameVersion);
    }

    [Fact]
    public async Task Usages_cua_khung_chua_ai_dung_thi_rong_ca_hai_danh_sach()
    {
        var pm = await ProgramManagerAsync("usages");
        var frameworkId = await CreateDraftAsync(pm, Code("usages"));

        var response = await pm.GetAsync($"/api/v1/frameworks/{frameworkId}/usages");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var usages = await response.ReadAsync<JsonElement>();
        usages.GetProperty("rounds").EnumerateArray().Should().BeEmpty();
        usages.GetProperty("decisions").EnumerateArray().Should().BeEmpty();

        // Field được GIỮ trong hợp đồng sau khi TRI lên, nhưng nay luôn false: danh sách rỗng
        // nghĩa là THẬT SỰ chưa có quyết định nào, không còn nghĩa "backend chưa làm phần đó".
        // Danh sách có dữ liệu thật được nghiệm thu ở TriEndpointTests.
        usages.GetProperty("decisionsNotAvailableYet").GetBoolean().Should().BeFalse(
            "module TRI đã hiện thực nên decisions là dữ liệu thật");
    }

    [Fact]
    public async Task Usages_liet_ke_moc_dang_dung_phien_ban_nay()
    {
        var pm = await ProgramManagerAsync("usages-round");
        var frameworkId = await CreateDraftAsync(pm, Code("usagesround"));
        await AddClaimAsync(pm, frameworkId, "R1-04");
        await pm.PostAsync($"/api/v1/frameworks/{frameworkId}/publish", null);

        var term = await Factory.CreateTermAsync("FWKU26");
        await Factory.CreateRoundAsync(term.Id, MilestoneTypes.ScopeReview, 1, frameworkId);

        var response = await pm.GetAsync($"/api/v1/frameworks/{frameworkId}/usages");

        var usages = await response.ReadAsync<JsonElement>();
        var rounds = usages.GetProperty("rounds").EnumerateArray().ToList();

        rounds.Should().ContainSingle();
        rounds[0].GetProperty("termCode").GetString().Should().Be("FWKU26");
    }

    // ── Enum ra JSON là CHUỖI, không phải số (api doc README §1.2) ─────────────

    [Fact]
    public async Task Moi_enum_trong_response_ra_JSON_la_chuoi()
    {
        var pm = await ProgramManagerAsync("enum");
        var frameworkId = await CreateDraftAsync(pm, Code("enum"));
        await AddClaimAsync(pm, frameworkId, "TC1");

        var framework = await (await pm.GetAsync($"/api/v1/frameworks/{frameworkId}")).ReadAsync<JsonElement>();

        framework.GetProperty("milestoneType").ValueKind.Should().Be(JsonValueKind.String);
        framework.GetProperty("status").ValueKind.Should().Be(JsonValueKind.String);

        var claim = framework.GetProperty("claims").EnumerateArray().First();
        claim.GetProperty("valueType").ValueKind.Should().Be(JsonValueKind.String);
        claim.GetProperty("scope").ValueKind.Should().Be(JsonValueKind.String);
        claim.GetProperty("consequenceScope").ValueKind.Should().Be(JsonValueKind.String);
    }

    // ── NOT_FOUND ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Khung_khong_ton_tai_thi_404_NOT_FOUND()
    {
        var pm = await ProgramManagerAsync("not-found");

        var response = await pm.GetAsync("/api/v1/frameworks/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.NotFound);
    }
}
