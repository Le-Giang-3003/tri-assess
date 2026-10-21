namespace TriAssess.Domain.SystemConfig;

/// <summary>
/// Một phiên bản của thông báo xử lý dữ liệu, lưu NGUYÊN VẸN. Khoá chính: <see cref="Version"/>.
/// </summary>
/// <remarks>
/// Phục vụ: FR-USR-05 · Quy tắc: BR-38. Bản xác nhận của người dùng là bằng chứng họ đã được
/// thông báo về MỘT NỘI DUNG cụ thể, nên nội dung của phiên bản cũ không bao giờ được mất —
/// lý do bảng này thay ba khoá <c>privacy.*</c> của <c>SystemSettings</c> (Database Design v3.8 §12.5).
/// <para>
/// Năm mục nội dung là năm thứ SRS bắt thông báo phải nêu; tách thành năm cột để việc "nêu đủ"
/// kiểm được bằng validator thay vì đọc Markdown tự do.
/// </para>
/// <para>
/// Không xoá dòng. Phiên bản chờ bị rút thì đánh dấu <see cref="WithdrawnAt"/>; số phiên bản đã cấp
/// không bao giờ dùng lại.
/// </para>
/// </remarks>
public class PrivacyNoticeVersion
{
    /// <summary>1, 2, 3… — cấp <c>max + 1</c> trong transaction.</summary>
    public int Version { get; set; }

    /// <summary>Mục 1 — lưu những dữ liệu gì.</summary>
    public string DataCollected { get; set; } = null!;

    /// <summary>Mục 2 — để làm gì.</summary>
    public string Purposes { get; set; } = null!;

    /// <summary>Mục 3 — lưu bao lâu.</summary>
    public string Retention { get; set; } = null!;

    /// <summary>Mục 4 — tài liệu và mã nguồn gửi cho nhà cung cấp LLM nào.</summary>
    public string LlmDisclosure { get; set; } = null!;

    /// <summary>Mục 5 — liên hệ ai.</summary>
    public string Contact { get; set; } = null!;

    /// <summary>Nội dung hiển thị, ghép từ năm mục lúc đăng và lưu lại để không đổi về sau.</summary>
    public string ContentMarkdown { get; set; } = null!;

    public DateTime EffectiveAt { get; set; }
    public DateTime PublishedAt { get; set; }

    /// <summary><c>null</c> với phiên bản seed lúc deploy.</summary>
    public int? PublishedByUserId { get; set; }

    public DateTime? WithdrawnAt { get; set; }
    public int? WithdrawnByUserId { get; set; }

    public bool IsWithdrawn => WithdrawnAt.HasValue;

    /// <summary>Đã tới thời điểm hiệu lực (bất kể đã bị phiên bản sau thay hay chưa).</summary>
    public bool HasTakenEffect(DateTime utcNow) => EffectiveAt <= utcNow;

    /// <summary>
    /// Ghép năm mục thành nội dung hiển thị theo khuôn cố định (api doc §4.1.10).
    /// </summary>
    public static string ComposeMarkdown(
        string dataCollected, string purposes, string retention, string llmDisclosure, string contact) =>
        $"""
        ## Dữ liệu được lưu

        {dataCollected.Trim()}

        ## Mục đích

        {purposes.Trim()}

        ## Thời hạn lưu

        {retention.Trim()}

        ## Dữ liệu gửi cho nhà cung cấp AI

        {llmDisclosure.Trim()}

        ## Liên hệ

        {contact.Trim()}
        """;
}
