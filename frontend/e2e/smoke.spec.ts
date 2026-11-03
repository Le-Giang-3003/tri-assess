import { expect, test } from '@playwright/test';

/** Chưa đăng nhập: mở `/` phải về SCR-01 với nút đăng nhập Google. */
test('chưa đăng nhập thì về trang đăng nhập', async ({ page }) => {
  await page.goto('/');
  await expect(page).toHaveURL(/\/login$/);
  await expect(page.getByRole('heading', { name: 'Đăng nhập' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Đăng nhập bằng Google' })).toBeVisible();
});
