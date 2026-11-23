namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi có chủ ý của ứng dụng — thứ mà middleware biết cách biến thành RFC 9457 Problem Details.
/// Mọi exception KHÔNG kế thừa lớp này đều bị coi là lỗi không lường trước và ra 500.
/// </summary>
/// <remarks>
/// Kiểu của exception quyết định HTTP status; <see cref="Code"/> quyết định nghĩa chính xác.
/// Hai thứ tách nhau vì nhiều mã lỗi dùng chung một status (ba mã 403 của NFR-05 + BR-31).
/// </remarks>
public abstract class AppException : Exception
{
    protected AppException(
        string code,
        string title,
        string? detail = null,
        string? internalReason = null,
        IReadOnlyDictionary<string, string[]>? errors = null,
        IReadOnlyDictionary<string, object?>? extensions = null,
        Exception? innerException = null)
        : base(detail ?? title, innerException)
    {
        Code = code;
        Title = title;
        Detail = detail;
        InternalReason = internalReason;
        Errors = errors;
        Extensions = extensions;
    }

    /// <summary>HTTP status tương ứng.</summary>
    public abstract int StatusCode { get; }

    /// <summary>Lỗi phát sinh ở tầng nào.</summary>
    public abstract ErrorSource ErrorSource { get; }

    /// <summary>Mã lỗi — hợp đồng với frontend. Lấy từ <see cref="ErrorCodes"/>.</summary>
    public string Code { get; }

    /// <summary>Tiêu đề cho người đọc.</summary>
    public string Title { get; }

    /// <summary>Giải thích cho người đọc. Có thể <c>null</c>.</summary>
    public string? Detail { get; }

    /// <summary>
    /// Lý do CHÍNH XÁC, chỉ để ghi log. KHÔNG BAO GIỜ được serialize ra response.
    /// Đây là cách giữ khả năng debug ở hai chỗ mà đặc tả buộc thông điệp phải mơ hồ
    /// (<c>INVALID_CREDENTIALS</c>, <c>RESET_TOKEN_INVALID</c> — CLAUDE.md §3.3).
    /// </summary>
    public string? InternalReason { get; }

    /// <summary>Lỗi theo từng field. Chỉ có ở <c>VALIDATION_FAILED</c>.</summary>
    public IReadOnlyDictionary<string, string[]>? Errors { get; }

    /// <summary>Field phụ thêm vào envelope, ví dụ <c>lockoutEndAt</c> của <c>ACCOUNT_LOCKED</c>.</summary>
    public IReadOnlyDictionary<string, object?>? Extensions { get; }
}

/// <summary>400 · Đầu vào sai hình dạng. Kèm lỗi theo từng field.</summary>
public sealed class AppValidationException : AppException
{
    public AppValidationException(IReadOnlyDictionary<string, string[]> errors, string? detail = null)
        : base(ErrorCodes.ValidationFailed, "Dữ liệu không hợp lệ", detail, errors: errors) { }

    public AppValidationException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] }) { }

    public override int StatusCode => 400;
    public override ErrorSource ErrorSource => ErrorSource.Validation;
}

/// <summary>
/// 400 · Đầu vào hợp lệ về hình dạng nhưng không dùng được: state sai, token hết hạn,
/// redirect URI không cho phép.
/// </summary>
public sealed class BadRequestException(
    string code,
    string title,
    string? detail = null,
    string? internalReason = null,
    IReadOnlyDictionary<string, object?>? extensions = null)
    : AppException(code, title, detail, internalReason, extensions: extensions)
{
    public override int StatusCode => 400;
    public override ErrorSource ErrorSource => ErrorSource.Validation;
}

/// <summary>400 · Vi phạm một quy tắc nghiệp vụ. <c>detail</c> phải nêu mã <c>BR-xx</c>.</summary>
public sealed class BusinessRuleException(
    string detail,
    string? code = null,
    string? title = null,
    IReadOnlyDictionary<string, object?>? extensions = null)
    : AppException(
        code ?? ErrorCodes.BusinessRuleViolated,
        title ?? "Vi phạm quy tắc nghiệp vụ",
        detail,
        extensions: extensions)
{
    public override int StatusCode => 400;
    public override ErrorSource ErrorSource => ErrorSource.BusinessRule;
}

/// <summary>401 · Chưa xác thực, hoặc thông tin xác thực sai.</summary>
public sealed class UnauthenticatedException(
    string code,
    string title,
    string? detail = null,
    string? internalReason = null)
    : AppException(code, title, detail, internalReason)
{
    public override int StatusCode => 401;
    public override ErrorSource ErrorSource => ErrorSource.Authentication;
}

