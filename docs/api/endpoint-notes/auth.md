# Ghi chú endpoint — AUTH · Xác thực và phiên đăng nhập

> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong
> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:
>
> ```powershell
> node docs/api/build-endpoint-notes.mjs
> ```

**1 controller class · 10 action.** Mục lục cả 223 action: [`endpoint-notes.md`](../endpoint-notes.md). Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [`docs/api/auth.md`](../auth.md), và **nó đúng khi hai bên lệch**.

| Controller | Route gốc | Action |
| --- | --- | ---: |
| [`AuthController`](#authcontroller) | `/api/v1/auth` | 10 |

---

## AuthController

`/api/v1/auth` · `AuthController.cs` · 10 action

Module AUTH — 9 endpoint của FR-AUTH-01…06. Hợp đồng đầy đủ ở `docs/api/auth.md`.

Controller chỉ nhận request, gọi `IMediator` và trả kết quả. KHÔNG có `if` nghiệp vụ nào ở đây (CLAUDE.md §2.4) — mọi quy tắc nằm trong handler, mọi lỗi đi qua `AppExceptionHandler`.

Cả controller được miễn trừ khỏi màn chặn BR-38: người chưa có phiên thì chưa xác nhận được, và `/auth/me` là nơi frontend biết mình cần xác nhận gì.

### `GET /api/v1/auth/password-policy`

*Action* `GetPasswordPolicy` · *Quyền* **ẩn danh**

FR-AUTH-03, FR-AUTH-05 · Chính sách mật khẩu đang hiệu lực (`minLength`, NFR-06) — công khai vì trang đặt lại mật khẩu chạy khi chưa có phiên.

Lỗi: không có lỗi nghiệp vụ riêng — chỉ INTERNAL_ERROR khi cấu hình hỏng.

### `GET /api/v1/auth/google/start`

*Action* `StartGoogleSignIn` · *Quyền* **ẩn danh**

FR-AUTH-01 · Bắt đầu đăng nhập Google: trả URL authorize và `state`.

Lỗi: VALIDATION_FAILED · REDIRECT_URI_NOT_ALLOWED.

### `POST /api/v1/auth/google/callback`

*Action* `GoogleCallback` · *Quyền* **ẩn danh**

FR-AUTH-01, FR-AUTH-02 · Đổi authorization code của Google lấy phiên đăng nhập.

Lỗi: VALIDATION_FAILED · INVALID_STATE · GOOGLE_EXCHANGE_FAILED · ACCOUNT_NOT_PROVISIONED · ACCOUNT_INACTIVE.

### `POST /api/v1/auth/refresh`

*Action* `Refresh` · *Quyền* **ẩn danh**

FR-AUTH-02 · Xoay vòng refresh token và phát access token mới.

Lỗi: VALIDATION_FAILED · REFRESH_TOKEN_INVALID · REFRESH_TOKEN_REUSED · ACCOUNT_INACTIVE.

Frontend KHÔNG gọi endpoint này song song nhiều lần — lần thứ hai sẽ nhận REFRESH_TOKEN_REUSED và toàn bộ phiên bị thu hồi. Dùng một hàng đợi cho refresh.

### `POST /api/v1/auth/login`

*Action* `Login` · *Quyền* **ẩn danh**

FR-AUTH-04 · Đăng nhập bằng email và mật khẩu dự phòng. Độ ưu tiên `Should`.

Lỗi: VALIDATION_FAILED · INVALID_CREDENTIALS · ACCOUNT_LOCKED · RATE_LIMITED (theo IP).

INVALID_CREDENTIALS gộp bốn nguyên nhân CÓ CHỦ Ý theo FR-AUTH-04 — frontend không được tự diễn giải thêm.

### `POST /api/v1/auth/password`

*Action* `SetPassword` · *Quyền* `đã đăng nhập`

FR-AUTH-03 · Đặt hoặc đổi mật khẩu dự phòng của chính người gọi. Độ ưu tiên `Should`.

Lỗi: VALIDATION_FAILED · CURRENT_PASSWORD_REQUIRED · INVALID_CREDENTIALS · ACCOUNT_INACTIVE.

Thành công thì thu hồi mọi phiên KHÁC, giữ lại phiên đang gọi.

### `POST /api/v1/auth/password/forgot`

*Action* `ForgotPassword` · *Quyền* **ẩn danh**

FR-AUTH-05 · Yêu cầu link đặt lại mật khẩu. Độ ưu tiên `Should`.

LUÔN trả 202 bất kể email có tồn tại hay không — chống dò email, cùng lý do với FR-AUTH-04. Vượt hạn mức theo email cũng vẫn 202 (im lặng không gửi). Lỗi: VALIDATION_FAILED · RATE_LIMITED (chỉ hạn mức theo IP).

### `POST /api/v1/auth/password/reset`

*Action* `ResetPassword` · *Quyền* **ẩn danh**

FR-AUTH-05 · Đặt lại mật khẩu bằng token trong email. Độ ưu tiên `Should`.

Lỗi: VALIDATION_FAILED · RESET_TOKEN_INVALID.

Thành công thì thu hồi TOÀN BỘ phiên — không giữ lại phiên nào.

### `POST /api/v1/auth/logout`

*Action* `Logout` · *Quyền* `đã đăng nhập`

FR-AUTH-06 · Đăng xuất: thu hồi refresh token của phiên hiện tại, hoặc của mọi phiên.

IDEMPOTENT — gọi lại khi token đã bị thu hồi vẫn trả 204. Tài khoản vừa bị vô hiệu hoá vẫn đăng xuất được, để thu hồi refresh token của chính mình. Lỗi: UNAUTHENTICATED · TOKEN_EXPIRED.

### `GET /api/v1/auth/me`

*Action* `Me` · *Quyền* `đã đăng nhập`

FR-AUTH-01 · Principal hiện tại: account role, phân công, trạng thái privacy notice.

Đây là DỮ LIỆU ĐỂ VẼ GIAO DIỆN, không phải để phân quyền — backend vẫn kiểm đủ ba lớp ở mọi endpoint (NFR-05). Lỗi: UNAUTHENTICATED · TOKEN_EXPIRED · ACCOUNT_INACTIVE.
