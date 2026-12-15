using TriAssess.Application.Common.Options;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Academic.Common;

/// <summary>
/// FR-ACD-02 · Nhập danh sách nhóm của một kỳ từ bảng tính: nhóm, sinh viên, leader và GVHD.
/// IDEMPOTENT, khớp dòng theo KHOÁ NGHIỆP VỤ (email, mã sinh viên, mã đề tài).
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-05 (đúng một leader) · BR-06, BR-20 (tài khoản chỉ sinh ra từ import) · BR-13
/// (tối đa 2 GVHD, một người là chính).
/// </para>
/// <para>
/// <b>Thuật toán, và vì sao nó có hai tầng.</b> FR-ACD-02 đòi <i>"báo lỗi theo dòng; dòng hợp lệ
/// vẫn được import"</i>, nhưng BR-05 và BR-13 là luật của CẢ NHÓM, không của một dòng. Nên:
/// </para>
/// <para>
/// (1) Mỗi dòng được kiểm riêng — thiếu ô, email sai hình dạng, cờ leader không đọc được, trùng
/// mã sinh viên trong cùng file, hoặc sinh viên đã thuộc nhóm khác. Dòng sai bị loại, dòng còn lại
/// đi tiếp.
/// </para>
/// <para>
/// (2) Các dòng sống sót được gom theo mã đề tài, rồi nhóm được kiểm như một TẬP. Nhóm vi phạm
/// luật tập (không đúng một leader, quá 2 GVHD, GVHD chưa import) bị bỏ CẢ NHÓM, và lý do được
/// ghi lên TỪNG DÒNG của nhóm đó. Bỏ cả nhóm chứ không bỏ một dòng là có chủ ý: một nhóm nhập vào
/// mà thiếu leader là nhóm không ai thao tác ghi được (BR-05), tức một nhóm chết — thà không tạo
/// nó và báo rõ, còn hơn tạo rồi để PM phát hiện ở tuần sau.
/// </para>
/// <para>
/// <b>Hồ sơ sinh viên:</b> import lại CẬP NHẬT họ tên, ngành, khoá; KHÔNG BAO GIỜ đổi email hay mã
/// sinh viên (FR-ACD-02 [v1.1], FR-USR-01) — hai thứ đó là khoá khớp dòng.
/// </para>
/// <para>
/// <b>GVHD phải đã được import</b> (FR-ACD-06 chạy trước): tiêu chí chấp nhận nói <i>"dùng lại
/// giảng viên đã import"</i>, nên file nhóm KHÔNG tạo tài khoản giảng viên — nếu nó tạo thì một ô
/// gõ sai sẽ sinh ra một giảng viên ảo đủ điều kiện ngồi hội đồng.
/// </para>
/// </remarks>
public sealed class TeamListImporter(IApplicationDbContext db, IDateTimeProvider clock, IOptions<AcademicOptions> academic)
{
    /// <summary>Xử lý cả bảng cho một kỳ; ghi bằng MỘT <c>SaveChangesAsync</c>.</summary>
    public async Task<ImportOutcome> ImportAsync(
        int termId,
        int importBatchId,
        SpreadsheetTable table,
        CancellationToken cancellationToken)
    {
        EnsureRequiredColumns(table);

        var errors = new List<ImportRowError>();
        var rows = ParseRows(table, errors);

        var groups = rows
            .GroupBy(r => r.ProjectCode, StringComparer.OrdinalIgnoreCase)
            .Select(g => new TeamGroup(g.Key, g.ToList()))
            .ToList();

        var lecturersByEmail = await LoadLecturersAsync(groups, cancellationToken);
        var acceptedGroups = new List<AcceptedTeamGroup>();

        foreach (var group in groups)
        {
            var accepted = ValidateGroup(group, lecturersByEmail, errors);
            if (accepted is not null) acceptedGroups.Add(accepted);
        }

        var succeeded = await UpsertAsync(termId, importBatchId, acceptedGroups, errors, cancellationToken);

        return new ImportOutcome(table.Rows.Count, succeeded, errors);
    }

