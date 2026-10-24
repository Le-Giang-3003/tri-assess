using TriAssess.Domain.Common;

namespace TriAssess.Domain.Evidence;

/// <summary>
/// Tag tài liệu. Lookup, khoá chính là KHOÁ TỰ NHIÊN <see cref="Code"/> — Database Design §7.1.
/// </summary>
/// <remarks>
/// <para>
/// <b>Bảng này thuộc module EVD và được tạo cùng ACD</b> vì <c>RoundRequiredArtifactTypes</c> là
/// khoá ngoại trỏ tới nó: FR-ACD-04 khai <i>danh sách tài liệu bắt buộc</i> của một mốc bằng tập
/// tag, và tag phải tồn tại trước. FR-EVD-06 (quản lý tag) đến cùng module EVD.
/// </para>
/// <para>
/// CHỈ VÔ HIỆU HOÁ, không xoá (<see cref="IsActive"/>): tag đã dùng trong một mốc đã đóng vẫn phải
/// đọc được tên, nếu không thì hồ sơ minh chứng của kỳ cũ mất nhãn.
/// </para>
/// </remarks>
public class ArtifactType : IAuditable
{
    /// <summary>Khoá chính tự nhiên, ví dụ <c>Report3</c>, <c>Slide</c>.</summary>
    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public int SortOrder { get; set; }

    /// <summary>Chỉ tag đang hoạt động được chọn làm tài liệu bắt buộc của mốc (FR-ACD-04).</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Mã của 13 tag được seed — Database Design §7.1. Dùng hằng số thay vì chuỗi rời rạc để
/// seeder, validator và test không bao giờ lệch nhau.
/// </summary>
public static class ArtifactTypeCodes
{
    public const string Slide = "Slide";
    public const string Report1 = "Report1";
    public const string Report2 = "Report2";
    public const string Report3 = "Report3";
    public const string Report4 = "Report4";
    public const string Report5 = "Report5";
    public const string Report6 = "Report6";
    public const string TestReport = "TestReport";
    public const string ProjectTracking = "ProjectTracking";
    public const string DemoScript = "DemoScript";
    public const string Diagrams = "Diagrams";
    public const string SourcePackage = "SourcePackage";
    public const string DemoVideo = "DemoVideo";

    /// <summary>Theo đúng thứ tự seed (<c>SortOrder</c> = vị trí + 1).</summary>
    public static readonly IReadOnlyList<(string Code, string Name)> Seed =
    [
        (Slide, "Slide trình bày"),
        (Report1, "Report 1 — Project Introduction"),
        (Report2, "Report 2 — Project Management Plan"),
        (Report3, "Report 3 — Software Requirement Specification"),
        (Report4, "Report 4 — Software Design Description"),
        (Report5, "Report 5 — Software Testing Documentation"),
        (Report6, "Report 6 — Installation Guide"),
        (TestReport, "Báo cáo kiểm thử"),
        (ProjectTracking, "Project tracking"),
        (DemoScript, "Kịch bản demo"),
        (Diagrams, "Sơ đồ thiết kế"),
        (SourcePackage, "Gói mã nguồn"),
        (DemoVideo, "Video demo"),
    ];
}
