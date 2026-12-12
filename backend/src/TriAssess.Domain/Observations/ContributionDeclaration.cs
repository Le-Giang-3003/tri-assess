using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Observations;

/// <summary>
/// Một dòng của bảng đóng góp mà nhóm khai cho một mốc. Khoá nghiệp vụ: <see cref="TeamId"/> +
/// <see cref="RoundId"/> + <see cref="StudentId"/> — Database Design §8.2.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-OBS-02 · Nuôi nhận định <c>C4</c>, <c>A1</c>, <c>R2-05</c> · Quy tắc: BR-05
/// (chỉ leader khai).
/// </para>
/// <para>
/// <see cref="OwnedPaths"/> là thứ làm bảng này khác một bảng phân công thông thường: nó biến
/// lời khai <i>"tôi làm phần X"</i> thành một tập mẫu glob mà Analytics đối chiếu được với commit
/// thật (<c>owned_path_commit_share</c>), và đó chính là đường kiểm nhận định <c>A1</c> — từng
/// người chứng minh được phần của mình. Khai mà để trống cột này thì <c>A1</c> không có bằng
/// chứng Industry nào.
/// </para>
/// </remarks>
public class ContributionDeclaration : IAuditable
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    public int RoundId { get; set; }

    /// <summary><c>Students.UserId</c>.</summary>
    public int StudentId { get; set; }

    /// <summary>Ví dụ <c>Team Leader</c>, <c>BA/Tester</c>.</summary>
    public string RoleTitle { get; set; } = null!;

    /// <summary>Module phụ trách.</summary>
    public string? DevelopmentWork { get; set; }

    /// <summary>Mục báo cáo phụ trách.</summary>
    public string? DocumentationWork { get; set; }

    /// <summary>
    /// Mẫu glob, MỖI DÒNG MỘT MẪU (ví dụ <c>backend/src/Scheduling/**</c>) — dùng cho nhận định
    /// <c>A1</c>.
    /// </summary>
    public string? OwnedPaths { get; set; }

    public decimal ManHours { get; set; }

    /// <summary>0–100; <i>(app)</i> tổng theo nhóm và mốc đúng bằng 100 — xem <see cref="ContributionRules"/>.</summary>
    public decimal SharePercent { get; set; }

    /// <summary>Giải thích chênh lệch lớn giữa các thành viên.</summary>
    public string? Note { get; set; }

    /// <summary>GVHD xác nhận cả bảng qua FR-OBS-01.</summary>
    public DateTime? SupervisorConfirmedAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public AssessmentRound Round { get; set; } = null!;
    public Student Student { get; set; } = null!;

    /// <summary>Các mẫu glob đã tách dòng và bỏ dòng trắng.</summary>
    public IReadOnlyList<string> OwnedPathPatterns => ContributionRules.ParseOwnedPaths(OwnedPaths);
}

/// <summary>
/// Hình dạng mà MỘT bảng đóng góp hoàn chỉnh phải thoả (FR-OBS-02).
/// </summary>
/// <remarks>
/// <para>
/// Ở Domain vì <i>"tổng tỉ lệ = 100"</i> là một phép tính thuần trên tập dòng, không cần truy vấn
/// gì thêm; và vì hai nơi phải cho cùng câu trả lời — đường ghi của FR-OBS-02 và lần đọc của
/// FR-OBS-01 khi GVHD xác nhận. Nếu GVHD xác nhận được một bảng tổng 97 thì nhận định <c>C4</c>
/// so tỉ lệ khai với tỉ lệ commit trên một mẫu số sai.
/// </para>
/// <para>
/// <see cref="SharePercentTolerance"/> KHÔNG phải ngưỡng nghiệp vụ mà NFR-21 cấm: nó chỉ tồn tại
/// vì tỉ lệ chia cho 3 người là 33.33 × 3 = 99.99. Đây là dung sai của phép làm tròn hai chữ số
/// thập phân — đúng bằng độ chính xác mà cột <c>decimal(5,2)</c> lưu được.
/// </para>
/// </remarks>
public static class ContributionRules
{
    /// <summary>Tổng tỉ lệ bắt buộc của một bảng đóng góp.</summary>
    public const decimal RequiredTotalSharePercent = 100m;

    /// <summary>Dung sai làm tròn của tổng tỉ lệ — xem phần ghi chú của lớp.</summary>
    public const decimal SharePercentTolerance = 0.05m;

    /// <summary>Tổng tỉ lệ đã đạt 100 (trong dung sai làm tròn) chưa.</summary>
    public static bool IsTotalShareValid(decimal totalSharePercent) =>
        Math.Abs(totalSharePercent - RequiredTotalSharePercent) <= SharePercentTolerance;

    /// <summary>
    /// Tách <see cref="ContributionDeclaration.OwnedPaths"/> thành các mẫu glob đã chuẩn hoá.
    /// </summary>
    /// <remarks>
    /// Chấp nhận cả <c>\n</c> và <c>\r\n</c> vì giá trị đến từ một textarea của trình duyệt, và
    /// hai hệ điều hành gửi hai kiểu xuống dòng khác nhau.
    /// </remarks>
    public static IReadOnlyList<string> ParseOwnedPaths(string? ownedPaths) =>
        string.IsNullOrWhiteSpace(ownedPaths)
            ? []
            : ownedPaths
                // `new[]` chứ KHÔNG phải collection expression: với collection expression,
                // Roslyn của SDK 8.0.1xx báo CS0121 ambiguous giữa
                // `Split(char[]?, StringSplitOptions)` và `Split(string?, StringSplitOptions)`,
                // nên ai còn SDK 8 đời đầu thì KHÔNG build được Domain. SDK 8.0.428 (CI dùng) và
                // 9.x đã sửa, nhưng `new[]` thì mọi phiên bản đều bind đúng một overload.
                .Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.Ordinal)
                .ToList();
}