    /// <summary>Thiếu cột bắt buộc là lỗi của CẢ FILE — xem <see cref="LecturerListImporter"/>.</summary>
    private static void EnsureRequiredColumns(SpreadsheetTable table)
    {
        var headers = table.Headers.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = ImportColumns.Team.Required
            .Where(column => !headers.Contains(SpreadsheetColumns.Normalize(column)))
            .ToList();

        if (missing.Count > 0) throw AcademicErrors.ImportFileMissingColumns(missing);
    }

    // ── Tầng 1: kiểm từng dòng ───────────────────────────────────────────────────

    private static List<TeamRow> ParseRows(SpreadsheetTable table, List<ImportRowError> errors)
    {
        var rows = new List<TeamRow>();
        var seenStudentCodes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var seenStudentEmails = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in table.Rows)
        {
            var projectCode = row.Value(ImportColumns.Team.ProjectCode);
            var nameEn = row.Value(ImportColumns.Team.NameEn);
            var studentEmail = row.Value(ImportColumns.Team.StudentEmail);
            var studentCode = row.Value(ImportColumns.Team.StudentCode);
            var studentFullName = row.Value(ImportColumns.Team.StudentFullName);

            var missing = new List<string>();
            if (projectCode is null) missing.Add(ImportColumns.Team.ProjectCode);
            if (nameEn is null) missing.Add(ImportColumns.Team.NameEn);
            if (studentEmail is null) missing.Add(ImportColumns.Team.StudentEmail);
            if (studentCode is null) missing.Add(ImportColumns.Team.StudentCode);
            if (studentFullName is null) missing.Add(ImportColumns.Team.StudentFullName);

            if (missing.Count > 0)
            {
                errors.Add(new ImportRowError(
                    row.RowNumber,
                    ImportRowErrorCodes.MissingValue,
                    $"Thiếu giá trị ở cột: {string.Join(", ", missing)}."));

                continue;
            }

            if (!ImportValueParser.IsEmailShaped(studentEmail!))
            {
                errors.Add(new ImportRowError(
                    row.RowNumber,
                    ImportRowErrorCodes.InvalidValue,
                    $"Email sinh viên không hợp lệ: {studentEmail}."));

                continue;
            }

            var isLeader = ImportValueParser.ParseFlag(row.Value(ImportColumns.Team.IsLeader));

            if (isLeader is null)
            {
                errors.Add(new ImportRowError(
                    row.RowNumber,
                    ImportRowErrorCodes.InvalidValue,
                    $"Không đọc được cột {ImportColumns.Team.IsLeader}: "
                    + $"\"{row.Value(ImportColumns.Team.IsLeader)}\". Dùng true/false, 1/0, yes/no, x."));

                continue;
            }

            if (seenStudentCodes.TryGetValue(studentCode!, out var firstCodeRow))
            {
                errors.Add(new ImportRowError(
                    row.RowNumber,
                    ImportRowErrorCodes.DuplicateInFile,
                    $"Mã sinh viên {studentCode} đã xuất hiện ở dòng {firstCodeRow}."));

                continue;
            }

            if (seenStudentEmails.TryGetValue(studentEmail!, out var firstEmailRow))
            {
                errors.Add(new ImportRowError(
                    row.RowNumber,
                    ImportRowErrorCodes.DuplicateInFile,
                    $"Email {studentEmail} đã xuất hiện ở dòng {firstEmailRow}."));

                continue;
            }

            seenStudentCodes[studentCode!] = row.RowNumber;
            seenStudentEmails[studentEmail!] = row.RowNumber;

            var supervisorEmails = new[]
                {
                    row.Value(ImportColumns.Team.SupervisorEmail),
                    row.Value(ImportColumns.Team.SecondSupervisorEmail),
                }
                .Where(email => email is not null)
                .Select(email => email!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            rows.Add(new TeamRow(
                row.RowNumber,
                projectCode!.ToUpperInvariant(),
                nameEn!,
                row.Value(ImportColumns.Team.NameVi),
                row.Value(ImportColumns.Team.Description),
                studentEmail!,
                studentCode!,
                studentFullName!,
                row.Value(ImportColumns.Team.Major),
                row.Value(ImportColumns.Team.Cohort),
                isLeader.Value,
                supervisorEmails));
        }

        return rows;
    }

