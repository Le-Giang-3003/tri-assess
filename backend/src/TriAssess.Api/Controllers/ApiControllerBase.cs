using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Application.Common.Models;

namespace TriAssess.Api.Controllers;

/// <summary>
/// Lớp cha của MỌI controller. Nó giữ đúng một việc: bọc kết quả của handler vào envelope
/// <see cref="ApiResponse{T}"/> (api doc §1.4a).
/// </summary>
/// <remarks>
/// <para>
/// Vì sao là lớp cha chứ không phải một result filter tự bọc mọi thứ: filter sẽ bọc cả những
/// response mà ta KHÔNG muốn bọc (health check, file tải về) và làm <c>ProducesResponseType</c>
/// khai sai kiểu, nên Swagger và client sinh từ OpenAPI đều lệch với thực tế. Ở đây mỗi endpoint
/// nói rõ nó trả gì, và compiler ép đúng kiểu.
/// </para>
/// <para>
/// Controller vẫn KHÔNG có <c>if</c> nghiệp vụ nào (CLAUDE.md §2.4): các hàm dưới đây chỉ dựng
/// hình dạng HTTP, không quyết định nghiệp vụ.
/// </para>
/// </remarks>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary><c>200 OK</c> kèm envelope.</summary>
    protected ActionResult<ApiResponse<T>> Payload<T>(T data) => Ok(Envelope(data));

    /// <summary>
    /// <c>200 OK</c> cho endpoint DANH SÁCH: <c>data</c> là mảng <c>items</c>, phần đếm đi vào
    /// <c>meta.pagination</c>. Nhờ tách như vậy, mọi endpoint danh sách của 12 module có cùng
    /// một hình dạng, và frontend đọc <c>data</c> như một mảng thuần.
    /// </summary>
    protected ActionResult<ApiResponse<IReadOnlyList<TItem>>> PagedPayload<TItem>(PagedResult<TItem> page) =>
        Ok(Envelope(page.Items, PaginationOf(page)));

    /// <summary>
    /// <c>200 OK</c> cho endpoint danh sách có THÊM field tổng hợp ngoài trang hiện tại
    /// (ví dụ số người đã / chưa xác nhận thông báo): <paramref name="data"/> mang cả phần tổng
    /// hợp lẫn <c>items</c>, <c>meta.pagination</c> vẫn là phần đếm của trang.
    /// </summary>
    protected ActionResult<ApiResponse<TData>> PagedPayload<TData, TItem>(TData data, PagedResult<TItem> page) =>
        Ok(Envelope(data, PaginationOf(page)));

    /// <summary><c>201 Created</c> kèm envelope và header <c>Location</c>.</summary>
    protected ActionResult<ApiResponse<T>> CreatedPayload<T>(string location, T data) =>
        Created(location, Envelope(data));

    /// <summary><c>201 Created</c> kèm envelope, không có <c>Location</c> (tài nguyên không có URL riêng).</summary>
    protected ActionResult<ApiResponse<T>> CreatedPayload<T>(T data) =>
        StatusCode(StatusCodes.Status201Created, Envelope(data));

    /// <summary><c>202 Accepted</c> kèm envelope — job bất đồng bộ (api doc §1.10).</summary>
    protected ActionResult<ApiResponse<T>> AcceptedPayload<T>(T data) =>
        Accepted(Envelope(data));

    private ApiResponse<T> Envelope<T>(T data, PaginationMeta? pagination = null) => new()
    {
        Data = data,
        Meta = new ApiMeta
        {
            // Cùng nguồn với `traceId` của envelope lỗi (ApiProblemFactory) để hai bên đối chiếu được.
            TraceId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            Timestamp = HttpContext.RequestServices.GetRequiredService<IDateTimeProvider>().UtcNow,
            Pagination = pagination,
        },
    };

    private static PaginationMeta PaginationOf<TItem>(PagedResult<TItem> page) => new()
    {
        Page = page.Page,
        PageSize = page.PageSize,
        TotalItems = page.TotalItems,
        TotalPages = page.TotalPages,
    };
}
