using TriAssess.Domain.Triangulation;

namespace TriAssess.Domain.Registration;

/// <summary>
/// Một dòng Record of Changes của một phiên bản phiếu, theo quy ước A/M/D của Nhà trường. Khoá
/// nghiệp vụ: <see cref="FormVersionId"/> + <see cref="Sequence"/> — Database Design §4.2.
/// </summary>
/// <remarks>
/// Phục vụ: FR-REG-02 · Quy tắc: BR-25.
/// <para>
/// <see cref="ReasonActionItemId"/> là thứ trả lời câu hỏi mà Hội đồng 1.1 hỏi đúng từng chữ:
/// <i>"góp ý nào ở Review 1 dẫn tới thay đổi nào trong phạm vi"</i>. Vì vậy mỗi dòng phải có
/// MỘT trong hai căn cứ — một mục cần xử lý, hoặc một căn cứ dạng chữ — và điều đó được ép bằng
/// CHECK constraint, không chỉ bằng validator.
/// </para>
/// </remarks>
public class RegistrationFormChange
{
    public int Id { get; set; }

    public int FormVersionId { get; set; }

    /// <summary>Thứ tự dòng trong phiên bản, 1-based.</summary>
    public int Sequence { get; set; }

    /// <summary><see cref="RegistrationChangeTypes"/>.</summary>
    public string ChangeType { get; set; } = null!;

    /// <summary>Một thay đổi phạm vi CÓ NGHĨA, không phải một lần sửa chính tả.</summary>
    public string Description { get; set; } = null!;

    /// <summary>
    /// Mục cần xử lý của Review 1 đã gây ra thay đổi này.
    /// </summary>
    /// <remarks>
    /// Khoá ngoại tới <c>ActionItems</c> (module TRI) đã có từ đợt AI/TRI, với
    /// <c>OnDelete(Restrict)</c>: xoá một mục cần xử lý mà một dòng Record of Changes đang dẫn
    /// chứng cho nó sẽ xoá luôn câu trả lời cho Hội đồng 1.1, nên database phải chặn.
    /// </remarks>
    public int? ReasonActionItemId { get; set; }

    /// <summary>Căn cứ dạng chữ khi thay đổi không đến từ một mục cần xử lý.</summary>
    public string? Reference { get; set; }

    public RegistrationFormVersion FormVersion { get; set; } = null!;

    /// <summary>Mục cần xử lý đã gây ra thay đổi này, khi có.</summary>
    public ActionItem? ReasonActionItem { get; set; }

    /// <summary>
    /// Dòng có căn cứ hay không — tiêu chí chấp nhận của FR-REG-02. Cùng một luật với CHECK
    /// constraint của bảng, viết ở đây để validator báo lỗi theo field thay vì để database ném.
    /// </summary>
    public bool HasReason => ReasonActionItemId is not null || !string.IsNullOrWhiteSpace(Reference);
}

/// <summary>Ba loại thay đổi theo quy ước A/M/D — Database Design §4.2.</summary>
public static class RegistrationChangeTypes
{
    public const string Added = "Added";
    public const string Modified = "Modified";
    public const string Deleted = "Deleted";

    public static readonly IReadOnlyList<string> All = [Added, Modified, Deleted];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
