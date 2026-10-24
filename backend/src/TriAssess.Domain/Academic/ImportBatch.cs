using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Academic;

/// <summary>
/// Một lần import Excel: danh sách nhóm của kỳ, hoặc danh sách giảng viên — Database Design §3.2.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-ACD-02, FR-ACD-06, BR-20 (mọi tài khoản sinh ra từ import).
/// </para>
/// <para>
/// <see cref="StorageKey"/> giữ lại FILE GỐC: khi có tranh chấp ("tôi đã gửi đúng danh sách"),
/// bảng này một mình không đủ — phải đối chiếu được với chính file đã nạp.
/// </para>
/// </remarks>
public class ImportBatch
{
    public int Id { get; set; }

    /// <summary><see cref="ImportTypes"/>.</summary>
    public string ImportType { get; set; } = null!;

    /// <summary>BẮT BUỘC với <see cref="ImportTypes.TeamList"/>; danh sách giảng viên không thuộc kỳ nào.</summary>
    public int? TermId { get; set; }

    public string FileName { get; set; } = null!;

    /// <summary>Đường dẫn tới file gốc đã lưu.</summary>
    public string StorageKey { get; set; } = null!;

    public int ImportedByUserId { get; set; }

    /// <summary><see cref="ImportBatchStatuses"/>.</summary>
    public string Status { get; set; } = ImportBatchStatuses.Processing;

    public int TotalRows { get; set; }
    public int SucceededRows { get; set; }
    public int FailedRows { get; set; }

    /// <summary>
    /// JSON: số dòng và lý do của từng dòng lỗi. FR-ACD-02 yêu cầu báo lỗi THEO DÒNG và dòng hợp
    /// lệ vẫn được import, nên đây là phần quan trọng nhất của bản ghi, không phải phần phụ.
    /// </summary>
    public string? ErrorDetails { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Term? Term { get; set; }
    public User ImportedByUser { get; set; } = null!;
}

/// <summary>Hai loại import — Database Design §3.2.</summary>
public static class ImportTypes
{
    /// <summary>Danh sách nhóm của một kỳ (FR-ACD-02). Bắt buộc có <c>TermId</c>.</summary>
    public const string TeamList = "TeamList";

    /// <summary>Danh sách giảng viên (FR-ACD-06). Không thuộc kỳ nào.</summary>
    public const string LecturerList = "LecturerList";

    public static readonly IReadOnlyList<string> All = [TeamList, LecturerList];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Ba trạng thái của một lần import — Database Design §3.2.</summary>
public static class ImportBatchStatuses
{
    /// <summary>Đang xử lý. Endpoint trả <c>202</c> rồi client poll (api doc §1.10).</summary>
    public const string Processing = "Processing";

    /// <summary>
    /// Đã xử lý xong. CÓ THỂ VẪN CÓ DÒNG LỖI: <c>Completed</c> nghĩa là đã chạy hết file, không
    /// nghĩa là mọi dòng đều vào được (FR-ACD-02).
    /// </summary>
    public const string Completed = "Completed";

    /// <summary>Không đọc được file, hoặc lỗi hệ thống giữa đường — không dòng nào được ghi.</summary>
    public const string Failed = "Failed";

    public static readonly IReadOnlyList<string> All = [Processing, Completed, Failed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
