import { fileURLToPath, URL } from 'node:url';

import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

import { i18nPlugin } from './i18n/plugin.ts';

export default defineConfig({
  plugins: [i18nPlugin(), react(), tailwindcss()],

  optimizeDeps: {
    // Prebundle MỌI dependency ngay lần đầu. Vite phát hiện dep muộn thì tối ưu lại giữa chừng, và cache
    // từng có HAI chunk React giống hệt (`react-CLHRhnU7.js` + `react-fZ5fD0_m.js`): react-hook-form,
    // lucide-react, radix-ui dùng một bản, react-dom dùng bản kia → `Cannot read properties of null
    // (reading 'useRef')`. Khai thêm dep mới thì thêm vào đây.
    include: [
      '@hookform/resolvers/zod',
      '@tanstack/react-query',
      'axios',
      'class-variance-authority',
      'lucide-react',
      'radix-ui',
      'react',
      'react-dom',
      'react-dom/client',
      'react-hook-form',
      'react-router',
      'react/jsx-dev-runtime',
      'react/jsx-runtime',
      'zod',
      'zustand',
      'zustand/middleware',
    ],
  },

  resolve: {
    alias: {
      // `@/...` -> `src/...`. Khai ở cả đây và trong tsconfig.*.json —
      // Vite dùng cái này lúc bundle, TypeScript dùng cái kia lúc typecheck.
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },

  server: {
    port: 5173,

    // KHÔNG đổi `strictPort` thành false. Backend ghim cứng origin 5173 ở
    // `Cors:AllowedOrigins` và `Google:AllowedRedirectUris`; nếu Vite tự nhảy
    // sang 5174 thì Google trả `redirect_uri_mismatch` và CORS chặn mọi request,
    // mà lỗi hiện ra lại không hề nhắc tới cổng.
    strictPort: true,

    // Nếu không muốn bật CORS phía backend, bỏ comment khối dưới và đổi
    // VITE_API_BASE_URL thành `/api/v1` để request đi qua dev server.
    // proxy: {
    //   '/api': { target: 'https://localhost:7001', changeOrigin: true, secure: false },
    //   '/hubs': { target: 'https://localhost:7001', ws: true, secure: false },
    // },
  },

  build: {
    outDir: 'dist',
    sourcemap: true,
  },

  test: {
    globals: true,
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    // `.env.local` không được nạp ở mode test; `config/env.ts` cần biến này lúc import.
    env: { VITE_API_BASE_URL: 'http://localhost:7001/api/v1' },
    include: ['src/**/*.{test,spec}.{ts,tsx}', 'i18n/**/*.test.ts'],

    // `e2e/` là của Playwright, không phải Vitest. Để lẫn thì Vitest sẽ nạp
    // `@playwright/test` và chết với "Playwright Test did not expect test() to be called here".
    exclude: ['e2e/**', 'node_modules/**', 'dist/**'],

    coverage: {
      provider: 'v8',
      reporter: ['text', 'html', 'lcov'],
      reportsDirectory: './coverage',
      include: ['src/**/*.{ts,tsx}'],
      exclude: ['src/**/*.{test,spec}.{ts,tsx}', 'src/test/**', 'src/components/ui/**'],
    },
  },
});
