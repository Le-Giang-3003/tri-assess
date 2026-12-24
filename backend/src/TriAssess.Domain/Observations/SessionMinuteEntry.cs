using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Domain.Observations;

/// <summary>
/// MỘT DÒNG biên bản của một lượt review, gắn với người viết. Khoá nghiệp vụ:
/// <see cref="ReviewSessionId"/> + <see cref="Sequence"/> — Database Design §8.7.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-OBS-11 <c>[v1.1]</c>, FR-TRI-06 · Quy tắc: NFR-03 (thay đổi hiện ≤ 2 s),
/// NFR-14 (từ quyết định về được người ghi).
/// </para>
/// <para>
/// <b>Vì sao biên bản là danh sách DÒNG chứ không phải một ô văn bản.</b> Ở Review 1, Review 2
/// và Council 1.1 KHÔNG có Thư ký, các phản biện phải tự ghi (SRS §3 ghi chú của FR-OBS-11). Một
/// ô văn bản dùng chung thì người này lưu sẽ đè mất đoạn người kia đang viết — nên biên bản phải
/// chia nhỏ tới mức mà hai người không bao giờ sửa cùng một đơn vị dữ liệu, và mỗi đơn vị mang tên
/// tác giả của nó để FR-TRI-06 nạp vào quyết định mà vẫn giữ được ai nói gì.
/// </para>
/// <para>
/// <b>Xoá là XOÁ MỀM.</b> FR-OBS-11 cho tác giả xoá dòng của mình, nhưng quy ước <i>"không xoá
/// cứng dữ liệu đánh giá"</i> vẫn áp (Report 4 §2): một dòng đã bị người khác đọc trong buổi
/// không được biến mất khỏi dấu vết. <see cref="DeletedAt"/> ẩn nó khỏi biên bản; audit log vẫn
/// giữ nội dung.
/// </para>
/// </remarks>
public class SessionMinuteEntry : IAuditable, IVersioned
{
    public int Id { get; set; }

    public int ReviewSessionId { get; set; }

    /// <summary>
    /// Thứ tự dòng trong biên bản; gán <c>max + 1</c> DƯỚI KHOÁ vì nhiều người thêm dòng cùng lúc.
    /// </summary>
    /// <remarks>
    /// Không dùng lại số của dòng đã xoá mềm: đơn giản hơn, và giữ được thứ tự thời gian thật của
    /// buổi. Hệ quả là dãy <see cref="Sequence"/> có thể có khoảng trống — người đọc biên bản
    /// không thấy điều đó vì API trả theo thứ tự chứ không trả số.
    /// </remarks>
    public int Sequence { get; set; }

    /// <summary><c>Users.Id</c> của người viết; <i>(app)</i> phải là thành viên hội đồng của lượt.</summary>
    public int AuthorUserId { get; set; }

