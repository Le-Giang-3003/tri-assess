using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Evidence;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Module EVD qua HOST THẬT — <c>docs/api/evd.md</c> (FR-EVD-01…04, 06…08).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ nghiệm thu <c>NFR-05</c></b> cho module này: mỗi nhóm endpoint có cả một test
/// ĐƯỢC PHÉP và một test BỊ TỪ CHỐI. Phân quyền lớp 1 chạy ở middleware
/// (<c>[Authorize(Roles = …)]</c>), nên test gọi handler trực tiếp sẽ bỏ qua đúng phần cần kiểm.
/// </para>
/// <para>
/// Hai chủ sở hữu: danh mục tag là của <c>Admin</c>, mọi thứ của bộ minh chứng là của
/// <c>Student +leader(team)</c>. Đường đọc mở hơn nhưng thành viên hội đồng **chỉ thấy bộ đã niêm
/// phong** (BR-24) — nghiệm thu ở unit test vì nó cần điều khiển trạng thái niêm phong.
/// </para>
/// <para>
/// <c>FR-EVD-05</c> (niêm phong) không có endpoint; job bị TẮT trong host test (xem
/// <c>TriAssessApiFactory</c>) và được nghiệm thu ở <c>SubmissionSealingTests</c>.
/// </para>
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class EvdEndpointTests(ApiTestFixture fixture)
{
    private TriAssessApiFactory Factory => fixture.Factory;

    private async Task<HttpClient> ClientFor(string email, int roleId)
    {
        var user = await Factory.CreateUserAsync(email, roleId: roleId, acknowledgePrivacyNotice: true);
        return await Factory.CreateAuthenticatedClientAsync(user.Id);
    }

    private Task<HttpClient> AdminAsync(string suffix) =>
        ClientFor($"evd-adm-{suffix}@fpt.edu.vn", RoleNames.Ids.Admin);

    private Task<HttpClient> ProgramManagerAsync(string suffix) =>
        ClientFor($"evd-pm-{suffix}@fpt.edu.vn", RoleNames.Ids.ProgramManager);

    private async Task<(HttpClient Client, User User)> StudentAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"evd-stu-{suffix}@fpt.edu.vn", roleId: RoleNames.Ids.Student,
            acknowledgePrivacyNotice: true);

        await Factory.AddStudentProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    private async Task<(HttpClient Client, User User)> LecturerAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"evd-lec-{suffix}@fpt.edu.vn", roleId: RoleNames.Ids.Lecturer,
            acknowledgePrivacyNotice: true);

        await Factory.AddLecturerProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    /// <summary>Một nhóm có leader, một mốc ở <c>Submission</c>, và một bộ minh chứng <c>Draft</c>.</summary>
    private async Task<EvdScenario> ScenarioAsync(
        string suffix,
        string submissionStatus = SubmissionStatuses.Draft,
        DateTime? lockAt = null)
    {
        // Leader được tạo TRƯỚC khung: CreateFrameworkAsync cần ít nhất một tài khoản tồn tại để ghi
        // CreatedByUserId, và khi chạy riêng file test này thì chưa có tài khoản nào.
        var (leaderClient, leader) = await StudentAsync($"{suffix}-leader");

        var term = await Factory.CreateTermAsync($"E{suffix}");

        var framework = await Factory.CreateFrameworkAsync(
            MilestoneTypes.EligibilityCommittee, $"SE-EVD-{suffix}");

        var round = await Factory.CreateRoundAsync(
            term.Id,
            MilestoneTypes.EligibilityCommittee,
            frameworkId: framework.Id,
            status: RoundStatuses.Submission);

        var team = await Factory.CreateTeamAsync(term.Id, $"FA26EV{suffix}", leader.Id);

        var submission = await Factory.CreateSubmissionAsync(
            team.Id, round.Id, submissionStatus, lockAt);

        return new EvdScenario(round, team, leaderClient, leader, submission);
    }

    private sealed record EvdScenario(
        AssessmentRound Round,
        Team Team,
        HttpClient Leader,
        User LeaderUser,
        Submission Submission);

    // ── FR-EVD-02, 03 · PM không đọc tài liệu của nhóm (SCR-53) ──────────────────

    [Fact]
    public async Task Ba_duong_doc_tai_lieu_chan_PM_va_mo_cho_Admin_va_nhom()
    {
        var s = await ScenarioAsync("pm-read");
        var pm = await ProgramManagerAsync("doc-read");
        var admin = await AdminAsync("doc-read");

        var submission = $"/api/v1/rounds/{s.Round.Id}/teams/{s.Team.Id}/submission";
        var artifacts = $"/api/v1/submissions/{s.Submission.Id}/artifacts";

        foreach (var url in new[] { submission, artifacts, "/api/v1/artifacts/1/file" })
        {
            var response = await pm.GetAsync(url);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, url);
            (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
        }

        foreach (var url in new[] { submission, artifacts })
        {
            (await admin.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.OK, url);
            (await s.Leader.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.OK, url);
        }
    }

    // ── FR-EVD-06 · danh mục tag (Admin) ────────────────────────────────────────

    [Fact]
    public async Task Doc_danh_muc_tag_mo_cho_moi_nguoi_dang_nhap()
    {
        var (student, _) = await StudentAsync("tag-read");

        var response = await student.GetAsync("/api/v1/artifact-types");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var types = await response.ReadAsync<JsonElement>();

        types.GetArrayLength().Should().Be(ArtifactTypeCodes.Seed.Count);
    }

    [Fact]
    public async Task Admin_them_va_vo_hieu_hoa_duoc_tag()
    {
        var admin = await AdminAsync("tag-write");

        var created = await admin.PostAsJsonAsync(
            "/api/v1/artifact-types", new { code = "EvdT1", name = "Tag thử 1" });

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        created.Headers.Location.Should().NotBeNull();

        var patched = await admin.PatchAsJsonAsync(
            "/api/v1/artifact-types/EvdT1", new { isActive = false });

        patched.StatusCode.Should().Be(HttpStatusCode.OK);
        (await patched.ReadAsync<JsonElement>()).GetProperty("isActive").GetBoolean().Should().BeFalse();

        // Không có endpoint xoá — FR-EVD-06 là "chỉ vô hiệu hoá".
        (await admin.DeleteAsync("/api/v1/artifact-types/EvdT1"))
            .StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task Program_Manager_KHONG_them_duoc_tag()
    {
        // Danh mục tag là cấu hình vận hành (Admin); việc mốc nào BẮT BUỘC tag nào mới là của PM.
        var pm = await ProgramManagerAsync("tag-deny");

        var response = await pm.PostAsJsonAsync(
            "/api/v1/artifact-types", new { code = "EvdT9", name = "Không được" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Ma_tag_trung_tra_409_kem_ma_rieng()
    {
        var admin = await AdminAsync("tag-dup");

        var response = await admin.PostAsJsonAsync(
            "/api/v1/artifact-types", new { code = ArtifactTypeCodes.Report3, name = "Trùng" });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ArtifactTypeCodeTaken);
    }

    // ── FR-EVD-01…04 · đường đi đầy đủ của một bộ minh chứng ────────────────────

    [Fact]
    public async Task Duong_di_day_du___tai_len_doc_tai_xuong_finalize_va_huy_finalize()
    {
        var scenario = await ScenarioAsync("FL");
        await Factory.AddRequiredArtifactTypesAsync(
            scenario.Round.Id, ArtifactTypeCodes.Report3, ArtifactTypeCodes.Slide);

        // 1 · tải lên — version tự gán (BR-17).
        using var upload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.Report3, TriAssessApiFactory.PdfBytes(), changeNote: "Bản đầu");

        var uploaded = await scenario.Leader.PostAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission/artifacts",
            upload);

        uploaded.StatusCode.Should().Be(HttpStatusCode.Created);

        var artifact = await uploaded.ReadAsync<JsonElement>();

        artifact.GetProperty("version").GetInt32().Should().Be(1);
        artifact.GetProperty("hasFile").GetBoolean().Should().BeTrue();
        artifact.GetProperty("sha256").GetString().Should().HaveLength(64);

        var artifactId = artifact.GetProperty("id").GetInt32();
        var downloadName = artifact.GetProperty("downloadFileName").GetString();

        downloadName.Should().Be(
            $"{scenario.Team.ProjectCode}_{MilestoneTypes.EligibilityCommittee}_"
            + $"{ArtifactTypeCodes.Report3}_v1.pdf");

        // 2 · đọc bộ minh chứng — kèm tag bắt buộc còn thiếu.
        var submission = await (await scenario.Leader.GetAsync(
                $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission"))
            .ReadAsync<JsonElement>();

        submission.GetProperty("status").GetString().Should().Be(SubmissionStatuses.Draft);
        submission.GetProperty("canUpload").GetBoolean().Should().BeTrue();
        submission.GetProperty("requiredTags").GetArrayLength().Should().Be(2);
        submission.GetProperty("missingRequiredTags").GetArrayLength().Should().Be(1);

        var submissionId = submission.GetProperty("id").GetInt32();

        // 3 · tải xuống — tên do hệ thống sinh, SHA-256 đã kiểm lại (NFR-12).
        var download = await scenario.Leader.GetAsync($"/api/v1/artifacts/{artifactId}/file");

        download.StatusCode.Should().Be(HttpStatusCode.OK);
        download.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        download.Content.Headers.ContentDisposition!.FileName.Should().Contain("_v1.pdf");

        // 4 · finalize — thiếu tag bắt buộc KHÔNG chặn (FR-EVD-04 [v1.1]).
        var finalized = await scenario.Leader.PostAsync(
            $"/api/v1/submissions/{submissionId}/finalize", null);

        finalized.StatusCode.Should().Be(HttpStatusCode.OK);

        var finalizedBody = await finalized.ReadAsync<JsonElement>();

        finalizedBody.GetProperty("status").GetString().Should().Be(SubmissionStatuses.Finalized);
        finalizedBody.GetProperty("canUpload").GetBoolean().Should().BeFalse();
        finalizedBody.GetProperty("missingRequiredTags").GetArrayLength().Should().Be(1);

        // Commit CHƯA được lấy — nó chỉ được chụp lúc niêm phong (BR-18).
        finalizedBody.GetProperty("commitSha").ValueKind.Should().Be(JsonValueKind.Null);

        // 5 · huỷ finalize rồi tải thêm.
        var unfinalized = await scenario.Leader.PostAsync(
            $"/api/v1/submissions/{submissionId}/unfinalize", null);

        unfinalized.StatusCode.Should().Be(HttpStatusCode.OK);
        (await unfinalized.ReadAsync<JsonElement>()).GetProperty("status").GetString()
            .Should().Be(SubmissionStatuses.Draft);

        using var secondUpload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.Report3, TriAssessApiFactory.PdfBytes(4096));

        var second = await scenario.Leader.PostAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission/artifacts",
            secondUpload);

        (await second.ReadAsync<JsonElement>()).GetProperty("version").GetInt32().Should().Be(2);

        // 6 · liệt kê theo tag — phiên bản cao nhất trước.
        var artifacts = await (await scenario.Leader.GetAsync(
                $"/api/v1/submissions/{submissionId}/artifacts"
                + $"?artifactTypeCode={ArtifactTypeCodes.Report3}"))
            .ReadAsync<JsonElement>();

        artifacts.GetArrayLength().Should().Be(2);
        artifacts[0].GetProperty("version").GetInt32().Should().Be(2);
        artifacts[0].GetProperty("isLatestOfTag").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Tai_lieu_la_lien_ket_ngoai_khong_can_file()
    {
        var scenario = await ScenarioAsync("EX");

        using var upload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.DemoVideo, fileBytes: null,
            externalUrl: "https://drive.example.com/demo");

        var response = await scenario.Leader.PostAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission/artifacts",
            upload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var artifact = await response.ReadAsync<JsonElement>();

        artifact.GetProperty("hasFile").GetBoolean().Should().BeFalse();
        artifact.GetProperty("externalUrl").GetString().Should().Be("https://drive.example.com/demo");

        // Không có file thì không tải xuống được — mã lỗi riêng, không phải 404.
        var download = await scenario.Leader.GetAsync(
            $"/api/v1/artifacts/{artifact.GetProperty("id").GetInt32()}/file");

        download.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await download.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ArtifactHasNoFile);
    }

    [Fact]
    public async Task Khong_co_file_cung_khong_co_lien_ket_tra_400()
    {
        var scenario = await ScenarioAsync("NC");

        using var upload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.Report3, fileBytes: null);

        var response = await scenario.Leader.PostAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission/artifacts",
            upload);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ArtifactContentRequired);
    }

    [Fact]
    public async Task File_doi_ten_tra_415_voi_ma_rieng()
    {
        // NFR-07 · chữ ký file, không phải phần mở rộng. Mã KHÁC loại-file-không-hỗ-trợ.
        var scenario = await ScenarioAsync("SG");

        byte[] disguised = [0x4D, 0x5A, 0x90, 0x00, 0x03];

        using var upload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.Report3, disguised, "report.pdf");

        var response = await scenario.Leader.PostAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission/artifacts",
            upload);

        response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ArtifactSignatureMismatch);
    }

    [Fact]
    public async Task Loai_file_ngoai_danh_sach_tra_415()
    {
        var scenario = await ScenarioAsync("UM");

        using var upload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.Report3, TriAssessApiFactory.PdfBytes(), "virus.exe");

        var response = await scenario.Leader.PostAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission/artifacts",
            upload);

        response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.UnsupportedMediaType);
    }

    [Fact]
    public async Task Finalize_mot_bo_RONG_tra_400()
    {
        var scenario = await ScenarioAsync("EM");

        var response = await scenario.Leader.PostAsync(
            $"/api/v1/submissions/{scenario.Submission.Id}/finalize", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.SubmissionEmpty);
    }

    [Fact]
    public async Task Qua_LockAt_tra_423_kem_ma_rieng()
    {
        var scenario = await ScenarioAsync("LK", lockAt: DateTime.UtcNow.AddDays(-1));

        using var upload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.Report3, TriAssessApiFactory.PdfBytes());

        var response = await scenario.Leader.PostAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission/artifacts",
            upload);

        response.StatusCode.Should().Be(HttpStatusCode.Locked);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.SubmissionLockPassed);
    }

    [Fact]
    public async Task Bo_da_niem_phong_tra_423_kem_ma_rieng()
    {
        var scenario = await ScenarioAsync("SL", SubmissionStatuses.Sealed);

        using var upload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.Report3, TriAssessApiFactory.PdfBytes());

        var response = await scenario.Leader.PostAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission/artifacts",
            upload);

        response.StatusCode.Should().Be(HttpStatusCode.Locked);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.SubmissionSealed);
    }

    [Fact]
    public async Task Moc_chua_cong_bo_lich_thi_nhom_chua_co_bo_minh_chung()
    {
        var (leaderClient, leader) = await StudentAsync("nw-leader");

        var term = await Factory.CreateTermAsync("ENW");

        var framework = await Factory.CreateFrameworkAsync(
            MilestoneTypes.EligibilityCommittee, "SE-EVD-NW");

        var round = await Factory.CreateRoundAsync(
            term.Id, MilestoneTypes.EligibilityCommittee,
            frameworkId: framework.Id, status: RoundStatuses.Draft);
        var team = await Factory.CreateTeamAsync(term.Id, "FA26EVNW", leader.Id);

        using var upload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.Report3, TriAssessApiFactory.PdfBytes());

        var response = await leaderClient.PostAsync(
            $"/api/v1/rounds/{round.Id}/teams/{team.Id}/submission/artifacts", upload);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.SubmissionWindowNotOpen);
    }

    // ── NFR-05 · lớp 1 và lớp 2 ─────────────────────────────────────────────────

    [Fact]
    public async Task Giang_vien_KHONG_tai_len_duoc_minh_chung()
    {
        var scenario = await ScenarioAsync("RD");
        var (lecturer, _) = await LecturerAsync("rd");

        using var upload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.Report3, TriAssessApiFactory.PdfBytes());

        var response = await lecturer.PostAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission/artifacts",
            upload);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Thanh_vien_khong_phai_leader_bi_chan_boi_LOP_2()
    {
        // NFR-05 · đúng role Student (lớp 1 cho qua), sai phân công (lớp 2 chặn) → hai mã khác nhau.
        var scenario = await ScenarioAsync("L2");
        var (member, memberUser) = await StudentAsync("l2-member");

        await Factory.AddTeamMemberAsync(scenario.Team.Id, memberUser.Id);

        using var upload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.Report3, TriAssessApiFactory.PdfBytes());

        var response = await member.PostAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission/artifacts",
            upload);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Nguoi_ngoai_nhom_nhan_404_chu_khong_403()
    {
        var scenario = await ScenarioAsync("OU");
        var (outsider, _) = await StudentAsync("ou-outsider");

        using var upload = TriAssessApiFactory.ArtifactUpload(
            ArtifactTypeCodes.Report3, TriAssessApiFactory.PdfBytes());

        var response = await outsider.PostAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission/artifacts",
            upload);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.NotFound);
    }

    [Fact]
    public async Task Thanh_vien_nhom_DOC_duoc_bo_minh_chung()
    {
        var scenario = await ScenarioAsync("MR");
        var (member, memberUser) = await StudentAsync("mr-member");

        await Factory.AddTeamMemberAsync(scenario.Team.Id, memberUser.Id);

        var response = await member.GetAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GVHD_DOC_duoc_ban_nhap()
    {
        // BR-24 · nửa đầu: GVHD phải thấy bản nháp để hướng dẫn.
        var scenario = await ScenarioAsync("SV");
        var (supervisor, supervisorUser) = await LecturerAsync("sv");

        await Factory.AddTeamSupervisorAsync(scenario.Team.Id, supervisorUser.Id);

        var response = await supervisor.GetAsync(
            $"/api/v1/rounds/{scenario.Round.Id}/teams/{scenario.Team.Id}/submission");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.ReadAsync<JsonElement>()).GetProperty("status").GetString()
            .Should().Be(SubmissionStatuses.Draft);
    }

    // ── FR-EVD-07 · repository GitHub ───────────────────────────────────────────

    [Fact]
    public async Task Leader_dang_ky_duoc_repository_va_doc_lai_duoc()
    {
        var scenario = await ScenarioAsync("RP");

        var response = await scenario.Leader.PostAsJsonAsync(
            $"/api/v1/teams/{scenario.Team.Id}/repository",
            new { repository = "https://github.com/fa26se121/triassess-rp" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var repository = await response.ReadAsync<JsonElement>();

        repository.GetProperty("owner").GetString().Should().Be("fa26se121");
        repository.GetProperty("name").GetString().Should().Be("triassess-rp");
        repository.GetProperty("defaultBranch").GetString().Should().Be("main");
        repository.GetProperty("isActive").GetBoolean().Should().BeTrue();

        var read = await (await scenario.Leader.GetAsync(
                $"/api/v1/teams/{scenario.Team.Id}/repository"))
            .ReadAsync<JsonElement>();

        read.GetProperty("fullName").GetString().Should().Be("fa26se121/triassess-rp");
    }

    [Fact]
    public async Task Nhom_chua_khai_repository_tra_data_null_chu_khong_404()
    {
        var scenario = await ScenarioAsync("RN");

        var response = await scenario.Leader.GetAsync($"/api/v1/teams/{scenario.Team.Id}/repository");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        // Đọc thô chứ không qua ReadAsync: tiện ích đó khẳng định `data` khác null, còn ở đây
        // `data: null` CHÍNH LÀ thứ đang được nghiệm thu.
        var raw = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(raw);

        document.RootElement.GetProperty("success").GetBoolean().Should().BeTrue();
        document.RootElement.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Duong_dan_repository_khong_doc_duoc_tra_400()
    {
        var scenario = await ScenarioAsync("RB");

        var response = await scenario.Leader.PostAsJsonAsync(
            $"/api/v1/teams/{scenario.Team.Id}/repository",
            new { repository = "khong-co-dau-gach-cheo" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.RepositoryUrlInvalid);
    }

    [Fact]
    public async Task Giang_vien_KHONG_dang_ky_duoc_repository_cho_nhom()
    {
        var scenario = await ScenarioAsync("RF");
        var (lecturer, _) = await LecturerAsync("rf");

        var response = await lecturer.PostAsJsonAsync(
            $"/api/v1/teams/{scenario.Team.Id}/repository",
            new { repository = "fa26se121/triassess-rf" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Moi_endpoint_cua_EVD_doi_dang_nhap()
    {
        var anonymous = Factory.CreateClient();

        (await anonymous.GetAsync("/api/v1/artifact-types"))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        (await anonymous.GetAsync("/api/v1/rounds/1/teams/1/submission"))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        (await anonymous.GetAsync("/api/v1/artifacts/1/file"))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
