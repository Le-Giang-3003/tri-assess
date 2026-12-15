using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Common;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.UnitTests.Academic;

/// <summary>
/// FR-ACD-06 · Import danh sách giảng viên, và FR-ACD-02 · Import danh sách nhóm.
/// </summary>
/// <remarks>
/// <para>
/// Ba tiêu chí chấp nhận được kiểm ở đây, và cả ba đều là thứ hay bị làm sai: <b>idempotent</b>
/// (nạp lại cùng một file không sinh bản ghi trùng), <b>báo lỗi theo dòng và dòng hợp lệ vẫn được
/// import</b>, và <b>import lại cập nhật hồ sơ nhưng KHÔNG BAO GIỜ đổi email hay mã</b>.
/// </para>
/// <para>
/// Test dựng dữ liệu dòng trực tiếp qua <see cref="SpreadsheetTable"/> thay vì sinh file Excel:
/// việc đọc <c>.xlsx</c> thuộc <c>SpreadsheetReader</c> ở Infrastructure, còn ở đây là nghiệp vụ
/// nhập liệu.
/// </para>
/// </remarks>
public sealed class ImportTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeClock _clock = FakeClock.At(2026, 10, 23, 9);

    private LecturerListImporter LecturerImporter() => new(_db.Context, _clock);
    private TeamListImporter TeamImporter() => new(_db.Context, _clock, TestOptions.Academic());

    /// <summary>Dựng một bảng tính từ tên cột và các dòng giá trị.</summary>
    private static SpreadsheetTable Table(
        IReadOnlyList<string> headers,
        params IReadOnlyList<string?>[] rows)
    {
        var normalized = headers.Select(SpreadsheetColumns.Normalize).ToList();

        var dataRows = rows.Select((row, index) => new SpreadsheetRow(
                // +2: dòng 1 là tiêu đề, nên dòng dữ liệu đầu tiên là dòng 2 trong Excel.
                index + 2,
                normalized
                    .Select((header, column) => (header, value: column < row.Count ? row[column] : null))
                    .Where(cell => cell.value is not null)
                    .ToDictionary(cell => cell.header, cell => cell.value!)))
            .ToList();

        return new SpreadsheetTable(normalized, dataRows);
    }

    // ── FR-ACD-06 · Danh sách giảng viên ────────────────────────────────────────

    private static readonly string[] LecturerHeaders =
        ["email", "lecturerCode", "fullName", "department"];

    [Fact]
    public async Task Import_giang_vien_tao_tai_khoan_ho_so_va_account_role_Lecturer()
    {
        var table = Table(LecturerHeaders,
            ["an@fpt.edu.vn", "LEC01", "Nguyễn Văn An", "SE"],
            ["binh@fpt.edu.vn", "LEC02", "Trần Thị Bình", "IT"]);

        var outcome = await LecturerImporter().ImportAsync(table, default);

        outcome.TotalRows.Should().Be(2);
        outcome.SucceededRows.Should().Be(2);
        outcome.Errors.Should().BeEmpty();

        var lecturers = await _db.Context.Lecturers.Include(l => l.User).ToListAsync();
        lecturers.Should().HaveCount(2);

        var an = lecturers.Single(l => l.LecturerCode == "LEC01");
        an.User.Email.Should().Be("an@fpt.edu.vn");
        an.User.FullName.Should().Be("Nguyễn Văn An");
        an.Department.Should().Be("SE");
        an.User.IsActive.Should().BeTrue();

        var roles = await _db.Context.UserRoles
            .Where(ur => ur.UserId == an.UserId)
            .Select(ur => ur.RoleId)
            .ToListAsync();

        roles.Should().Equal([RoleNames.Ids.Lecturer], "BR-01: Lecturer là account role");
    }

    [Fact]
    public async Task Import_lai_cung_file_la_IDEMPOTENT()
    {
        var table = Table(LecturerHeaders, ["an@fpt.edu.vn", "LEC01", "Nguyễn Văn An", "SE"]);

        await LecturerImporter().ImportAsync(table, default);
        var second = await LecturerImporter().ImportAsync(table, default);

        second.SucceededRows.Should().Be(1);
        second.Errors.Should().BeEmpty();

        (await _db.Context.Users.CountAsync()).Should().Be(1);
        (await _db.Context.Lecturers.CountAsync()).Should().Be(1);
        (await _db.Context.UserRoles.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Import_lai_CAP_NHAT_ho_ten_va_bo_mon()
    {
        await LecturerImporter().ImportAsync(
            Table(LecturerHeaders, ["an@fpt.edu.vn", "LEC01", "Nguyễn Văn An", "SE"]), default);

        await LecturerImporter().ImportAsync(
            Table(LecturerHeaders, ["an@fpt.edu.vn", "LEC01", "Nguyễn Văn An (TS)", "IT"]), default);

        var lecturer = await _db.Context.Lecturers.Include(l => l.User).SingleAsync();

        lecturer.User.FullName.Should().Be("Nguyễn Văn An (TS)",
            "FR-ACD-06 [v1.1]: import là nguồn duy nhất của dữ liệu hồ sơ");

        lecturer.Department.Should().Be("IT");
    }

    [Fact]
    public async Task Import_KHONG_BAO_GIO_doi_ma_giang_vien_cua_mot_email_da_co()
    {
        await LecturerImporter().ImportAsync(
            Table(LecturerHeaders, ["an@fpt.edu.vn", "LEC01", "Nguyễn Văn An", "SE"]), default);

        var outcome = await LecturerImporter().ImportAsync(
            Table(LecturerHeaders, ["an@fpt.edu.vn", "LEC99", "Nguyễn Văn An", "SE"]), default);

        outcome.SucceededRows.Should().Be(0);
        outcome.Errors.Should().ContainSingle()
            .Which.Code.Should().Be(ImportRowErrorCodes.IdentityMismatch);

        (await _db.Context.Lecturers.SingleAsync()).LecturerCode.Should().Be("LEC01");
    }

    [Fact]
    public async Task Import_KHONG_BAO_GIO_doi_email_cua_mot_ma_giang_vien_da_co()
    {
        await LecturerImporter().ImportAsync(
            Table(LecturerHeaders, ["an@fpt.edu.vn", "LEC01", "Nguyễn Văn An", "SE"]), default);

        var outcome = await LecturerImporter().ImportAsync(
            Table(LecturerHeaders, ["an.moi@fpt.edu.vn", "LEC01", "Nguyễn Văn An", "SE"]), default);

        outcome.Errors.Should().ContainSingle()
            .Which.Code.Should().Be(ImportRowErrorCodes.IdentityMismatch);

        (await _db.Context.Users.SingleAsync()).Email.Should().Be("an@fpt.edu.vn");
    }

    [Fact]
    public async Task Giang_vien_thieu_trong_file_thi_KHONG_bi_tu_dong_vo_hieu_hoa()
    {
        await LecturerImporter().ImportAsync(
            Table(LecturerHeaders,
                ["an@fpt.edu.vn", "LEC01", "An", "SE"],
                ["binh@fpt.edu.vn", "LEC02", "Bình", "SE"]),
            default);

        // File lần hai chỉ có một người.
        await LecturerImporter().ImportAsync(
            Table(LecturerHeaders, ["an@fpt.edu.vn", "LEC01", "An", "SE"]), default);

        var binh = await _db.Context.Lecturers
            .Include(l => l.User)
            .SingleAsync(l => l.LecturerCode == "LEC02");

        binh.User.IsActive.Should().BeTrue(
            "FR-ACD-06: giảng viên thiếu thì BÁO, không tự vô hiệu hoá — "
            + "vô hiệu hoá tự động sẽ đánh sập tài khoản của người đang chấm");
    }

    [Fact]
    public async Task Dong_thieu_o_bat_buoc_bi_bao_rieng_dong_hop_le_van_vao()
    {
        var table = Table(LecturerHeaders,
            ["an@fpt.edu.vn", "LEC01", "An", "SE"],
            [null, "LEC02", "Bình", "SE"],
            ["chi@fpt.edu.vn", "LEC03", "Chi", "SE"]);

        var outcome = await LecturerImporter().ImportAsync(table, default);

        outcome.TotalRows.Should().Be(3);
        outcome.SucceededRows.Should().Be(2, "dòng hợp lệ vẫn được import");
        outcome.FailedRows.Should().Be(1);

        var error = outcome.Errors.Should().ContainSingle().Subject;
        error.RowNumber.Should().Be(3, "số dòng đúng như người dùng thấy trong Excel");
        error.Code.Should().Be(ImportRowErrorCodes.MissingValue);
        error.Message.Should().Contain("email");

        (await _db.Context.Lecturers.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Email_sai_hinh_dang_bi_bao_theo_dong()
    {
        var outcome = await LecturerImporter().ImportAsync(
            Table(LecturerHeaders, ["khong-phai-email", "LEC01", "An", "SE"]), default);

        outcome.SucceededRows.Should().Be(0);
        outcome.Errors.Should().ContainSingle()
            .Which.Code.Should().Be(ImportRowErrorCodes.InvalidValue);
    }

    [Fact]
    public async Task Hai_dong_trung_khoa_nghiep_vu_trong_CUNG_FILE_bi_bao_ro()
    {
        var table = Table(LecturerHeaders,
            ["an@fpt.edu.vn", "LEC01", "An", "SE"],
            ["an@fpt.edu.vn", "LEC02", "An (trùng)", "SE"]);

        var outcome = await LecturerImporter().ImportAsync(table, default);

        outcome.SucceededRows.Should().Be(1);

        var error = outcome.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be(ImportRowErrorCodes.DuplicateInFile);
        error.Message.Should().Contain("dòng 2", "phải chỉ ra dòng nào đã dùng giá trị đó trước");
    }

    [Fact]
    public async Task Thieu_cot_bat_buoc_la_loi_cua_CA_FILE_chu_khong_cua_tung_dong()
    {
        var table = Table(["email", "fullName"], ["an@fpt.edu.vn", "An"]);

        var act = () => LecturerImporter().ImportAsync(table, default);

        var error = await act.Should().ThrowAsync<BadRequestException>();
        error.Which.Code.Should().Be(ErrorCodes.ImportFileMissingColumns);
        error.Which.Detail.Should().Contain("lecturerCode");
    }

    [Fact]
    public async Task Ten_cot_khong_phan_biet_hoa_thuong_khoang_trang_hay_gach_duoi()
    {
        var table = Table(
            ["E-Mail", "Lecturer Code", "Full_Name", "DEPARTMENT"],
            ["an@fpt.edu.vn", "LEC01", "An", "SE"]);

        // "E-Mail" chuẩn hoá thành "email", "Lecturer Code" thành "lecturercode"...
        var outcome = await LecturerImporter().ImportAsync(table, default);

        outcome.SucceededRows.Should().Be(1,
            "người dùng là PM với file Excel của phòng đào tạo, không phải một hệ thống gọi API");
    }

    [Fact]
    public async Task Tai_khoan_da_co_nhung_chua_co_ho_so_giang_vien_thi_them_ho_so_khong_tao_tai_khoan_moi()
    {
        var existing = _db.AddUser("admin@fpt.edu.vn", "Quản trị viên", roleId: RoleNames.Ids.Admin);

        var outcome = await LecturerImporter().ImportAsync(
            Table(LecturerHeaders, ["admin@fpt.edu.vn", "LEC01", "Quản trị viên", "SE"]), default);

        outcome.SucceededRows.Should().Be(1);
        (await _db.Context.Users.CountAsync()).Should().Be(1);

        var lecturer = await _db.Context.Lecturers.SingleAsync();
        lecturer.UserId.Should().Be(existing.Id);

        var roles = await _db.Context.UserRoles
            .Where(ur => ur.UserId == existing.Id)
            .Select(ur => ur.RoleId)
            .ToListAsync();

        roles.Should().BeEquivalentTo([RoleNames.Ids.Admin, RoleNames.Ids.Lecturer],
            "một người giữ được nhiều role (BR-01)");
    }

    // ── FR-ACD-02 · Danh sách nhóm ──────────────────────────────────────────────

    private static readonly string[] TeamHeaders =
    [
        "projectCode", "nameEn", "nameVi", "studentEmail", "studentCode", "studentFullName",
        "major", "cohort", "isLeader", "supervisorEmail", "secondSupervisorEmail",
    ];

    private Lecturer SeedSupervisor(string email = "gv@fpt.edu.vn", string code = "LEC01") =>
        _db.AddLecturer(email, code);

    /// <summary>
    /// Id của một bản ghi <c>ImportBatches</c> THẬT. Không dùng số cứng được: <c>Teams.ImportBatchId</c>
    /// là khoá ngoại, và SQLite của test ép nó đúng như SQL Server.
    /// </summary>
    private int BatchId(int? termId = null) => _db.AddImportBatch(termId: termId).Id;

    [Fact]
    public async Task Import_nhom_tao_nhom_sinh_vien_leader_va_GVHD()
    {
        var term = _db.AddTerm();
        var supervisor = SeedSupervisor();

        var table = Table(TeamHeaders,
            ["FA26SE121", "TriAssess", "Đánh giá đồ án", "sv1@fpt.edu.vn", "SE000001", "SV Một",
                "SE", "K18", "x", supervisor.User.Email, null],
            ["FA26SE121", "TriAssess", "Đánh giá đồ án", "sv2@fpt.edu.vn", "SE000002", "SV Hai",
                "SE", "K18", null, null, null]);

        var outcome = await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), table, default);

        outcome.SucceededRows.Should().Be(2);
        outcome.Errors.Should().BeEmpty();

        var team = await _db.Context.Teams
            .Include(t => t.Members).ThenInclude(m => m.Student).ThenInclude(s => s.User)
            .Include(t => t.Supervisors)
            .SingleAsync();

        team.ProjectCode.Should().Be("FA26SE121");
        team.NameEn.Should().Be("TriAssess");
        team.NameVi.Should().Be("Đánh giá đồ án");
        team.Members.Should().HaveCount(2);
        team.Members.Count(m => m.IsLeader).Should().Be(1, "BR-05");
        team.Members.Single(m => m.IsLeader).Student.StudentCode.Should().Be("SE000001");
        team.Supervisors.Should().ContainSingle().Which.IsPrimary.Should().BeTrue();

        var studentRoles = await _db.Context.UserRoles
            .Where(ur => ur.RoleId == RoleNames.Ids.Student)
            .CountAsync();

        studentRoles.Should().Be(2, "BR-06: tài khoản sinh viên cũng chỉ sinh ra từ import");
    }

    [Fact]
    public async Task Co_isLeader_doc_duoc_nhieu_cach_viet()
    {
        var term = _db.AddTerm();

        foreach (var (flag, index) in new[] { "true", "1", "YES", "x", "Có" }.Select((f, i) => (f, i)))
        {
            var table = Table(TeamHeaders,
                [$"FA26SE{index:D3}", "Project", null, $"sv{index}@fpt.edu.vn", $"SE{index:D6}",
                    "SV", null, null, flag, null, null]);

            var outcome = await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), table, default);

            outcome.Errors.Should().BeEmpty($"\"{flag}\" phải đọc được thành leader");
            outcome.SucceededRows.Should().Be(1);
        }
    }

    [Fact]
    public async Task Co_isLeader_khong_doc_duoc_thi_bao_loi_theo_dong()
    {
        var term = _db.AddTerm();

        var table = Table(TeamHeaders,
            ["FA26SE001", "Project", null, "sv1@fpt.edu.vn", "SE000001", "SV", null, null,
                "có lẽ", null, null]);

        var outcome = await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), table, default);

        outcome.SucceededRows.Should().Be(0);
        outcome.Errors.Should().ContainSingle()
            .Which.Code.Should().Be(ImportRowErrorCodes.InvalidValue);
    }

    [Fact]
    public async Task Nhom_khong_co_leader_thi_bo_CA_NHOM_va_bao_tren_tung_dong()
    {
        var term = _db.AddTerm();

        var table = Table(TeamHeaders,
            ["FA26SE001", "Project A", null, "a1@fpt.edu.vn", "SE000001", "A1", null, null, null, null, null],
            ["FA26SE001", "Project A", null, "a2@fpt.edu.vn", "SE000002", "A2", null, null, null, null, null],
            ["FA26SE002", "Project B", null, "b1@fpt.edu.vn", "SE000003", "B1", null, null, "x", null, null]);

        var outcome = await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), table, default);

        outcome.SucceededRows.Should().Be(1, "nhóm B hợp lệ vẫn được import");
        outcome.Errors.Should().HaveCount(2, "mỗi dòng của nhóm A nhận cùng một lý do");
        outcome.Errors.Should().OnlyContain(
            e => e.Code == ImportRowErrorCodes.TeamCompositionInvalid);
        outcome.Errors.Select(e => e.RowNumber).Should().BeEquivalentTo([2, 3]);

        var teams = await _db.Context.Teams.ToListAsync();
        teams.Should().ContainSingle().Which.ProjectCode.Should().Be("FA26SE002",
            "nhóm không có leader là nhóm không ai ghi được gì (BR-05) — thà không tạo nó");
    }

    [Fact]
    public async Task Nhom_co_hai_leader_thi_bo_ca_nhom()
    {
        var term = _db.AddTerm();

        var table = Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE000001", "A", null, null, "x", null, null],
            ["FA26SE001", "Project", null, "b@fpt.edu.vn", "SE000002", "B", null, null, "x", null, null]);

        var outcome = await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), table, default);

        outcome.SucceededRows.Should().Be(0);
        outcome.Errors.Should().HaveCount(2);
        outcome.Errors[0].Message.Should().Contain("2 dòng đánh dấu leader");
        (await _db.Context.Teams.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task GVHD_chua_duoc_import_thi_bo_ca_nhom_va_noi_ro_phai_chay_FR_ACD_06_truoc()
    {
        var term = _db.AddTerm();

        var table = Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE000001", "A", null, null, "x",
                "chua-import@fpt.edu.vn", null]);

        var outcome = await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), table, default);

        outcome.SucceededRows.Should().Be(0);

        var error = outcome.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be(ImportRowErrorCodes.LecturerNotImported);
        error.Message.Should().Contain("FR-ACD-06");

        (await _db.Context.Lecturers.CountAsync()).Should().Be(0,
            "file nhóm KHÔNG tạo tài khoản giảng viên — một ô gõ sai sẽ sinh giảng viên ảo");
    }

    [Fact]
    public async Task Nhom_khai_qua_hai_GVHD_thi_bi_bo()
    {
        var term = _db.AddTerm();
        var first = SeedSupervisor("gv1@fpt.edu.vn", "LEC01");
        var second = SeedSupervisor("gv2@fpt.edu.vn", "LEC02");
        var third = SeedSupervisor("gv3@fpt.edu.vn", "LEC03");

        var table = Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE000001", "A", null, null, "x",
                first.User.Email, second.User.Email],
            ["FA26SE001", "Project", null, "b@fpt.edu.vn", "SE000002", "B", null, null, null,
                third.User.Email, null]);

        var outcome = await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), table, default);

        outcome.SucceededRows.Should().Be(0);
        outcome.Errors.Should().OnlyContain(
            e => e.Code == ImportRowErrorCodes.TeamCompositionInvalid);
        outcome.Errors[0].Message.Should().Contain("BR-13");
    }

    [Fact]
    public async Task GVHD_dau_tien_trong_file_la_GVHD_chinh()
    {
        var term = _db.AddTerm();
        var first = SeedSupervisor("gv1@fpt.edu.vn", "LEC01");
        var second = SeedSupervisor("gv2@fpt.edu.vn", "LEC02");

        var table = Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE000001", "A", null, null, "x",
                first.User.Email, second.User.Email]);

        await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), table, default);

        var supervisors = await _db.Context.TeamSupervisors.ToListAsync();

        supervisors.Should().HaveCount(2);
        supervisors.Single(s => s.LecturerId == first.UserId).IsPrimary.Should().BeTrue();
        supervisors.Single(s => s.LecturerId == second.UserId).IsPrimary.Should().BeFalse();
    }

    [Fact]
    public async Task Import_nhom_lai_la_IDEMPOTENT_va_CAP_NHAT_ho_so_sinh_vien()
    {
        var term = _db.AddTerm();
        var supervisor = SeedSupervisor();

        var first = Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE000001", "Tên cũ", "SE", "K17", "x",
                supervisor.User.Email, null]);

        await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), first, default);

        var second = Table(TeamHeaders,
            ["FA26SE001", "Project đổi tên", null, "a@fpt.edu.vn", "SE000001", "Tên mới", "IT", "K18", "x",
                supervisor.User.Email, null]);

        var outcome = await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), second, default);

        outcome.SucceededRows.Should().Be(1);
        outcome.Errors.Should().BeEmpty();

        (await _db.Context.Teams.CountAsync()).Should().Be(1);
        (await _db.Context.Users.CountAsync(u => u.Email == "a@fpt.edu.vn")).Should().Be(1);

        var student = await _db.Context.Students.Include(s => s.User).SingleAsync();
        student.User.FullName.Should().Be("Tên mới");
        student.Major.Should().Be("IT");
        student.Cohort.Should().Be("K18");
        student.StudentCode.Should().Be("SE000001", "mã sinh viên không bao giờ đổi");

        var team = await _db.Context.Teams.SingleAsync();
        team.NameEn.Should().Be("Project đổi tên");
    }

    [Fact]
    public async Task Import_lai_KHONG_doi_ma_sinh_vien_cua_mot_email_da_co()
    {
        var term = _db.AddTerm();

        await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE000001", "A", null, null, "x", null, null]),
            default);

        var outcome = await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE999999", "A", null, null, "x", null, null]),
            default);

        outcome.Errors.Should().ContainSingle()
            .Which.Code.Should().Be(ImportRowErrorCodes.IdentityMismatch);

        (await _db.Context.Students.SingleAsync()).StudentCode.Should().Be("SE000001");
    }

    [Fact]
    public async Task Sinh_vien_dang_thuoc_nhom_khac_cua_cung_ky_thi_bi_bao_theo_dong()
    {
        var term = _db.AddTerm();
        var student = _db.AddStudent("a@fpt.edu.vn", "SE000001");
        _db.AddTeam(term.Id, "FA26SE999", leaderStudentId: student.UserId);

        var table = Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE000001", "A", null, null, "x", null, null],
            ["FA26SE001", "Project", null, "b@fpt.edu.vn", "SE000002", "B", null, null, null, null, null]);

        var outcome = await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), table, default);

        var error = outcome.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be(ImportRowErrorCodes.StudentInAnotherTeam);
        error.Message.Should().Contain("FA26SE999");
    }

    [Fact]
    public async Task Hai_dong_cung_ma_sinh_vien_trong_cung_file_bi_bao_ro()
    {
        var term = _db.AddTerm();

        var table = Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE000001", "A", null, null, "x", null, null],
            ["FA26SE001", "Project", null, "b@fpt.edu.vn", "SE000001", "B", null, null, null, null, null]);

        var outcome = await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), table, default);

        outcome.Errors.Should().ContainSingle()
            .Which.Code.Should().Be(ImportRowErrorCodes.DuplicateInFile);
    }

    [Fact]
    public async Task Thanh_vien_khong_con_trong_file_bi_bo_khoi_nhom()
    {
        var term = _db.AddTerm();

        await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE000001", "A", null, null, "x", null, null],
            ["FA26SE001", "Project", null, "b@fpt.edu.vn", "SE000002", "B", null, null, null, null, null]),
            default);

        await TeamImporter().ImportAsync(term.Id, BatchId(term.Id), Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE000001", "A", null, null, "x", null, null]),
            default);

        var members = await _db.Context.TeamMembers.Include(m => m.Student).ToListAsync();

        members.Should().ContainSingle()
            .Which.Student.StudentCode.Should().Be("SE000001",
                "import là ẢNH của danh sách hiện hành");

        // Tài khoản của người bị gỡ KHÔNG bị xoá — chỉ phân công bị gỡ.
        (await _db.Context.Students.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Nhom_moi_duoc_gan_lan_import_da_tao_no()
    {
        var term = _db.AddTerm();
        var batchId = BatchId(term.Id);

        await TeamImporter().ImportAsync(term.Id, batchId, Table(TeamHeaders,
            ["FA26SE001", "Project", null, "a@fpt.edu.vn", "SE000001", "A", null, null, "x", null, null]),
            default);

        (await _db.Context.Teams.SingleAsync()).ImportBatchId.Should().Be(batchId);
    }

    [Fact]
    public async Task Thieu_cot_bat_buoc_cua_file_nhom_la_loi_cua_ca_file()
    {
        var term = _db.AddTerm();
        var table = Table(["projectCode", "nameEn"], ["FA26SE001", "Project"]);

        var act = () => TeamImporter().ImportAsync(term.Id, BatchId(term.Id), table, default);

        var error = await act.Should().ThrowAsync<BadRequestException>();
        error.Which.Code.Should().Be(ErrorCodes.ImportFileMissingColumns);
        error.Which.Detail.Should().Contain("studentCode");
    }

    public void Dispose() => _db.Dispose();
}
