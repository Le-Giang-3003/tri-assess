using MediatR;
using Microsoft.Extensions.Options;
using TriAssess.Application.Common.Options;

namespace TriAssess.Application.Auth.Queries;

/// <summary>
/// NFR-06 · Chính sách mật khẩu đang hiệu lực, để frontend kiểm cùng ngưỡng với backend thay vì
/// tự giữ một bản sao (NFR-21: không hard-code ngưỡng).
/// </summary>
public sealed record GetPasswordPolicyQuery : IRequest<PasswordPolicyDto>;

/// <summary>Chính sách mật khẩu. Hai luật còn lại — có chữ và có số — là luật cố định, không phải ngưỡng.</summary>
/// <param name="MinLength">Số ký tự tối thiểu — <c>Auth:PasswordMinLength</c>.</param>
public sealed record PasswordPolicyDto(int MinLength);

/// <summary>NFR-06 · Đọc <c>Auth:PasswordMinLength</c>. Không truy vấn database, không cần đăng nhập.</summary>
public sealed class GetPasswordPolicyQueryHandler(IOptions<AuthOptions> authOptions)
    : IRequestHandler<GetPasswordPolicyQuery, PasswordPolicyDto>
{
    public Task<PasswordPolicyDto> Handle(
        GetPasswordPolicyQuery request,
        CancellationToken cancellationToken) =>
        Task.FromResult(new PasswordPolicyDto(authOptions.Value.PasswordMinLength));
}
