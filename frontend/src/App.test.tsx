import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import App from './App.tsx';

/**
 * Smoke test của BỘ KHUNG TEST, không phải test nghiệp vụ.
 *
 * Nó chỉ chứng minh bốn thứ đã lắp đúng: Vitest chạy, jsdom có DOM, Testing
 * Library render được component React, và matcher của jest-dom
 * (`toBeInTheDocument`) đã được nạp qua `src/test/setup.ts`.
 *
 * Người thay `App.tsx` bằng `<RouterProvider>` hãy XOÁ file này và viết test
 * thật cho màn hình đầu tiên.
 */
describe('bộ khung test', () => {
  it('render được App và nạp được matcher của jest-dom', () => {
    render(<App />);
    expect(screen.getByRole('heading', { name: 'TriAssess' })).toBeInTheDocument();
  });
});
