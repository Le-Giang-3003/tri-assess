using System.Text.Json;

namespace TriAssess.Application.Reporting.Common;

/// <summary>Định dạng cho hai lần xuất của RPT.</summary>
/// <remarks>
/// Hai định dạng giống <c>FR-USR-06</c>: <c>Xlsx</c> cho người đọc, <c>Csv</c> cho ai muốn nạp vào
/// công cụ khác. Đặc tả <c>FR-RPT-02</c> chỉ nói "Excel file", nên <c>Xlsx</c> là mặc định; CSV là
/// phần thêm không tốn gì vì exporter đã phải dựng bảng phẳng.
/// </remarks>
public static class ReportExportFormats
{
    public const string Xlsx = "Xlsx";
    public const string Csv = "Csv";

    public static readonly IReadOnlyList<string> All = [Xlsx, Csv];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// FR-RPT-02 · Tham số của một lần xuất tổng hợp mốc, lưu ở <c>GeneratedReports.Parameters</c>.
/// </summary>
public sealed record RoundSummaryParameters(int RoundId, string Format)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static RoundSummaryParameters FromJson(string json) =>
        JsonSerializer.Deserialize<RoundSummaryParameters>(json, Json)
        ?? throw new InvalidOperationException("GeneratedReports.Parameters rỗng.");
}

/// <summary>
/// FR-RPT-05 · Tham số của một lần xuất bộ dữ liệu nghiên cứu.
/// </summary>
/// <param name="TermId">Giới hạn về một kỳ, hoặc <c>null</c> để lấy mọi kỳ.</param>
/// <param name="RoundId">Giới hạn về một mốc, hoặc <c>null</c>.</param>
public sealed record ResearchDatasetParameters(int? TermId, int? RoundId, string Format)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static ResearchDatasetParameters FromJson(string json) =>
        JsonSerializer.Deserialize<ResearchDatasetParameters>(json, Json)
        ?? throw new InvalidOperationException("GeneratedReports.Parameters rỗng.");
}

/// <summary>
/// FR-RPT-02 · Nội dung của bản tổng hợp mốc — <i>"Excel file of outcomes and action items"</i>.
/// </summary>
/// <remarks>
/// Là DTO thuần, không chứa gì của ClosedXML: exporter dịch nó ra file, và test của FR-RPT-02 kiểm
/// NỘI DUNG ở đây chứ không mở file xlsx ra đọc lại — cùng lý do với <c>IPermissionReportExporter</c>.
/// </remarks>
public sealed record RoundSummaryDto
{
    public required int RoundId { get; init; }

    public required string RoundName { get; init; }

    public required string TermCode { get; init; }

    public required string OutcomeMode { get; init; }

    public required DateTime GeneratedAt { get; init; }

    /// <summary>Một dòng cho mỗi nhóm có quyết định đã công bố.</summary>
    public required IReadOnlyList<RoundSummaryTeamRow> Teams { get; init; }

    /// <summary>Một dòng cho mỗi mục cần xử lý của các quyết định đó.</summary>
    public required IReadOnlyList<RoundSummaryActionItemRow> ActionItems { get; init; }
}

/// <summary>FR-RPT-02 · Một nhóm trong bản tổng hợp.</summary>
public sealed record RoundSummaryTeamRow
{
    public required string ProjectCode { get; init; }

    public required string TeamName { get; init; }

    /// <summary>Kết luận cuối do hội đồng chốt.</summary>
    public string? FinalOutcome { get; init; }

    /// <summary>Kết luận có hiệu lực — khác cột trên sau khi theo dõi hạn sửa thất bại.</summary>
    public string? EffectiveOutcome { get; init; }

    public string? OutcomeNote { get; init; }

    public DateTime? RevisionDueAt { get; init; }

    public string? FollowUpResult { get; init; }

    public required DateTime? PublishedAt { get; init; }

    /// <summary><c>true</c> khi công bố muộn so với hạn của mốc (<c>BR-29</c>).</summary>
    public required bool PublishedLate { get; init; }

    public required int MandatoryActionItems { get; init; }

    public required int OpenMandatoryActionItems { get; init; }

    /// <summary>Số nhận định còn ở trạng thái xung đột khi công bố.</summary>
    public required int ConflictClaims { get; init; }

    /// <summary>Điểm tổng trung bình của các sinh viên trong nhóm — <c>null</c> khi mốc không có điểm.</summary>
    public decimal? AverageTotalScore { get; init; }
}

/// <summary>FR-RPT-02 · Một mục cần xử lý trong bản tổng hợp.</summary>
public sealed record RoundSummaryActionItemRow
{
    public required string ProjectCode { get; init; }

    public required string Code { get; init; }

    public required string Priority { get; init; }

    public required string Title { get; init; }

    public DateTime? DueAt { get; init; }

    public required string Status { get; init; }

    /// <summary>Mã nhận định mà mục này nhằm sửa, nếu có.</summary>
    public string? ClaimCode { get; init; }

    public string? VerificationNote { get; init; }
}
