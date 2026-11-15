using FluentValidation;
using MediatR;
using TriAssess.Application.Common.Errors;

namespace TriAssess.Application.Common.Behaviors;

/// <summary>
/// Chạy toàn bộ FluentValidation validator của một request TRƯỚC khi handler chạy.
/// Đây là "global validation": handler không bao giờ phải tự kiểm hình dạng đầu vào.
/// </summary>
/// <remarks>
/// <para>
/// Gom lỗi của MỌI validator và MỌI field thành một <see cref="AppValidationException"/>,
/// để frontend nhận đủ lỗi trong một lần gọi thay vì sửa một field rồi lại bị trả về lỗi tiếp.
/// </para>
/// <para>
/// Validator chỉ kiểm HÌNH DẠNG đầu vào. Quy tắc cần truy vấn database thuộc handler —
/// xem SRS §5.1 cột Tầng.
/// </para>
/// </remarks>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var validatorList = validators as IValidator<TRequest>[] ?? validators.ToArray();
        if (validatorList.Length == 0) return await next();

        var results = await Task.WhenAll(
            validatorList.Select(v => v.ValidateAsync(request, cancellationToken)));

        var failures = results
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count == 0) return await next();

        // Gom theo field, và camelCase hoá tên field để khớp JSON mà frontend đã gửi lên.
        var errors = failures
            .GroupBy(f => ToCamelCase(f.PropertyName))
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).Distinct().ToArray());

        throw new AppValidationException(errors);
    }

    private static string ToCamelCase(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName)) return propertyName;

        // FluentValidation trả "NewPassword" hoặc "Items[0].Name"; chỉ hạ chữ đầu của mỗi đoạn.
        var parts = propertyName.Split('.');
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length > 0 && char.IsUpper(parts[i][0]))
            {
                parts[i] = char.ToLowerInvariant(parts[i][0]) + parts[i][1..];
            }
        }

        return string.Join('.', parts);
    }
}
