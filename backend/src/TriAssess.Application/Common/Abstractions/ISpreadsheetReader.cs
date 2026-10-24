namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Đọc một file bảng tính thành các dòng có tên cột — dùng bởi FR-ACD-02 và FR-ACD-06.
/// </summary>
/// <remarks>
/// <para>
/// Có interface vì hai lý do của CLAUDE.md §2.4: (a) hiện thực cần thư viện ngoài (ClosedXML cho
/// <c>.xlsx</c>) nên nó thuộc Infrastructure, và (b) unit test của trình nhập phải dựng được dữ
/// liệu dòng mà không phải sinh file Excel thật.
/// </para>
/// <para>
/// Interface này KHÔNG biết gì về nghiệp vụ: nó trả về ô dạng chuỗi, còn việc "cột nào bắt buộc"
/// và "giá trị nào hợp lệ" là của tầng Application.
/// </para>
/// </remarks>
public interface ISpreadsheetReader
{
    /// <summary>
    /// Đọc dòng tiêu đề và các dòng dữ liệu.
    /// </summary>
    /// <param name="content">Nội dung file. Người gọi chịu trách nhiệm dispose.</param>
    /// <param name="fileName">Tên file — dùng để chọn cách đọc theo phần mở rộng.</param>
    /// <exception cref="Errors.AppException">
    /// Phần mở rộng không hỗ trợ, hoặc file không đọc được.
    /// </exception>
    SpreadsheetTable Read(Stream content, string fileName);
}

/// <summary>Một bảng tính đã đọc.</summary>
/// <param name="Headers">Tên cột ĐÃ CHUẨN HOÁ, theo thứ tự trong file.</param>
/// <param name="Rows">Các dòng dữ liệu, bỏ dòng trống.</param>
public sealed record SpreadsheetTable(
    IReadOnlyList<string> Headers,
    IReadOnlyList<SpreadsheetRow> Rows);

/// <summary>Một dòng dữ liệu.</summary>
/// <param name="RowNumber">
/// Số dòng TRONG FILE, 1-based, tính cả dòng tiêu đề — để người dùng mở Excel ra là thấy đúng
/// dòng bị lỗi.
/// </param>
/// <param name="Cells">Giá trị theo tên cột đã chuẩn hoá.</param>
public sealed record SpreadsheetRow(int RowNumber, IReadOnlyDictionary<string, string> Cells)
{
    /// <summary>Giá trị của một ô, đã <c>Trim</c>; <c>null</c> nếu cột không có hoặc ô rỗng.</summary>
    public string? Value(string column) =>
        Cells.TryGetValue(SpreadsheetColumns.Normalize(column), out var value)
        && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;

    /// <summary>Ô này có giá trị nào không.</summary>
    public bool Has(string column) => Value(column) is not null;
}

/// <summary>
/// Chuẩn hoá tên cột, để một file nhập vào không bị từ chối chỉ vì tiêu đề viết
/// <c>"Student Code"</c> thay vì <c>"studentCode"</c>.
/// </summary>
/// <remarks>
/// Người dùng của FR-ACD-02 và FR-ACD-06 là Program Manager với file Excel do phòng đào tạo gửi,
/// không phải một hệ thống gọi API. Bắt họ sửa tiêu đề cột cho khớp hoa thường là cách chắc chắn
/// để endpoint import không được dùng.
/// </remarks>
public static class SpreadsheetColumns
{
    /// <summary>Bỏ khoảng trắng, dấu gạch dưới, gạch nối; hạ chữ thường.</summary>
    public static string Normalize(string header) =>
        new(header
            .Where(c => !char.IsWhiteSpace(c) && c is not '_' and not '-')
            .Select(char.ToLowerInvariant)
            .ToArray());
}
