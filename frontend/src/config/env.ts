/**
 * Đọc và validate biến môi trường lúc khởi động — thiếu biến bắt buộc thì throw ngay,
 * đừng để lỗi lộ ra khi người dùng bấm vào đúng tính năng đó (xem `.env.example`).
 *
 * `VITE_GOOGLE_CLIENT_ID` chưa đọc ở đây: luồng FR-AUTH-01 lấy URL Google từ
 * `GET /auth/google/start` nên frontend chưa cần tới client ID.
 */
function required(name: keyof ImportMetaEnv): string {
  const value = import.meta.env[name] as string | undefined;
  if (!value || value.includes('<')) {
    throw new Error(`Thiếu biến môi trường ${name} — copy .env.example thành .env.local rồi điền.`);
  }
  return value;
}

export const env = {
  apiBaseUrl: required('VITE_API_BASE_URL').replace(/\/+$/, ''),
} as const;
