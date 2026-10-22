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
/// <remarks>
/// Thông báo xử lý dữ liệu KHÔNG còn ở đây (Database Design v3.8): một khoá chỉ giữ được một phiên
/// bản, nên nội dung cũ mất khi đăng phiên bản mới — xem <see cref="PrivacyNoticeVersion"/>.
/// </remarks>
public static class SystemSettingKeys
{
    /// <summary>
    /// Giá trị MẶC ĐỊNH của <c>Terms.AiEnabled</c> khi tạo kỳ mới. Công tắc thật là theo kỳ
    /// (FR-AI-05, BR-34) và nằm ở bảng <c>Terms</c> — Database Design v3.8 §3.1.
    /// </summary>
    public const string AiEnabled = "ai.enabled";
}
