using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Evidence;

/// <summary>
/// Một PHIÊN BẢN đã tải lên của một tài liệu có tag. Khoá nghiệp vụ: <see cref="SubmissionId"/> +
/// <see cref="ArtifactTypeCode"/> + <see cref="Version"/> — Database Design §7.3.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-EVD-01, FR-EVD-02, FR-EVD-03, BR-17. <b>Bảng CHỈ THÊM</b>: tải lên lần nữa cùng
/// một tag sinh ra phiên bản mới, không sửa dòng cũ. Nhờ vậy hội đồng luôn truy được bản mà họ đã
/// xem, và một nhóm không thể lặng lẽ thay nội dung sau khi đã nộp.
/// </para>
/// <para>
/// Hoặc <see cref="StorageKey"/> hoặc <see cref="ExternalUrl"/> phải có giá trị (CHECK): phần lớn
/// tài liệu là file tải lên, nhưng video demo thường là một liên kết — bắt nhóm tải một video
/// 500 MB lên hệ thống là vô ích và vi phạm trần 50 MB của NFR-07.
/// </para>
/// </remarks>
public class SubmissionArtifact
{
    public int Id { get; set; }

    public int SubmissionId { get; set; }

    /// <summary>Tag chọn khi tải lên — <c>ArtifactTypes.Code</c>.</summary>
    public string ArtifactTypeCode { get; set; } = null!;

    /// <summary>
    /// Hệ thống gán: max của tag đó + 1, **dưới khoá dòng** (BR-17). Client không gửi field này.
    /// </summary>
    public int Version { get; set; }

    /// <summary>Tên gốc người dùng gửi lên; chỉ để đối chiếu, KHÔNG dùng làm tên trên đĩa.</summary>
    public string? FileName { get; set; }

    /// <summary>Khoá đọc lại file. <b>Không bao giờ</b> nằm dưới web root (NFR-07).</summary>
    public string? StorageKey { get; set; }

    /// <summary>Liên kết ngoài, ví dụ video demo.</summary>
    public string? ExternalUrl { get; set; }

    /// <summary>Xác định bằng CHỮ KÝ FILE, không bằng phần mở rộng (NFR-07).</summary>
    public string? ContentType { get; set; }

    public long? SizeBytes { get; set; }

    /// <summary>SHA-256 hex chữ thường, 64 ký tự. Kiểm lại khi tải xuống (NFR-12).</summary>
    public string? Sha256 { get; set; }

    /// <summary>Nhóm giải thích phiên bản này khác bản trước ở đâu.</summary>
    public string? ChangeNote { get; set; }

    /// <summary><c>Students.UserId</c> của leader đã tải lên (BR-05).</summary>
    public int UploadedByStudentId { get; set; }

    public DateTime CreatedAt { get; set; }

    public Submission Submission { get; set; } = null!;
    public ArtifactType ArtifactType { get; set; } = null!;
    public Student UploadedByStudent { get; set; } = null!;
}

/// <summary>
/// Luật của file minh chứng — `NFR-07`: loại được nhận, trần dung lượng, và việc xác định loại
/// bằng CHỮ KÝ FILE.
/// </summary>
/// <remarks>
/// <para>
/// Ở Domain vì đây là một bất biến của nghiệp vụ, không phải một ngưỡng cấu hình: NFR-07 nêu đúng
/// sáu loại và đúng một con số, và chúng là cam kết bảo mật — nới chúng qua cấu hình sẽ cho phép
/// một deployment nhận file thực thi mà không ai duyệt lại.
/// </para>
/// <para>
/// <b>Vì sao phải xem chữ ký file.</b> Phần mở rộng do client đặt, nên <c>virus.exe</c> đổi tên
/// thành <c>report.pdf</c> vẫn lọt nếu chỉ kiểm đuôi. Chữ ký (magic number) là thứ nằm trong chính
/// nội dung file.
/// </para>
/// </remarks>
public static class ArtifactFileRules
{
    /// <summary>Trần dung lượng một file — NFR-07.</summary>
    public const long MaxFileBytes = 50L * 1024 * 1024;

    /// <summary>Sáu loại được nhận — NFR-07.</summary>
    public static readonly IReadOnlyList<string> AllowedExtensions =
        [".pdf", ".docx", ".pptx", ".xlsx", ".md", ".zip"];

