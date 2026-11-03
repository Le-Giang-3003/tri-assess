namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Người gọi của request hiện tại, đọc từ access token. Implementation ở tầng Api vì nó
/// cần <c>HttpContext</c> — Application chỉ biết interface này.
/// </summary>
/// <remarks>
/// Đây là LỚP 1 và LỚP 3 của mô hình phân quyền (xác thực + account role). Lớp 2 (phân công theo
/// nhóm và mốc) thuộc assignment guard, sẽ thêm khi có module ACD — xem API doc §2.
/// </remarks>
public interface ICurrentUser
{
    /// <summary><c>null</c> nghĩa là request chưa xác thực.</summary>
    int? UserId { get; }

    string? Email { get; }

    /// <summary>Các account role đang giữ. Rỗng nếu chưa xác thực.</summary>
    IReadOnlyCollection<string> Roles { get; }

    /// <summary>
    /// Id của refresh token đã phát ra access token này (claim <c>sid</c>).
    /// Dùng để đăng xuất đúng phiên hiện tại, và để đổi mật khẩu giữ lại phiên đang gọi.
    /// </summary>
    int? SessionTokenId { get; }

    /// <summary>Địa chỉ IP của request, ghi vào audit log và bằng chứng xác nhận privacy notice.</summary>
    string? IpAddress { get; }

    bool IsAuthenticated { get; }

    /// <summary>
    /// Trả về <see cref="UserId"/> hoặc ném <c>UNAUTHENTICATED</c>. Dùng trong handler của các
    /// endpoint đã yêu cầu <c>[Authorize]</c>, nơi thiếu user là lỗi lập trình chứ không phải
    /// trạng thái hợp lệ.
    /// </summary>
    int RequireUserId();
}
