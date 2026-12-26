using TriAssess.Domain.Identity;

namespace TriAssess.Domain.SystemConfig;

/// <summary>
/// Một thông báo TRONG ỨNG DỤNG của một người dùng — Database Design §12.2.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ <c>FR-RPT-04</c> (11 sự kiện chính) và <c>FR-ANL-04</c> (cảnh báo sớm).
/// </para>
/// <para>
/// <b>Vì sao có bảng này khi đã có email.</b> Thư gửi đi không có hàng đợi gửi lại: một đợt SMTP
/// chết là một đợt thư mất, và <c>SmtpEmailSender</c> chỉ ghi log mức <c>Error</c> chứ không ném.
/// Dòng trong bảng này là đường thứ hai và được ghi bằng một lần lưu RIÊNG, không đi qua SMTP, nên
/// nhà cung cấp thư lỗi KHÔNG làm mất thông báo (<c>FR-RPT-04</c>).
/// </para>
/// <para>
/// <b>Ghi SAU khi dữ liệu đã commit</b>, cùng chỗ với email: người nhận của 11 sự kiện được tính
/// bởi <c>ScheduleNotifier</c> và <c>DecisionNotifier</c>, và hai chỗ đó chạy sau
/// <c>SaveChangesAsync</c> của command (CLAUDE.md §2.5 — không gọi dịch vụ ngoài trong transaction
/// đang giữ khoá). Hệ quả phải biết: nếu tiến trình chết đúng giữa hai lần lưu thì thông báo không
/// có, trong khi dữ liệu đã đổi. Chấp nhận được vì thông báo chỉ là đường DẪN tới dữ liệu — kết quả
/// thật luôn đọc được ở <c>FR-RPT-03</c> và màn hình của mốc, nên mất một thông báo không mất thông
/// tin. Đổi lại, quyết định không bị một lỗi SMTP chặn commit.
/// </para>
/// <para>
/// <b>Không có <c>RowVersion</c>.</b> Thông báo là bản ghi CHỈ-THÊM; thứ duy nhất đổi được sau khi
/// tạo là <see cref="IsRead"/>, và hai request cùng đánh dấu đã đọc một dòng cho cùng một kết quả
/// nên không có gì để phát hiện xung đột.
/// </para>
/// </remarks>
public class Notification
{
    public int Id { get; set; }

    /// <summary>Người NHẬN. Thông báo luôn thuộc đúng một người — không có thông báo "toàn hệ thống".</summary>
    public int UserId { get; set; }

    /// <summary>Một giá trị của <see cref="NotificationTypes"/>.</summary>
    public string Type { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string? Body { get; set; }

    /// <summary>
    /// Đường dẫn TƯƠNG ĐỐI của frontend (ví dụ <c>/rounds/12/decision</c>) — không phải URL tuyệt đối.
    /// </summary>
    /// <remarks>
    /// Tương đối vì backend không biết nó đang được phục vụ ở origin nào, và một link tuyệt đối lưu
    /// trong database sẽ chết ngay lần đầu đổi domain.
    /// </remarks>
    public string? LinkUrl { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ReadAt { get; set; }

    public User User { get; set; } = null!;

    /// <summary>Đánh dấu đã đọc. Idempotent: gọi lại không đổi <see cref="ReadAt"/> đã ghi.</summary>
    public void MarkRead(DateTime now)
    {
        if (IsRead) return;

        IsRead = true;
        ReadAt = now;
    }
}

/// <summary>
/// Giá trị cho <see cref="Notification.Type"/> — 11 sự kiện của <c>FR-RPT-04</c> cộng cảnh báo sớm
/// của <c>FR-ANL-04</c>.
/// </summary>
/// <remarks>
/// Danh mục ĐÓNG, ép bằng CHECK constraint: frontend chọn icon và nhóm theo <c>type</c>, nên một
/// giá trị lạ là một thông báo không hiển thị được. Thêm loại mới thì phải có migration.
/// </remarks>
public static class NotificationTypes
{
    /// <summary>Mở đăng ký phiếu — <c>FR-REG-05</c>.</summary>
    public const string RegistrationOpened = "RegistrationOpened";

    /// <summary>Lịch đã công bố — <c>FR-SCH-10</c>.</summary>
    public const string SchedulePublished = "SchedulePublished";

    /// <summary>Còn 24 giờ tới <c>LockAt</c> — <c>FR-EVD-05</c>.</summary>
    public const string LockAtApproaching = "LockAtApproaching";

    /// <summary>Bộ minh chứng đã niêm phong — <c>FR-EVD-05</c>.</summary>
    public const string SubmissionSealed = "SubmissionSealed";

    /// <summary>Quyết định của mốc đã công bố — <c>FR-TRI-08</c>.</summary>
    public const string DecisionPublished = "DecisionPublished";

    /// <summary>Mục cần xử lý tới hạn — <c>FR-TRI-11</c>.</summary>
    public const string ActionItemDue = "ActionItemDue";

    /// <summary>Kết quả theo dõi sau sửa — <c>FR-TRI-12</c>.</summary>
    public const string RevisionFollowUp = "RevisionFollowUp";

    /// <summary>Lượt bị huỷ — <c>FR-SCH-12</c>.</summary>
    public const string SessionCancelled = "SessionCancelled";

    /// <summary>Lượt bị chuyển giờ hoặc phòng — <c>FR-SCH-12</c>.</summary>
    public const string SessionRescheduled = "SessionRescheduled";

    /// <summary>Thành viên hội đồng bị thay — <c>FR-SCH-13</c>.</summary>
    public const string CouncilMemberReplaced = "CouncilMemberReplaced";

    /// <summary>Hạng mục được chuyển sang Hội đồng 2 — <c>FR-TRI-14</c>.</summary>
    public const string CarriedOverToCouncil2 = "CarriedOverToCouncil2";

    /// <summary>
    /// Cảnh báo trước buổi hội đồng: điều kiện cá nhân không đạt (<c>FR-OBS-09</c>) và cảnh báo sớm của
    /// bảng phân tích (<c>FR-ANL-04</c>).
    /// </summary>
    public const string EarlyWarning = "EarlyWarning";

    public static readonly IReadOnlyList<string> All =
    [
        RegistrationOpened, SchedulePublished, LockAtApproaching, SubmissionSealed,
        DecisionPublished, ActionItemDue, RevisionFollowUp, SessionCancelled,
        SessionRescheduled, CouncilMemberReplaced, CarriedOverToCouncil2, EarlyWarning,
    ];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
