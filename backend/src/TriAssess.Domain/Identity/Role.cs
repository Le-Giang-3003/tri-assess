namespace TriAssess.Domain.Identity;

/// <summary>
/// Bốn account role cố định, seed lúc deploy. Khoá nghiệp vụ: <see cref="Name"/>.
/// </summary>
/// <remarks>
/// Phục vụ: FR-USR-01 · Quy tắc: BR-01 — Lecturer là account role, còn supervisor / reviewer /
/// chair / secretary là PHÂN CÔNG theo nhóm và theo mốc, không phải role.
/// </remarks>
public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

/// <summary>
/// Tên và id của bốn account role. Dùng hằng số ở đây thay vì chuỗi rời rạc trong code,
/// để <c>[Authorize(Roles = ...)]</c> và seeder không bao giờ lệch nhau.
/// </summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string ProgramManager = "ProgramManager";
    public const string Lecturer = "Lecturer";
    public const string Student = "Student";

    /// <summary>Id seed, khớp Database Design §2: 1 Admin · 2 ProgramManager · 3 Lecturer · 4 Student.</summary>
    public static class Ids
    {
        public const int Admin = 1;
        public const int ProgramManager = 2;
        public const int Lecturer = 3;
        public const int Student = 4;
    }

    public static readonly IReadOnlyDictionary<int, string> ById = new Dictionary<int, string>
    {
        [Ids.Admin] = Admin,
        [Ids.ProgramManager] = ProgramManager,
        [Ids.Lecturer] = Lecturer,
        [Ids.Student] = Student,
    };
}
