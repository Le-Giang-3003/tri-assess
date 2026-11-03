namespace TriAssess.Api.Contracts;

/// <summary>
/// Hình dạng body của các endpoint AUTH.
/// </summary>
/// <remarks>
/// <para>
/// Tách khỏi command là CÓ CHỦ Ý: đây là HỢP ĐỒNG HTTP, còn command là đầu vào của tầng
/// Application. Hai thứ hiện trùng nhau nhưng không phải luôn trùng — <c>logout</c> đã khác
/// (có thêm tham số query), và một ngày nào đó đổi hình dạng JSON mà không muốn đổi command.
/// </para>
/// <para>
/// Các record này KHÔNG có attribute validate. Mọi phép kiểm nằm ở FluentValidation của command,
/// để chỉ có MỘT nơi định nghĩa quy tắc và chỉ có MỘT hình dạng response lỗi (CLAUDE.md §3.1).
/// </para>
/// </remarks>
/// <param name="Code">Authorization code Google trả về ở query string của trang callback.</param>
/// <param name="State">Đúng giá trị nhận ở <c>/auth/google/start</c>. Dùng một lần.</param>
/// <param name="RedirectUri">Phải trùng giá trị đã gửi ở bước start.</param>
public sealed record GoogleCallbackRequest(string Code, string State, string RedirectUri);

/// <param name="RefreshToken">Refresh token còn hiệu lực và chưa bị xoay vòng.</param>
public sealed record RefreshSessionRequest(string RefreshToken);

/// <param name="Email">Email của tài khoản.</param>
/// <param name="Password">Mật khẩu dự phòng.</param>
public sealed record PasswordLoginRequest(string Email, string Password);

/// <param name="CurrentPassword">Bắt buộc khi tài khoản đã có mật khẩu; lần đặt đầu để trống.</param>
/// <param name="NewPassword">Theo NFR-06: ≥ 10 ký tự, có cả chữ và số.</param>
public sealed record SetPasswordRequest(string? CurrentPassword, string NewPassword);

/// <param name="Email">Email cần gửi link đặt lại mật khẩu.</param>
public sealed record ForgotPasswordRequest(string Email);

/// <param name="Token">Token lấy từ query string của link trong email.</param>
/// <param name="NewPassword">Theo NFR-06: ≥ 10 ký tự, có cả chữ và số.</param>
public sealed record ResetPasswordRequest(string Token, string NewPassword);

/// <param name="RefreshToken">
/// Token cụ thể cần thu hồi. Để trống thì thu hồi token của phiên đang gọi.
/// </param>
public sealed record LogoutRequest(string? RefreshToken);

/// <param name="Version">Phiên bản thông báo đang xác nhận — hiện hành hoặc phiên bản chờ.</param>
/// <param name="ResearchConsent">
/// Tuỳ chọn — đồng ý cho dữ liệu dùng trong nghiên cứu (FR-USR-05 [v1.1]). Bỏ trống là <c>false</c>.
/// </param>
public sealed record AcknowledgePrivacyNoticeRequest(int? Version, bool? ResearchConsent = null);

/// <param name="ResearchConsent">Bắt buộc — <c>true</c> đồng ý, <c>false</c> rút lại.</param>
public sealed record SetResearchConsentRequest(bool? ResearchConsent);

/// <summary>Thông điệp trung tính, dùng cho các endpoint luôn trả thành công.</summary>
/// <param name="Message">Nội dung để frontend hiển thị nguyên văn.</param>
public sealed record MessageResponse(string Message);
