using MediatR;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.Users.Common;

namespace TriAssess.Application.Users.Queries;

/// <summary>FR-USR-01 · Chi tiết một tài khoản cho màn hình quản trị — api doc §4.1.3.</summary>
public sealed record GetUserDetailQuery(int UserId) : IRequest<UserDetailDto>;

/// <summary>
/// FR-USR-01 · Đọc tài khoản kèm role, hồ sơ, trạng thái khoá tạm, bản xác nhận thông báo gần
/// nhất và phân công còn hiệu lực.
/// </summary>
/// <remarks>
/// <para>
/// Phân công hiện trả rỗng: ba bảng phân công thuộc module ACD và SCH, chưa có. Hình dạng đã khớp
/// hợp đồng nên frontend không phải sửa khi hai module kia lên.
/// </para>
/// <para>Lỗi: NOT_FOUND.</para>
/// </remarks>
public sealed class GetUserDetailQueryHandler(UserDetailReader reader)
    : IRequestHandler<GetUserDetailQuery, UserDetailDto>
{
    public async Task<UserDetailDto> Handle(GetUserDetailQuery request, CancellationToken cancellationToken) =>
        await reader.ReadAsync(request.UserId, cancellationToken)
        ?? throw new NotFoundException("tài khoản", request.UserId);
}
