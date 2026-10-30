import { useSyncExternalStore } from 'react';

/**
 * `true` khi media query khớp. Dùng khi một khối phải dựng ĐÚNG MỘT LẦN (form đang mở giữ state
 * riêng) thay vì dựng cả hai bản rồi ẩn một bản bằng CSS.
 */
export function useMediaQuery(query: string): boolean {
  return useSyncExternalStore(
    (onChange) => {
      const media = window.matchMedia(query);
      media.addEventListener('change', onChange);
      return () => media.removeEventListener('change', onChange);
    },
    () => window.matchMedia(query).matches,
  );
}
