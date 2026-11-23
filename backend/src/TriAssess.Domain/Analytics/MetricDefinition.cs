using TriAssess.Domain.Framework;

namespace TriAssess.Domain.Analytics;

/// <summary>
/// Định nghĩa CÔNG BỐ của một số đo (ISO/IEC/IEEE 15939). Khoá nghiệp vụ: <see cref="Key"/> —
/// Database Design §10.1.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-ANL-01…04 · Quy tắc: BR-08 (công cụ chỉ cung cấp bằng chứng, không kết luận).
/// </para>
/// <para>
/// <b>Vì sao định nghĩa phải nằm trong database và phải trả ra được qua API.</b> FR-ANL-03 đòi
/// <i>"mỗi metric có một định nghĩa công bố: công thức, đơn vị, hướng tốt, nhận định nó nuôi"</i>.
/// Một con số trước hội đồng mà không ai đọc được công thức của nó thì không phải bằng chứng —
/// nhóm không phản biện được, và trụ Industry mất tính kiểm chứng vốn là lý do nó tồn tại.
/// </para>
/// <para>
/// <b>"Nhận định nó nuôi" KHÔNG lưu ở đây</b> mà suy ra từ <c>ClaimSources.CheckKey = Key</c>:
/// nhận định thuộc từng phiên bản khung, nên cùng một metric nuôi nhận định khác nhau ở hai khung
/// khác nhau (Database Design §10.1). Lưu ở đây sẽ buộc phải sửa danh mục mỗi lần PM tạo một
/// phiên bản khung mới.
/// </para>
/// <para>
/// Bảng được seed bằng <c>HasData</c> từ <see cref="MetricCatalog"/>: thêm một metric là viết
/// code tính nó, nên danh mục đi cùng một lần deploy. Đây KHÔNG phải ngưỡng mà NFR-21 cấm —
/// ngưỡng của từng nhận định vẫn ở <c>ClaimSources.PassThreshold</c>.
/// </para>
/// </remarks>
public class MetricDefinition
{
    /// <summary>Khoá chính — cùng tập giá trị với <see cref="FrameworkCheckKeys.MetricKeys"/>.</summary>
    public string Key { get; set; } = null!;

    public string Name { get; set; } = null!;

    /// <summary>Đơn vị (<c>percent</c>, <c>week</c>, …); <c>null</c> = số không đơn vị.</summary>
    public string? Unit { get; set; }

    /// <summary><see cref="MetricProviders"/> — công cụ nào đo.</summary>
    public string Provider { get; set; } = null!;

    /// <summary><see cref="MetricScopes"/> — đo cho cả nhóm hay cho từng sinh viên.</summary>
    public string Scope { get; set; } = null!;

    /// <summary>Hướng tốt: <c>true</c> = cao hơn thì tốt hơn.</summary>
    public bool HigherIsBetter { get; set; }

    /// <summary>CÔNG THỨC tính, viết cho người đọc — phần bắt buộc của định nghĩa công bố.</summary>
    public string Description { get; set; } = null!;
}

/// <summary>Ba công cụ đo — Database Design §10.1, SRS §4.1 interface 2–4.</summary>
public static class MetricProviders
{
    /// <summary>GitHub API: commit và pull request.</summary>
    public const string GitHub = "GitHub";

    /// <summary>SonarQube Web API: số đo chất lượng mã.</summary>
    public const string SonarQube = "SonarQube";

    /// <summary>Báo cáo Cobertura XML do CI của nhóm sinh ra.</summary>
    public const string Coverage = "Coverage";

    public static readonly IReadOnlyList<string> All = [GitHub, SonarQube, Coverage];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Phạm vi của một số đo — Database Design §10.1.
/// </summary>
/// <remarks>
/// Trùng tên với <see cref="ClaimScopes"/> nhưng là một thứ khác và không được dùng lẫn: phạm vi
/// của metric nói <i>số đo tính cho ai</i>, phạm vi của nhận định nói <i>nhận định chấm cho ai</i>.
/// Một metric <see cref="Team"/> vẫn nuôi được một nhận định <c>Individual</c> (và ngược lại là
/// không, vì không có cách chia một số của cả nhóm cho từng người mà vẫn đúng).
/// </remarks>
public static class MetricScopes
{
    /// <summary>Một giá trị cho cả nhóm — <c>MetricValues.StudentId</c> là <c>null</c>.</summary>
    public const string Team = "Team";

    /// <summary>Một giá trị cho mỗi sinh viên.</summary>
    public const string Individual = "Individual";

    public static readonly IReadOnlyList<string> All = [Team, Individual];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Sáu metric mà Analytics Engine hiện thực, kèm định nghĩa công bố của từng cái — giá trị SEED
/// của <see cref="MetricDefinition"/> (FR-ANL-03).
/// </summary>
/// <remarks>
/// <para>
/// Danh sách này phải khớp <see cref="FrameworkCheckKeys.MetricKeys"/> ĐÚNG MỘT–MỘT, và
/// <c>MetricCatalogTests</c> kiểm điều đó. Lý do: <c>FrameworkCheckKeys.IsKnown</c> chấp nhận một
/// key khi PM khai nguồn dẫn xuất (FR-FWK-02), nên một key có trong danh mục khung mà không có
/// phép tính phía sau sẽ làm nhận định đứng ở <c>Pending</c> mãi mà không ai biết tại sao.
/// </para>
/// <para>
/// <see cref="MetricCommitWeekConcentrationWeeks"/> là con số duy nhất ở đây nhìn giống ngưỡng,
/// nhưng nó là phần ĐỊNH NGHĨA của metric chứ không phải mức đạt: <i>"tỉ lệ commit rơi vào 3 tuần
/// cuối"</i> — ngưỡng *bao nhiêu phần trăm là quá tập trung* vẫn ở
/// <c>ClaimSources.PassThreshold</c> của TC2, PM sửa được (NFR-21, SRS §5.4 #4).
/// </para>
/// </remarks>
public static class MetricCatalog
{
    /// <summary>Số tuần cuối mà <c>commit_week_concentration</c> đo — phần định nghĩa của metric.</summary>
    public const int MetricCommitWeekConcentrationWeeks = 3;

