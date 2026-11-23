using TriAssess.Domain.Common;

namespace TriAssess.Domain.Framework;

/// <summary>
/// Một điều cần kiểm ở một mốc: cách đo và hệ quả. Khoá nghiệp vụ:
/// <see cref="FrameworkId"/> + <see cref="Code"/> — Database Design §5.2.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-FWK-01, FR-FWK-02, FR-TRI-02, FR-TRI-05 · Quy tắc: BR-21 (khung đã
/// <c>Published</c> là chỉ đọc) · BR-22 (nhận định <see cref="ClaimScopes.Individual"/> không có
/// nguồn Industry AI) · BR-35 (mức trần áp lên ai).
/// </para>
/// <para>
/// HAI CỘT DỄ NHẦM, và nhầm là làm sai BR-35: <see cref="Scope"/> trả lời <i>nhận định được ĐÁNH
/// GIÁ ở cấp nào</i>, còn <see cref="ConsequenceScope"/> trả lời <i>mức trần của nó ÁP LÊN AI</i>.
/// A1 và TC9 của khung 1.1 là <c>Individual</c> + <c>Team</c>: chấm từng người, cả nhóm chịu
/// (SRS §5.5.5).
/// </para>
/// </remarks>
public class ClaimDefinition : IAuditable
{
    public int Id { get; set; }

    public int FrameworkId { get; set; }

    /// <summary>Ví dụ <c>A1</c>, <c>B1</c>, <c>TC3</c>, <c>R1-04</c>. Duy nhất trong khung.</summary>
    public string Code { get; set; } = null!;

    /// <summary><see cref="ClaimCategories"/>.</summary>
    public string Category { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    /// <summary>Nhóm cần chuẩn bị gì — hiện trên màn hình ghi nhận.</summary>
    public string? GuidanceForTeams { get; set; }

    /// <summary><see cref="ClaimValueTypes"/>.</summary>
    public string ValueType { get; set; } = null!;

    /// <summary><see cref="ClaimScopes"/> — nhận định được ĐÁNH GIÁ ở cấp nào.</summary>
    public string Scope { get; set; } = null!;

    /// <summary><see cref="ClaimComparators"/>. Bắt buộc với YesNo và Number (FR-FWK-04).</summary>
    public string? Comparator { get; set; }

    /// <summary>Ví dụ 0.75 cho B1, 20 cho B2, 3 cho B3. Bắt buộc với YesNo và Number.</summary>
    public decimal? Threshold { get; set; }

    /// <summary>Chênh lệch tối đa giữa các nguồn vẫn tính là đồng thuận (FR-TRI-02).</summary>
    public decimal Tolerance { get; set; }

    /// <summary>TC3, TC7, TC9 của khung 1.1. Chỉ có nghĩa khi khung có mức trần.</summary>
    public bool IsCritical { get; set; }

    /// <summary><see cref="ClaimConsequenceScopes"/> — mức trần ÁP LÊN AI (BR-35).</summary>
    public string ConsequenceScope { get; set; } = ClaimConsequenceScopes.Team;

    /// <summary>Kết luận tốt nhất được phép khi YesNo/Number KHÔNG ĐẠT. <see cref="CeilingOutcomes"/>.</summary>
    public string? CeilingOnNotMet { get; set; }

    /// <summary>… khi Level là <c>NeedsRevision</c>.</summary>
    public string? CeilingOnNeedsRevision { get; set; }

    /// <summary>… khi Level là <c>Fail</c>.</summary>
    public string? CeilingOnFail { get; set; }

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public AssessmentFramework Framework { get; set; } = null!;

    /// <summary>Trụ nào xác minh nhận định này. Phải có ≥ 1 mới publish được (FR-FWK-04).</summary>
    public ICollection<ClaimSource> Sources { get; set; } = new List<ClaimSource>();

    /// <summary>Neo vào tiêu chuẩn — "standards reference register" của phiếu v1.1 (FR-FWK-03).</summary>
    public ICollection<ClaimStandardRef> StandardRefs { get; set; } = new List<ClaimStandardRef>();

    /// <summary>
    /// Nhận định có khai mức trần nào không. FR-FWK-04 chỉ cho mức trần ở khung
    /// <c>EligibilityCommittee</c>, nên đây là thứ lần kiểm trước publish đọc.
    /// </summary>
    public bool HasAnyCeiling =>
        CeilingOnNotMet is not null || CeilingOnNeedsRevision is not null || CeilingOnFail is not null;

    /// <summary>
    /// Nhận định KHÔNG phải Level thì phải có toán tử và ngưỡng mới publish được (FR-FWK-04) —
    /// không có chúng thì TRI-2 không biết giá trị nào là đạt.
    /// </summary>
    public bool NeedsComparatorAndThreshold => ValueType != ClaimValueTypes.Level;
}

/// <summary>
/// Trụ nào xác minh một nhận định, và trụ Industry đo nó thế nào. Khoá chính GHÉP
/// <see cref="ClaimDefinitionId"/> + <see cref="Source"/> — Database Design §5.3.
/// </summary>
/// <remarks>
/// Phục vụ: FR-FWK-02, BR-07 (ba trụ trên cùng một nhận định) · Quy tắc: BR-22.
/// Khoá chính ghép CHÍNH LÀ khoá nghiệp vụ: một nhận định không bao giờ có hai dòng cho cùng
/// một trụ, nên không cần cột <c>Id</c> riêng.
/// </remarks>
public class ClaimSource
{
    public int ClaimDefinitionId { get; set; }

