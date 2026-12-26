namespace TriAssess.Domain.SystemConfig;

/// <summary>
/// Log thay đổi, CHỈ GHI THÊM (append-only), do EF Core interceptor viết.
/// Bảng kỹ thuật — không có API ghi, chỉ có API tra cứu của Admin.
/// </summary>
/// <remarks>
/// Phục vụ: FR-USR-03 · NFR-13 — MỌI thay đổi trên bảng nghiệp vụ phải vào đây.
/// Có đường ghi dữ liệu đi vòng qua interceptor (raw SQL, ExecuteUpdate, bulk) là dấu hiệu
/// đã làm sai NFR-13.
/// </remarks>
public class AuditLog
{
    /// <summary>
    /// Đủ cho khoá dài nhất (<c>RepoCommitFiles</c>: id repository, SHA và đường dẫn 400 ký tự), và vẫn
    /// dưới trần 1700 byte của chỉ mục <c>IX_AuditLogs_Entity</c>.
    /// </summary>
    public const int EntityIdMaxLength = 500;

    public long Id { get; set; }

    /// <summary><c>null</c> nghĩa là hành động của HỆ THỐNG (job nền, Analytics, AI).</summary>
    public int? UserId { get; set; }

    public string Action { get; set; } = null!;
    public string EntityType { get; set; } = null!;

    /// <summary>Kiểu chuỗi vì một số bảng dùng khoá phức hợp.</summary>
    public string EntityId { get; set; } = null!;

    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>Giá trị cho <see cref="AuditLog.Action"/>.</summary>
public static class AuditActions
{
    public const string Create = "Create";
    public const string Update = "Update";
    public const string Delete = "Delete";
    public const string Login = "Login";
    public const string Logout = "Logout";
    public const string Export = "Export";

    /// <summary>
    /// ADM gỡ GitHub username bị chiếm (FR-USR-04). Ghi tay kèm lý do — dòng <c>Update</c> tự động
    /// của interceptor không có chỗ cho lý do.
    /// </summary>
    public const string GitHubUsernameReleased = "GitHubUsernameReleased";

    /// <summary>
    /// PM chuyển trạng thái một mốc (FR-ACD-08). Ghi tay kèm lý do và danh sách điều kiện chưa
    /// kiểm được — dòng <c>Update</c> tự động của interceptor chỉ thấy cột <c>Status</c> đổi.
    /// </summary>
    public const string RoundTransitioned = "RoundTransitioned";

    /// <summary>
    /// PM clone chuỗi mốc của một kỳ sang kỳ mới (FR-ACD-09). Tiêu chí chấp nhận yêu cầu ghi lại
    /// kỳ nguồn, kỳ đích, người thực hiện, thời điểm và danh sách mốc đã tạo.
    /// </summary>
    public const string TermRoundsCloned = "TermRoundsCloned";

    /// <summary>
    /// GVHD hoặc phản biện sửa một demo workflow SAU khi danh sách đã chốt (FR-REG-09). Tiêu chí
    /// chấp nhận yêu cầu ghi lại thay đổi đó, và dòng <c>Update</c> tự động của interceptor không
    /// có chỗ cho CĂN CỨ của người sửa.
    /// </summary>
    public const string DemoWorkflowChangedAfterFreeze = "DemoWorkflowChangedAfterFreeze";

    /// <summary>
    /// Danh sách demo workflow của một nhóm được chốt (FR-REG-09). Ghi tay vì chốt là thao tác
    /// trên CẢ TẬP: interceptor sẽ ghi n dòng <c>Update</c> rời rạc, không dòng nào nói rằng đó
    /// là một lần chốt và danh sách gồm những workflow nào.
    /// </summary>
    public const string DemoWorkflowsFrozen = "DemoWorkflowsFrozen";
}
