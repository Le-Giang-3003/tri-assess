// Chạy trước mỗi file test (khai ở `test.setupFiles` của vite.config.ts).
// Thêm matcher của jest-dom cho Vitest: toBeInTheDocument, toHaveAttribute, ...
import '@testing-library/jest-dom/vitest';

// jsdom không có matchMedia; `stores/theme.ts` đọc nó lúc nạp module.
if (typeof window.matchMedia !== 'function') {
  Object.defineProperty(window, 'matchMedia', {
    writable: true,
    value: (query: string): MediaQueryList =>
      ({
        matches: false,
        media: query,
        onchange: null,
        addEventListener: () => undefined,
        removeEventListener: () => undefined,
        addListener: () => undefined,
        removeListener: () => undefined,
        dispatchEvent: () => false,
      }) as MediaQueryList,
  });
}
