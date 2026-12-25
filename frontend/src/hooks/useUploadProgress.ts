import type { AxiosRequestConfig } from 'axios';
import { useState } from 'react';

export type OnUploadProgress = NonNullable<AxiosRequestConfig['onUploadProgress']>;

/**
 * Phần dữ liệu đã gửi đi (0–1), do trình duyệt đếm thật. Gọi `track()` ngay lúc gửi: nó đưa số về 0
 * rồi trả hàm để truyền vào `onUploadProgress` của lời gọi API.
 */
export function useUploadProgress() {
  const [sent, setSent] = useState(0);
  const track = (): OnUploadProgress => {
    setSent(0);
    return (e) => setSent(e.progress ?? 0);
  };
  return [sent, track] as const;
}
