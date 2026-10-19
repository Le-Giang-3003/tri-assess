namespace TriAssess.Application.Common.Abstractions;

/// <summary>
/// Kho tạm giữ <c>state</c> và <c>code_verifier</c> giữa hai bước của luồng Google OAuth.
/// </summary>
/// <remarks>
/// <para>
/// <c>state</c> chống CSRF; <c>code_verifier</c> là bản gốc của <c>code_challenge</c> trong PKCE
/// và KHÔNG BAO GIỜ ra client. Mỗi bản ghi dùng MỘT LẦN và hết hạn sau 10 phút.
/// </para>
/// <para>
/// Implementation hiện tại dùng bộ nhớ của tiến trình — đủ cho một instance. Hệ quả đã biết:
/// server khởi động lại giữa lúc người dùng đang ở trang Google thì họ phải bấm đăng nhập lại.
/// Chấp nhận được cho giai đoạn này; khi chạy nhiều instance thì đổi sang Redis hoặc một bảng,
/// chỉ cần thay implementation.
/// </para>
/// </remarks>
public interface IOAuthStateStore
{
    /// <summary>Lưu một phiên khởi tạo đăng nhập. Trả về thời điểm hết hạn để API báo cho frontend.</summary>
    DateTime Save(string state, OAuthStateEntry entry);

    /// <summary>
    /// Lấy ra và XOÁ bản ghi theo <c>state</c>. Trả <c>null</c> khi không tồn tại, đã dùng,
    /// hoặc đã hết hạn — cả ba đều ra <c>INVALID_STATE</c>.
    /// </summary>
    OAuthStateEntry? Consume(string state);
}

/// <summary>Dữ liệu server giữ lại giữa hai bước của luồng OAuth.</summary>
/// <param name="CodeVerifier">Bản gốc PKCE. Không ra client.</param>
/// <param name="RedirectUri">
/// Giá trị đã dùng khi dựng URL authorize. Giữ lại để đối chiếu với giá trị client gửi ở bước
/// callback — Google yêu cầu hai lần phải khớp.
/// </param>
public sealed record OAuthStateEntry(string CodeVerifier, string RedirectUri);