    /// <summary><see cref="ClaimSourcePillars"/>.</summary>
    public string Source { get; set; } = null!;

    /// <summary>Kết quả ở <c>Pending</c> tới khi nguồn bắt buộc có giá trị (FR-TRI-02).</summary>
    public bool IsRequired { get; set; }

    /// <summary><see cref="ClaimSourceOrigins"/>.</summary>
    public string Origin { get; set; } = null!;

    /// <summary>
    /// Với <see cref="ClaimSourceOrigins.Derived"/>: rule key, metric key hoặc AI check key.
    /// Phải tồn tại trong <see cref="FrameworkCheckKeys"/> (FR-FWK-02).
    /// </summary>
    public string? CheckKey { get; set; }

    /// <summary>Chỉ <c>Derived</c> + Level: giá trị số quy thành <c>Pass</c> từ mức này.</summary>
    public decimal? PassThreshold { get; set; }

    /// <summary>… quy thành <c>Fail</c> từ mức này.</summary>
    public decimal? FailThreshold { get; set; }

    /// <summary>Người ghi nên nhìn vào đâu — hiện trên màn hình ghi nhận.</summary>
    public string? InputHint { get; set; }

    public ClaimDefinition ClaimDefinition { get; set; } = null!;
}

/// <summary>
/// Neo một nhận định vào tiêu chuẩn hoặc văn bản chính thức. Khoá nghiệp vụ:
/// <see cref="ClaimDefinitionId"/> + <see cref="Standard"/> + <see cref="Reference"/> —
/// Database Design §5.4.
/// </summary>
/// <remarks>
/// Tập dòng của bảng này CHÍNH LÀ "standards reference register" mà phiếu v1.1 §3.2f bàn giao —
/// nền của trụ "industry standard" và của RQ1. Phục vụ: FR-FWK-03 ⚠ SRS v1.0 §5.3 #25 (Report 3 bỏ) (function này
/// chỉ là <c>Should</c> trong khi register là sản phẩm bàn giao).
/// </remarks>
public class ClaimStandardRef
{
    public int Id { get; set; }

    public int ClaimDefinitionId { get; set; }

    /// <summary>Ví dụ <c>ISO/IEC 25010:2023</c>, <c>UML 2.5.1</c>, <c>Syllabus SEP490 ID 14085</c>.</summary>
    public string Standard { get; set; } = null!;

    /// <summary>Điều khoản hoặc mục trong tiêu chuẩn đó.</summary>
    public string Reference { get; set; } = null!;

    public string? Note { get; set; }

    public ClaimDefinition ClaimDefinition { get; set; } = null!;
}

/// <summary>Hai nhóm nhận định — Database Design §5.2.</summary>
/// <remarks>
/// Ở khung Review 1/2 thì <see cref="Condition"/> KHÔNG phải cổng xét điều kiện, vì hai khung đó
/// không có mức trần nào; nó chỉ giữ đúng ngữ nghĩa cột.
/// </remarks>
public static class ClaimCategories
{
    /// <summary>Điều kiện bắt buộc — nhóm A, B, C và S của khung 1.1.</summary>
    public const string Condition = "Condition";

    /// <summary>Tiêu chí đánh giá theo mức — TC1…TC9 của khung 1.1.</summary>
    public const string Criterion = "Criterion";

