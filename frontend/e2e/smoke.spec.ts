import { expect, test } from '@playwright/test';

/**
 * Smoke test của BỘ KHUNG E2E, không phải test nghiệp vụ.
 *
 * Nó chứng minh Playwright dựng được dev server (xem `webServer` trong
 * `playwright.config.ts`), mở được trang, và `baseURL` trỏ đúng cổng 5173.
 *
 * Người làm luồng đăng nhập đầu tiên hãy XOÁ file này và viết spec thật.
 */
test('trang chủ mở được và render bộ khung', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'TriAssess' })).toBeVisible();
});
