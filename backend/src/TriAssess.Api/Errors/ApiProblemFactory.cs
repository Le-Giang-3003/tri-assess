using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Api.Errors;

/// <summary>
/// Dựng envelope lỗi RFC 9457 cho toàn hệ thống. MỘT ĐƯỜNG RA DUY NHẤT — không controller nào
/// tự tạo response lỗi.
/// </summary>
/// <remarks>
/// Hình dạng envelope được khai ở <c>docs/triassess-api-v1.0.md</c> §1.4. Đổi ở đây thì phải
/// đổi cả tài liệu và cả <c>ApiProblem</c> trong TypeScript interface ở §3.12.
/// </remarks>
internal static class ApiProblemFactory
{
    private const string TypeUriPrefix = "https://triassess.app/errors/";

    /// <summary>Dựng Problem Details từ một <see cref="AppException"/>.</summary>
    public static ProblemDetails FromAppException(AppException exception, HttpContext httpContext)
    {
        var problem = CreateBase(
            code: exception.Code,
            title: exception.Title,
            status: exception.StatusCode,
            source: exception.ErrorSource,
            detail: exception.Detail,
            httpContext: httpContext);

        problem.Extensions["errors"] = exception.Errors;

        if (exception.Extensions is not null)
        {
            foreach (var (key, value) in exception.Extensions)
            {
                // Field phụ KHÔNG được ghi đè field chuẩn của RFC 9457. Đây là một lỗi thật đã
                // xảy ra: một exception kèm `["status"] = "Scheduling"` làm `status` của envelope
                // thành chuỗi thay vì số HTTP, nên client sinh từ OpenAPI không parse được
                // response lỗi đó nữa. Tên field phụ phải khác — ví dụ `currentStatus`.
                if (ReservedMembers.Contains(key))
                {
                    throw new InvalidOperationException(
                        $"Mã lỗi {exception.Code} khai field phụ \"{key}\", trùng với field chuẩn "
                        + "của RFC 9457. Đổi tên field đó (ví dụ \"currentStatus\").");
                }

                problem.Extensions[key] = value;
            }
        }

        return problem;
    }

    /// <summary>
    /// Field chuẩn của RFC 9457 cộng ba field cố định mà envelope này luôn có. Tên field phụ
    /// trùng một trong số chúng sẽ phá hợp đồng lỗi, nên nó bị chặn thẳng.
    /// </summary>
    private static readonly HashSet<string> ReservedMembers = new(StringComparer.Ordinal)
    {
        "type", "title", "status", "detail", "instance", "code", "source", "traceId", "errors",
    };

    /// <summary>
    /// Dựng Problem Details cho lỗi KHÔNG lường trước. Thông điệp nội bộ không bao giờ ra response —
    /// người gọi chỉ nhận <c>traceId</c> để báo lại, chi tiết nằm trong log.
    /// </summary>
    public static ProblemDetails FromUnexpected(HttpContext httpContext)
    {
        var problem = CreateBase(
            code: ErrorCodes.InternalError,
            title: "Lỗi hệ thống",
            status: StatusCodes.Status500InternalServerError,
            source: ErrorSource.Unexpected,
            detail: "Đã xảy ra lỗi không lường trước. Hãy gửi traceId cho nhóm phát triển.",
            httpContext: httpContext);

        problem.Extensions["errors"] = null;

        return problem;
    }

    /// <summary>
    /// Dựng Problem Details cho lỗi model binding của ASP.NET — JSON sai cú pháp, sai kiểu dữ
    /// liệu, thiếu tham số bắt buộc. Đi qua cùng envelope để frontend chỉ phải xử lý một hình dạng.
    /// </summary>
    public static ProblemDetails FromModelState(
        IDictionary<string, string[]> modelStateErrors,
        HttpContext httpContext)
    {
        var problem = CreateBase(
            code: ErrorCodes.ValidationFailed,
            title: "Dữ liệu không hợp lệ",
            status: StatusCodes.Status400BadRequest,
            source: ErrorSource.Validation,
            detail: null,
            httpContext: httpContext);

        problem.Extensions["errors"] = NormalizeFieldNames(modelStateErrors);

        return problem;
    }

    private static ProblemDetails CreateBase(
        string code,
        string title,
        int status,
        ErrorSource source,
        string? detail,
        HttpContext httpContext)
    {
        var problem = new ProblemDetails
        {
            Type = TypeUriPrefix + ToKebabCase(code),
            Title = title,
            Status = status,
            Detail = detail,
            Instance = httpContext.Request.Path,
        };

        // Thứ tự thêm extension quyết định thứ tự field trong JSON — giữ `code` và `source`
        // ngay sau các field chuẩn để người đọc log thấy chúng trước.
        problem.Extensions["code"] = code;
        problem.Extensions["source"] = source.ToString();
        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        return problem;
    }

    /// <summary>
    /// Hạ chữ đầu mỗi đoạn tên field để khớp JSON mà frontend đã gửi lên
    /// (<c>NewPassword</c> → <c>newPassword</c>).
    /// </summary>
    private static Dictionary<string, string[]> NormalizeFieldNames(IDictionary<string, string[]> errors)
    {
        var normalized = new Dictionary<string, string[]>(errors.Count);

        foreach (var (key, messages) in errors)
        {
            // ASP.NET dùng "$" cho lỗi ở gốc body (ví dụ JSON sai cú pháp).
            var fieldName = key is "$" or "" ? "body" : ToCamelCasePath(key);
            normalized[fieldName] = messages;
        }

        return normalized;
    }

    private static string ToCamelCasePath(string path)
    {
        var parts = path.Split('.');

        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length > 0 && char.IsUpper(parts[i][0]))
            {
                parts[i] = char.ToLowerInvariant(parts[i][0]) + parts[i][1..];
            }
        }

        return string.Join('.', parts);
    }

    /// <summary><c>ACCOUNT_NOT_PROVISIONED</c> → <c>account-not-provisioned</c>.</summary>
    private static string ToKebabCase(string errorCode) =>
        errorCode.Replace('_', '-').ToLowerInvariant();
}
