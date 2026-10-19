using TriAssess.Domain.Identity;

namespace TriAssess.Domain.SystemConfig;

/// <summary>
/// Bằng chứng một người dùng đã xác nhận MỘT PHIÊN BẢN của thông báo xử lý dữ liệu.
/// Khoá chính: (<see cref="UserId"/>, <see cref="NoticeVersion"/>).
/// </summary>
/// <remarks>
/// Phục vụ: FR-USR-05 · Quy tắc: BR-38 — mọi người dùng phải xác nhận phiên bản HIỆN HÀNH
/// trước khi dùng hệ thống; mọi request trừ đăng nhập và chính endpoint thông báo đều bị
/// 403 PRIVACY_NOTICE_REQUIRED tới khi xác nhận.
/// <para>
/// Lưu theo từng phiên bản chứ không một cờ boolean: đây là bằng chứng rằng hệ thống được
/// phép gửi tài liệu và mã nguồn cho nhà cung cấp LLM mà không phải xin phép lại từng nhóm.
/// Bản ghi này KHÔNG xoá.
/// </para>
/// </remarks>
public class PrivacyNoticeAcknowledgement
{
    public int UserId { get; set; }
    public string NoticeVersion { get; set; } = null!;
    public DateTime AcknowledgedAt { get; set; }
    public string? IpAddress { get; set; }

    public User User { get; set; } = null!;
}
