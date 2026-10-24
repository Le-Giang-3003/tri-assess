namespace TriAssess.Api.Contracts;

/// <summary>
/// Envelope CHUẨN của mọi response THÀNH CÔNG — api doc §1.4a. Một hình dạng duy nhất cho cả 12
/// module, để frontend viết đúng một lớp đọc response và không phải nhớ endpoint nào trả gì.
/// </summary>
/// <remarks>
/// <para>
/// Lỗi KHÔNG dùng envelope này: lỗi đi theo RFC 9457 Problem Details (api doc §1.4) qua
/// <c>AppExceptionHandler</c>. Hai hình dạng là CÓ CHỦ Ý — Problem Details là chuẩn có sẵn, đã
/// được SRS §3.1 cam kết, và <c>status</c> của HTTP đã nói "thành công hay không". Vì vậy
/// <see cref="Success"/> ở đây luôn <c>true</c>: nó có mặt để frontend phân biệt hai envelope
/// bằng một field duy nhất, không phải bằng việc đoán theo status.
/// </para>
/// <para>
/// <c>204 No Content</c> KHÔNG có body nên không có envelope — đó là ngữ nghĩa của HTTP, không
/// phải ngoại lệ của quy ước này.
/// </para>
/// </remarks>
/// <typeparam name="T">Kiểu của phần thân. Luôn là DTO, không bao giờ là entity (CLAUDE.md §2.3).</typeparam>
public sealed record ApiResponse<T>
{
    /// <summary>Luôn <c>true</c>. Response lỗi không có field này mà có <c>code</c> và <c>source</c>.</summary>
    public bool Success { get; init; } = true;

    /// <summary>
    /// Phần thân — thứ mà endpoint thực sự trả. Với endpoint danh sách thì đây là MẢNG
    /// <c>items</c>, còn phần đếm nằm ở <see cref="ApiMeta.Pagination"/>.
    /// </summary>
    public required T Data { get; init; }

    /// <summary>Thông tin kèm theo: truy vết, thời điểm, và phân trang nếu có.</summary>
    public required ApiMeta Meta { get; init; }
}

/// <summary>Phần <c>meta</c> của <see cref="ApiResponse{T}"/>.</summary>
public sealed record ApiMeta
{
    /// <summary>
    /// Cùng giá trị với <c>traceId</c> của envelope lỗi — nhờ vậy một request thành công cũng
    /// đối chiếu được với log khi frontend báo "dữ liệu trả về sai".
    /// </summary>
    public required string TraceId { get; init; }

    /// <summary>Thời điểm server dựng response, UTC (api doc §1.3).</summary>
    public required DateTime Timestamp { get; init; }

    /// <summary>
    /// Chỉ có giá trị ở endpoint danh sách; <c>null</c> ở các endpoint khác. Field luôn CÓ MẶT
    /// trong JSON kể cả khi <c>null</c> (api doc §1.3).
    /// </summary>
    public PaginationMeta? Pagination { get; init; }
}

/// <summary>Phần đếm của một endpoint danh sách — api doc §1.6.</summary>
public sealed record PaginationMeta
{
    /// <summary>1-based.</summary>
    public required int Page { get; init; }

    public required int PageSize { get; init; }

    /// <summary>Tổng SAU khi lọc và SAU khi áp phân quyền (NFR-05).</summary>
    public required int TotalItems { get; init; }

    public required int TotalPages { get; init; }
}