    // ── Tầng 2: kiểm cả nhóm ─────────────────────────────────────────────────────

    /// <summary>
    /// Mọi GVHD được tham chiếu trong file, tra theo email. Tra MỘT LẦN cho cả file thay vì mỗi
    /// nhóm một query.
    /// </summary>
    private async Task<Dictionary<string, Lecturer>> LoadLecturersAsync(
        IReadOnlyList<TeamGroup> groups,
        CancellationToken cancellationToken)
    {
        var emails = groups
            .SelectMany(g => g.Rows)
            .SelectMany(r => r.SupervisorEmails)
            .Select(email => email.ToLowerInvariant())
            .Distinct()
            .ToList();

        if (emails.Count == 0) return [];

        var lecturers = await db.Lecturers
            .Include(l => l.User)
            .Where(l => emails.Contains(l.User.Email.ToLower()))
            .ToListAsync(cancellationToken);

        return lecturers.ToDictionary(
            l => l.User.Email.ToLowerInvariant(), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Kiểm một nhóm như một TẬP: đúng một leader (BR-05), tối đa 2 GVHD (BR-13), GVHD đã được
    /// import. Nhóm không thoả thì mọi dòng của nó nhận cùng một lý do.
    /// </summary>
    private AcceptedTeamGroup? ValidateGroup(
        TeamGroup group,
        Dictionary<string, Lecturer> lecturersByEmail,
        List<ImportRowError> errors)
    {
        var leaderCount = group.Rows.Count(r => r.IsLeader);

        if (leaderCount != 1)
        {
            RejectGroup(
                group,
                errors,
                leaderCount == 0
                    ? $"Nhóm {group.ProjectCode} không có dòng nào đánh dấu leader. "
                      + "Mỗi nhóm phải có đúng một leader (BR-05)."
                    : $"Nhóm {group.ProjectCode} có {leaderCount} dòng đánh dấu leader. "
                      + "Mỗi nhóm phải có đúng một leader (BR-05).");

            return null;
        }

        // GVHD của nhóm là HỢP của các ô GVHD trên mọi dòng của nhóm: file thực tế thường chỉ điền
        // GVHD ở dòng đầu của mỗi nhóm.
        var supervisorEmails = group.Rows
            .SelectMany(r => r.SupervisorEmails)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (supervisorEmails.Count > academic.Value.MaxSupervisorsPerTeam)
        {
            RejectGroup(
                group,
                errors,
                $"Nhóm {group.ProjectCode} khai {supervisorEmails.Count} GVHD; "
                + $"tối đa {academic.Value.MaxSupervisorsPerTeam} (BR-13).");

            return null;
        }

        var unknown = supervisorEmails
            .Where(email => !lecturersByEmail.ContainsKey(email))
            .ToList();

        if (unknown.Count > 0)
        {
            foreach (var row in group.Rows)
            {
                errors.Add(new ImportRowError(
                    row.RowNumber,
                    ImportRowErrorCodes.LecturerNotImported,
                    $"GVHD chưa được import: {string.Join(", ", unknown)}. "
                    + "Chạy import danh sách giảng viên (FR-ACD-06) trước."));
            }

            return null;
        }

        return new AcceptedTeamGroup(
            group.ProjectCode,
            group.Rows,
            supervisorEmails.Select(email => lecturersByEmail[email]).ToList());
    }

    private static void RejectGroup(TeamGroup group, List<ImportRowError> errors, string message)
    {
        foreach (var row in group.Rows)
        {
            errors.Add(new ImportRowError(row.RowNumber, ImportRowErrorCodes.TeamCompositionInvalid, message));
        }
    }

    // ── Ghi vào database ─────────────────────────────────────────────────────────

    /// <summary>
    /// Ghép từng nhóm và từng sinh viên với dữ liệu đang có theo khoá nghiệp vụ, rồi thêm hoặc
    /// cập nhật. Tất cả trong MỘT <c>SaveChangesAsync</c> (Database Design §0).
    /// </summary>
    /// <returns>Số DÒNG ghi được.</returns>
    private async Task<int> UpsertAsync(
        int termId,
        int importBatchId,
        IReadOnlyList<AcceptedTeamGroup> groups,
        List<ImportRowError> errors,
        CancellationToken cancellationToken)
    {
        if (groups.Count == 0) return 0;

        var projectCodes = groups.Select(g => g.ProjectCode).ToList();
        var studentCodes = groups.SelectMany(g => g.Rows).Select(r => r.StudentCode).ToList();
        var studentEmails = groups.SelectMany(g => g.Rows)
            .Select(r => r.StudentEmail.ToLowerInvariant())
            .ToList();

        var teamsByCode = await db.Teams
            .Include(t => t.Members)
            .Include(t => t.Supervisors)
            .Where(t => t.TermId == termId && projectCodes.Contains(t.ProjectCode))
            .ToDictionaryAsync(t => t.ProjectCode, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var studentsByCode = await db.Students
            .Include(s => s.User)
            .Where(s => studentCodes.Contains(s.StudentCode))
            .ToDictionaryAsync(s => s.StudentCode, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var usersByEmail = await db.Users
            .Include(u => u.Student)
            .Where(u => studentEmails.Contains(u.Email.ToLower()))
            .ToDictionaryAsync(u => u.Email.ToLowerInvariant(), StringComparer.OrdinalIgnoreCase, cancellationToken);

        // Sinh viên đang thuộc nhóm khác CỦA CÙNG KỲ. Luật "một sinh viên một nhóm mỗi kỳ" không
        // ép được bằng unique index (TermId sống ở Teams), nên nó được kiểm ở đây.
        var otherTeamByStudentId = await db.TeamMembers
            .AsNoTracking()
            .Where(m => m.Team.TermId == termId && !projectCodes.Contains(m.Team.ProjectCode))
            .Select(m => new { m.StudentId, m.Team.ProjectCode })
            .ToDictionaryAsync(x => x.StudentId, x => x.ProjectCode, cancellationToken);

        var usersWithStudentRole = (await db.UserRoles
                .AsNoTracking()
                .Where(ur => ur.RoleId == RoleNames.Ids.Student
                             && usersByEmail.Values.Select(u => u.Id).Contains(ur.UserId))
                .Select(ur => ur.UserId)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var now = clock.UtcNow;
        var succeeded = 0;

        foreach (var group in groups)
        {
            var team = UpsertTeam(termId, importBatchId, group, teamsByCode);
            var keptStudentIds = new List<int>();

            foreach (var row in group.Rows)
            {
                var student = ResolveStudent(row, studentsByCode, usersByEmail, usersWithStudentRole, now, errors);
                if (student is null) continue;

                // Sinh viên đã có Id và đang ở một nhóm khác của kỳ này.
                if (student.UserId != 0
                    && otherTeamByStudentId.TryGetValue(student.UserId, out var otherProjectCode))
                {
                    errors.Add(new ImportRowError(
                        row.RowNumber,
                        ImportRowErrorCodes.StudentInAnotherTeam,
                        $"Sinh viên {row.StudentCode} đang thuộc nhóm {otherProjectCode} của cùng kỳ."));

                    continue;
                }

                UpsertMembership(team, student, row, now);
                if (student.UserId != 0) keptStudentIds.Add(student.UserId);
                succeeded++;
            }

            // Thành viên không còn trong file bị bỏ khỏi nhóm — import là ảnh của danh sách hiện
            // hành. Chỉ áp với thành viên đã có Id: người mới chưa có Id và vừa được thêm ở trên.
            db.TeamMembers.RemoveRange(team.Members
                .Where(m => m.StudentId != 0 && !keptStudentIds.Contains(m.StudentId))
                .ToList());

            UpsertSupervisors(team, group.Supervisors);
        }

        await db.SaveChangesAsync(cancellationToken);

        return succeeded;
    }

    /// <summary>Nhóm đã có thì cập nhật tên và mô tả; chưa có thì tạo.</summary>
    private Team UpsertTeam(
        int termId,
        int importBatchId,
        AcceptedTeamGroup group,
        Dictionary<string, Team> teamsByCode)
    {
        // Mọi dòng của nhóm mang cùng dữ liệu mức nhóm; lấy dòng đầu làm nguồn.
        var source = group.Rows[0];

        if (teamsByCode.TryGetValue(group.ProjectCode, out var existing))
        {
            existing.NameEn = source.NameEn;
            if (source.NameVi is not null) existing.NameVi = source.NameVi;
            if (source.Description is not null) existing.Description = source.Description;

            return existing;
        }

        var team = new Team
        {
            TermId = termId,
            ProjectCode = group.ProjectCode,
            NameEn = source.NameEn,
            NameVi = source.NameVi,
            Description = source.Description,
            Status = TeamStatuses.Active,
            ImportBatchId = importBatchId,
        };

        db.Teams.Add(team);
        teamsByCode[group.ProjectCode] = team;

        return team;
    }

    /// <summary>
    /// Tra sinh viên theo mã rồi theo email; chưa có thì tạo tài khoản mới (BR-06, BR-20).
    /// Trả <c>null</c> khi hai khoá nghiệp vụ xung đột — việc đó người ra file phải sửa.
    /// </summary>
    private Student? ResolveStudent(
        TeamRow row,
        Dictionary<string, Student> studentsByCode,
        Dictionary<string, User> usersByEmail,
        HashSet<int> usersWithStudentRole,
        DateTime now,
        List<ImportRowError> errors)
    {
        var byCode = studentsByCode.GetValueOrDefault(row.StudentCode);
        var byEmail = usersByEmail.GetValueOrDefault(row.StudentEmail);

        if (byCode is not null
            && !string.Equals(byCode.User.Email, row.StudentEmail, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(new ImportRowError(
                row.RowNumber,
                ImportRowErrorCodes.IdentityMismatch,
                $"Mã sinh viên {row.StudentCode} đang gắn với email {byCode.User.Email}; "
                + "import không bao giờ đổi email (FR-ACD-02)."));

            return null;
        }

        if (byEmail?.Student is not null
            && !string.Equals(byEmail.Student.StudentCode, row.StudentCode, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(new ImportRowError(
                row.RowNumber,
                ImportRowErrorCodes.IdentityMismatch,
                $"Email {row.StudentEmail} đang mang mã sinh viên {byEmail.Student.StudentCode}; "
                + "import không bao giờ đổi mã sinh viên (FR-ACD-02)."));

            return null;
        }

        if (byCode is not null)
        {
            // Import lại CẬP NHẬT hồ sơ (FR-ACD-02 [v1.1]).
            byCode.User.FullName = row.StudentFullName;
            if (row.Major is not null) byCode.Major = row.Major;
            if (row.Cohort is not null) byCode.Cohort = row.Cohort;

            return byCode;
        }

        if (byEmail is not null)
        {
            byEmail.FullName = row.StudentFullName;

            // Tài khoản đã có nhưng chưa có hồ sơ sinh viên — thêm hồ sơ, không tạo tài khoản thứ hai.
            var profile = new Student
            {
                UserId = byEmail.Id,
                StudentCode = row.StudentCode,
                Major = row.Major,
                Cohort = row.Cohort,
            };

            db.Students.Add(profile);
            studentsByCode[row.StudentCode] = profile;

            if (usersWithStudentRole.Add(byEmail.Id))
            {
                db.UserRoles.Add(new UserRole
                {
                    UserId = byEmail.Id,
                    RoleId = RoleNames.Ids.Student,
                    AssignedAt = now,
                });
            }

            return profile;
        }

        var user = new User
        {
            Email = row.StudentEmail,
            FullName = row.StudentFullName,
            IsActive = true,
        };

        var student = new Student
        {
            // Gán qua navigation để EF truyền Id của User sang khoá chính dùng chung.
            User = user,
            StudentCode = row.StudentCode,
            Major = row.Major,
            Cohort = row.Cohort,
        };

        db.Users.Add(user);
        db.Students.Add(student);

        db.UserRoles.Add(new UserRole
        {
            User = user,
            RoleId = RoleNames.Ids.Student,
            AssignedAt = now,
        });

        studentsByCode[row.StudentCode] = student;
        usersByEmail[row.StudentEmail] = user;

        return student;
    }

    /// <summary>Thêm thành viên, hoặc cập nhật cờ leader của người đã có.</summary>
    private static void UpsertMembership(Team team, Student student, TeamRow row, DateTime now)
    {
        var existing = student.UserId == 0
            ? null
            : team.Members.FirstOrDefault(m => m.StudentId == student.UserId);

        if (existing is not null)
        {
            existing.IsLeader = row.IsLeader;
            return;
        }

        team.Members.Add(new TeamMember
        {
            // Navigation thay cho StudentId: sinh viên mới chưa có Id trước SaveChanges.
            Student = student,
            IsLeader = row.IsLeader,
            JoinedAt = now,
        });
    }

    /// <summary>
    /// Thay tập GVHD của nhóm. GVHD đầu trong file là GVHD CHÍNH (BR-13) — file không có cột riêng
    /// cho việc đó, và thứ tự cột <c>supervisorEmail</c> trước <c>secondSupervisorEmail</c> đã nói
    /// đủ ý.
    /// </summary>
    private static void UpsertSupervisors(Team team, IReadOnlyList<Lecturer> supervisors)
    {
        for (var index = 0; index < supervisors.Count; index++)
        {
            var lecturerId = supervisors[index].UserId;
            var isPrimary = index == 0;
            var existing = team.Supervisors.FirstOrDefault(s => s.LecturerId == lecturerId);

            if (existing is not null)
            {
                existing.IsPrimary = isPrimary;
                continue;
            }

            team.Supervisors.Add(new TeamSupervisor
            {
                LecturerId = lecturerId,
                IsPrimary = isPrimary,
            });
        }

        var keptLecturerIds = supervisors.Select(l => l.UserId).ToHashSet();

        foreach (var removed in team.Supervisors.Where(s => !keptLecturerIds.Contains(s.LecturerId)).ToList())
        {
            team.Supervisors.Remove(removed);
        }
    }

    /// <summary>Một dòng của file danh sách nhóm, đã parse xong.</summary>
    private sealed record TeamRow(
        int RowNumber,
        string ProjectCode,
        string NameEn,
        string? NameVi,
        string? Description,
        string StudentEmail,
        string StudentCode,
        string StudentFullName,
        string? Major,
        string? Cohort,
        bool IsLeader,
        IReadOnlyList<string> SupervisorEmails);

    /// <summary>Các dòng của cùng một mã đề tài, trước khi kiểm luật tập.</summary>
    private sealed record TeamGroup(string ProjectCode, IReadOnlyList<TeamRow> Rows);

    /// <summary>Một nhóm đã qua cả hai tầng kiểm, kèm GVHD đã tra được.</summary>
    private sealed record AcceptedTeamGroup(
        string ProjectCode,
        IReadOnlyList<TeamRow> Rows,
        IReadOnlyList<Lecturer> Supervisors);
}
