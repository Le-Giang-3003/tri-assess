# AUTH — Authentication (6 FR)

Căn cứ: `docs/srs/10-fr-auth.md` (SRS §3.2) · `docs/api/auth.md` · `NFR-06`.
Mọi đường dẫn tính từ `backend/`.

| FR | Hành vi SRS yêu cầu | Trạng thái | Hiện thực thật | Thiếu / Gap | Evidence | Pri |
| --- | --- | --- | --- | --- | --- | --- |
| **FR-AUTH-01** | Google OAuth/OIDC cho tài khoản đã import; email lạ → từ chối (BR-20); lưu `GoogleSubjectId` lần đầu rồi khớp theo nó; tài khoản vô hiệu → từ chối | `IMPLEMENTED` | `GET /auth/google/start` + `POST /auth/google/callback` → `StartGoogleSignInCommand`, `SignInWithGoogleCommand` → `SessionIssuer` | — | `src/TriAssess.Application/Auth/Commands/SignInWithGoogleCommand.cs` · `src/TriAssess.Api/Controllers/AuthController.cs:38,57` | — |
| **FR-AUTH-02** | Access token 15 phút, refresh token 7 ngày xoay vòng; dùng lại token đã thu hồi → thu hồi cả chuỗi | `IMPLEMENTED` | `POST /auth/refresh` → `RefreshSessionCommand`; hai ngưỡng ở `AuthOptions.AccessTokenLifetimeMinutes = 15`, `RefreshTokenLifetimeDays = 7` (cấu hình, không hard-code) | — | `src/TriAssess.Application/Auth/Commands/RefreshSessionCommand.cs` · `src/TriAssess.Application/Common/Options/AuthOptions.cs:18,21` | — |
| **FR-AUTH-03** | Đặt / đổi mật khẩu dự phòng sau khi đăng nhập; đổi mật khẩu thu hồi các phiên khác | `IMPLEMENTED` | `POST /auth/password` → `SetPasswordCommand`; chính sách ở `PasswordRules` | — | `src/TriAssess.Application/Auth/Commands/SetPasswordCommand.cs` · `src/TriAssess.Application/Auth/Common/PasswordRules.cs` | — |
| **FR-AUTH-04** | Đăng nhập email + mật khẩu; 5 lần sai khoá 15 phút; thông điệp lỗi không tiết lộ email có tồn tại | `IMPLEMENTED` | `POST /auth/login` → `SignInWithPasswordCommand`; bốn nguyên nhân đều trả `401 INVALID_CREDENTIALS` với `InternalReason` chỉ vào log; bộ đếm sai dùng concurrency token nên đúng cả khi gọi song song | — | `src/TriAssess.Application/Auth/Commands/SignInWithPasswordCommand.cs:151` · `src/TriAssess.Infrastructure/Persistence/Configurations/IdentityConfigurations.cs:26` · test `Auth/SignInWithPasswordConcurrencyTests.cs` | — |
| **FR-AUTH-05** | Đặt lại mật khẩu qua link email, hiệu lực 30 phút, dùng một lần, chỉ cho tài khoản đã có mật khẩu | `PARTIALLY_IMPLEMENTED` | `POST /auth/password/forgot` + `/reset` → `RequestPasswordResetCommand`, `ResetPasswordCommand`; token hash SHA-256 tất định; `SmtpEmailSender` gửi thật | **Không có hàng đợi gửi lại** — `SmtpEmailSender` bắt mọi lỗi và chỉ ghi log mức Error, nên một đợt SMTP chết là một đợt thư mất, và người dùng không nhận được thông báo nào. `[F9]` · `be-open-issues.md B2` | `src/TriAssess.Infrastructure/Email/SmtpEmailSender.cs:342` | High |
| **FR-AUTH-06** | Đăng xuất; thu hồi refresh token hiện tại | `IMPLEMENTED` | `POST /auth/logout` → `SignOutCommand`, miễn trừ `AccountGate` qua `[AllowInactiveAccount]` | — | `src/TriAssess.Api/Controllers/AuthController.cs` · `src/TriAssess.Application/Auth/Commands/SignOutCommand.cs` | — |

## Ghi chú riêng của module

- **`NFR-06` đạt đủ**: `AspNetPasswordHasher` dùng `PasswordHasher<User>` của ASP.NET Core
  (PBKDF2-HMAC-SHA512, 100 000 vòng, salt riêng). Refresh token và reset token lưu **hash
  SHA-256 tất định** — có chủ ý và được giải thích tại chỗ: tra theo hash cần một hash tất định,
  và token là chuỗi ngẫu nhiên entropy cao nên không có nguy cơ dò ngược như mật khẩu
  (`src/TriAssess.Infrastructure/Identity/HashingServices.cs:51`).
- **Hai ngoại lệ "lỗi phải mơ hồ"** (`backend/CLAUDE.md` §3.3) được hiện thực đúng cả hai chỗ.
- **`AuthController` là controller duy nhất không có `[Authorize]` ở mức class** — đúng: 6 trong
  9 action của nó là `[AllowAnonymous]`, ba action còn lại khai `[Authorize]` ở mức action.
- **Khoảng trống test**: `AuthEndpointTests.cs` có 21 fact nhưng chỉ **1** dòng khẳng định một
  nhánh từ chối. Hạn mức theo IP được phủ riêng ở `RateLimitingTests.cs` (4 fact) với host riêng
  theo bẫy #8.
