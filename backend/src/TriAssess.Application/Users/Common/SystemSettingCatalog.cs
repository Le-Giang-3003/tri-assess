using TriAssess.Application.Common.Errors;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.Users.Common;

/// <summary>
/// FR-USR-02 · Danh mục khoá cấu hình mà hệ thống quản lý: khoá nào tồn tại, giá trị dạng gì, và
/// mô tả cho người vận hành.
/// </summary>
/// <remarks>
/// <para>
/// Phục vụ: FR-USR-02 · Quy tắc: NFR-08 (secret KHÔNG BAO GIỜ ở đây) · NFR-21.
/// </para>
/// <para>
/// <b>Danh mục ĐÓNG, không phải bảng khoá–giá trị tự do.</b> Một endpoint nhận khoá bất kỳ nghĩa
/// là người vận hành gõ sai một chữ và tạo ra một khoá chết mà không ai phát hiện — trong khi code
/// vẫn đọc khoá cũ. Vì vậy <c>PUT /settings/{key}</c> chỉ sửa được khoá có trong danh sách này, và
/// không có endpoint tạo khoá mới.
/// </para>
/// <para>
/// <b>Không khoá nào ở đây là secret</b> (NFR-08): khoá API, connection string và signing key sống
/// ở <c>appsettings.Development.json</c> hoặc kho bí mật của môi trường. Mỗi khoá dưới đây là một
/// giá trị mà người vận hành được phép xem.
/// </para>
/// <para>
/// <b>Thứ gì thuộc đây, thứ gì thuộc <c>AiOptions</c>.</b> Bảng này giữ những giá trị đổi được
/// <i>lúc chạy</i> mà không cần deploy; <c>AiOptions</c> giữ những giá trị thuộc hạ tầng của một
/// lần triển khai (timeout, giá token). Một giá trị ở cả hai chỗ là một giá trị sẽ có hai câu trả
/// lời khác nhau.
/// </para>
/// </remarks>
public static class SystemSettingCatalog
{
    /// <summary>Giá trị <c>true</c> / <c>false</c>.</summary>
    public const string BooleanType = "Boolean";

    /// <summary>Số nguyên không âm.</summary>
    public const string IntegerType = "Integer";

    /// <summary>Chuỗi tự do, không rỗng.</summary>
    public const string StringType = "String";

    /// <summary>
    /// Mọi khoá hệ thống quản lý. <b>Thêm một khoá thì thêm một dòng ở đây</b> — nếu không thì
    /// endpoint của FR-USR-02 không thấy nó, và nó thành một giá trị chỉ sửa được bằng SQL.
    /// </summary>
    public static readonly IReadOnlyList<SystemSettingDescriptor> All =
    [
        new(
            SystemSettingKeys.AiEnabled,
            BooleanType,
            "Giá trị mặc định của công tắc AI khi tạo kỳ mới. Công tắc THẬT là của từng kỳ "
            + "(FR-AI-05) và Admin đổi ở cấu hình AI của kỳ — đổi khoá này không ảnh hưởng kỳ đã "
            + "tạo.",
            IsRequired: true),
    ];

    /// <summary>Khoá theo tên, hoặc <c>null</c> khi không có trong danh mục.</summary>
    public static SystemSettingDescriptor? Find(string? key) =>
        key is null ? null : All.FirstOrDefault(d => d.Key == key);

    /// <summary>
    /// Kiểm giá trị theo dạng của khoá, và chuẩn hoá nó về dạng lưu.
    /// </summary>
    /// <remarks>
    /// Chuẩn hoá chứ không chỉ kiểm: <c>True</c>, <c>true</c> và <c>TRUE</c> đều hợp lệ từ phía
    /// người gọi, nhưng chỉ MỘT dạng được lưu — nếu không thì code đọc khoá phải so chuỗi theo
    /// nhiều cách, và một chỗ sẽ so sai.
    /// </remarks>
    public static string Normalise(SystemSettingDescriptor descriptor, string? value)
    {
        var trimmed = value?.Trim() ?? string.Empty;

        return descriptor.ValueType switch
        {
            BooleanType => bool.TryParse(trimmed, out var flag)
                ? flag ? "true" : "false"
                : throw UserErrors.SettingValueInvalid(descriptor.Key, descriptor.ValueType),

            IntegerType => int.TryParse(trimmed, out var number) && number >= 0
                ? number.ToString()
                : throw UserErrors.SettingValueInvalid(descriptor.Key, descriptor.ValueType),

            _ => trimmed.Length > 0
                ? trimmed
                : throw UserErrors.SettingValueInvalid(descriptor.Key, descriptor.ValueType),
        };
    }
}

/// <summary>Một khoá cấu hình của hệ thống — FR-USR-02.</summary>
/// <param name="Key">Tên khoá, ví dụ <c>ai.enabled</c>.</param>
/// <param name="ValueType">
/// <see cref="SystemSettingCatalog.BooleanType"/> · <see cref="SystemSettingCatalog.IntegerType"/>
/// · <see cref="SystemSettingCatalog.StringType"/>.
/// </param>
/// <param name="Description">Khoá này làm gì, viết cho người vận hành.</param>
/// <param name="IsRequired">Khoá bắt buộc thì chỉ sửa được giá trị, không xoá được.</param>
public sealed record SystemSettingDescriptor(
    string Key,
    string ValueType,
    string Description,
    bool IsRequired);
