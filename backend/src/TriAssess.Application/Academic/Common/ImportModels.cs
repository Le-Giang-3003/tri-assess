using System.Text.Json;
using TriAssess.Application.Common.Abstractions;

namespace TriAssess.Application.Academic.Common;

/// <summary>
/// Kết quả xử lý một file import: số dòng vào được và lý do của từng dòng không vào được.
/// </summary>
/// <param name="TotalRows">Tổng dòng dữ liệu trong file.</param>
/// <param name="SucceededRows">Số dòng đã ghi vào database.</param>
/// <param name="Errors">Dòng không ghi được, kèm lý do chính xác.</param>
public sealed record ImportOutcome(
    int TotalRows,
    int SucceededRows,
    IReadOnlyList<ImportRowError> Errors)
{
    public int FailedRows => Errors.Select(e => e.RowNumber).Distinct().Count();
}

/// <summary>Một dòng không import được.</summary>
/// <param name="RowNumber">Số dòng trong file, tính cả dòng tiêu đề.</param>
/// <param name="Code">Mã lý do — frontend nhóm các lỗi giống nhau theo field này.</param>
/// <param name="Message">Lý do cho người đọc, nói rõ ô nào sai và sai gì.</param>
public sealed record ImportRowError(int RowNumber, string Code, string Message);

/// <summary>
/// Mã lý do của lỗi THEO DÒNG. FR-ACD-02 yêu cầu <i>"báo lỗi theo dòng; dòng hợp lệ vẫn được
/// import"</i>, nên những mã này là hợp đồng thật với frontend, không phải thông điệp tạm.
/// </summary>
public static class ImportRowErrorCodes
{
    /// <summary>Ô bắt buộc để trống.</summary>
    public const string MissingValue = "MISSING_VALUE";

    /// <summary>Giá trị sai hình dạng — email, cờ yes/no.</summary>
    public const string InvalidValue = "INVALID_VALUE";

    /// <summary>
    /// Email đã tồn tại nhưng gắn với MÃ KHÁC. Import không bao giờ đổi email hay mã
    /// (FR-ACD-02 [v1.1]), nên đây là việc người ra file phải sửa, không phải việc hệ thống đoán.
    /// </summary>
    public const string IdentityMismatch = "IDENTITY_MISMATCH";

    /// <summary>Giảng viên được tham chiếu nhưng CHƯA được import (FR-ACD-06 chạy trước).</summary>
    public const string LecturerNotImported = "LECTURER_NOT_IMPORTED";

    /// <summary>Sinh viên đã thuộc một nhóm khác của cùng kỳ.</summary>
    public const string StudentInAnotherTeam = "STUDENT_IN_ANOTHER_TEAM";

    /// <summary>Cả nhóm bị bỏ vì vi phạm luật thành phần nhóm (BR-05, BR-13).</summary>
    public const string TeamCompositionInvalid = "TEAM_COMPOSITION_INVALID";

    /// <summary>Dòng trùng khoá nghiệp vụ với một dòng khác TRONG CÙNG FILE.</summary>
    public const string DuplicateInFile = "DUPLICATE_IN_FILE";
}

/// <summary>Đọc và ghi cột JSON <c>ImportBatches.ErrorDetails</c>.</summary>
/// <remarks>
/// Serialize ở tầng Application chứ không ở Domain: entity chỉ giữ một chuỗi, và Domain không
/// tham chiếu thư viện nào (CLAUDE.md §2).
/// </remarks>
public static class ImportErrorDetails
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string? Serialize(IReadOnlyList<ImportRowError> errors) =>
        errors.Count == 0 ? null : JsonSerializer.Serialize(errors, Options);

    /// <summary>Trả về danh sách rỗng nếu cột <c>null</c> hoặc không parse được.</summary>
    public static IReadOnlyList<ImportRowError> Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];

        try
        {
            return JsonSerializer.Deserialize<List<ImportRowError>>(json, Options) ?? [];
        }
        catch (JsonException)
        {
            // Cột lỗi hỏng không được làm sập endpoint tra cứu trạng thái import: người gọi vẫn
            // cần biết lần import đó đã chạy xong hay chưa.
            return [];
        }
    }
}

