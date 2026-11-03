using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Errors;
using TriAssess.Domain.Identity;

namespace TriAssess.Application.Academic.Common;

/// <summary>
/// FR-ACD-06 · Nhập danh sách giảng viên từ một bảng tính. IDEMPOTENT, khớp dòng theo KHOÁ NGHIỆP
/// VỤ (email, mã giảng viên).
/// </summary>
/// <remarks>
/// <para>
/// Quy tắc: BR-06 và BR-20 (tài khoản chỉ sinh ra từ import) · BR-01 (<c>Lecturer</c> là account
/// role; supervisor / reviewer / chair là PHÂN CÔNG, không phải hồ sơ).
/// </para>
/// <para>
/// Ba luật của FR-ACD-06, và chỗ hiện thực:
/// </para>
/// <para>
/// (1) <b>Import lại CẬP NHẬT họ tên và bộ môn</b> của giảng viên đã có — import là nguồn DUY NHẤT
/// của dữ liệu hồ sơ (FR-USR-01), nên nó phải thắng.
/// </para>
/// <para>
/// (2) <b>Không bao giờ đổi email hay mã giảng viên.</b> Chúng là khoá để khớp dòng; đổi chúng là
/// làm mất liên kết với mọi phân công đã có. Dòng có email trùng mà mã khác (hoặc ngược lại) bị
/// báo lỗi <c>IDENTITY_MISMATCH</c>, không được tự ý sửa.
/// </para>
/// <para>
/// (3) <b>Giảng viên thiếu thì BÁO, không tự vô hiệu hoá.</b> Một file import là ảnh của phòng ban
/// gửi lên, không phải tuyên bố "những người khác không còn làm việc" — vô hiệu hoá tự động sẽ
/// đánh sập tài khoản của người đang chấm chỉ vì họ không có trong file lần này.
/// </para>
/// </remarks>
public sealed class LecturerListImporter(IApplicationDbContext db, IDateTimeProvider clock)
{
    /// <summary>Xử lý cả bảng; ghi vào database bằng MỘT <c>SaveChangesAsync</c>.</summary>
    public async Task<ImportOutcome> ImportAsync(
        SpreadsheetTable table,
        CancellationToken cancellationToken)
    {
        EnsureRequiredColumns(table);

        var errors = new List<ImportRowError>();
        var parsed = new List<LecturerRow>();
        var seenEmails = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var seenCodes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in table.Rows)
        {
            var candidate = ParseRow(row, errors);
            if (candidate is null) continue;

            // Trùng TRONG CÙNG FILE phải bị bắt ở đây: nếu để xuống database thì dòng sau sẽ âm
            // thầm ghi đè dòng trước, và người ra file không biết là mình gửi hai dòng cho một người.
            if (seenEmails.TryGetValue(candidate.Email, out var firstEmailRow))
            {
                errors.Add(new ImportRowError(
                    row.RowNumber,
                    ImportRowErrorCodes.DuplicateInFile,
                    $"Email {candidate.Email} đã xuất hiện ở dòng {firstEmailRow}."));

                continue;
            }

            if (seenCodes.TryGetValue(candidate.LecturerCode, out var firstCodeRow))
            {
                errors.Add(new ImportRowError(
                    row.RowNumber,
                    ImportRowErrorCodes.DuplicateInFile,
                    $"Mã giảng viên {candidate.LecturerCode} đã xuất hiện ở dòng {firstCodeRow}."));

                continue;
            }

            seenEmails[candidate.Email] = row.RowNumber;
            seenCodes[candidate.LecturerCode] = row.RowNumber;
            parsed.Add(candidate);
        }

        var succeeded = await UpsertAsync(parsed, errors, cancellationToken);

