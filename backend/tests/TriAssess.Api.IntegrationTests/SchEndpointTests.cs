using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// Module SCH qua HOST THẬT — <c>docs/api/sch.md</c> (FR-SCH-01…13).
/// </summary>
/// <remarks>
/// <para>
/// <b>Đây là chỗ nghiệm thu <c>NFR-05</c></b> cho module này: mỗi nhóm endpoint có cả một test
/// ĐƯỢC PHÉP và một test BỊ TỪ CHỐI. Phân quyền lớp 1 chạy ở middleware
/// (<c>[Authorize(Roles = …)]</c>), nên test gọi handler trực tiếp sẽ bỏ qua đúng phần cần kiểm.
/// </para>
/// <para>
/// SCH có <b>ba chủ sở hữu khác nhau</b>, và các test ở đây giữ đúng ranh giới đó: khuôn slot là
/// của <c>Admin</c> (vận hành kỹ thuật), mọi thứ còn lại về xếp lịch là của <c>ProgramManager</c>,
/// còn lịch rảnh là của chính <c>Lecturer</c> / leader của nhóm (lớp 2).
/// </para>
/// </remarks>
[Collection(ApiTestCollection.Name)]
public sealed class SchEndpointTests(ApiTestFixture fixture)
{
    private TriAssessApiFactory Factory => fixture.Factory;

    private async Task<HttpClient> ClientFor(string email, int roleId)
    {
        var user = await Factory.CreateUserAsync(email, roleId: roleId, acknowledgePrivacyNotice: true);
        return await Factory.CreateAuthenticatedClientAsync(user.Id);
    }

    private Task<HttpClient> ProgramManagerAsync(string suffix) =>
        ClientFor($"sch-pm-{suffix}@fpt.edu.vn", RoleNames.Ids.ProgramManager);

    private Task<HttpClient> AdminAsync(string suffix) =>
        ClientFor($"sch-adm-{suffix}@fpt.edu.vn", RoleNames.Ids.Admin);

    private Task<HttpClient> StudentAsync(string suffix) =>
        ClientFor($"sch-stu-{suffix}@fpt.edu.vn", RoleNames.Ids.Student);

