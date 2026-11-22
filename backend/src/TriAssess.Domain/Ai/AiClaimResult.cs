using TriAssess.Domain.Framework;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Ai;

/// <summary>
/// Câu trả lời của AI cho MỘT nhận định trong MỘT lần chạy. Khoá nghiệp vụ: <see cref="RunId"/> +
/// <see cref="ClaimDefinitionId"/> — Report 4 §2.3 bảng 51.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-AI-02 · Quy tắc: BR-22 (chỉ nhận định cấp nhóm) · BR-34 · NFR-15 (mọi nội dung AI
/// sinh ra phải có nhãn).
/// </para>
/// <para>
/// <b>Đây KHÔNG phải quan sát Industry.</b> Bảng này là bản ghi thô của nhà cung cấp — có độ tự
/// tin, lý do và vị trí minh chứng. Quan sát mà TRI-2 đọc là một dòng
/// <c>ClaimObservations</c> riêng với <c>Source = Industry</c> và <c>AiRunId</c> trỏ về đây. Tách
/// hai bảng có chủ ý: <c>ClaimObservations</c> giữ đúng MỘT giá trị trên MỘT thang chung cho cả ba
/// trụ, còn <see cref="Confidence"/> và <see cref="Rationale"/> chỉ có nghĩa với trụ AI. Gộp
/// chúng vào một bảng nghĩa là hai trụ kia có hai cột vĩnh viễn rỗng, và thuật toán đồng thuận
/// phải biết nguồn nào có độ tự tin — thứ nó không được phép biết.
/// </para>
/// <para>
/// <b><see cref="EvidenceLocations"/> là BẮT BUỘC</b> (FR-AI-02: <i>"at least one evidence
/// location"</i>). Một câu trả lời AI không chỉ được vào đâu trong tài liệu hay code thì người
/// xác nhận không kiểm lại được, và cả cơ chế <i>mọi nhận định của AI đều do người chốt</i>
/// (FR-AI-04) mất chỗ dựa.
/// </para>
/// </remarks>
public class AiClaimResult
{
    public int Id { get; set; }

    public int RunId { get; set; }

    public int ClaimDefinitionId { get; set; }

    /// <summary>
    /// Giá trị đã mã hoá theo <see cref="ClaimValueCoding"/> — cùng thang với
    /// <c>ClaimObservations.Value</c>. <c>null</c> khi AI không kết luận được.
    /// </summary>
    public decimal? Value { get; set; }

    /// <summary>Độ tự tin 0–1 do nhà cung cấp báo.</summary>
    /// <remarks>
    /// <b>Không</b> được dùng làm trọng số trong TRI-2: SRS §3.12.1 nói rõ ba trụ không bao giờ
    /// được bình quân, và một trọng số theo độ tự tin chính là một phép bình quân có ngụy trang.
    /// Nó ở đây để người xác nhận biết nên soi dòng nào trước.
    /// </remarks>
    public decimal? Confidence { get; set; }

    /// <summary>Lý do AI đưa ra giá trị đó, viết cho người đọc.</summary>
    public string? Rationale { get; set; }

    /// <summary>
    /// JSON mảng: file, dòng, mục tài liệu hoặc commit mà AI dựa vào. BẮT BUỘC có ≥ 1 phần tử.
    /// </summary>
    public string EvidenceLocations { get; set; } = null!;

    /// <summary>
    /// Luôn <c>true</c> — nhãn <i>AI-generated</i> của NFR-15.
    /// </summary>
    /// <remarks>
    /// Là một CỘT chứ không phải một hằng số ở tầng trình bày: NFR-15 yêu cầu nhãn đi cùng dữ
    /// liệu, nên bản ghi phải tự mang nó. Khi dữ liệu này được xuất ra bộ dữ liệu nghiên cứu
    /// (FR-RPT-05) thì nhãn vẫn còn, kể cả ngoài ngữ cảnh của API.
    /// </remarks>
    public bool IsAiGenerated { get; set; } = true;

    public AiAssessmentRun Run { get; set; } = null!;
    public ClaimDefinition ClaimDefinition { get; set; } = null!;
}

/// <summary>
/// Một nhận xét của AI trong một lần chạy, có thể gắn vào một nhận định. Khoá nghiệp vụ:
/// <see cref="RunId"/> + <see cref="Sequence"/> — Report 4 §2.3 bảng 52.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-AI-03, FR-AI-04 · Quy tắc: BR-22 · NFR-15 · NFR-22.
/// </para>
/// <para>
/// <b>Vòng người-chốt là lý do bảng này tồn tại riêng.</b> Mỗi dòng đi từ
/// <see cref="AiFindingStatuses.Open"/> sang <c>Confirmed</c> hoặc <c>Dismissed</c> cùng với
/// <see cref="ReviewedByUserId"/> và <see cref="ReviewedAt"/>, và tỉ lệ <c>Confirmed</c> trên tổng
/// số đã xét CHÍNH LÀ số đo độ chính xác mà NFR-22 yêu cầu. Không có cột trạng thái thì không có
/// cách nào đo, và FR-AI-04 trở thành một nút bấm không ghi lại gì.
/// </para>
/// <para>
/// <see cref="Sequence"/> nằm trong khoá nghiệp vụ thay vì một khoá tự nhiên theo nội dung: nhà
/// cung cấp có thể trả hai nhận xét cùng loại, cùng mức độ trên cùng một nhận định với hai lý do
/// khác nhau, và cả hai đều hợp lệ.
/// </para>
/// </remarks>
public class AiFinding
{
    public int Id { get; set; }

