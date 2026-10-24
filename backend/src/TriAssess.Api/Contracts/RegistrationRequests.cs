using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Application.Registration.Commands;

namespace TriAssess.Api.Contracts;

// Hình dạng ĐẦU VÀO của module REG — api doc §4.3. Chúng sống ở tầng Api vì chúng là hợp đồng
// HTTP: binding từ body JSON, từ query string, từ multipart. Command của Application nhận kiểu
// riêng của nó, nên entity không bao giờ là tham số (CLAUDE.md §2.3).

/// <summary>
/// Body <c>multipart/form-data</c> của <c>POST /teams/{id}/registration-versions/v1</c>
/// (FR-REG-01).
/// </summary>
/// <remarks>
/// <c>multipart</c> chứ không JSON vì FR-REG-01 là "tải phiếu v1.0 <b>kèm</b> danh sách tính
/// năng": file và tính năng phải vào cùng một lần gọi, nếu không sẽ có lúc tồn tại một bản v1.0
/// không có tính năng nào — và v1.0 thì không sửa được nữa (BR-25).
/// <para>
/// Client gửi tính năng theo cú pháp form lồng của ASP.NET: <c>features[0].code</c>,
/// <c>features[0].title</c>, …
/// </para>
/// </remarks>
public sealed record LoadInitialRegistrationVersionRequest
{
    /// <summary>File phiếu đăng ký. Chỉ nhận <c>.docx</c> và <c>.pdf</c>.</summary>
    public IFormFile? File { get; init; }

    /// <summary>Tính năng khai trong phiếu gốc. Phải có ít nhất một.</summary>
    public List<RegisteredFeatureItem>? Features { get; init; }
}

/// <summary>Một tính năng trong body của FR-REG-01 và FR-REG-02.</summary>
public sealed record RegisteredFeatureItem
{
    /// <summary>Ví dụ <c>FR-07</c>. Server lưu chữ hoa.</summary>
    public string? Code { get; init; }

    public string? Title { get; init; }
    public string? ActorName { get; init; }

    /// <summary><c>Must</c> · <c>Should</c> · <c>Nice</c>. Để trống thì là <c>Must</c>.</summary>
    public string? Priority { get; init; }

    public bool IsOutOfScope { get; init; }
}

/// <summary>Body của <c>PATCH /registration-versions/{id}</c> (FR-REG-02). <c>null</c> = KHÔNG ĐỔI.</summary>
public sealed record UpdateRegistrationVersionRequest
{
    /// <summary>Gửi lên là THAY CẢ TẬP tính năng của phiên bản.</summary>
    public List<RegisteredFeatureItem>? Features { get; init; }

    /// <summary>Gửi lên là THAY CẢ Record of Changes; thứ tự trong mảng là thứ tự dòng.</summary>
    public List<RegistrationChangeItem>? Changes { get; init; }
}

/// <summary>Một dòng Record of Changes trong body của FR-REG-02.</summary>
public sealed record RegistrationChangeItem
{
    /// <summary><c>Added</c> · <c>Modified</c> · <c>Deleted</c>.</summary>
    public string? ChangeType { get; init; }

    public string? Description { get; init; }

    /// <summary>
    /// Mục cần xử lý của Review 1 đã gây ra thay đổi. Phải có field này HOẶC
    /// <see cref="Reference"/> (FR-REG-02).
    /// </summary>
    public int? ReasonActionItemId { get; init; }

    /// <summary>Căn cứ dạng chữ khi thay đổi không đến từ một mục cần xử lý.</summary>
    public string? Reference { get; init; }
}

/// <summary>Body của <c>POST /registration-versions/{id}/return</c> (FR-REG-04).</summary>
public sealed record ReturnRegistrationVersionRequest
{
    /// <summary>Nhận xét cho nhóm. BẮT BUỘC.</summary>
    public string? Comment { get; init; }
}

/// <summary>Query của <c>GET /teams/{id}/use-cases</c> (FR-REG-06).</summary>
public sealed record ListUseCasesRequest
{
    /// <summary><c>NotStarted</c> · <c>InProgress</c> · <c>Completed</c> · <c>Dropped</c>.</summary>
    public string? TeamStatus { get; init; }

    /// <summary>
    /// <c>true</c> để lấy cả use case đã bị bỏ. Mặc định <c>false</c>: chúng không bao giờ bị xoá
    /// (FR-REG-06) nên màn hình hằng ngày che chúng đi, còn hồ sơ minh chứng thì cần thấy.
    /// </summary>
    public bool IncludeDropped { get; init; }
}

/// <summary>Body của <c>POST /teams/{id}/use-cases</c> (FR-REG-06).</summary>
public sealed record CreateUseCaseRequest
{
    /// <summary>Ví dụ <c>UC-12</c>. Server lưu chữ hoa.</summary>
    public string? Code { get; init; }

    /// <summary>Động từ + tân ngữ.</summary>
    public string? Name { get; init; }

    /// <summary>Tính năng của bản baseline mà use case này hiện thực.</summary>
    public int? FeatureId { get; init; }

    /// <summary>Có đăng ký ở Report 3. Mặc định <c>true</c>.</summary>
    public bool RegisteredInReport3 { get; init; } = true;