    /// <summary>Sáu metric của Analytics Engine, theo thứ tự nhận định mà chúng nuôi.</summary>
    public static readonly IReadOnlyList<MetricDefinitionSeed> Seed =
    [
        new(
            FrameworkCheckKeys.MetricCommitShare,
            "Tỉ lệ commit của sinh viên",
            Unit: "percent",
            MetricProviders.GitHub,
            MetricScopes.Individual,
            HigherIsBetter: true,
            "Số commit KHÔNG phải merge của sinh viên (ghép theo GitHub username) chia tổng số "
            + "commit không phải merge của nhóm, × 100. Commit merge bị loại vì chúng không mang "
            + "thay đổi của riêng ai (FR-ANL-03). Nuôi nhận định C4 và R2-05."),

        new(
            FrameworkCheckKeys.MetricOwnedPathCommitShare,
            "Tỉ lệ commit trong đường dẫn đã khai phụ trách",
            Unit: "percent",
            MetricProviders.GitHub,
            MetricScopes.Individual,
            HigherIsBetter: true,
            "Số commit không phải merge của sinh viên chia tổng số commit không phải merge của "
            + "nhóm, tính TRÊN TẬP commit chạm vào các mẫu glob mà chính sinh viên đó khai ở bảng "
            + "đóng góp (FR-OBS-02), × 100. Khai mà để trống `ownedPaths` thì metric này không có "
            + "giá trị. Nuôi nhận định A1."),

        new(
            FrameworkCheckKeys.MetricCommitWeekConcentration,
            "Tỉ lệ commit dồn vào ba tuần cuối",
            Unit: "percent",
            MetricProviders.GitHub,
            MetricScopes.Team,
            HigherIsBetter: false,
            $"Số commit không phải merge trong {MetricCommitWeekConcentrationWeeks} tuần cuối "
            + "trước mốc chụp, chia tổng số commit không phải merge của nhóm, × 100. Cao nghĩa là "
            + "nhóm làm dồn cuối kỳ. Nuôi nhận định TC2."),

        new(
            FrameworkCheckKeys.MetricActiveWeeks,
            "Số tuần có commit",
            Unit: "week",
            MetricProviders.GitHub,
            MetricScopes.Team,
            HigherIsBetter: true,
            "Số tuần ISO khác nhau có ít nhất một commit không phải merge, tính từ commit đầu tiên "
            + "tới mốc chụp. Nuôi nhận định TC2 và quy tắc cảnh báo sớm (FR-ANL-04)."),

        new(
            FrameworkCheckKeys.MetricPrReviewRatio,
            "Tỉ lệ pull request có review",
            Unit: "percent",
            MetricProviders.GitHub,
            MetricScopes.Team,
            HigherIsBetter: true,
            "Số pull request có ít nhất một review chia tổng số pull request đã đồng bộ, × 100. "
            + "Nhóm không dùng pull request thì metric này không có giá trị, KHÔNG phải 0 — "
            + "\"không dùng\" và \"dùng mà không ai review\" là hai việc khác nhau. Tham khảo cho "
            + "nhận định TC2."),

        new(
            FrameworkCheckKeys.MetricLineCoverage,
            "Độ phủ dòng",
            Unit: "percent",
            MetricProviders.Coverage,
            MetricScopes.Team,
            HigherIsBetter: true,
            "Độ phủ dòng đọc từ báo cáo Cobertura XML mà CI của nhóm sinh ra, tại commit đã niêm "
            + "phong. Chưa có nguồn phủ thì metric này không có giá trị (BR-34). Tham khảo cho "
            + "nhận định TC5."),
    ];

    /// <summary>Metric này có trong danh mục không.</summary>
    public static bool IsKnown(string? key) =>
        key is not null && Seed.Any(m => m.Key == key);

    /// <summary>Phạm vi của một metric, hoặc <c>null</c> nếu key không có trong danh mục.</summary>
    public static string? ScopeOf(string? key) =>
        Seed.FirstOrDefault(m => m.Key == key)?.Scope;
}

/// <summary>Một metric trong bộ seed của danh mục.</summary>
/// <param name="Key">Khoá, trùng một giá trị của <see cref="FrameworkCheckKeys.MetricKeys"/>.</param>
/// <param name="Name">Tên hiển thị.</param>
/// <param name="Unit">Đơn vị; <c>null</c> = không đơn vị.</param>
/// <param name="Provider"><see cref="MetricProviders"/>.</param>
/// <param name="Scope"><see cref="MetricScopes"/>.</param>
/// <param name="HigherIsBetter">Hướng tốt.</param>
/// <param name="Description">Công thức, viết cho người đọc.</param>
public sealed record MetricDefinitionSeed(
    string Key,
    string Name,
    string? Unit,
    string Provider,
    string Scope,
    bool HigherIsBetter,
    string Description);