/// <summary>Tên cột của hai loại file import.</summary>
/// <remarks>
/// Tên cột được so sau khi CHUẨN HOÁ (<see cref="SpreadsheetColumns.Normalize"/>), nên file viết
/// <c>"Student Code"</c>, <c>"student_code"</c> hay <c>"studentcode"</c> đều khớp.
/// </remarks>
public static class ImportColumns
{
    /// <summary>Cột của file danh sách giảng viên (FR-ACD-06).</summary>
    public static class Lecturer
    {
        public const string Email = "email";
        public const string LecturerCode = "lecturerCode";
        public const string FullName = "fullName";
        public const string Department = "department";

        /// <summary>Thiếu cột nào trong ba cột này thì cả file bị từ chối, không phải từng dòng.</summary>
        public static readonly IReadOnlyList<string> Required = [Email, LecturerCode, FullName];
    }

    /// <summary>
    /// Cột của file danh sách nhóm (FR-ACD-02). MỘT DÒNG = MỘT SINH VIÊN; các cột mức nhóm
    /// (<c>projectCode</c>, tên đề tài, GVHD) lặp lại ở mọi dòng của cùng một nhóm — đó là hình
    /// dạng file mà phòng đào tạo gửi.
    /// </summary>
    public static class Team
    {
        public const string ProjectCode = "projectCode";
        public const string NameEn = "nameEn";
        public const string NameVi = "nameVi";
        public const string Description = "description";

        public const string StudentEmail = "studentEmail";
        public const string StudentCode = "studentCode";
        public const string StudentFullName = "studentFullName";
        public const string Major = "major";
        public const string Cohort = "cohort";
        public const string IsLeader = "isLeader";

        /// <summary>GVHD chính — phải là giảng viên ĐÃ import (FR-ACD-06).</summary>
        public const string SupervisorEmail = "supervisorEmail";

        /// <summary>GVHD thứ hai, tuỳ chọn. Tối đa 2 GVHD mỗi nhóm (BR-13).</summary>
        public const string SecondSupervisorEmail = "secondSupervisorEmail";

        public static readonly IReadOnlyList<string> Required =
            [ProjectCode, NameEn, StudentEmail, StudentCode, StudentFullName, IsLeader];
    }
}

/// <summary>Đọc các giá trị thường gặp trong file import.</summary>
public static class ImportValueParser
{
    private static readonly string[] TrueValues = ["true", "1", "yes", "y", "x", "có", "co", "leader"];
    private static readonly string[] FalseValues = ["false", "0", "no", "n", "", "không", "khong"];

    /// <summary>
    /// Đọc một ô cờ yes/no. Nhận nhiều cách viết vì file do người làm: cột "isLeader" trong thực
    /// tế được điền <c>x</c>, <c>Yes</c>, <c>1</c> hay <c>Có</c>.
    /// </summary>
    public static bool? ParseFlag(string? value)
    {
        if (value is null) return false;

        var normalized = value.Trim().ToLowerInvariant();

        if (TrueValues.Contains(normalized)) return true;
        if (FalseValues.Contains(normalized)) return false;

        return null;
    }

    /// <summary>
    /// Email hợp lệ ở mức đủ dùng: có đúng một <c>@</c>, có phần tên và phần miền, phần miền có dấu chấm.
    /// </summary>
    /// <remarks>
    /// Không dùng regex RFC 5322 đầy đủ: nó dài, chậm và vẫn không chặn được email không tồn tại.
    /// Việc email có thật hay không được trả lời ở lần đăng nhập Google đầu tiên (FR-AUTH-01).
    /// </remarks>
    public static bool IsEmailShaped(string value)
    {
        var parts = value.Split('@');

        return parts.Length == 2
               && parts[0].Length > 0
               && parts[1].Contains('.')
               && !parts[1].StartsWith('.')
               && !parts[1].EndsWith('.');
    }
}
