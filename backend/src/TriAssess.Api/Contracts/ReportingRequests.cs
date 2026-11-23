using TriAssess.Application.Common.Models;
using TriAssess.Application.Reporting.Common;

namespace TriAssess.Api.Contracts;

/// <summary>FR-RPT-02 · Yêu cầu xuất bản tổng hợp một mốc.</summary>
public sealed record StartRoundSummaryRequest
{
    /// <summary>Mốc cần tổng hợp.</summary>
    public int RoundId { get; init; }

    /// <summary><c>Xlsx</c> (mặc định) hoặc <c>Csv</c>.</summary>
    public string? Format { get; init; }
}

/// <summary>FR-RPT-05 · Yêu cầu xuất bộ dữ liệu nghiên cứu đã ẩn danh.</summary>
public sealed record StartResearchDatasetRequest
{
    /// <summary>Giới hạn về một kỳ, hoặc bỏ trống để lấy mọi kỳ.</summary>
    public int? TermId { get; init; }

    /// <summary>Giới hạn về một mốc, hoặc bỏ trống để lấy mọi mốc.</summary>
    public int? RoundId { get; init; }

    /// <summary><c>Xlsx</c> (mặc định) hoặc <c>Csv</c>.</summary>
    public string? Format { get; init; }
}

/// <summary>FR-RPT-02, FR-RPT-05 · Phân trang danh sách các lần xuất.</summary>
public sealed record ListReportExportsRequest
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

/// <summary>FR-RPT-04 · Lọc danh sách thông báo của chính mình.</summary>
public sealed record ListMyNotificationsRequest
{
    /// <summary><c>true</c> = chỉ thông báo chưa đọc.</summary>
    public bool UnreadOnly { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

/// <summary>FR-RPT-03 · Lọc kết quả đã công bố của chính mình.</summary>
public sealed record MyResultsRequest
{
    /// <summary>Giới hạn về một mốc, hoặc bỏ trống để lấy mọi mốc đã công bố.</summary>
    public int? RoundId { get; init; }
}

/// <summary>
/// FR-RPT-02, FR-RPT-05 · Định dạng mặc định khi client không gửi <c>format</c>.
/// </summary>
/// <remarks>
/// <c>Xlsx</c> vì đặc tả của cả hai FR nói "Excel file"; CSV là phần thêm. Mặc định ở controller chứ
/// không ở validator: validator phải từ chối một giá trị LẠ, còn một giá trị TRỐNG là lời mời dùng
/// mặc định — gộp hai việc đó sẽ làm `format: "xlsx"` viết thường cũng lọt qua.
/// </remarks>
public static class ReportRequestDefaults
{
    public static string FormatOrDefault(string? format) =>
        string.IsNullOrWhiteSpace(format) ? ReportExportFormats.Xlsx : format;
}
