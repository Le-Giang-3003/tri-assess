namespace TriAssess.Domain.SystemConfig;

/// <summary>
/// Cấu hình hệ thống dạng khoá–giá trị. Khoá chính là <see cref="Key"/> (khoá tự nhiên).
/// </summary>
/// <remarks>
/// Phục vụ: FR-USR-02, FR-AI-05, FR-USR-05.
/// <para>
/// SECRET KHÔNG BAO GIỜ được lưu ở đây (FR-USR-02, NFR-08) — client secret, connection string,
/// API key đều nằm ở biến môi trường hoặc kho bí mật.
/// </para>
/// </remarks>
public class SystemSetting
{
    public string Key { get; set; } = null!;
    public string Value { get; set; } = null!;
    public string? Description { get; set; }

    /// <summary>Khoá bắt buộc thì không xoá được — chỉ sửa giá trị.</summary>
    public bool IsRequired { get; set; }

    public int? UpdatedByUserId { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Các khoá cấu hình mà code đọc theo tên. Khai hằng số ở đây để không rải chuỗi rời rạc
/// khắp handler và seeder.
/// </summary>
public static class SystemSettingKeys
{
    /// <summary>Phiên bản thông báo xử lý dữ liệu đang hiệu lực (FR-USR-05, BR-38).</summary>
    public const string PrivacyNoticeVersion = "privacy.notice_version";

    /// <summary>Nội dung thông báo xử lý dữ liệu, định dạng Markdown (FR-USR-05).</summary>
    public const string PrivacyNoticeText = "privacy.notice_text";

    /// <summary>Thời điểm phiên bản thông báo hiện hành bắt đầu hiệu lực.</summary>
    public const string PrivacyNoticeEffectiveAt = "privacy.notice_effective_at";

    /// <summary>
    /// Giá trị MẶC ĐỊNH của <c>Terms.AiEnabled</c> khi tạo kỳ mới. Công tắc thật là theo kỳ
    /// (FR-AI-05, BR-34) và nằm ở bảng <c>Terms</c> — Database Design v3.8 §3.1.
    /// </summary>
    public const string AiEnabled = "ai.enabled";
}
