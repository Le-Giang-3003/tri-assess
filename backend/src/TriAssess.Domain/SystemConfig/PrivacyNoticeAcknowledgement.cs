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
/// Bản ghi này KHÔNG xoá. <see cref="NoticeVersion"/> và <see cref="AcknowledgedAt"/> không bao
/// giờ sửa; chỉ <see cref="ResearchConsent"/> được đổi.
/// </para>
/// </remarks>
public class PrivacyNoticeAcknowledgement
{
    public int UserId { get; set; }
    /// <summary>FK → <see cref="PrivacyNoticeVersion.Version"/>.</summary>
    public int NoticeVersion { get; set; }
    public DateTime AcknowledgedAt { get; set; }
    public string? IpAddress { get; set; }

    /// <summary>
    /// Đồng ý cho dữ liệu của mình được dùng trong nghiên cứu (RQ2) — tách khỏi việc xác nhận
    /// thông báo, KHÔNG bắt buộc và không chặn việc dùng hệ thống (FR-USR-05 [v1.1]).
    /// </summary>
    /// <remarks>
    /// Bản xác nhận có <see cref="AcknowledgedAt"/> mới nhất của người đó là bản hiệu lực; bộ dữ
    /// liệu nghiên cứu (FR-RPT-05) loại mọi dòng có người liên quan chưa đồng ý. Phiếu đăng ký
    /// v1.1 §3.3c: "Data come from platform logs of consenting participants".
    /// </remarks>
    public bool ResearchConsent { get; set; }

    public User User { get; set; } = null!;
    public PrivacyNoticeVersion Notice { get; set; } = null!;
}