    /// <summary>Số transaction nhóm khai; ≥ 1. Mặc định 1.</summary>
    public int TransactionCount { get; init; } = 1;

    /// <summary>Để trống thì là <c>NotStarted</c>.</summary>
    public string? TeamStatus { get; init; }

    /// <summary>Bắt buộc khi <see cref="TeamStatus"/> là <c>Dropped</c>.</summary>
    public string? ChangeNote { get; init; }
}

/// <summary>Body của <c>PATCH /use-cases/{id}</c> (FR-REG-06). <c>null</c> = KHÔNG ĐỔI.</summary>
public sealed record UpdateUseCaseRequest
{
    public string? Name { get; init; }

    public int? FeatureId { get; init; }

    /// <summary><c>true</c> để GỠ tính năng. Cần cờ riêng vì <c>null</c> đã mang nghĩa "không đổi".</summary>
    public bool ClearFeature { get; init; }

    public bool? RegisteredInReport3 { get; init; }
    public int? TransactionCount { get; init; }
    public string? TeamStatus { get; init; }
    public string? ChangeNote { get; init; }
}

/// <summary>Body của <c>POST /teams/{id}/use-cases/confirm</c> (FR-REG-07).</summary>
public sealed record ConfirmUseCasesRequest
{
    /// <summary>
    /// Các use case cần xác nhận. Để trống = xác nhận MỌI use case chưa bị bỏ của nhóm, tức
    /// nhánh "hàng loạt" của FR-REG-07.
    /// </summary>
    public List<int>? UseCaseIds { get; init; }
}

/// <summary>Body của <c>POST /teams/{id}/demo-workflows</c> (FR-REG-08).</summary>
public sealed record CreateDemoWorkflowRequest
{
    /// <summary><c>WF01</c> … Server lưu chữ hoa.</summary>
    public string? Code { get; init; }

    public string? Title { get; init; }

    /// <summary>Danh sách actor, phân cách bằng dấu phẩy. BR-26 kiểm phủ main actor theo field này.</summary>
    public string? Actors { get; init; }

    /// <summary>Tài khoản và dữ liệu mẫu đã chuẩn bị.</summary>
    public string? Preconditions { get; init; }

    /// <summary>Kết quả QUAN SÁT ĐƯỢC.</summary>
    public string? ExpectedResult { get; init; }

    /// <summary>Mỗi nhóm phải có ít nhất một workflow đi nhánh ngoại lệ (BR-26).</summary>
    public bool HasExceptionBranch { get; init; }

    public int DurationMinutes { get; init; }

    /// <summary><c>Students.UserId</c> của người demo.</summary>
    public int? PresenterStudentId { get; init; }

    /// <summary>Để trống thì workflow được đặt cuối danh sách.</summary>
    public int? SortOrder { get; init; }

    /// <summary>Use case mà workflow bao phủ. Phải có ít nhất một và phải thuộc cùng nhóm.</summary>
    public List<int>? UseCaseIds { get; init; }
}

/// <summary>Body của <c>PATCH /demo-workflows/{id}</c> (FR-REG-08, FR-REG-09). <c>null</c> = KHÔNG ĐỔI.</summary>
public sealed record UpdateDemoWorkflowRequest
{
    public string? Title { get; init; }
    public string? Actors { get; init; }
    public string? Preconditions { get; init; }
    public string? ExpectedResult { get; init; }
    public bool? HasExceptionBranch { get; init; }
    public int? DurationMinutes { get; init; }
    public int? PresenterStudentId { get; init; }

    /// <summary><c>true</c> để GỠ người demo.</summary>
    public bool ClearPresenter { get; init; }

    public int? SortOrder { get; init; }

    /// <summary>Gửi lên là THAY CẢ TẬP use case được bao phủ.</summary>
    public List<int>? UseCaseIds { get; init; }

    /// <summary>
    /// Căn cứ của thay đổi. BẮT BUỘC khi danh sách đã chốt (FR-REG-09); bỏ qua khi chưa chốt.
    /// </summary>
    public string? ChangeNote { get; init; }
}

/// <summary>Đổi hình dạng HTTP của REG thành đầu vào của Application.</summary>
/// <remarks>
/// Ở tầng Api vì nó chỉ dịch hợp đồng HTTP; không có quyết định nghiệp vụ nào ở đây
/// (CLAUDE.md §2.4). <c>null</c> được đổi thành chuỗi rỗng để VALIDATOR của Application báo lỗi
/// theo field, thay vì để một <c>NullReferenceException</c> ra <c>500</c>.
/// </remarks>
public static class RegistrationRequestMapping
{
    public static IReadOnlyList<RegisteredFeatureInput> ToInputs(
        this IEnumerable<RegisteredFeatureItem> items) =>
        items.Select(item => new RegisteredFeatureInput(
                item.Code ?? string.Empty,
                item.Title ?? string.Empty,
                item.ActorName ?? string.Empty,
                item.Priority,
                item.IsOutOfScope))
            .ToList();

    public static IReadOnlyList<RegistrationChangeInput> ToInputs(
        this IEnumerable<RegistrationChangeItem> items) =>
        items.Select(item => new RegistrationChangeInput(
                item.ChangeType ?? string.Empty,
                item.Description ?? string.Empty,
                item.ReasonActionItemId,
                item.Reference))
            .ToList();
}
