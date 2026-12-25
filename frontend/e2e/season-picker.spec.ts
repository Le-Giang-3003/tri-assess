import { expect, test } from '@playwright/test';

/** Tháng 11 theo lịch là mùa đông, nên mọi mùa khác hiện ra đều do người dùng chọn. */
test.beforeEach(async ({ page }) => {
  await page.route('**/api/v1/**', (route) => route.abort());
  await page.clock.setFixedTime(new Date(2026, 10, 10, 9));
  await page.goto('/login');
});

test('chọn mùa ở màn đăng nhập: đổi ngay, nhớ sau khi tải lại, tắt được', async ({ page }) => {
  const effect = page.locator('.login-season');
  const trigger = page.getByRole('button', { name: /^Hiệu ứng theo mùa/ });
  const choose = async (label: string) => {
    await trigger.click();
    await page.getByRole('menuitemradio', { name: label, exact: true }).click();
    await expect(page.getByRole('menu')).toHaveCount(0);
  };

  await expect(effect).toHaveAttribute('data-season', 'winter');
  await trigger.click();
  await expect(page.getByRole('menuitemradio', { name: 'Theo lịch' })).toBeChecked();
  await page.keyboard.press('Escape');

  await choose('Thu');
  await expect(effect).toHaveAttribute('data-season', 'autumn');
  await expect(trigger).toHaveText('Thu');
  await expect(trigger).toHaveAccessibleName('Hiệu ứng theo mùa: Thu');
  await page.reload();
  await expect(effect).toHaveAttribute('data-season', 'autumn');

  await choose('Tắt');
  await expect(trigger).toHaveText('');
  await expect(effect).toHaveCount(0);
  await expect(page.locator('.login-season-front')).toHaveCount(0);
  await choose('Theo lịch');
  await expect(effect).toHaveAttribute('data-season', 'winter');
});

test('nút sáng / tối đổi ngay và nhớ sau khi tải lại', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light' });
  const html = page.locator('html');
  const toggle = page.getByRole('button', { name: 'Đổi nền sáng / tối' });

  await expect(html).not.toHaveClass(/dark/);
  await toggle.click();
  await expect(html).toHaveClass(/dark/);
  await page.reload();
  await expect(html).toHaveClass(/dark/);
  await toggle.click();
  await expect(html).not.toHaveClass(/dark/);
});

for (const width of [360, 480, 640, 768]) {
  test(`nút ở góc phải không che tên hệ thống, màn rộng ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 800 });
    for (const [lang, language] of [
      ['vi', 'Tiếng Việt'],
      ['en', 'English'],
    ] as const) {
      await page.getByRole('button', { name: language }).click();
      // Đổi ngôn ngữ là nạp lại trang.
      await expect(page.locator('html')).toHaveAttribute('lang', lang);
      const tools = (await page.locator('.login-tools').boundingBox())!;
      for (const part of await page.locator('.login-brand > *').all()) {
        const box = await part.boundingBox();
        if (box) expect(box.x + box.width).toBeLessThanOrEqual(tools.x);
      }
    }
  });
}
