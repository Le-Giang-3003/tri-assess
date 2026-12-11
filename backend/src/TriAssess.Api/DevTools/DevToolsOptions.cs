namespace TriAssess.Api.DevTools;

/// <summary>
/// ⚠ DEV-ONLY. Cấu hình của bộ công cụ CRUD thô dùng khi test tay. KHÔNG thuộc đặc tả —
/// xem <c>docs/dev-only-crud-endpoints.md</c> để biết cách gỡ trước khi nộp.
/// </summary>
public sealed class DevToolsOptions
{
    public const string SectionName = "DevTools";

    /// <summary>
    /// Mặc định <c>false</c>. Bật thì <c>/api/v1/dev/*</c> mới tồn tại; tắt thì mọi route đó trả
    /// 404 y như chưa từng được map, và chúng cũng không xuất hiện trong Swagger.
    /// </summary>
    /// <remarks>
    /// Cờ này KHÔNG có hiệu lực ở môi trường Production: ở đó bộ công cụ luôn tắt, bất kể cấu hình.
    /// </remarks>
    public bool Enabled { get; set; }
}
