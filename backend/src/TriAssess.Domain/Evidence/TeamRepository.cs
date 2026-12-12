using TriAssess.Domain.Academic;
using TriAssess.Domain.Common;
using TriAssess.Domain.Identity;

namespace TriAssess.Domain.Evidence;

/// <summary>
/// Repository mã nguồn của một nhóm. Khoá nghiệp vụ: <see cref="Provider"/> +
/// <see cref="Owner"/> + <see cref="Name"/> — Database Design §7.4.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-EVD-07 (nhóm đăng ký), FR-EVD-05 (niêm phong chụp HEAD SHA), FR-ANL-01 (đồng bộ
/// commit và pull request).
/// </para>
/// <para>
/// <b>Mỗi nhóm MỘT repository đang hoạt động</b> — ép bằng unique index có điều kiện trên
/// (<see cref="TeamId"/>) WHERE <see cref="IsActive"/> = 1, không bằng một đoạn <c>if</c>: hai lần
/// đăng ký song song đều vượt qua phép kiểm trong code. Repository cũ không bị xoá mà bị
/// <see cref="IsActive"/> = 0, vì những commit đã dùng để chấm ở mốc trước phải còn truy được.
/// </para>
/// <para>
/// Khoá nghiệp vụ là (<b>kỳ</b>, provider, owner, name) chứ không kèm nhóm: hai nhóm khai cùng một
/// repository <b>trong một kỳ</b> là dấu hiệu một nhóm sao chép sản phẩm của nhóm kia, và đó là
/// thứ hệ thống phải chặn. Qua kỳ khác thì KHÔNG: một nhóm làm tiếp đề tài của kỳ trước trên đúng
/// repository cũ là chuyện bình thường, và khoá toàn cục biến nó thành một bức tường không ai gỡ
/// được từ giao diện.
/// </para>
/// </remarks>
public class TeamRepository : IAuditable
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    /// <summary>
    /// Kỳ của <see cref="TeamId"/>, chép xuống đây để nằm trong khoá nghiệp vụ.
    /// </summary>
    /// <remarks>
    /// Dư thừa có chủ ý: unique index chỉ dùng được cột của CHÍNH bảng này, nên muốn "trùng trong
    /// cùng kỳ" là ràng buộc của database chứ không phải một đoạn <c>if</c> thì kỳ phải có mặt ở
    /// đây. Nhóm không đổi kỳ nên giá trị này không bao giờ lệch với <c>Teams.TermId</c>.
    /// </remarks>
    public int TermId { get; set; }

    /// <summary><see cref="RepositoryProviders"/> — hiện chỉ <c>GitHub</c>.</summary>
    public string Provider { get; set; } = RepositoryProviders.GitHub;

    /// <summary>Chủ repository: người dùng hoặc tổ chức.</summary>
    public string Owner { get; set; } = null!;

    public string Name { get; set; } = null!;

    /// <summary>Nhánh mà niêm phong lấy HEAD từ đó (BR-18).</summary>
    public string DefaultBranch { get; set; } = null!;

    /// <summary>Mỗi nhóm tối đa MỘT repository đang hoạt động.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Mốc đồng bộ tăng dần của FR-ANL-01; <c>null</c> = chưa đồng bộ lần nào.</summary>
    public DateTime? LastSyncedAt { get; set; }

    /// <summary><c>Students.UserId</c> của leader đã đăng ký (BR-05).</summary>
    public int RegisteredByStudentId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public Student RegisteredByStudent { get; set; } = null!;

    /// <summary><c>owner/name</c> — dạng người đọc và dạng gọi API GitHub đều dùng.</summary>
    public string FullName => $"{Owner}/{Name}";
}

/// <summary>Nhà cung cấp repository — Database Design §7.4.</summary>
/// <remarks>
/// Chỉ có <c>GitHub</c>: repository ngoài GitHub là <b>out of scope</b> (phiếu đăng ký v1.1). Enum
/// một giá trị vẫn tồn tại vì cột có CHECK, và vì thêm nhà cung cấp sau là thêm một giá trị chứ
/// không phải đổi kiểu cột.
/// </remarks>
public static class RepositoryProviders
{
    public const string GitHub = "GitHub";

    public static readonly IReadOnlyList<string> All = [GitHub];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