    public string Content { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Ai sửa LẦN CUỐI — khác <see cref="AuthorUserId"/> khi <c>Chair</c> hoặc <c>Secretary</c>
    /// sửa dòng của người khác (FR-OBS-11).
    /// </summary>
    public int? LastEditedByUserId { get; set; }

    /// <summary>Xoá MỀM — xem phần ghi chú của lớp.</summary>
    public DateTime? DeletedAt { get; set; }

    public int? DeletedByUserId { get; set; }

    /// <summary>
    /// Hai người sửa cùng một dòng: người sau nhận <c>409 CONFLICT</c> kèm nội dung hiện hành,
    /// KHÔNG ghi đè âm thầm (FR-OBS-11) — xem <see cref="IVersioned"/>.
    /// </summary>
    public int RowVersion { get; set; }

    public ReviewSession ReviewSession { get; set; } = null!;
    public User AuthorUser { get; set; } = null!;
    public User? LastEditedByUser { get; set; }
    public User? DeletedByUser { get; set; }

    /// <summary>Dòng đã bị xoá mềm — không hiện trong biên bản nữa.</summary>
    public bool IsDeleted => DeletedAt is not null;

    /// <summary>Dòng đã bị người KHÁC tác giả sửa — thứ mà giao diện phải hiện rõ (NFR-14).</summary>
    public bool WasEditedByAnotherUser =>
        LastEditedByUserId is not null && LastEditedByUserId != AuthorUserId;
}

/// <summary>
/// Ai được sửa và xoá dòng nào, và khi nào cả biên bản thành chỉ đọc (FR-OBS-11).
/// </summary>
/// <remarks>
/// <para>
/// Ở Domain vì đây là một quy tắc thuần trên ba dữ kiện — vai của người gọi, tác giả của dòng,
/// trạng thái của lượt — và vì ba đường ghi (thêm, sửa, xoá) phải đọc cùng một luật. Viết lại
/// trong từng handler là cách chắc chắn để một trong ba đường cho <c>Chair</c> sửa được dòng của
/// người khác trong khi hai đường kia thì không.
/// </para>
/// <para>
/// <b>Vì sao <c>Chair</c> và <c>Secretary</c> sửa được mọi dòng</b>: họ là người chịu trách nhiệm
/// về biên bản cuối cùng của buổi, nên phải sửa được lỗi chính tả và gộp được dòng trùng. Nhưng
/// mỗi lần sửa dòng của người khác được ghi lại qua
/// <see cref="SessionMinuteEntry.LastEditedByUserId"/> — quyền đó không được là quyền vô hình.
/// </para>
/// </remarks>
public static class MinuteEntryRights
{
    /// <summary>Hai vai sửa và xoá được MỌI dòng của biên bản.</summary>
    public static readonly IReadOnlyList<string> RolesThatEditAnyEntry =
        [CouncilRoles.Chair, CouncilRoles.Secretary];

    /// <summary>
    /// Người ở vai <paramref name="councilRole"/> có được sửa hoặc xoá dòng của
    /// <paramref name="authorUserId"/> không.
    /// </summary>
    public static bool CanEdit(int userId, string councilRole, int authorUserId) =>
        authorUserId == userId || RolesThatEditAnyEntry.Contains(councilRole);

    /// <summary>
    /// Biên bản của lượt này còn ghi được không — <c>false</c> khi lượt đã <c>Completed</c> hoặc
    /// đã <c>Cancelled</c> (FR-OBS-11).
    /// </summary>
    /// <remarks>
    /// ⚠ Tiêu chí chấp nhận của FR-OBS-11 còn một điều kiện thứ hai — <i>"quyết định của mốc đó đã
    /// <c>Approved</c>"</i> — và nó <b>vẫn chưa được kiểm ở đâu</b>: hàm này chỉ đọc trạng thái
    /// lượt, và cả bốn chỗ gọi nó trong <c>MinuteCommands</c> đều không tra
    /// <c>MilestoneDecisions</c>. Và <b>trạng thái lượt KHÔNG che được nó</b>: cả
    /// <c>SignDecisionCommandHandler</c> lẫn <c>PublishDecisionCommandHandler</c> chỉ lọc lượt
    /// <c>Status != Cancelled</c>, nên một quyết định ký và duyệt được trong khi lượt còn
    /// <c>InProgress</c> — tức biên bản vẫn ghi được sau khi quyết định đã <c>Approved</c>. Luật
    /// này chỉ SIẾT thêm chứ không nới, nên thiếu nó không mở quyền cho ai, nhưng nó là một tiêu
    /// chí chấp nhận chưa đạt. Thêm phép kiểm thật phải làm ở Application — chỗ truy vấn được;
    /// đừng nối database vào Domain để làm nó.
    /// </remarks>
    public static bool IsEditable(string reviewSessionStatus) =>
        reviewSessionStatus is ReviewSessionStatuses.Scheduled or ReviewSessionStatuses.InProgress;
}
