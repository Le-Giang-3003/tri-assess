import { defineConfig, devices } from '@playwright/test';

// Chạy FE thật nối BE thật (cổng 5174 → API 5099, DB TriAssessE2E). Không dựng web server.
export default defineConfig({
  testDir: './e2e-live',
  workers: 1,
  timeout: 90_000,
  reporter: [['list']],
  use: { baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:5174', ...devices['Desktop Chrome'], screenshot: 'off' },
});