/// <summary>
/// 403 · Đã xác thực nhưng không đủ quyền. Chọn ĐÚNG MỘT trong các mã: <c>FORBIDDEN_ROLE</c>,
/// <c>FORBIDDEN_ASSIGNMENT</c>, <c>FORBIDDEN_BEFORE_JUDGMENT_LOCK</c>,
/// <c>PRIVACY_NOTICE_REQUIRED</c>, <c>ACCOUNT_NOT_PROVISIONED</c>, <c>ACCOUNT_INACTIVE</c>.
/// </summary>
public sealed class ForbiddenException(
    string code,
    string title,
    string? detail = null,
    string? internalReason = null,
    IReadOnlyDictionary<string, object?>? extensions = null)
    : AppException(code, title, detail, internalReason, extensions: extensions)
{
    public override int StatusCode => 403;
    public override ErrorSource ErrorSource => ErrorSource.Authorization;
}

/// <summary>
/// 404 · Không tồn tại, HOẶC người gọi không được phép biết nó tồn tại.
/// Id trong hệ thống này là số tuần tự đoán được, nên trả 403 ở đây là rò rỉ sự tồn tại.
/// </summary>
public sealed class NotFoundException(string resource, object? key = null)
    : AppException(
        ErrorCodes.NotFound,
        "Không tìm thấy",
        key is null ? $"Không tìm thấy {resource}." : $"Không tìm thấy {resource} với định danh {key}.")
{
    public override int StatusCode => 404;
    public override ErrorSource ErrorSource => ErrorSource.NotFound;
}

/// <summary>409 · Tranh chấp đồng thời, hoặc trạng thái không cho phép thao tác.</summary>
public sealed class ConflictException(
    string detail,
    string? code = null,
    string? title = null,
    IReadOnlyDictionary<string, object?>? extensions = null,
    string? internalReason = null)
    : AppException(
        code ?? ErrorCodes.Conflict,
        title ?? "Xung đột dữ liệu",
        detail,
        internalReason,
        extensions: extensions)
{
    public override int StatusCode => 409;
    public override ErrorSource ErrorSource => ErrorSource.Conflict;
}

/// <summary>423 · Tài khoản bị khoá tạm, hoặc dữ liệu đã niêm phong.</summary>
public sealed class LockedException(
    string code,
    string title,
    string? detail = null,
    IReadOnlyDictionary<string, object?>? extensions = null)
    : AppException(code, title, detail, extensions: extensions)
{
    public override int StatusCode => 423;
    public override ErrorSource ErrorSource => ErrorSource.Authorization;
}

/// <summary>429 · Vượt hạn mức gọi.</summary>
/// <remarks>
/// <paramref name="code"/> và <paramref name="title"/> là TUỲ CHỌN và mặc định giữ nguyên hành vi
/// cũ. Chúng tồn tại vì không phải mọi 429 có cùng nguyên nhân: hạn mức HTTP của chính TriAssess
/// (<c>RATE_LIMITED</c>) khác với việc tôn trọng hạn mức của GitHub
/// (<c>REPOSITORY_SYNC_TOO_SOON</c>, FR-ANL-01), và CLAUDE.md §3.2 đòi mỗi nguyên nhân một mã.
/// </remarks>
public sealed class RateLimitedException(
    TimeSpan retryAfter,
    string? detail = null,
    string? code = null,
    string? title = null)
    : AppException(
        code ?? ErrorCodes.RateLimited,
        title ?? "Quá nhiều yêu cầu",
        detail ?? $"Thử lại sau {(int)retryAfter.TotalSeconds} giây.",
        extensions: new Dictionary<string, object?> { ["retryAfterSeconds"] = (int)retryAfter.TotalSeconds })
{
    public TimeSpan RetryAfter { get; } = retryAfter;
    public override int StatusCode => 429;
    public override ErrorSource ErrorSource => ErrorSource.RateLimit;
}

/// <summary>503 · Dịch vụ ngoài lỗi. KHÔNG dùng cho đường niêm phong hay ra quyết định (NFR-10).</summary>
/// <remarks>
/// <paramref name="code"/> là TUỲ CHỌN, mặc định <c>DEPENDENCY_UNAVAILABLE</c>. Module nào cần
/// frontend phản ứng KHÁC khi dịch vụ của nó lỗi thì truyền mã riêng — ví dụ
/// <c>ANALYTICS_PROVIDER_UNAVAILABLE</c> của FR-ANL-01, nơi người dùng cần thấy "số liệu chưa
/// đồng bộ được, thử lại sau" chứ không phải một lỗi hệ thống chung.
/// </remarks>
public sealed class ExternalServiceException(
    string service,
    string? detail = null,
    Exception? inner = null,
    string? code = null)
    : AppException(
        code ?? ErrorCodes.DependencyUnavailable,
        "Dịch vụ bên ngoài không khả dụng",
        detail ?? $"{service} hiện không phản hồi.",
        internalReason: service,
        innerException: inner)
{
    public override int StatusCode => 503;
    public override ErrorSource ErrorSource => ErrorSource.ExternalService;
}