    public static readonly IReadOnlyList<string> All = [Condition, Criterion];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Ba kiểu giá trị của một nhận định — Database Design §5.2, SRS §3.12.1.</summary>
/// <remarks>
/// Thang số chung của TRI-2: Level là <c>Pass</c> 2 · <c>NeedsRevision</c> 1 · <c>Fail</c> 0 ·
/// YesNo là 1 / 0 · Number là giá trị thật. Một thang duy nhất nên MỘT thuật toán so sánh xử lý
/// được cả ba kiểu.
/// </remarks>
public static class ClaimValueTypes
{
    /// <summary>Ba mức Đạt / Cần sửa / Không đạt.</summary>
    public const string Level = "Level";

    /// <summary>Có / không.</summary>
    public const string YesNo = "YesNo";

    /// <summary>Giá trị số, so với <see cref="ClaimDefinition.Threshold"/>.</summary>
    public const string Number = "Number";

    public static readonly IReadOnlyList<string> All = [Level, YesNo, Number];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Nhận định được ĐÁNH GIÁ ở cấp nào — Database Design §5.2.</summary>
public static class ClaimScopes
{
    /// <summary>Một giá trị cho cả nhóm.</summary>
    public const string Team = "Team";

    /// <summary>Một giá trị cho từng sinh viên.</summary>
    public const string Individual = "Individual";

    public static readonly IReadOnlyList<string> All = [Team, Individual];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Mức trần của nhận định ÁP LÊN AI — Database Design §5.2, BR-35.</summary>
public static class ClaimConsequenceScopes
{
    /// <summary>Cả nhóm chịu — A1 và TC9 của khung 1.1 dùng giá trị này dù chấm từng người.</summary>
    public const string Team = "Team";

    /// <summary>Chỉ sinh viên đó — A3, S1, S2.</summary>
    public const string Student = "Student";

    public static readonly IReadOnlyList<string> All = [Team, Student];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Toán tử so sánh của nhận định YesNo và Number — Database Design §5.2.</summary>
public static class ClaimComparators
{
    /// <summary>Đạt khi giá trị ≥ ngưỡng — B1 (≥ 75%), B2 (≥ 20 use case).</summary>
    public const string Gte = "Gte";

    /// <summary>Đạt khi giá trị ≤ ngưỡng — B3 (≤ 3 lỗi logic), B4 (≤ 1 show-stopper).</summary>
    public const string Lte = "Lte";

    public static readonly IReadOnlyList<string> All = [Gte, Lte];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Bốn kết luận được phép làm mức trần — Database Design §5.2. <c>null</c> ở cột mức trần nghĩa
/// là nhận định KHÔNG ảnh hưởng tới kết luận.
/// </summary>
/// <remarks>
/// Thứ tự trong <see cref="All"/> là từ TỐT xuống XẤU, và quy tắc "mức thấp nhất" của FR-TRI-05
/// dựa vào đúng thứ tự này. Đừng sắp lại.
/// </remarks>
public static class CeilingOutcomes
{
    public const string Pass = "Pass";
    public const string PassWithRevisions = "PassWithRevisions";
    public const string RetakeDefense2 = "RetakeDefense2";
    public const string Redo = "Redo";

    /// <summary>Từ TỐT xuống XẤU.</summary>
    public static readonly IReadOnlyList<string> All = [Pass, PassWithRevisions, RetakeDefense2, Redo];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Ba trụ bằng chứng — Database Design §5.3, BR-07.</summary>
public static class ClaimSourcePillars
{
    /// <summary>GVHD — người theo nhóm suốt kỳ.</summary>
    public const string Internal = "Internal";

    /// <summary>Hội đồng — người đọc hồ sơ lần đầu.</summary>
    public const string External = "External";

    /// <summary>Dữ liệu và công cụ: Analytics, quy tắc hệ thống, AI.</summary>
    public const string Industry = "Industry";

    public static readonly IReadOnlyList<string> All = [Internal, External, Industry];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Quan sát của một trụ đến từ đâu — Database Design §5.3.</summary>
public static class ClaimSourceOrigins
{
    /// <summary>Người ghi trực tiếp.</summary>
    public const string Manual = "Manual";

    /// <summary>
    /// Tính từ dữ liệu có cấu trúc hoặc từ công cụ. Phải có <see cref="ClaimSource.CheckKey"/>,
    /// nếu không thì nguồn này sẽ âm thầm không bao giờ sinh quan sát nào.
    /// </summary>
    public const string Derived = "Derived";

    public static readonly IReadOnlyList<string> All = [Manual, Derived];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