        return new ImportOutcome(table.Rows.Count, succeeded, errors);
    }

    /// <summary>
    /// Thiếu cột bắt buộc là lỗi của CẢ FILE, không phải của từng dòng: không có cột mã giảng viên
    /// thì không dòng nào khớp được, nên báo một lần cho rõ.
    /// </summary>
    private static void EnsureRequiredColumns(SpreadsheetTable table)
    {
        var headers = table.Headers.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = ImportColumns.Lecturer.Required
            .Where(column => !headers.Contains(SpreadsheetColumns.Normalize(column)))
            .ToList();

        if (missing.Count > 0) throw AcademicErrors.ImportFileMissingColumns(missing);
    }

    private static LecturerRow? ParseRow(SpreadsheetRow row, List<ImportRowError> errors)
    {
        var email = row.Value(ImportColumns.Lecturer.Email);
        var lecturerCode = row.Value(ImportColumns.Lecturer.LecturerCode);
        var fullName = row.Value(ImportColumns.Lecturer.FullName);

        var missing = new List<string>();
        if (email is null) missing.Add(ImportColumns.Lecturer.Email);
        if (lecturerCode is null) missing.Add(ImportColumns.Lecturer.LecturerCode);
        if (fullName is null) missing.Add(ImportColumns.Lecturer.FullName);

        if (missing.Count > 0)
        {
            errors.Add(new ImportRowError(
                row.RowNumber,
                ImportRowErrorCodes.MissingValue,
                $"Thiếu giá trị ở cột: {string.Join(", ", missing)}."));

            return null;
        }

        if (!ImportValueParser.IsEmailShaped(email!))
        {
            errors.Add(new ImportRowError(
                row.RowNumber,
                ImportRowErrorCodes.InvalidValue,
                $"Email không hợp lệ: {email}."));

            return null;
        }

        return new LecturerRow(
            row.RowNumber,
            email!,
            lecturerCode!,
            fullName!,
            row.Value(ImportColumns.Lecturer.Department));
    }

    /// <summary>
    /// Ghép từng dòng với dữ liệu đang có theo khoá nghiệp vụ, rồi thêm hoặc cập nhật.
    /// </summary>
    /// <returns>Số dòng ghi được.</returns>
    private async Task<int> UpsertAsync(
        IReadOnlyList<LecturerRow> rows,
        List<ImportRowError> errors,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return 0;

        var emails = rows.Select(r => r.Email.ToLowerInvariant()).ToList();
        var codes = rows.Select(r => r.LecturerCode).ToList();

        var usersByEmail = await db.Users
            .Include(u => u.Lecturer)
            .Where(u => emails.Contains(u.Email.ToLower()))
            .ToDictionaryAsync(u => u.Email.ToLowerInvariant(), cancellationToken);

        var lecturersByCode = await db.Lecturers
            .Include(l => l.User)
            .Where(l => codes.Contains(l.LecturerCode))
            .ToDictionaryAsync(l => l.LecturerCode, cancellationToken);

        // Ai đã có account role Lecturer. Thiếu bước này thì một tài khoản đã có role sẽ bị thêm
        // dòng UserRoles thứ hai và lần lưu nổ vì trùng khoá chính kép.
        var existingUserIds = usersByEmail.Values.Select(u => u.Id)
            .Concat(lecturersByCode.Values.Select(l => l.UserId))
            .Distinct()
            .ToList();

        var usersWithLecturerRole = (await db.UserRoles
                .AsNoTracking()
                .Where(ur => existingUserIds.Contains(ur.UserId) && ur.RoleId == RoleNames.Ids.Lecturer)
                .Select(ur => ur.UserId)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var now = clock.UtcNow;
        var succeeded = 0;

        foreach (var row in rows)
        {
            var byEmail = usersByEmail.GetValueOrDefault(row.Email.ToLowerInvariant());
            var byCode = lecturersByCode.GetValueOrDefault(row.LecturerCode);

            // Hai khoá nghiệp vụ trỏ về hai người khác nhau: file sai, và chỉ người ra file sửa được.
            if (byEmail is not null && byCode is not null && byEmail.Id != byCode.UserId)
            {
                errors.Add(new ImportRowError(
                    row.RowNumber,
                    ImportRowErrorCodes.IdentityMismatch,
                    $"Email {row.Email} và mã giảng viên {row.LecturerCode} đang thuộc hai tài khoản khác nhau."));

                continue;
            }

            if (byEmail is not null && byEmail.Lecturer is not null
                && byEmail.Lecturer.LecturerCode != row.LecturerCode)
            {
                errors.Add(new ImportRowError(
                    row.RowNumber,
                    ImportRowErrorCodes.IdentityMismatch,
                    $"Email {row.Email} đang mang mã giảng viên {byEmail.Lecturer.LecturerCode}; "
                    + "import không bao giờ đổi mã giảng viên (FR-ACD-06)."));

                continue;
            }

            if (byCode is not null
                && !string.Equals(byCode.User.Email, row.Email, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(new ImportRowError(
                    row.RowNumber,
                    ImportRowErrorCodes.IdentityMismatch,
                    $"Mã giảng viên {row.LecturerCode} đang gắn với email {byCode.User.Email}; "
                    + "import không bao giờ đổi email (FR-ACD-06)."));

                continue;
            }

            UpsertOne(row, byEmail ?? byCode?.User, usersWithLecturerRole, now);
            succeeded++;
        }

        await db.SaveChangesAsync(cancellationToken);

        return succeeded;
    }

    /// <summary>Thêm mới, hoặc cập nhật họ tên và bộ môn của người đã có.</summary>
    private void UpsertOne(
        LecturerRow row,
        User? existing,
        HashSet<int> usersWithLecturerRole,
        DateTime now)
    {
        if (existing is null)
        {
            var user = new User
            {
                Email = row.Email,
                FullName = row.FullName,
                IsActive = true,
            };

            // Gán qua navigation để EF tự truyền Id của User sang Lecturer.UserId và
            // UserRole.UserId — khoá chính chỉ có sau SaveChanges (Database Design §0).
            db.Users.Add(user);

            db.Lecturers.Add(new Lecturer
            {
                User = user,
                LecturerCode = row.LecturerCode,
                Department = row.Department,
            });

            db.UserRoles.Add(new UserRole
            {
                User = user,
                RoleId = RoleNames.Ids.Lecturer,
                AssignedAt = now,
            });

            return;
        }

        // Import lại CẬP NHẬT hồ sơ (FR-ACD-06 [v1.1]): import là nguồn duy nhất của dữ liệu này.
        existing.FullName = row.FullName;

        if (existing.Lecturer is null)
        {
            // Tài khoản đã có nhưng chưa có hồ sơ giảng viên — ví dụ Admin được seed lúc deploy,
            // nay cũng là giảng viên. Thêm hồ sơ và role, không tạo tài khoản thứ hai.
            db.Lecturers.Add(new Lecturer
            {
                UserId = existing.Id,
                LecturerCode = row.LecturerCode,
                Department = row.Department,
            });

            if (usersWithLecturerRole.Add(existing.Id))
            {
                db.UserRoles.Add(new UserRole
                {
                    UserId = existing.Id,
                    RoleId = RoleNames.Ids.Lecturer,
                    AssignedAt = now,
                });
            }

            return;
        }

        existing.Lecturer.Department = row.Department;
    }

    /// <summary>Một dòng giảng viên đã parse xong.</summary>
    private sealed record LecturerRow(
        int RowNumber,
        string Email,
        string LecturerCode,
        string FullName,
        string? Department);
}