    /// <summary>Loại MIME tương ứng, dùng khi phục vụ file tải xuống.</summary>
    public static string ContentTypeFor(string extension) => extension.ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".md" => "text/markdown",
        ".zip" => "application/zip",
        _ => "application/octet-stream",
    };

    public static bool IsAllowedExtension(string? extension) =>
        extension is not null && AllowedExtensions.Contains(extension.ToLowerInvariant());

    /// <summary>
    /// Nội dung có khớp phần mở rộng không, xét theo CHỮ KÝ FILE (NFR-07).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>.docx</c>, <c>.pptx</c>, <c>.xlsx</c> và <c>.zip</c> dùng CÙNG chữ ký <c>PK\x03\x04</c>
    /// vì cả ba định dạng Office OpenXML thực chất là file ZIP. Phân biệt sâu hơn phải mở gói và
    /// đọc <c>[Content_Types].xml</c> — việc đó không làm ở đây: mục tiêu của NFR-07 là chặn một
    /// file thực thi đổi tên, không phải phân loại chính xác ba biến thể của một container.
    /// </para>
    /// <para>
    /// <c>.md</c> không có chữ ký nào — nó là văn bản thuần. Với nó, phép kiểm là "không chứa byte
    /// 0", vì byte 0 là dấu hiệu rõ nhất của một file nhị phân bị đổi tên thành <c>.md</c>.
    /// </para>
    /// </remarks>
    public static bool SignatureMatches(string extension, ReadOnlySpan<byte> header)
    {
        switch (extension.ToLowerInvariant())
        {
            case ".pdf":
                return StartsWith(header, "%PDF"u8);

            case ".docx":
            case ".pptx":
            case ".xlsx":
            case ".zip":
                // PK\x03\x04 là khối đầu của một ZIP; PK\x05\x06 và PK\x07\x08 là ZIP rỗng và ZIP
                // nhiều phần — nhận cả ba để không từ chối một gói hợp lệ.
                return header.Length >= 4
                    && header[0] == 0x50 && header[1] == 0x4B
                    && header[2] is 0x03 or 0x05 or 0x07
                    && header[3] is 0x04 or 0x06 or 0x08;

            case ".md":
                return !header.Contains((byte)0);

            default:
                return false;
        }
    }

    /// <summary>Số byte đầu cần đọc để kiểm chữ ký.</summary>
    public const int SignatureProbeBytes = 512;

    private static bool StartsWith(ReadOnlySpan<byte> header, ReadOnlySpan<byte> prefix) =>
        header.Length >= prefix.Length && header[..prefix.Length].SequenceEqual(prefix);
}

/// <summary>
/// Tên file do HỆ THỐNG sinh khi tải xuống — FR-EVD-03:
/// <c>{ProjectCode}_{Milestone}_{Tag}_v{N}.{ext}</c>.
/// </summary>
/// <remarks>
/// Hệ thống sinh tên chứ không trả tên gốc, vì tên gốc do nhóm đặt: hội đồng tải 30 file về một
/// thư mục và tất cả đều tên <c>Report3.docx</c> thì không ai biết file nào của nhóm nào. Tên sinh
/// ra mang đủ bốn thứ cần để phân biệt.
/// </remarks>
public static class ArtifactDownloadName
{
    public static string For(
        string projectCode,
        string milestoneType,
        string artifactTypeCode,
        int version,
        string? originalFileName)
    {
        var extension = Path.GetExtension(originalFileName ?? string.Empty);

        if (string.IsNullOrEmpty(extension)) extension = ".bin";

        return $"{Sanitize(projectCode)}_{Sanitize(milestoneType)}_{Sanitize(artifactTypeCode)}"
            + $"_v{version}{extension.ToLowerInvariant()}";
    }

    /// <summary>
    /// Bỏ mọi ký tự không an toàn cho tên file. Bốn thành phần đều đến từ dữ liệu của hệ thống,
    /// nhưng tên file đi vào header <c>Content-Disposition</c> nên nó không được chứa dấu nháy,
    /// dấu chấm phẩy hay ký tự đường dẫn.
    /// </summary>
    private static string Sanitize(string value)
    {
        var chars = value
            .Select(c => char.IsLetterOrDigit(c) || c is '-' or '.' ? c : '-')
            .ToArray();

        return new string(chars).Trim('-');
    }
}
