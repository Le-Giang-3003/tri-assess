import { expect, test } from '@playwright/test';

test.beforeEach(async ({ page }) => {
  await page.route('**/api/v1/**', (route) => route.abort());
  await page.route('https://fonts.googleapis.com/**', (route) =>
    route.fulfill({ contentType: 'text/css', body: '' }),
  );
});

for (const colorScheme of ['light', 'dark'] as const) {
  for (const [width, height] of [
    [360, 800],
    [768, 1024],
    [1024, 768],
    [1366, 768],
    [1440, 900],
    [1920, 1080],
  ]) {
    test(`Login layout ${colorScheme} ${width}x${height}`, async ({ page }) => {
      const runtimeErrors: string[] = [];
      page.on('pageerror', (error) => runtimeErrors.push(error.message));
      await page.emulateMedia({ colorScheme });
      await page.setViewportSize({ width, height });
      await page.goto('/login');
      await expect(page.getByRole('heading', { name: 'Đăng nhập', exact: true })).toBeVisible();
      const panel = await page.locator('.login-panel').boundingBox();
      const intro = await page.locator('.login-intro').boundingBox();
      if (width >= 1366) {
        const headline = page.locator('.login-headline');
        await expect(headline).toHaveText('Đánh giá đồ án tốt nghiệp');
        // "Đánh giá đồ án" / "tốt nghiệp": đúng hai dòng.
        const lineHeight = await headline.evaluate(
          (el: { computedStyleMap: () => { get: (name: string) => { value: number } } }) =>
            el.computedStyleMap().get('font-size').value * 1.06,
        );
        const title = await headline.boundingBox();
        expect(Math.round(title!.height / lineHeight)).toBe(2);
        expect(title!.x + title!.width).toBeLessThan(panel!.x);
        expect(panel!.width).toBeGreaterThanOrEqual(440);
      }
      if (width >= 1024) {
        expect(panel!.y + panel!.height).toBeLessThanOrEqual(height);
        expect(
          await page.evaluate('document.documentElement.scrollHeight <= window.innerHeight'),
        ).toBe(true);
        const brand = await page.locator('.login-brand').boundingBox();
        const copy = await page.locator('.login-intro-copy').boundingBox();
        expect(copy!.x).toBeCloseTo(brand!.x, 0);
      } else {
        expect(panel!.y + panel!.height).toBeLessThan(intro!.y);
      }
      if (width === 360) {
        const triangle = await page.locator('.login-illustration svg').boundingBox();
        expect(triangle!.height).toBeLessThanOrEqual(220);
      }
      expect(await page.evaluate('document.documentElement.scrollWidth <= window.innerWidth')).toBe(
        true,
      );
      expect(runtimeErrors).toEqual([]);
    });
  }
}

test('Login keyboard navigation and reduced motion', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light', reducedMotion: 'reduce' });
  await page.goto('/login');
  await expect(page.getByRole('heading', { name: 'Đăng nhập', exact: true })).toBeVisible();
  await page.keyboard.press('Tab');
  await expect(page.getByRole('link', { name: 'Đến phần đăng nhập' })).toBeFocused();
  await page.keyboard.press('Enter');
  await page.keyboard.press('Tab');
  await expect(
    page.getByRole('button', { name: 'Đăng nhập bằng Google', exact: true }),
  ).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(page.locator('.login-more summary')).toBeFocused();
  await page.keyboard.press('Enter');
  await page.keyboard.press('Tab');
  await expect(page.locator('#email')).toBeFocused();
  await expect(page.locator('#email')).toHaveCSS('outline-color', 'rgb(79, 70, 229)');
  await expect(page.locator('#email')).toHaveCSS('transition-duration', '0s');
  await page.keyboard.press('Tab');
  await expect(page.locator('#password')).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(page.getByRole('button', { name: 'Hiện mật khẩu' })).toBeFocused();
  await page.keyboard.press('Space');
  await expect(page.locator('#password')).toHaveAttribute('type', 'text');
  await page.keyboard.press('Tab');
  await expect(page.getByRole('button', { name: 'Quên mật khẩu?' })).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(page.getByRole('button', { name: 'Đăng nhập', exact: true })).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(page.getByRole('link', { name: 'thông báo quyền riêng tư' })).toBeFocused();
});

test('Login pending and error do not clip long API feedback', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'dark' });
  await page.setViewportSize({ width: 360, height: 800 });
  await page.goto('/login');
  await page.getByText('Hoặc dùng mật khẩu').click();
  await page.getByLabel('Tài khoản').fill('presentation@example.test');
  await page.getByLabel('Mật khẩu', { exact: true }).fill('presentation-only');
  let release!: () => void;
  const gate = new Promise<void>((resolve) => {
    release = resolve;
  });
  await page.route('**/auth/login', async (route) => {
    expect(route.request().postDataJSON()).toEqual({
      email: 'presentation@example.test',
      password: 'presentation-only',
    });
    await gate;
    await route.fulfill({
      status: 401,
      contentType: 'application/problem+json',
      body: JSON.stringify({
        status: 401,
        code: 'INVALID_CREDENTIALS',
        traceId: 'presentation-trace-'.repeat(10),
      }),
    });
  });
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
  await expect(page.getByRole('button', { name: 'Đang đăng nhập…' })).toBeDisabled();
  release();
  await expect(page.getByRole('alert')).toContainText('Email hoặc mật khẩu không đúng.');
  await expect(page.locator('#password')).toHaveValue('');
  expect(await page.evaluate('document.documentElement.scrollWidth <= window.innerWidth')).toBe(
    true,
  );
});
