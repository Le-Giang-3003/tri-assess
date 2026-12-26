using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Module ACD qua HOST THẬT — api doc §4.2 (FR-ACD-01…09).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ nghiệm thu <c>NFR-05</c></b>, vốn yêu cầu test phủ CẢ trường hợp được phép lẫn bị
/// từ chối, cho từng role. Một test gọi handler trực tiếp sẽ bỏ qua đúng phần phân quyền cần
/// kiểm, vì <c>[Authorize(Roles = ...)]</c> được kiểm ở pipeline.
/// </para>
/// <para>
/// Phân quyền của ACD là <c>ProgramManager</c>, không phải <c>Admin</c> (SRS 1.1) — nên các test
/// "từ chối" ở đây dùng Admin làm người gọi: nếu code vô tình để Admin ghi được cấu hình nghiệp
/// vụ thì những test đó đỏ.
/// </para>
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class AcdEndpointTests(ApiTestFixture fixture)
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
        ClientFor($"acd-pm-{suffix}@fpt.edu.vn", RoleNames.Ids.ProgramManager);

    private Task<HttpClient> AdminAsync(string suffix) =>
        ClientFor($"acd-adm-{suffix}@fpt.edu.vn", RoleNames.Ids.Admin);

    // ── Envelope chuẩn (api doc §1.4a) ──────────────────────────────────────────

    [Fact]
    public async Task Moi_response_thanh_cong_dung_envelope_success_data_meta()
    {
        var pm = await ProgramManagerAsync("envelope");

        var response = await pm.PostAsJsonAsync("/api/v1/terms", new
        {
            code = "ENV26",
            name = "Kỳ kiểm envelope",
            startDate = "2026-09-01",
            endDate = "2026-12-31",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull("201 phải kèm header Location");

        var raw = await response.Content.ReadFromJsonAsync<JsonElement>(Json);

        raw.GetProperty("success").GetBoolean().Should().BeTrue();
        raw.GetProperty("data").GetProperty("code").GetString().Should().Be("ENV26");
        raw.GetProperty("meta").GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
        raw.GetProperty("meta").GetProperty("timestamp").GetString().Should().EndWith("Z");

        raw.GetProperty("meta").TryGetProperty("pagination", out var pagination).Should().BeTrue(
            "field luôn CÓ MẶT trong JSON kể cả khi null (api doc §1.3)");

        pagination.ValueKind.Should().Be(JsonValueKind.Null, "endpoint không phải danh sách");
    }

    [Fact]
    public async Task Endpoint_danh_sach_tra_data_la_mang_va_phan_trang_o_meta()
    {
        var pm = await ProgramManagerAsync("paging");
        await Factory.CreateTermAsync("PAG26");

        var (items, pagination) = await (await pm.GetAsync("/api/v1/terms?q=PAG26"))
            .ReadPageAsync<JsonElement>();

        items.Should().ContainSingle();
        items[0].GetProperty("code").GetString().Should().Be("PAG26");

        pagination.Page.Should().Be(1);
        pagination.PageSize.Should().Be(20);
        pagination.TotalItems.Should().Be(1);
        pagination.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task Response_loi_van_dung_RFC_9457_chu_khong_dung_envelope_thanh_cong()
    {
        var pm = await ProgramManagerAsync("errorshape");

        var problem = await (await pm.GetAsync("/api/v1/terms/999999")).ReadProblemAsync();

        problem.Status.Should().Be(404);
        problem.Code.Should().Be("NOT_FOUND");
        problem.Source.Should().Be("NotFound");
    }

    // ── FR-ACD-01 · Kỳ học: NFR-05 cả hai chiều ───────────────────────────────

    [Fact]
    public async Task Moi_nguoi_dang_nhap_doc_duoc_danh_sach_ky()
    {
        await Factory.CreateTermAsync("READ26");
        var student = await ClientFor("acd-student-readterms@fpt.edu.vn", RoleNames.Ids.Student);

        var response = await student.GetAsync("/api/v1/terms");

        response.StatusCode.Should().Be(HttpStatusCode.OK,
            "sinh viên cần biết kỳ nào đang chạy để chọn ở màn hình của mình");
    }

    [Fact]
    public async Task Chua_dang_nhap_thi_khong_doc_duoc_danh_sach_ky()
    {
        var anonymous = Factory.CreateClient();

        var response = await anonymous.GetAsync("/api/v1/terms");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(RoleNames.Ids.Admin)]
    [InlineData(RoleNames.Ids.Lecturer)]
    [InlineData(RoleNames.Ids.Student)]
    public async Task Chi_ProgramManager_tao_duoc_ky(int roleId)
    {
        var client = await ClientFor($"acd-createterm-{roleId}@fpt.edu.vn", roleId);

        var response = await client.PostAsJsonAsync("/api/v1/terms", new
        {
            code = $"DENY{roleId}",
            name = "Không được tạo",
            startDate = "2026-09-01",
            endDate = "2026-12-31",
        });

        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE",
            "SRS 1.1 chuyển cấu hình nghiệp vụ từ ADM sang PM");
    }

    [Fact]
    public async Task PM_tao_sua_va_xoa_duoc_ky()
    {
        var pm = await ProgramManagerAsync("crud");

        var created = await (await pm.PostAsJsonAsync("/api/v1/terms", new
        {
            code = "CRU26",
            name = "Kỳ CRUD",
            startDate = "2026-09-01",
            endDate = "2026-12-31",
        })).ReadAsync<JsonElement>();

        var termId = created.GetProperty("id").GetInt32();
        created.GetProperty("roundCount").GetInt32().Should().Be(0);
        created.GetProperty("teamCount").GetInt32().Should().Be(0);

        var patched = await (await pm.PatchAsJsonAsync($"/api/v1/terms/{termId}", new
        {
            name = "Kỳ CRUD (đã sửa)",
            baselineDeadline = "2026-10-12T17:00:00Z",
        })).ReadAsync<JsonElement>();

        patched.GetProperty("name").GetString().Should().Be("Kỳ CRUD (đã sửa)");
        patched.GetProperty("baselineDeadline").GetString().Should().EndWith("Z");

        var deleted = await pm.DeleteAsync($"/api/v1/terms/{termId}");
        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData("NOD26", null)]
    [InlineData("END26", "2026-12-31")]
    public async Task Tao_ky_thieu_ngay_bat_dau_thi_van_201(string code, string? endDate)
    {
        var pm = await ProgramManagerAsync(code.ToLowerInvariant());

        var response = await pm.PostAsJsonAsync("/api/v1/terms", new { code, name = "Không ngày", endDate });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var data = (await response.Content.ReadFromJsonAsync<JsonElement>(Json)).GetProperty("data");
        data.GetProperty("startDate").ValueKind.Should().Be(JsonValueKind.Null);
        data.GetProperty("endDate").GetString().Should().Be(endDate);
    }

    [Fact]
    public async Task Tao_ky_voi_ngay_ket_thuc_truoc_ngay_bat_dau_thi_VALIDATION_FAILED_theo_field()
    {
        var pm = await ProgramManagerAsync("baddate");

        var response = await pm.PostAsJsonAsync("/api/v1/terms", new
        {
            code = "BAD26",
            name = "Ngày sai",
            startDate = "2026-12-31",
            endDate = "2026-09-01",
        });

        var problem = await response.ReadProblemAsync();
        problem.Code.Should().Be("VALIDATION_FAILED");
        problem.Errors.Should().ContainKey("endDate");
    }

    [Fact]
    public async Task Xoa_ky_da_co_nhom_thi_409_TERM_HAS_TEAMS()
    {
        var pm = await ProgramManagerAsync("delterm");
        var term = await Factory.CreateTermAsync("DEL26");

        var student = await Factory.CreateUserAsync(
            "acd-delterm-student@fpt.edu.vn", roleId: RoleNames.Ids.Student);

        await Factory.AddStudentProfileAsync(student.Id);
        await Factory.CreateTeamAsync(term.Id, "DEL26SE001", student.Id);

        var problem = await (await pm.DeleteAsync($"/api/v1/terms/{term.Id}")).ReadProblemAsync();

        problem.Status.Should().Be(409);
        problem.Code.Should().Be("TERM_HAS_TEAMS");
    }

    // ── FR-ACD-07 · Các phần OGA ──────────────────────────────────────────────

    [Fact]
    public async Task GVHD_doc_duoc_bo_phan_OGA_nhung_khong_sua_duoc()
    {
        var term = await Factory.CreateTermAsync("OGA26");
        var lecturer = await ClientFor("acd-oga-lecturer@fpt.edu.vn", RoleNames.Ids.Lecturer);

        var components = await (await lecturer.GetAsync($"/api/v1/terms/{term.Id}/oga-components"))
            .ReadAsync<JsonElement>();

        components.GetProperty("totalWeightPercent").GetDecimal().Should().Be(100m);
        components.GetProperty("components").GetArrayLength().Should().Be(7);
        components.GetProperty("isLocked").GetBoolean().Should().BeFalse();

        var write = await lecturer.PutAsJsonAsync($"/api/v1/terms/{term.Id}/oga-components", new
        {
            components = new[] { new { reportNo = 1, name = "Tất cả", weightPercent = 100m } },
        });

        (await write.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE");
    }

    [Fact]
    public async Task PM_doi_duoc_trong_so_OGA_khi_tong_van_bang_100()
    {
        var pm = await ProgramManagerAsync("ogawrite");
        var term = await Factory.CreateTermAsync("OGW26");

        var result = await (await pm.PutAsJsonAsync($"/api/v1/terms/{term.Id}/oga-components", new
        {
            components = new[]
            {
                new { reportNo = 1, name = "Giữa kỳ", weightPercent = 40m, minPartScore = 3m },
                new { reportNo = 2, name = "Cuối kỳ", weightPercent = 60m, minPartScore = 2m },
            },
        })).ReadAsync<JsonElement>();

        result.GetProperty("totalWeightPercent").GetDecimal().Should().Be(100m);
        result.GetProperty("components").GetArrayLength().Should().Be(2);
    }

    [Fact]
    public async Task Tong_trong_so_khac_100_thi_400_OGA_WEIGHT_SUM_INVALID()
    {
        var pm = await ProgramManagerAsync("ogasum");
        var term = await Factory.CreateTermAsync("OGS26");

        var response = await pm.PutAsJsonAsync($"/api/v1/terms/{term.Id}/oga-components", new
        {
            components = new[] { new { reportNo = 1, name = "Một phần", weightPercent = 50m } },
        });

        var problem = await response.ReadProblemAsync();
        problem.Status.Should().Be(400);
        problem.Code.Should().Be("OGA_WEIGHT_SUM_INVALID");
    }

    // ── FR-ACD-04 · Cấu hình mốc ──────────────────────────────────────────────

    [Fact]
    public async Task PM_tao_moc_voi_mac_dinh_theo_loai_moc()
    {
        var pm = await ProgramManagerAsync("round");
        var term = await Factory.CreateTermAsync("RND26");
        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.EligibilityCommittee);

        var round = await (await pm.PostAsJsonAsync($"/api/v1/terms/{term.Id}/rounds", new
        {
            milestoneType = MilestoneTypes.EligibilityCommittee,
            name = "Council 1.1",
            sequence = 1,
            frameworkId = framework.Id,
            requiredArtifactTypes = new[] { ArtifactTypeCodes.Slide, ArtifactTypeCodes.Report3 },
        })).ReadAsync<JsonElement>();

        round.GetProperty("outcomeMode").GetString().Should().Be(OutcomeModes.ClaimCeiling);
        round.GetProperty("reviewerPolicy").GetString().Should().Be(ReviewerPolicies.AllNew);
        round.GetProperty("status").GetString().Should().Be(RoundStatuses.Draft);

        // BR-09 · Council 1.1: ba phản biện, không Chủ tịch, không Thư ký.
        var councilRole = round.GetProperty("councilRoles").EnumerateArray().Should().ContainSingle().Subject;
        councilRole.GetProperty("councilRole").GetString().Should().Be(CouncilRoles.Reviewer);
        councilRole.GetProperty("memberCount").GetInt32().Should().Be(3);

        round.GetProperty("requiredArtifactTypes").GetArrayLength().Should().Be(2);
        round.GetProperty("framework").GetProperty("status").GetString().Should().Be(FrameworkStatuses.Published);
        round.GetProperty("isConfigurable").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Gan_khung_con_Draft_cho_moc_thi_400_FRAMEWORK_NOT_PUBLISHED()
    {
        var pm = await ProgramManagerAsync("draftfw");
        var term = await Factory.CreateTermAsync("DFW26");

        var draft = await Factory.CreateFrameworkAsync(
            MilestoneTypes.ScopeReview, status: FrameworkStatuses.Draft);

        var response = await pm.PostAsJsonAsync($"/api/v1/terms/{term.Id}/rounds", new
        {
            milestoneType = MilestoneTypes.ScopeReview,
            name = "Review 1",
            sequence = 1,
            frameworkId = draft.Id,
        });

        (await response.ReadProblemAsync()).Code.Should().Be("FRAMEWORK_NOT_PUBLISHED");
    }

    [Fact]
    public async Task Moc_SecondDefense_khai_sourceRoundId_thay_cho_frameworkId()
    {
        var pm = await ProgramManagerAsync("second");
        var term = await Factory.CreateTermAsync("SEC26");
        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.DefenseCommittee);
        var binding = await Factory.CreateRoundAsync(
            term.Id, MilestoneTypes.DefenseCommittee, 1, framework.Id);

        var round = await (await pm.PostAsJsonAsync($"/api/v1/terms/{term.Id}/rounds", new
        {
            milestoneType = MilestoneTypes.SecondDefense,
            name = "Council 2",
            sequence = 2,
            sourceRoundId = binding.Id,
        })).ReadAsync<JsonElement>();

        round.GetProperty("framework").ValueKind.Should().Be(JsonValueKind.Null);
        round.GetProperty("sourceRoundId").GetInt32().Should().Be(binding.Id);
    }

    [Fact]
    public async Task PM_thay_duoc_thanh_phan_hoi_dong_cua_moc()
    {
        var pm = await ProgramManagerAsync("council");
        var term = await Factory.CreateTermAsync("CNC26");
        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.ScopeReview);
        var round = await Factory.CreateRoundAsync(term.Id, frameworkId: framework.Id);

        var updated = await (await pm.PutAsJsonAsync($"/api/v1/rounds/{round.Id}/council-roles", new
        {
            roles = new[]
            {
                new { councilRole = CouncilRoles.Chair, memberCount = 1 },
                new { councilRole = CouncilRoles.Reviewer, memberCount = 2 },
                new { councilRole = CouncilRoles.Secretary, memberCount = 1 },
            },
        })).ReadAsync<JsonElement>();

        updated.GetProperty("councilRoles").GetArrayLength().Should().Be(3);
    }

    [Fact]
    public async Task Admin_khong_sua_duoc_cau_hinh_moc()
    {
        var admin = await AdminAsync("round");
        var term = await Factory.CreateTermAsync("ADR26");
        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.ScopeReview);
        var round = await Factory.CreateRoundAsync(term.Id, frameworkId: framework.Id);

        var response = await admin.PatchAsJsonAsync($"/api/v1/rounds/{round.Id}", new { name = "Đổi" });

        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE");
    }

    [Fact]
    public async Task Moi_nguoi_dang_nhap_doc_duoc_chuoi_moc_va_tai_lieu_bat_buoc()
    {
        var term = await Factory.CreateTermAsync("PUB26");
        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.ScopeReview);
        var round = await Factory.CreateRoundAsync(term.Id, frameworkId: framework.Id);

        var student = await ClientFor("acd-readrounds-student@fpt.edu.vn", RoleNames.Ids.Student);

        var rounds = await (await student.GetAsync($"/api/v1/terms/{term.Id}/rounds"))
            .ReadAsync<JsonElement>();

        rounds.GetArrayLength().Should().Be(1);

        var tags = await (await student.GetAsync($"/api/v1/rounds/{round.Id}/required-artifact-types"))
            .ReadAsync<JsonElement>();

        tags.GetProperty("available").GetArrayLength().Should().BeGreaterThan(0,
            "màn hình cần danh mục tag mà module EVD chưa có endpoint");
    }

    // ── FR-ACD-08 · Vòng đời mốc ──────────────────────────────────────────────

    [Fact]
    public async Task Preflight_bao_du_dieu_kien_roi_chuyen_duoc_sang_SlotRegistration()
    {
        var pm = await ProgramManagerAsync("transition");
        var term = await Factory.CreateTermAsync("TRN26");
        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.ScopeReview);

        var round = await Factory.CreateRoundAsync(
            term.Id,
            frameworkId: framework.Id,
            slotRegistrationDeadline: new DateTime(2026, 11, 1, 17, 0, 0, DateTimeKind.Utc));

        // `timeSlots.generated` đọc dữ liệu thật từ đợt SCH nên nó CHẶN khi mốc chưa có slot nào.
        await Factory.CreateTimeSlotsAsync(round.Id);

        var preflight = await (await pm.GetAsync($"/api/v1/rounds/{round.Id}/transitions/preflight"))
            .ReadAsync<JsonElement>();

        preflight.GetProperty("currentStatus").GetString().Should().Be(RoundStatuses.Draft);
        preflight.GetProperty("isReadOnly").GetBoolean().Should().BeFalse();

        var target = preflight.GetProperty("targets")[0];
        target.GetProperty("to").GetString().Should().Be(RoundStatuses.SlotRegistration);
        target.GetProperty("canTransition").GetBoolean().Should().BeTrue();

        // SCH và TRI đã hiện thực nên MỌI điều kiện đọc được dữ liệu thật: không mục nào còn
        // `Deferred`, và `status` của enum ra JSON là chuỗi PascalCase (NFR của §1.2 api doc).
        target.GetProperty("checks").EnumerateArray()
            .Should().OnlyContain(c => c.GetProperty("status").GetString() == "Passed");

        target.GetProperty("checks").EnumerateArray()
            .Single(c => c.GetProperty("key").GetString() == "timeSlots.generated")
            .GetProperty("pendingFunction").ValueKind.Should().Be(JsonValueKind.Null);

        var result = await (await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/transitions", new
        {
            to = RoundStatuses.SlotRegistration,
        })).ReadAsync<JsonElement>();

        result.GetProperty("from").GetString().Should().Be(RoundStatuses.Draft);
        result.GetProperty("to").GetString().Should().Be(RoundStatuses.SlotRegistration);
        result.GetProperty("deferredChecks").GetArrayLength().Should().Be(0);
        result.GetProperty("warningChecks").GetArrayLength().Should().Be(0);
        result.GetProperty("round").GetProperty("status").GetString().Should().Be(RoundStatuses.SlotRegistration);
    }

    [Fact]
    public async Task Thieu_dieu_kien_thi_409_kem_danh_sach_blockers()
    {
        var pm = await ProgramManagerAsync("blockers");
        var term = await Factory.CreateTermAsync("BLK26");
        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.ScopeReview);

        // Không đặt hạn đăng ký slot.
        var round = await Factory.CreateRoundAsync(term.Id, frameworkId: framework.Id);

        var response = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/transitions", new
        {
            to = RoundStatuses.SlotRegistration,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var raw = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        raw.GetProperty("code").GetString().Should().Be("TRANSITION_PRECONDITIONS_NOT_MET");

        var blockers = raw.GetProperty("blockers");
        blockers.GetArrayLength().Should().BeGreaterThan(0,
            "FR-ACD-08 yêu cầu LIỆT KÊ mục còn thiếu, không chỉ từ chối");

        blockers.EnumerateArray().Select(b => b.GetProperty("key").GetString())
            .Should().Contain("slotRegistrationDeadline.set");
    }

    [Fact]
    public async Task Nhay_coc_thi_409_TRANSITION_NOT_ALLOWED()
    {
        var pm = await ProgramManagerAsync("skip");
        var term = await Factory.CreateTermAsync("SKP26");
        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.ScopeReview);
        var round = await Factory.CreateRoundAsync(term.Id, frameworkId: framework.Id);

        var response = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/transitions", new
        {
            to = RoundStatuses.Reviewing,
        });

        var problem = await response.ReadProblemAsync();
        problem.Status.Should().Be(409);
        problem.Code.Should().Be("TRANSITION_NOT_ALLOWED");
    }

    [Fact]
    public async Task Moc_Closed_la_chi_doc_nen_tra_423_ROUND_CLOSED()
    {
        var pm = await ProgramManagerAsync("closed");
        var term = await Factory.CreateTermAsync("CLS26");
        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.ScopeReview);

        var round = await Factory.CreateRoundAsync(
            term.Id, frameworkId: framework.Id, status: RoundStatuses.Closed);

        var patch = await pm.PatchAsJsonAsync($"/api/v1/rounds/{round.Id}", new { name = "Đổi" });
        var patchProblem = await patch.ReadProblemAsync();
        patchProblem.Status.Should().Be(423);
        patchProblem.Code.Should().Be("ROUND_CLOSED");

        var transition = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/transitions", new
        {
            to = RoundStatuses.Reviewing,
            reason = "mở lại",
        });

        (await transition.ReadProblemAsync()).Code.Should().Be("ROUND_CLOSED");
    }

    [Fact]
    public async Task Quay_lui_ve_Draft_khong_co_ly_do_thi_VALIDATION_FAILED()
    {
        var pm = await ProgramManagerAsync("rollback");
        var term = await Factory.CreateTermAsync("RBK26");
        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.ScopeReview);

        var round = await Factory.CreateRoundAsync(
            term.Id, frameworkId: framework.Id, status: RoundStatuses.SlotRegistration);

        var withoutReason = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/transitions", new
        {
            to = RoundStatuses.Draft,
        });

        var problem = await withoutReason.ReadProblemAsync();
        problem.Code.Should().Be("VALIDATION_FAILED");
        problem.Errors.Should().ContainKey("reason");

        var withReason = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/transitions", new
        {
            to = RoundStatuses.Draft,
            reason = "Phòng đào tạo đổi lịch",
        });

        var result = await withReason.ReadAsync<JsonElement>();
        result.GetProperty("to").GetString().Should().Be(RoundStatuses.Draft);
    }

    // ── FR-ACD-09 · Clone chuỗi mốc ───────────────────────────────────────────

    [Fact]
    public async Task PM_xem_truoc_roi_clone_duoc_chuoi_moc_sang_ky_moi()
    {
        var pm = await ProgramManagerAsync("clone");
        var source = await Factory.CreateTermAsync("CSRC26");
        var target = await Factory.CreateTermAsync("CTGT27");

        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.ScopeReview);

        await Factory.CreateRoundAsync(
            source.Id,
            frameworkId: framework.Id,
            slotRegistrationDeadline: new DateTime(2026, 10, 1, 17, 0, 0, DateTimeKind.Utc));

        var preview = await (await pm.GetAsync(
                $"/api/v1/terms/{target.Id}/rounds/clone-preview?sourceTermId={source.Id}"))
            .ReadAsync<JsonElement>();

        preview.GetProperty("canClone").GetBoolean().Should().BeTrue();
        preview.GetProperty("rounds").GetArrayLength().Should().Be(1);
        preview.GetProperty("notCloned").GetArrayLength().Should().BeGreaterThan(0);

        var result = await (await pm.PostAsJsonAsync($"/api/v1/terms/{target.Id}/rounds/clone", new
        {
            sourceTermId = source.Id,
            frameworkStrategy = FrameworkStrategies.KeepVersion,
        })).ReadAsync<JsonElement>();

        var created = result.GetProperty("createdRounds");
        created.GetArrayLength().Should().Be(1);
        created[0].GetProperty("status").GetString().Should().Be(RoundStatuses.Draft);

        created[0].GetProperty("slotRegistrationDeadline").ValueKind.Should().Be(JsonValueKind.Null,
            "FR-ACD-09: clone để trống mọi cột thời gian");
    }

    [Fact]
    public async Task Clone_vao_ky_da_co_moc_thi_409_TARGET_TERM_HAS_ROUNDS()
    {
        var pm = await ProgramManagerAsync("clonedup");
        var source = await Factory.CreateTermAsync("CDSRC26");
        var target = await Factory.CreateTermAsync("CDTGT27");

        var framework = await Factory.CreateFrameworkAsync(MilestoneTypes.ScopeReview);
        await Factory.CreateRoundAsync(source.Id, frameworkId: framework.Id);
        await Factory.CreateRoundAsync(target.Id, frameworkId: framework.Id);

        var response = await pm.PostAsJsonAsync($"/api/v1/terms/{target.Id}/rounds/clone", new
        {
            sourceTermId = source.Id,
            frameworkStrategy = FrameworkStrategies.KeepVersion,
        });

        var problem = await response.ReadProblemAsync();
        problem.Status.Should().Be(409);
        problem.Code.Should().Be("TARGET_TERM_HAS_ROUNDS");
    }

    // ── FR-ACD-03, 05 · Nhóm và LỚP 2 của NFR-05 ──────────────────────────────

    [Fact]
    public async Task PM_tao_duoc_nhom_voi_dung_mot_leader()
    {
        var pm = await ProgramManagerAsync("team");
        var term = await Factory.CreateTermAsync("TEA26");

        var leader = await Factory.CreateUserAsync("acd-team-leader@fpt.edu.vn", roleId: RoleNames.Ids.Student);
        var member = await Factory.CreateUserAsync("acd-team-member@fpt.edu.vn", roleId: RoleNames.Ids.Student);
        await Factory.AddStudentProfileAsync(leader.Id);
        await Factory.AddStudentProfileAsync(member.Id);

        var team = await (await pm.PostAsJsonAsync($"/api/v1/terms/{term.Id}/teams", new
        {
            projectCode = "TEA26SE001",
            nameEn = "TriAssess",
            members = new[]
            {
                new { studentId = leader.Id, isLeader = true },
                new { studentId = member.Id, isLeader = false },
            },
        })).ReadAsync<JsonElement>();

        team.GetProperty("projectCode").GetString().Should().Be("TEA26SE001");
        team.GetProperty("members").GetArrayLength().Should().Be(2);
        team.GetProperty("members")[0].GetProperty("isLeader").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Nhom_khong_co_leader_thi_400_TEAM_LEADER_REQUIRED()
    {
        var pm = await ProgramManagerAsync("noleader");
        var term = await Factory.CreateTermAsync("NLD26");

        var student = await Factory.CreateUserAsync("acd-noleader@fpt.edu.vn", roleId: RoleNames.Ids.Student);
        await Factory.AddStudentProfileAsync(student.Id);

        var response = await pm.PostAsJsonAsync($"/api/v1/terms/{term.Id}/teams", new
        {
            projectCode = "NLD26SE001",
            nameEn = "Không leader",
            members = new[] { new { studentId = student.Id, isLeader = false } },
        });

        (await response.ReadProblemAsync()).Code.Should().Be("TEAM_LEADER_REQUIRED");
    }

    [Fact]
    public async Task Leader_sua_duoc_mo_ta_de_tai_cua_nhom_minh()
    {
        var term = await Factory.CreateTermAsync("DSC26");

        var leader = await Factory.CreateUserAsync(
            "acd-desc-leader@fpt.edu.vn", roleId: RoleNames.Ids.Student, acknowledgePrivacyNotice: true);

        await Factory.AddStudentProfileAsync(leader.Id);
        var team = await Factory.CreateTeamAsync(term.Id, "DSC26SE001", leader.Id);

        var client = await Factory.CreateAuthenticatedClientAsync(leader.Id);

        var updated = await (await client.PatchAsJsonAsync($"/api/v1/teams/{team.Id}/description", new
        {
            description = "Hệ thống đánh giá đồ án ba nguồn",
        })).ReadAsync<JsonElement>();

        updated.GetProperty("description").GetString().Should().Be("Hệ thống đánh giá đồ án ba nguồn");
    }

    [Fact]
    public async Task Sinh_vien_khong_phai_leader_thi_403_FORBIDDEN_ASSIGNMENT()
    {
        var term = await Factory.CreateTermAsync("ASG26");

        var leader = await Factory.CreateUserAsync(
            "acd-asg-leader@fpt.edu.vn", roleId: RoleNames.Ids.Student);

        var outsider = await Factory.CreateUserAsync(
            "acd-asg-outsider@fpt.edu.vn", roleId: RoleNames.Ids.Student, acknowledgePrivacyNotice: true);

        await Factory.AddStudentProfileAsync(leader.Id);
        await Factory.AddStudentProfileAsync(outsider.Id);
        var team = await Factory.CreateTeamAsync(term.Id, "ASG26SE001", leader.Id);

        var client = await Factory.CreateAuthenticatedClientAsync(outsider.Id);

        var response = await client.PatchAsJsonAsync($"/api/v1/teams/{team.Id}/description", new
        {
            description = "sửa nhóm người khác",
        });

        var problem = await response.ReadProblemAsync();
        problem.Status.Should().Be(403);
        problem.Code.Should().Be("FORBIDDEN_ASSIGNMENT",
            "đúng role Student nhưng sai phân công — LỚP 2 của NFR-05");
        problem.Source.Should().Be("Authorization");
    }

    [Fact]
    public async Task PM_khong_sua_duoc_mo_ta_de_tai_vi_do_la_viec_cua_leader()
    {
        var pm = await ProgramManagerAsync("descpm");
        var term = await Factory.CreateTermAsync("DPM26");

        var leader = await Factory.CreateUserAsync(
            "acd-descpm-leader@fpt.edu.vn", roleId: RoleNames.Ids.Student);

        await Factory.AddStudentProfileAsync(leader.Id);
        var team = await Factory.CreateTeamAsync(term.Id, "DPM26SE001", leader.Id);

        var response = await pm.PatchAsJsonAsync($"/api/v1/teams/{team.Id}/description", new
        {
            description = "PM sửa",
        });

        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE",
            "FR-ACD-05 là của Student Leader");
    }

    [Fact]
    public async Task PM_doc_duoc_ma_va_email_cua_nhom()
    {
        var pm = await ProgramManagerAsync("visipm");
        var term = await Factory.CreateTermAsync("VIP26");

        var leader = await Factory.CreateUserAsync(
            "acd-vis-leader@fpt.edu.vn", roleId: RoleNames.Ids.Student);

        await Factory.AddStudentProfileAsync(leader.Id);
        var team = await Factory.CreateTeamAsync(term.Id, "VIP26SE001", leader.Id);

        var detail = await (await pm.GetAsync($"/api/v1/teams/{team.Id}")).ReadAsync<JsonElement>();

        var member = detail.GetProperty("members")[0];
        member.GetProperty("email").GetString().Should().Be("acd-vis-leader@fpt.edu.vn");
        member.GetProperty("studentCode").GetString().Should().NotBeNull();
    }

    [Fact]
    public async Task Sinh_vien_nhom_khac_doc_duoc_de_tai_nhung_ma_va_email_bi_che()
    {
        var term = await Factory.CreateTermAsync("VIS26");

        var leader = await Factory.CreateUserAsync(
            "acd-vis2-leader@fpt.edu.vn", roleId: RoleNames.Ids.Student);

        var outsider = await Factory.CreateUserAsync(
            "acd-vis2-outsider@fpt.edu.vn",
            roleId: RoleNames.Ids.Student,
            acknowledgePrivacyNotice: true);

        await Factory.AddStudentProfileAsync(leader.Id);
        await Factory.AddStudentProfileAsync(outsider.Id);
        var team = await Factory.CreateTeamAsync(term.Id, "VIS26SE001", leader.Id);

        var client = await Factory.CreateAuthenticatedClientAsync(outsider.Id);

        var response = await client.GetAsync($"/api/v1/teams/{team.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK,
            "endpoint vẫn mở — hợp đồng `any` của docs/api/acd.md không đổi");

        var detail = await response.ReadAsync<JsonElement>();
        detail.GetProperty("projectCode").GetString().Should().Be("VIS26SE001");

        var member = detail.GetProperty("members")[0];
        member.GetProperty("email").ValueKind.Should().Be(JsonValueKind.Null,
            "id nhóm là số tuần tự nên một endpoint mở mà trả email là một endpoint xuất danh bạ "
            + "của cả trường (NFR-05 lớp 2)");
        member.GetProperty("studentCode").ValueKind.Should().Be(JsonValueKind.Null);
        member.GetProperty("fullName").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Phan_cong_cua_leader_hien_ra_o_auth_me()
    {
        var term = await Factory.CreateTermAsync("MEA26");

        var leader = await Factory.CreateUserAsync(
            "acd-me-leader@fpt.edu.vn", roleId: RoleNames.Ids.Student, acknowledgePrivacyNotice: true);

        await Factory.AddStudentProfileAsync(leader.Id);
        var team = await Factory.CreateTeamAsync(term.Id, "MEA26SE001", leader.Id);

        var client = await Factory.CreateAuthenticatedClientAsync(leader.Id);

        var me = await (await client.GetAsync("/api/v1/auth/me")).ReadAsync<JsonElement>();
        var assignments = me.GetProperty("assignments");

        var teams = assignments.GetProperty("teams");
        teams.GetArrayLength().Should().Be(1,
            "ACD đã có TeamMembers nên `assignments.teams` không còn là mảng rỗng");

        teams[0].GetProperty("teamId").GetInt32().Should().Be(team.Id);
        teams[0].GetProperty("isLeader").GetBoolean().Should().BeTrue();

        assignments.GetProperty("councilMemberships").GetArrayLength().Should().Be(0,
            "CouncilMembers thuộc module SCH, chưa có — hợp đồng API không đổi khi nó lên");
    }

    // ── FR-ACD-02, 06 · Import ────────────────────────────────────────────────

    [Fact]
    public async Task Import_giang_vien_tra_202_roi_client_poll_trang_thai()
    {
        var pm = await ProgramManagerAsync("implec");
        var term = await Factory.CreateTermAsync("ILC26");

        var csv = """
            email,lecturerCode,fullName,department
            acd-imp-lec1@fpt.edu.vn,ILC01,Giảng viên Một,SE
            acd-imp-lec2@fpt.edu.vn,ILC02,Giảng viên Hai,IT
            """;

        var response = await pm.PostAsync(
            $"/api/v1/terms/{term.Id}/imports/lecturers", TriAssessApiFactory.CsvUpload(csv));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted, "api doc §1.10: endpoint chạy lâu là 202");

        var batch = await response.ReadAsync<JsonElement>();
        var batchId = batch.GetProperty("id").GetInt32();
        batch.GetProperty("importType").GetString().Should().Be(ImportTypes.LecturerList);
        batch.GetProperty("status").GetString().Should().Be(ImportBatchStatuses.Processing);

        await Factory.RunPendingJobsAsync();

        var polled = await (await pm.GetAsync($"/api/v1/import-batches/{batchId}"))
            .ReadAsync<JsonElement>();

        polled.GetProperty("status").GetString().Should().Be(ImportBatchStatuses.Completed);
        polled.GetProperty("totalRows").GetInt32().Should().Be(2);
        polled.GetProperty("succeededRows").GetInt32().Should().Be(2);
        polled.GetProperty("failedRows").GetInt32().Should().Be(0);
        polled.GetProperty("errors").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task Admin_cung_import_duoc_danh_sach_giang_vien()
    {
        var admin = await AdminAsync("implec");
        var term = await Factory.CreateTermAsync("ALC26");

        var csv = """
            email,lecturerCode,fullName
            acd-adm-imp-lec@fpt.edu.vn,ALC01,Giảng viên Admin nạp
            """;

        var response = await admin.PostAsync(
            $"/api/v1/terms/{term.Id}/imports/lecturers", TriAssessApiFactory.CsvUpload(csv));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted,
            "FR-ACD-06 cho cả ADM và PM — đây là ngoại lệ duy nhất của module");
    }

    [Fact]
    public async Task Admin_KHONG_import_duoc_danh_sach_nhom()
    {
        var admin = await AdminAsync("impteam");
        var term = await Factory.CreateTermAsync("ATM26");

        var csv = "projectCode,nameEn,studentEmail,studentCode,studentFullName,isLeader\n"
                  + "ATM26SE001,Project,sv@fpt.edu.vn,SE900001,SV,x\n";

        var response = await admin.PostAsync(
            $"/api/v1/terms/{term.Id}/imports/teams", TriAssessApiFactory.CsvUpload(csv));

        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE",
            "FR-ACD-02 chỉ cho PM");
    }

    [Fact]
    public async Task Import_nhom_bao_loi_THEO_DONG_va_dong_hop_le_van_vao()
    {
        var pm = await ProgramManagerAsync("improws");
        var term = await Factory.CreateTermAsync("IRW26");

        // Nhóm A thiếu leader → bỏ cả nhóm; nhóm B hợp lệ → vào được.
        var csv = """
            projectCode,nameEn,studentEmail,studentCode,studentFullName,isLeader
            IRW26SE001,Project A,acd-irw-a1@fpt.edu.vn,IRW00001,A Một,
            IRW26SE001,Project A,acd-irw-a2@fpt.edu.vn,IRW00002,A Hai,
            IRW26SE002,Project B,acd-irw-b1@fpt.edu.vn,IRW00003,B Một,x
            """;

        var accepted = await pm.PostAsync(
            $"/api/v1/terms/{term.Id}/imports/teams", TriAssessApiFactory.CsvUpload(csv));

        var batchId = (await accepted.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();
        await Factory.RunPendingJobsAsync();

        var batch = await (await pm.GetAsync($"/api/v1/import-batches/{batchId}"))
            .ReadAsync<JsonElement>();

        batch.GetProperty("status").GetString().Should().Be(ImportBatchStatuses.Completed,
            "Completed nghĩa là đã chạy hết file, không nghĩa là mọi dòng đều vào được");

        batch.GetProperty("totalRows").GetInt32().Should().Be(3);
        batch.GetProperty("succeededRows").GetInt32().Should().Be(1);
        batch.GetProperty("failedRows").GetInt32().Should().Be(2);

        var errors = batch.GetProperty("errors");
        errors.GetArrayLength().Should().Be(2);
        errors[0].GetProperty("code").GetString().Should().Be("TEAM_COMPOSITION_INVALID");
        errors[0].GetProperty("rowNumber").GetInt32().Should().Be(2);

        var teams = await (await pm.GetAsync($"/api/v1/terms/{term.Id}/teams")).ReadAsync<JsonElement>();
        teams.GetArrayLength().Should().Be(1);
        teams[0].GetProperty("projectCode").GetString().Should().Be("IRW26SE002");
    }

    [Fact]
    public async Task File_thieu_cot_bat_buoc_thi_batch_Failed_kem_ly_do()
    {
        var pm = await ProgramManagerAsync("impcols");
        var term = await Factory.CreateTermAsync("ICL26");

        var csv = "email,fullName\nacd-icl@fpt.edu.vn,Thiếu mã\n";

        var accepted = await pm.PostAsync(
            $"/api/v1/terms/{term.Id}/imports/lecturers", TriAssessApiFactory.CsvUpload(csv));

        var batchId = (await accepted.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();
        await Factory.RunPendingJobsAsync();

        var batch = await (await pm.GetAsync($"/api/v1/import-batches/{batchId}"))
            .ReadAsync<JsonElement>();

        batch.GetProperty("status").GetString().Should().Be(ImportBatchStatuses.Failed);

        var error = batch.GetProperty("errors")[0];
        error.GetProperty("rowNumber").GetInt32().Should().Be(0, "0 = lỗi của cả file");
        error.GetProperty("code").GetString().Should().Be("IMPORT_FILE_MISSING_COLUMNS");
        error.GetProperty("message").GetString().Should().Contain("lecturerCode");
    }

    [Fact]
    public async Task Request_import_co_form_nhung_khong_co_file_thi_400_IMPORT_FILE_REQUIRED()
    {
        var pm = await ProgramManagerAsync("nofile");
        var term = await Factory.CreateTermAsync("NFL26");

        // Form hợp lệ nhưng không có part nào tên `file` — đây là trường hợp client gửi sai, khác
        // với một body multipart rỗng (cái đó bị model binding từ chối trước, thành VALIDATION_FAILED).
        var form = new MultipartFormDataContent { { new StringContent("lecturers"), "kind" } };

        var response = await pm.PostAsync($"/api/v1/terms/{term.Id}/imports/lecturers", form);

        var problem = await response.ReadProblemAsync();
        problem.Status.Should().Be(400);
        problem.Code.Should().Be("IMPORT_FILE_REQUIRED");
    }

    [Fact]
    public async Task Loai_file_khong_ho_tro_thi_415_UNSUPPORTED_MEDIA_TYPE()
    {
        var pm = await ProgramManagerAsync("badfile");
        var term = await Factory.CreateTermAsync("BFL26");

        var response = await pm.PostAsync(
            $"/api/v1/terms/{term.Id}/imports/lecturers",
            TriAssessApiFactory.CsvUpload("email\n", "danh-sach.pdf"));

        var problem = await response.ReadProblemAsync();
        problem.Status.Should().Be(415);
        problem.Code.Should().Be("UNSUPPORTED_MEDIA_TYPE");
    }

    [Fact]
    public async Task Import_lai_cung_file_khong_sinh_ban_ghi_trung()
    {
        var pm = await ProgramManagerAsync("impidem");
        var term = await Factory.CreateTermAsync("IDM26");

        var csv = """
            email,lecturerCode,fullName,department
            acd-idm-lec@fpt.edu.vn,IDM01,Giảng viên,SE
            """;

        async Task<int> ImportAsync()
        {
            var accepted = await pm.PostAsync(
                $"/api/v1/terms/{term.Id}/imports/lecturers", TriAssessApiFactory.CsvUpload(csv));

            var batchId = (await accepted.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();
            await Factory.RunPendingJobsAsync();

            var batch = await (await pm.GetAsync($"/api/v1/import-batches/{batchId}"))
                .ReadAsync<JsonElement>();

            return batch.GetProperty("succeededRows").GetInt32();
        }

        (await ImportAsync()).Should().Be(1);
        (await ImportAsync()).Should().Be(1, "idempotent: nạp lại cùng file vẫn một dòng thành công");

        var admin = await AdminAsync("impidem-check");
        var (users, _) = await (await admin.GetAsync("/api/v1/users?q=acd-idm-lec"))
            .ReadPageAsync<JsonElement>();

        users.Should().ContainSingle("không được tạo tài khoản thứ hai cho cùng một người");
    }

    [Fact]
    public async Task Lich_su_import_cua_ky_lay_duoc_moi_nhat_truoc()
    {
        var pm = await ProgramManagerAsync("imphist");
        var term = await Factory.CreateTermAsync("IHS26");

        var csv = "email,lecturerCode,fullName\nacd-ihs-lec@fpt.edu.vn,IHS01,GV\n";

        await pm.PostAsync($"/api/v1/terms/{term.Id}/imports/lecturers", TriAssessApiFactory.CsvUpload(csv));

        var history = await (await pm.GetAsync($"/api/v1/terms/{term.Id}/imports")).ReadAsync<JsonElement>();

        history.GetArrayLength().Should().Be(1);
        history[0].GetProperty("fileName").GetString().Should().Be("danh-sach.csv");
    }

    [Fact]
    public async Task Sinh_vien_khong_tra_cuu_duoc_lan_import()
    {
        var student = await ClientFor("acd-imp-student@fpt.edu.vn", RoleNames.Ids.Student);

        var response = await student.GetAsync("/api/v1/import-batches/1");

        (await response.ReadProblemAsync()).Code.Should().Be("FORBIDDEN_ROLE");
    }
}