    /// <summary>Một giảng viên có HỒ SƠ giảng viên — cần cho mọi thứ liên quan tới hội đồng.</summary>
    private async Task<(HttpClient Client, User User)> LecturerAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"sch-lec-{suffix}@fpt.edu.vn", roleId: RoleNames.Ids.Lecturer, acknowledgePrivacyNotice: true);

        await Factory.AddLecturerProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    /// <summary>Một sinh viên có hồ sơ sinh viên.</summary>
    private async Task<(HttpClient Client, User User)> StudentWithProfileAsync(string suffix)
    {
        var user = await Factory.CreateUserAsync(
            $"sch-stu-{suffix}@fpt.edu.vn", roleId: RoleNames.Ids.Student, acknowledgePrivacyNotice: true);

        await Factory.AddStudentProfileAsync(user.Id);

        return (await Factory.CreateAuthenticatedClientAsync(user.Id), user);
    }

    /// <summary>Một mốc kèm kỳ và khung, ở trạng thái cho trước.</summary>
    private async Task<AssessmentRound> RoundAsync(
        string suffix,
        string status = RoundStatuses.SlotRegistration,
        DateTime? deadline = null)
    {
        var term = await Factory.CreateTermAsync($"S{suffix}");

        var framework = await Factory.CreateFrameworkAsync(
            MilestoneTypes.EligibilityCommittee, $"SE-SCH-{suffix}");

        return await Factory.CreateRoundAsync(
            term.Id,
            MilestoneTypes.EligibilityCommittee,
            frameworkId: framework.Id,
            status: status,

            // Hạn đăng ký slot phải tính TỪ HIỆN TẠI. Integration test chạy trên đồng hồ THẬT
            // (không có fake clock như unit test), nên một mốc tuyệt đối là một quả bom hẹn giờ:
            // hạn `2026-12-01` giữ ba test của FR-SCH-03/04 xanh tới hết 2026-11-30 rồi đỏ VĨNH VIỄN
            // từ 2026-12-01, với `SLOT_REGISTRATION_DEADLINE_PASSED` thay cho mã lỗi đang kiểm.
            slotRegistrationDeadline: deadline ?? DateTime.UtcNow.AddDays(30));
    }

    // ── FR-SCH-01 · khuôn slot (Admin) ───────────────────────────────────────────

    [Fact]
    public async Task Doc_khuon_slot_mo_cho_moi_nguoi_dang_nhap()
    {
        var student = await StudentAsync("tmpl-read");

        var response = await student.GetAsync("/api/v1/slot-templates");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var templates = await response.ReadAsync<JsonElement>();

        templates.GetArrayLength().Should().Be(5);
        templates[0].GetProperty("startTime").GetString().Should().Be("07:00");
    }

    [Fact]
    public async Task Admin_sua_duoc_khuon_slot()
    {
        var admin = await AdminAsync("tmpl-write");

        var response = await admin.PutAsJsonAsync("/api/v1/slot-templates", new
        {
            slots = SlotTemplateSeed.Slots.Select(s => new
            {
                slotNumber = s.SlotNumber,
                startTime = s.Start.ToString("HH\\:mm"),
                endTime = s.End.ToString("HH\\:mm"),
                isActive = true,
            }),
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Program_Manager_KHONG_sua_duoc_khuon_slot()
    {
        // Giờ làm việc của cơ sở là vận hành kỹ thuật, thuộc Admin (phiếu v1.1 §3.2c).
        var pm = await ProgramManagerAsync("tmpl-deny");

        var response = await pm.PutAsJsonAsync("/api/v1/slot-templates", new
        {
            slots = new[] { new { slotNumber = 1, startTime = "07:00", endTime = "09:15", isActive = true } },
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Khuon_slot_chong_gio_tra_ma_loi_rieng()
    {
        var admin = await AdminAsync("tmpl-overlap");

        var response = await admin.PutAsJsonAsync("/api/v1/slot-templates", new
        {
            slots = new[]
            {
                new { slotNumber = 1, startTime = "07:00", endTime = "09:15", isActive = true },
                new { slotNumber = 2, startTime = "09:00", endTime = "11:00", isActive = true },
            },
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.SlotTemplateOverlap);
    }

    // ── FR-SCH-02 · sinh slot (ProgramManager) ───────────────────────────────────

    [Fact]
    public async Task Program_Manager_sinh_duoc_slot_cho_mot_moc()
    {
        var pm = await ProgramManagerAsync("slots");
        var round = await RoundAsync("SL", RoundStatuses.Draft);

        var response = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/time-slots", new
        {
            reviewDates = new[] { "2026-11-10", "2026-11-11" },
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var slots = await response.ReadAsync<JsonElement>();

        slots.GetArrayLength().Should().Be(10);
    }

    [Fact]
    public async Task Sinh_vien_KHONG_sinh_duoc_slot()
    {
        var student = await StudentAsync("slots-deny");
        var round = await RoundAsync("SD", RoundStatuses.Draft);

        var response = await student.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/time-slots", new
        {
            reviewDates = new[] { "2026-11-10" },
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Sinh_slot_khi_moc_da_xep_lich_bi_tu_choi()
    {
        var pm = await ProgramManagerAsync("slots-locked");
        var round = await RoundAsync("SK", RoundStatuses.Scheduling);

        var response = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/time-slots", new
        {
            reviewDates = new[] { "2026-11-10" },
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.TimeSlotsLocked);
    }

    // ── FR-SCH-03 · lịch rảnh của giảng viên ─────────────────────────────────────

    [Fact]
    public async Task Giang_vien_khai_duoc_lich_ranh_cua_minh_khong_gioi_han_so_slot()
    {
        var round = await RoundAsync("AV");
        var slots = await Factory.CreateTimeSlotsAsync(round.Id);
        var (lecturer, _) = await LecturerAsync("av");

        var response = await lecturer.PutAsJsonAsync(
            $"/api/v1/rounds/{round.Id}/my-availability",
            new { timeSlotIds = slots.Select(s => s.Id) });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.ReadAsync<JsonElement>();

        result.GetProperty("selectedCount").GetInt32().Should().Be(slots.Count);
        result.GetProperty("isOpen").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Sinh_vien_KHONG_khai_duoc_lich_ranh_cua_giang_vien()
    {
        var round = await RoundAsync("AVD");
        var student = await StudentAsync("av-deny");

        var response = await student.PutAsJsonAsync(
            $"/api/v1/rounds/{round.Id}/my-availability", new { timeSlotIds = Array.Empty<int>() });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Khai_lich_ranh_khi_moc_khong_o_SlotRegistration_bi_tu_choi()
    {
        var round = await RoundAsync("AVC", RoundStatuses.Scheduling);
        var (lecturer, _) = await LecturerAsync("av-closed");

        var response = await lecturer.PutAsJsonAsync(
            $"/api/v1/rounds/{round.Id}/my-availability", new { timeSlotIds = Array.Empty<int>() });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.SlotRegistrationClosed);
    }

    // ── FR-SCH-04 · lịch rảnh của nhóm (lớp 2 của NFR-05) ────────────────────────

    [Fact]
    public async Task Leader_khai_duoc_DUNG_so_slot_ma_moc_yeu_cau()
    {
        var round = await RoundAsync("TA");
        var slots = await Factory.CreateTimeSlotsAsync(round.Id);

        var (leader, leaderUser) = await StudentWithProfileAsync("ta-leader");
        var team = await Factory.CreateTeamAsync(round.TermId, "FA26TA001", leaderUser.Id);

        var response = await leader.PutAsJsonAsync(
            $"/api/v1/rounds/{round.Id}/teams/{team.Id}/availability",
            new { timeSlotIds = slots.Take(round.RequiredTeamSlots).Select(s => s.Id) });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.ReadAsync<JsonElement>();

        result.GetProperty("selectedCount").GetInt32().Should().Be(round.RequiredTeamSlots);
        result.GetProperty("requiredSlotCount").GetInt32().Should().Be(round.RequiredTeamSlots);
    }

    [Fact]
    public async Task Leader_khai_thieu_slot_nhan_ma_loi_rieng_kem_so_can_thiet()
    {
        var round = await RoundAsync("TAI");
        var slots = await Factory.CreateTimeSlotsAsync(round.Id);

        var (leader, leaderUser) = await StudentWithProfileAsync("tai-leader");
        var team = await Factory.CreateTeamAsync(round.TermId, "FA26TAI01", leaderUser.Id);

        var response = await leader.PutAsJsonAsync(
            $"/api/v1/rounds/{round.Id}/teams/{team.Id}/availability",
            new { timeSlotIds = slots.Take(2).Select(s => s.Id) });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.TeamSlotCountInvalid);
    }

    [Fact]
    public async Task Thanh_vien_khong_phai_leader_bi_chan_boi_LOP_2_voi_ma_rieng()
    {
        // NFR-05 · đúng role Student (lớp 1 cho qua), sai phân công (lớp 2 chặn) → hai mã khác nhau.
        var round = await RoundAsync("TAM");
        var slots = await Factory.CreateTimeSlotsAsync(round.Id);

        var (_, leaderUser) = await StudentWithProfileAsync("tam-leader");
        var team = await Factory.CreateTeamAsync(round.TermId, "FA26TAM01", leaderUser.Id);

        var (member, memberUser) = await StudentWithProfileAsync("tam-member");
        await Factory.AddTeamMemberAsync(team.Id, memberUser.Id);

        var response = await member.PutAsJsonAsync(
            $"/api/v1/rounds/{round.Id}/teams/{team.Id}/availability",
            new { timeSlotIds = slots.Take(round.RequiredTeamSlots).Select(s => s.Id) });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenAssignment);
    }

    [Fact]
    public async Task Nguoi_ngoai_nhom_nhan_404_chu_khong_403()
    {
        var round = await RoundAsync("TAO");
        var slots = await Factory.CreateTimeSlotsAsync(round.Id);

        var (_, leaderUser) = await StudentWithProfileAsync("tao-leader");
        var team = await Factory.CreateTeamAsync(round.TermId, "FA26TAO01", leaderUser.Id);

        var (outsider, _) = await StudentWithProfileAsync("tao-outsider");

        var response = await outsider.PutAsJsonAsync(
            $"/api/v1/rounds/{round.Id}/teams/{team.Id}/availability",
            new { timeSlotIds = slots.Take(round.RequiredTeamSlots).Select(s => s.Id) });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.NotFound);
    }

    // ── FR-SCH-05, 06, 10, 11 · đường đi đầy đủ ──────────────────────────────────

    [Fact]
    public async Task Duong_di_day_du___chay_pha_1_ap_dung_cong_bo_va_xem_lich_cua_minh()
    {
        var pm = await ProgramManagerAsync("flow");
        var round = await RoundAsync("FL", RoundStatuses.Scheduling);
        var slots = await Factory.CreateTimeSlotsAsync(round.Id);

        // Ba giảng viên đủ cho ba phản biện của Council 1.1, tất cả rảnh mọi slot.
        var lecturerIds = new List<int>();

        for (var i = 0; i < 3; i++)
        {
            var (_, user) = await LecturerAsync($"flow{i}");
            lecturerIds.Add(user.Id);
            await Factory.AddLecturerAvailabilityAsync(user.Id, slots.Select(s => s.Id));
        }

        var (leaderClient, leaderUser) = await StudentWithProfileAsync("flow-leader");
        var team = await Factory.CreateTeamAsync(round.TermId, "FA26FL001", leaderUser.Id);
        await Factory.AddTeamAvailabilityAsync(team.Id, leaderUser.Id, slots.Select(s => s.Id));

        // 1 · chạy pha 1 — BẤT ĐỒNG BỘ, trả 202.
        var started = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/schedule-runs", new { });

        started.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var runId = (await started.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();

        await Factory.RunPendingJobsAsync();

        // 2 · poll tới khi xong.
        var run = await (await pm.GetAsync($"/api/v1/schedule-runs/{runId}")).ReadAsync<JsonElement>();

        run.GetProperty("status").GetString().Should().Be(ScheduleRunStatuses.Succeeded);
        run.GetProperty("unscheduledTeams").GetInt32().Should().Be(0);

        // 3 · áp dụng — KHÔNG chuyển trạng thái mốc (FR-SCH-06 [v1.1]).
        var applied = await (await pm.PostAsync($"/api/v1/schedule-runs/{runId}/apply", null))
            .ReadAsync<JsonElement>();

        applied.GetProperty("isApplied").GetBoolean().Should().BeTrue();

        var councils = await (await pm.GetAsync($"/api/v1/rounds/{round.Id}/councils"))
            .ReadAsync<JsonElement>();

        councils.GetArrayLength().Should().BeGreaterThan(0);

        // 4 · công bố — chuyển mốc sang Submission và thông báo mọi người.
        var published = await (await pm.PostAsync($"/api/v1/rounds/{round.Id}/schedule/publish", null))
            .ReadAsync<JsonElement>();

        published.GetProperty("roundStatus").GetString().Should().Be(RoundStatuses.Submission);
        published.GetProperty("notifiedLecturerCount").GetInt32().Should().Be(3);
        published.GetProperty("notifiedStudentCount").GetInt32().Should().Be(1);
        published.GetProperty("submissionsWithLockAt").GetInt32().Should().Be(1);

        // 5 · leader xem lịch của mình.
        var mySchedule = await (await leaderClient.GetAsync("/api/v1/me/schedule"))
            .ReadAsync<JsonElement>();

        mySchedule.GetArrayLength().Should().Be(1);
        mySchedule[0].GetProperty("role").GetString().Should().Be("TeamLeader");
        mySchedule[0].GetProperty("projectCode").GetString().Should().Be("FA26FL001");
        mySchedule[0].GetProperty("councilMembers").GetArrayLength().Should().Be(3);
    }

    [Fact]
    public async Task Sinh_vien_KHONG_chay_duoc_xep_lich()
    {
        var student = await StudentAsync("run-deny");
        var round = await RoundAsync("RD", RoundStatuses.Scheduling);

        var response = await student.PostAsJsonAsync(
            $"/api/v1/rounds/{round.Id}/schedule-runs", new { });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Chay_xep_lich_khi_moc_chua_o_Scheduling_tra_ma_rieng()
    {
        var pm = await ProgramManagerAsync("run-state");
        var round = await RoundAsync("RS", RoundStatuses.SlotRegistration);

        var response = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/schedule-runs", new { });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.RoundNotScheduling);
    }

    [Fact]
    public async Task Cong_bo_lich_khi_chua_co_lich_tra_blockers()
    {
        var pm = await ProgramManagerAsync("pub-empty");
        var round = await RoundAsync("PE", RoundStatuses.Scheduling);

        // Phải có một nhóm đang hoạt động: "mốc chưa có lịch" chỉ là thiếu sót khi có nhóm CẦN
        // lịch. Kỳ không có nhóm nào thì không có gì để xếp, nên cũng không có gì chặn.
        var (_, leaderUser) = await StudentWithProfileAsync("pe-leader");
        await Factory.CreateTeamAsync(round.TermId, "FA26PE001", leaderUser.Id);

        var response = await pm.PostAsync($"/api/v1/rounds/{round.Id}/schedule/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var problem = await response.ReadProblemAsync();

        problem.Code.Should().Be(ErrorCodes.ScheduleNotReadyToPublish);

        // FR-SCH-10 đòi LIỆT KÊ cái còn thiếu, không chỉ từ chối.
        var raw = await response.Content.ReadAsStringAsync();
        raw.Should().Contain("blockers");
    }

    [Fact]
    public async Task Sinh_vien_KHONG_cong_bo_duoc_lich()
    {
        var student = await StudentAsync("pub-deny");
        var round = await RoundAsync("PD", RoundStatuses.Scheduling);

        var response = await student.PostAsync($"/api/v1/rounds/{round.Id}/schedule/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    // ── FR-SCH-07 · lập hội đồng thủ công ────────────────────────────────────────

    [Fact]
    public async Task Lap_hoi_dong_thu_cong_tra_201_kem_header_Location()
    {
        var pm = await ProgramManagerAsync("manual");
        var round = await RoundAsync("MN", RoundStatuses.Scheduling);
        var slots = await Factory.CreateTimeSlotsAsync(round.Id);

        var lecturerIds = new List<int>();

        for (var i = 0; i < 3; i++)
        {
            var (_, user) = await LecturerAsync($"manual{i}");
            lecturerIds.Add(user.Id);
            await Factory.AddLecturerAvailabilityAsync(user.Id, slots.Select(s => s.Id));
        }

        var (_, leaderUser) = await StudentWithProfileAsync("manual-leader");
        var team = await Factory.CreateTeamAsync(round.TermId, "FA26MN001", leaderUser.Id);
        await Factory.AddTeamAvailabilityAsync(team.Id, leaderUser.Id, slots.Select(s => s.Id));

        var response = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/councils", new
        {
            code = "CMN-01",
            members = new[]
            {
                new { lecturerId = lecturerIds[0], councilRole = CouncilRoles.Reviewer },
                new { lecturerId = lecturerIds[1], councilRole = CouncilRoles.Reviewer },
                new { lecturerId = lecturerIds[2], councilRole = CouncilRoles.Reviewer },
            },
            assignments = new[]
            {
                new { timeSlotId = slots[0].Id, teamIds = new[] { team.Id } },
            },
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var council = await response.ReadAsync<JsonElement>();

        council.GetProperty("code").GetString().Should().Be("CMN-01");
        council.GetProperty("scheduleRunId").ValueKind.Should().Be(JsonValueKind.Null);
        council.GetProperty("members").GetArrayLength().Should().Be(3);
    }

    [Fact]
    public async Task Lap_hoi_dong_thieu_vai_tra_blockers_kem_ma_rang_buoc()
    {
        var pm = await ProgramManagerAsync("manual-h9");
        var round = await RoundAsync("MH", RoundStatuses.Scheduling);
        var (_, lecturer) = await LecturerAsync("manual-h9");

        var response = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/councils", new
        {
            members = new[] { new { lecturerId = lecturer.Id, councilRole = CouncilRoles.Reviewer } },
            assignments = Array.Empty<object>(),
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.ReadProblemAsync();

        problem.Code.Should().Be(ErrorCodes.ScheduleConstraintViolated);

        var raw = await response.Content.ReadAsStringAsync();
        raw.Should().Contain(HardConstraints.CouncilCompositionMatchesRound);
    }

    [Fact]
    public async Task Giang_vien_KHONG_lap_duoc_hoi_dong()
    {
        var round = await RoundAsync("MD", RoundStatuses.Scheduling);
        var (lecturer, lecturerUser) = await LecturerAsync("manual-deny");

        var response = await lecturer.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/councils", new
        {
            members = new[] { new { lecturerId = lecturerUser.Id, councilRole = CouncilRoles.Reviewer } },
            assignments = Array.Empty<object>(),
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    // ── FR-SCH-08 · phòng ────────────────────────────────────────────────────────

    [Fact]
    public async Task Program_Manager_them_va_vo_hieu_hoa_duoc_phong()
    {
        var pm = await ProgramManagerAsync("room");

        var created = await pm.PostAsJsonAsync("/api/v1/rooms", new { code = "BE-R01", building = "Beta" });

        created.StatusCode.Should().Be(HttpStatusCode.Created);

        var roomId = (await created.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();

        var patched = await pm.PatchAsJsonAsync($"/api/v1/rooms/{roomId}", new { isActive = false });

        patched.StatusCode.Should().Be(HttpStatusCode.OK);
        (await patched.ReadAsync<JsonElement>()).GetProperty("isActive").GetBoolean().Should().BeFalse();

        // Không có endpoint xoá — FR-SCH-08 là "vô hiệu hoá, không xoá".
        var deleted = await pm.DeleteAsync($"/api/v1/rooms/{roomId}");

        deleted.StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task Sinh_vien_KHONG_them_duoc_phong()
    {
        var student = await StudentAsync("room-deny");

        var response = await student.PostAsJsonAsync(
            "/api/v1/rooms", new { code = "BE-R99", building = "Beta" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ForbiddenRole);
    }

    [Fact]
    public async Task Ma_phong_trung_tra_409_kem_ma_rieng()
    {
        var pm = await ProgramManagerAsync("room-dup");

        await pm.PostAsJsonAsync("/api/v1/rooms", new { code = "BE-DUP", building = "Beta" });

        var response = await pm.PostAsJsonAsync("/api/v1/rooms", new { code = "BE-DUP", building = "Alpha" });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.RoomCodeTaken);
    }

    // ── FR-SCH-09 · gán phòng pha 2 ──────────────────────────────────────────────

    [Fact]
    public async Task Chay_pha_2_khi_pha_1_chua_ap_dung_tra_ma_rieng()
    {
        var pm = await ProgramManagerAsync("phase2");
        var round = await RoundAsync("P2", RoundStatuses.Scheduling);

        var response = await pm.PostAsJsonAsync(
            $"/api/v1/rounds/{round.Id}/room-assignment-runs", new { });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.SchedulePhase1NotApplied);
    }

    [Fact]
    public async Task Ap_dung_mot_lan_chay_chua_thanh_cong_tra_409_kem_trang_thai_hien_tai()
    {
        // Cũng là test hồi quy cho một cái bẫy đã gặp: field phụ của envelope lỗi KHÔNG được trùng
        // tên field chuẩn của RFC 9457 (`status`, `code`, `title`…) — nếu trùng, ApiProblemFactory
        // ném InvalidOperationException và người gọi nhận 500 thay vì 409.
        var pm = await ProgramManagerAsync("apply-running");
        var round = await RoundAsync("AR", RoundStatuses.Scheduling);

        var started = await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/schedule-runs", new { });
        var runId = (await started.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();

        // CHƯA chạy việc nền, nên lần chạy còn ở Running.
        var response = await pm.PostAsync($"/api/v1/schedule-runs/{runId}/apply", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.ScheduleRunNotSucceeded);

        var raw = await response.Content.ReadAsStringAsync();
        raw.Should().Contain("currentStatus");

        await Factory.RunPendingJobsAsync();
    }

    [Fact]
    public async Task Gan_mot_phong_da_bi_vo_hieu_hoa_tra_400_kem_ma_phong()
    {
        var pm = await ProgramManagerAsync("room-inactive");
        var round = await RoundAsync("RI", RoundStatuses.Scheduling);
        var slots = await Factory.CreateTimeSlotsAsync(round.Id);

        var lecturerIds = new List<int>();

        for (var i = 0; i < 3; i++)
        {
            var (_, user) = await LecturerAsync($"ri{i}");
            lecturerIds.Add(user.Id);
            await Factory.AddLecturerAvailabilityAsync(user.Id, slots.Select(s => s.Id));
        }

        var (_, leaderUser) = await StudentWithProfileAsync("ri-leader");
        var team = await Factory.CreateTeamAsync(round.TermId, "FA26RI001", leaderUser.Id);
        await Factory.AddTeamAvailabilityAsync(team.Id, leaderUser.Id, slots.Select(s => s.Id));

        var council = await (await pm.PostAsJsonAsync($"/api/v1/rounds/{round.Id}/councils", new
        {
            code = "CRI-01",
            members = new[]
            {
                new { lecturerId = lecturerIds[0], councilRole = CouncilRoles.Reviewer },
                new { lecturerId = lecturerIds[1], councilRole = CouncilRoles.Reviewer },
                new { lecturerId = lecturerIds[2], councilRole = CouncilRoles.Reviewer },
            },
            assignments = new[] { new { timeSlotId = slots[0].Id, teamIds = new[] { team.Id } } },
        })).ReadAsync<JsonElement>();

        var councilSlotId = council.GetProperty("slots")[0].GetProperty("id").GetInt32();

        var room = await Factory.CreateRoomAsync("BE-RI99", "Beta");
        await pm.PatchAsJsonAsync($"/api/v1/rooms/{room.Id}", new { isActive = false });

        var response = await pm.PutAsJsonAsync(
            $"/api/v1/council-slots/{councilSlotId}/room", new { roomId = room.Id });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.RoomInactive);

        var raw = await response.Content.ReadAsStringAsync();
        raw.Should().Contain("roomCode");
    }

    [Fact]
    public async Task Gan_phong_cho_mot_council_slot_khong_ton_tai_tra_404()
    {
        var pm = await ProgramManagerAsync("room-404");
        var room = await Factory.CreateRoomAsync("BE-R404", "Beta");

        var response = await pm.PutAsJsonAsync(
            "/api/v1/council-slots/999999/room", new { roomId = room.Id });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemAsync()).Code.Should().Be(ErrorCodes.NotFound);
    }

    // ── FR-SCH-11 · lịch của mình ────────────────────────────────────────────────

    [Fact]
    public async Task Nguoi_chua_co_lich_nhan_danh_sach_rong_chu_khong_phai_loi()
    {
        var (lecturer, _) = await LecturerAsync("sched-empty");

        var response = await lecturer.GetAsync("/api/v1/me/schedule");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.ReadAsync<JsonElement>()).GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task Lich_cua_minh_doi_dang_nhap()
    {
        var anonymous = Factory.CreateClient();

        var response = await anonymous.GetAsync("/api/v1/me/schedule");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
