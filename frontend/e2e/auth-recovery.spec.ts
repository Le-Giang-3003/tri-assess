import { expect, test } from '@playwright/test';

test.beforeEach(async ({ page }) => {
  await page.route('**/api/v1/**', (route) => route.abort());
  await page.route('https://fonts.googleapis.com/**', (route) =>
    route.fulfill({ contentType: 'text/css', body: '' }),
  );
});

for (const colorScheme of ['light', 'dark'] as const) {
  for (const width of [360, 1280]) {
    test(`recovery and callback remain usable: ${colorScheme}, ${width}px`, async ({ page }) => {
      await page.emulateMedia({ colorScheme });
      await page.setViewportSize({ width, height: 640 });
      for (const path of ['/auth/reset-password', '/auth/callback?error=access_denied']) {
        await page.goto(path);
        await expect(page.locator('.login-panel')).toBeVisible();
        await expect(page.locator('main h1')).toBeVisible();
        expect(
          await page.evaluate('document.documentElement.scrollWidth <= window.innerWidth'),
        ).toBe(true);
      }
      await page.getByRole('link', { name: 'Về trang đăng nhập' }).click();
      await expect(page).toHaveURL(/\/login$/);
    });
  }
}

test('invalid reset link leads directly to requesting another link', async ({ page }) => {
  await page.route('**/auth/password/reset', (route) =>
    route.fulfill({
      status: 400,
      contentType: 'application/problem+json',
      body: JSON.stringify({ status: 400, code: 'RESET_TOKEN_INVALID', title: 'Invalid token' }),
    }),
  );
  await page.goto('/auth/reset-password?token=expired-test-token');
  await page.getByLabel('Mật khẩu mới', { exact: true }).fill('Example12345');
  await page.getByRole('button', { name: 'Hiện mật khẩu mới', exact: true }).click();
  await expect(page.locator('#new-password')).toHaveAttribute('type', 'text');
  await page.getByLabel('Nhập lại mật khẩu mới', { exact: true }).fill('Example12345');
  await page.getByRole('button', { name: 'Đặt mật khẩu mới', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText('Liên kết không còn hiệu lực');
  await page.getByRole('link', { name: 'Xin liên kết đặt lại mới' }).click();
  await expect(page.getByRole('heading', { name: 'Quên mật khẩu?' })).toBeVisible();
  const message = 'Nếu email tồn tại và đã có mật khẩu, một liên kết đặt lại đã được gửi.';
  await page.route('**/auth/password/forgot', (route) =>
    route.fulfill({
      status: 202,
      contentType: 'application/json',
      body: JSON.stringify({ success: true, data: { message } }),
    }),
  );
  await page.getByLabel('Email', { exact: true }).fill('student@example.test');
  await page.getByRole('button', { name: 'Gửi liên kết đặt lại' }).click();
  await expect(page.getByRole('status')).toContainText(message);
});

test('Google callback rejects mismatched state without exchanging the code', async ({ page }) => {
  let exchanges = 0;
  await page.route('**/auth/google/callback', (route) => {
    exchanges += 1;
    return route.abort();
  });
  await page.goto('/auth/callback?code=test-code&state=unmatched');
  await expect(page.getByText(/Phiên đăng nhập này không khớp/)).toBeVisible();
  expect(exchanges).toBe(0);
});
