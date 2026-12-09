import { expect, test } from '@playwright/test';

// All authentication requests are intercepted: these presentation checks never write to a database.
test.beforeEach(async ({ page }) => {
  await page.route('**/api/v1/**', (route) => route.abort());
  await page.route('https://fonts.googleapis.com/**', (route) =>
    route.fulfill({ contentType: 'text/css', body: '' }),
  );
});

for (const colorScheme of ['light', 'dark'] as const) {
  for (const width of [360, 768, 1024, 1280, 1600]) {
    test(`login layout: ${colorScheme}, ${width}px`, async ({ page }) => {
      await page.emulateMedia({ colorScheme });
      await page.setViewportSize({ width, height: 900 });
      await page.goto('/login');
      await expect(page.getByRole('heading', { name: 'Đăng nhập', exact: true })).toBeVisible();
      const google = page.getByRole('button', { name: 'Đăng nhập bằng Google', exact: true });
      await expect(google).toBeVisible();
      await page.getByText('Chọn đăng nhập bằng phương thức khác').click();
      await page.locator('#email').focus();
      await expect(page.locator('#email')).toHaveCSS(
        'background-color',
        colorScheme === 'dark' ? 'rgb(43, 50, 61)' : 'rgb(255, 255, 255)',
      );
      await expect(page.locator('#email')).toHaveCSS(
        'outline-color',
        colorScheme === 'dark' ? 'rgb(157, 185, 255)' : 'rgb(33, 85, 214)',
      );
      const fills =
        colorScheme === 'dark'
          ? ['rgb(79, 184, 171)', 'rgb(189, 148, 220)', 'rgb(229, 166, 92)']
          : ['rgb(15, 118, 110)', 'rgb(109, 58, 149)', 'rgb(163, 74, 6)'];
      for (const [index, fill] of fills.entries()) {
        await expect(page.locator('.login-illustration g[clip-path] > path').nth(index)).toHaveCSS(
          'fill',
          fill,
        );
      }
      expect(await page.evaluate('document.documentElement.scrollWidth <= window.innerWidth')).toBe(
        true,
      );
      expect(
        await google.evaluate(
          (el: { scrollWidth: number; clientWidth: number }) => el.scrollWidth <= el.clientWidth,
        ),
      ).toBe(true);
      if (width < 1024) {
        const form = await page.locator('.login-main').boundingBox();
        const intro = await page.locator('.login-intro').boundingBox();
        expect(form!.y).toBeLessThan(intro!.y);
      } else {
        const form = await page.locator('.login-main').boundingBox();
        expect(form!.x).toBeGreaterThan(0);
        expect(form!.x + form!.width).toBeLessThanOrEqual(width);
      }
      await expect(page.getByRole('img', { name: /Internal, External, Industry/ })).toBeVisible();
      await expect(page.getByRole('link', { name: 'thông báo quyền riêng tư' })).toHaveAttribute(
        'href',
        '/privacy-notice',
      );
    });
  }
}