    public int RunId { get; set; }

    /// <summary>Thứ tự trong lần chạy, ≥ 1. Duy nhất trong một run.</summary>
    public int Sequence { get; set; }

    /// <summary>Nhận định mà nhận xét này gắn vào; <c>null</c> khi nó nói về cả bộ hồ sơ.</summary>
    public int? ClaimDefinitionId { get; set; }

    /// <summary><see cref="AiFindingTypes"/>.</summary>
    public string FindingType { get; set; } = null!;

    /// <summary><see cref="AiFindingSeverities"/>.</summary>
    public string Severity { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string Detail { get; set; } = null!;

    /// <summary>JSON mảng: vị trí minh chứng — cùng hình dạng với <see cref="AiClaimResult.EvidenceLocations"/>.</summary>
    public string Evidence { get; set; } = null!;

    /// <summary><see cref="AiFindingStatuses"/>.</summary>
    public string Status { get; set; } = AiFindingStatuses.Open;

    /// <summary><c>Users.Id</c> của người xác nhận hoặc bỏ qua (FR-AI-04).</summary>
    public int? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAt { get; set; }

    /// <summary>Ghi chú của người xét — tuỳ chọn ở cả hai hướng.</summary>
    public string? ReviewNote { get; set; }

    /// <summary>Luôn <c>true</c> — nhãn <i>AI-generated</i> của NFR-15.</summary>
    public bool IsAiGenerated { get; set; } = true;

    public AiAssessmentRun Run { get; set; } = null!;
    public ClaimDefinition? ClaimDefinition { get; set; }
    public User? ReviewedByUser { get; set; }

    /// <summary>Chưa ai xét — cửa của FR-AI-04.</summary>
    public bool IsOpen => Status == AiFindingStatuses.Open;
}

/// <summary>Ba loại nhận xét của AI — Report 4 §2.3 bảng 52, SRS FR-AI-03.</summary>
public static class AiFindingTypes
{
    /// <summary>Tài liệu và code nói khác nhau — loại nhận xét chính của FR-AI-02.</summary>
    public const string DocCodeInconsistency = "DocCodeInconsistency";

    /// <summary>Rủi ro của sản phẩm hoặc của tiến độ.</summary>
    public const string Risk = "Risk";

    /// <summary>Đề xuất cải thiện — KHÔNG kéo theo hệ quả nào về kết luận.</summary>
    public const string Recommendation = "Recommendation";

    public static readonly IReadOnlyList<string> All = [DocCodeInconsistency, Risk, Recommendation];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>Ba mức độ của một nhận xét — Report 4 §2.3 bảng 52.</summary>
/// <remarks>Thứ tự trong <see cref="All"/> là từ NHẸ lên NẶNG, để giao diện sắp nặng lên trước.</remarks>
public static class AiFindingSeverities
{
    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";

    /// <summary>Từ NHẸ lên NẶNG.</summary>
    public static readonly IReadOnlyList<string> All = [Low, Medium, High];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Ba trạng thái xét của một nhận xét — Report 4 §2.3 bảng 52, SRS FR-AI-04.
/// </summary>
/// <remarks>
/// Chủ sở hữu chuyển trạng thái: <b>FR-AI-03</b> tạo ở <see cref="Open"/>, <b>FR-AI-04</b> chuyển
/// sang <see cref="Confirmed"/> hoặc <see cref="Dismissed"/>. Một lần đã xét KHÔNG quay lại
/// <see cref="Open"/> — nếu quay lại được thì số đo của NFR-22 đổi theo mỗi lần ai đó đổi ý, và
/// không còn là một phép đo.
/// </remarks>
public static class AiFindingStatuses
{
    /// <summary>Chưa ai xét.</summary>
    public const string Open = "Open";

    /// <summary>Người xét đồng ý: nhận xét này đúng.</summary>
    public const string Confirmed = "Confirmed";

    /// <summary>Người xét bỏ qua: nhận xét này sai hoặc không liên quan.</summary>
    public const string Dismissed = "Dismissed";

    public static readonly IReadOnlyList<string> All = [Open, Confirmed, Dismissed];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);

    /// <summary>Đã được người xét chốt — mẫu số của NFR-22.</summary>
    public static bool IsReviewed(string? status) => status is Confirmed or Dismissed;
}
