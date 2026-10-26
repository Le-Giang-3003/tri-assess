import { z } from 'zod';

// Chính sách NFR-06 (backend `PasswordRules`): ≥ 10 ký tự, có cả chữ và số.
export const newPasswordField = z
  .string()
  .min(10, 'Mật khẩu phải có ít nhất 10 ký tự.')
  .regex(/\p{L}/u, 'Mật khẩu phải có cả chữ và số.')
  .regex(/\d/, 'Mật khẩu phải có cả chữ và số.');

export const PASSWORD_HINT = 'Ít nhất 10 ký tự, có cả chữ và số.';

// docs/api/usr.md: 1–39 ký tự, chữ/số/gạch nối, không gạch nối ở hai đầu hay hai cái liền nhau.
export const gitHubUsernameField = z
  .string()
  .trim()
  .regex(/^[A-Za-z0-9](?:[A-Za-z0-9]|-(?=[A-Za-z0-9])){0,38}$/, 'Username GitHub không hợp lệ.');