test('validation, password visibility, pending/error and forgot password', async ({ page }) => {
  await page.goto('/login');
  const submit = page.getByRole('button', { name: 'Đăng nhập', exact: true });
  await page.getByText('Chọn đăng nhập bằng phương thức khác').click();
  await submit.click();
  await expect(page.getByText('Nhập đúng định dạng email trường.')).toBeVisible();
  await expect(page.getByText('Nhập mật khẩu.', { exact: true })).toBeVisible();
  await expect(page.getByLabel('Tài khoản')).toBeFocused();
  await page.getByLabel('Tài khoản').fill('ui-check@example.test');
  await page.getByLabel('Mật khẩu', { exact: true }).fill('presentation-only');
  await page.getByRole('button', { name: 'Hiện mật khẩu' }).click();
  await expect(page.locator('#password')).toHaveAttribute('type', 'text');
  await page.getByRole('button', { name: 'Ẩn mật khẩu' }).click();
  await expect(page.locator('#password')).toHaveAttribute('type', 'password');
  let release!: () => void;
  const gate = new Promise<void>((resolve) => {
    release = resolve;
  });
  await page.route('**/auth/login', async (route) => {
    expect(route.request().postDataJSON()).toEqual({
      email: 'ui-check@example.test',
      password: 'presentation-only',
    });
    await gate;
    await route.fulfill({
      status: 401,
      contentType: 'application/problem+json',
      body: JSON.stringify({
        status: 401,
        title: 'Invalid credentials',
        code: 'INVALID_CREDENTIALS',
        traceId: 'ui-check',
      }),
    });
  });
  await submit.click();
  await expect(page.getByRole('button', { name: 'Đang đăng nhập…' })).toBeDisabled();
  release();
  await expect(page.getByRole('alert')).toContainText('Email hoặc mật khẩu không đúng.');
  await expect(page.locator('#password')).toHaveValue('');
  await page.getByRole('button', { name: 'Quên mật khẩu?' }).click();
  await expect(page.getByRole('heading', { name: 'Quên mật khẩu?' })).toBeVisible();
  await page.getByRole('button', { name: 'Gửi liên kết đặt lại' }).click();
  await expect(page.getByText('Nhập đúng định dạng email.', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Quay lại đăng nhập' }).click();
  await expect(submit).toBeVisible();
});

test('Google keeps the existing start endpoint and callback URI', async ({ page }) => {
  await page.route('**/auth/google/start?**', async (route) => {
    const url = new URL(route.request().url());
    expect(url.searchParams.get('redirectUri')).toBe(new URL('/auth/callback', page.url()).href);
    await route.fulfill({
      status: 401,
      contentType: 'application/problem+json',
      body: JSON.stringify({ status: 401, title: 'Not configured', code: 'UNAUTHORIZED' }),
    });
  });
  await page.goto('/login');
  await page.getByRole('button', { name: 'Đăng nhập bằng Google', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText('Chưa cấu hình Google Client ID');
  await expect(
    page.getByRole('button', { name: 'Đăng nhập bằng Google', exact: true }),
  ).toBeEnabled();
});

test('obsolete preview parameters cannot enable alternate designs', async ({ page }) => {
  for (const design of ['A', 'B', 'C']) {
    await page.goto(`/login?designPreview=${design}&previewControls=hidden`);
    await expect(
      page.getByRole('heading', { name: 'Đánh giá đồ án tốt nghiệp Kỹ thuật Phần mềm' }),
    ).toBeVisible();
    await expect(page.locator('.login-design-preview, .login-preview-controls')).toHaveCount(0);
    await expect(page.locator('.login-shell')).toHaveCSS('background-color', 'rgb(255, 255, 255)');
  }
});

test('restored illustration keeps three balanced regions and its academic center', async ({
  page,
}) => {
  await page.goto('/login');
  const regions = page.locator('.login-illustration g[clip-path] > path');
  const restoredPaths = [
    'M200 35 L275 165 L200 208.333 L125 165 Z',
    'M125 165 L200 208.333 L200 295 L50 295 Z',
    'M275 165 L350 295 L200 295 L200 208.333 Z',
  ];
  await expect(regions).toHaveCount(3);
  for (const [index, d] of restoredPaths.entries())
    await expect(regions.nth(index)).toHaveAttribute('d', d);
  await expect(page.locator('.login-illustration circle[cx="200"][cy="208.333"]')).toHaveAttribute(
    'r',
    '33',
  );
  await expect(page.getByText('Chào mừng trở lại', { exact: true })).toHaveCount(0);
  await expect(
    page.getByText('Tiếp tục công việc của bạn trên TriAssess.', { exact: true }),
  ).toHaveCount(0);
  // Chủ ý thiết kế: mặc định chỉ hiện Google, form mật khẩu thu gọn.
  await expect(page.getByLabel('Tài khoản', { exact: true })).toBeHidden();
  await page.getByText('Chọn đăng nhập bằng phương thức khác').click();
  await expect(page.getByLabel('Tài khoản', { exact: true })).toBeVisible();
});
