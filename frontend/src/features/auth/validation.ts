import { z } from 'zod';

/**
 * Chính sách NFR-06 (backend `PasswordRules`): có cả chữ và số, và ≥ `minLength` ký tự.
 * `minLength` lấy từ `GET /auth/password-policy` (`usePasswordPolicy`) chứ không viết cứng ở đây —
 * chưa có giá trị (đang tải, hoặc lỗi mạng) thì bỏ kiểm độ dài; server vẫn kiểm và trả `errors`.
 */
export const newPasswordField = (minLength?: number) => {
  const base = z.string();
  return (minLength ? base.min(minLength, `Mật khẩu phải có ít nhất ${minLength} ký tự.`) : base)
    .regex(/\p{L}/u, 'Mật khẩu phải có cả chữ và số.')
    .regex(/\d/, 'Mật khẩu phải có cả chữ và số.');
};

export const passwordHint = (minLength?: number) =>
  minLength ? `Ít nhất ${minLength} ký tự, có cả chữ và số.` : 'Có cả chữ và số.';

// docs/api/usr.md: 1–39 ký tự, chữ/số/gạch nối, không gạch nối ở hai đầu hay hai cái liền nhau.
// 39 là giới hạn của chính GitHub (không phải ngưỡng của hệ thống), nên giữ ở đây.
export const gitHubUsernameField = z
  .string()
  .trim()
  .regex(/^[A-Za-z0-9](?:[A-Za-z0-9]|-(?=[A-Za-z0-9])){0,38}$/, 'Username GitHub không hợp lệ.');
