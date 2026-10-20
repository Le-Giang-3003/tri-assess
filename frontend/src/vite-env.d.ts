/// <reference types="vite/client" />

/**
 * Hợp đồng TypeScript cho biến môi trường.
 *
 * MỖI LẦN THÊM MỘT BIẾN `VITE_*` PHẢI SỬA ĐÚNG BA CHỖ:
 *   1. `.env.example`     — khai biến + ghi rõ lấy giá trị ở đâu, bắt buộc hay không
 *   2. file này           — khai kiểu, để `import.meta.env.VITE_X` được typecheck
 *   3. `src/config/env.ts` — đọc và validate lúc khởi động (fail fast nếu thiếu)
 *
 * Thiếu bước 1 thì người kế tiếp clone về sẽ không biết phải điền gì.
 * Thiếu bước 2 thì `import.meta.env.VITE_X` là `any`, sai tên biến không ai phát hiện.
 * Thiếu bước 3 thì biến thiếu chỉ lộ ra khi người dùng bấm vào tính năng đó.
 *
 * Vite CHỈ nhúng biến có tiền tố `VITE_` vào bundle. Mọi biến ở đây đều đi vào
 * JavaScript tải về máy người dùng, nên KHÔNG BAO GIỜ đặt secret ở đây —
 * không client secret của Google, không API key của LLM, không connection string.
 * Secret chỉ sống ở backend (`appsettings.Development.json`).
 */
interface ImportMetaEnv {
  /** Base URL của REST API, đã gồm `/api/v1`. Ví dụ: `https://localhost:7001/api/v1` */
  readonly VITE_API_BASE_URL: string;

  /** OAuth Client ID của Google (public, không phải secret). Dùng cho FR-AUTH-01. */
  readonly VITE_GOOGLE_CLIENT_ID: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
