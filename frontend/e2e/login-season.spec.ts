import { expect, test } from '@playwright/test';

/** Mỗi mùa chỉ chạy ba tháng trong năm, nên phải giả tháng để lỗi của mùa khác lộ ra ngay. */
const SEASONS = [
  { season: 'spring', month: 2 },
  { season: 'summer', month: 5 },
  { season: 'autumn', month: 8 },
  { season: 'winter', month: 11 },
];

for (const { season, month } of SEASONS) {
  for (const colorScheme of ['light', 'dark'] as const) {
    test(`seasonal effect stays decorative: ${season}, ${colorScheme}`, async ({ page }) => {
      const problems: string[] = [];
      page.on('pageerror', (error) => problems.push(error.message));
      page.on('console', (message) => {
        if (message.text().includes('hiệu ứng theo mùa')) problems.push(message.text());
      });
      await page.route('**/api/v1/**', (route) => route.abort());
      await page.emulateMedia({ colorScheme, reducedMotion: 'no-preference' });
      await page.clock.setFixedTime(new Date(2026, month - 1, 10, 9));
      await page.goto('/login');

      await expect(page.locator('.login-season')).toHaveAttribute('data-season', season);
      // Góc trên bên phải là gốc cành cây: có màu nghĩa là cảnh đã vẽ xong.
      await expect
        .poll(() =>
          page.evaluate(`(() => {
            const canvas = document.querySelector('.login-season-front');
            const corner = canvas.getContext('2d').getImageData(canvas.width - 60, 0, 60, 60).data;
            return corner.some((value) => value > 0);
          })()`),
        )
        .toBe(true);

      for (const selector of ['.login-season', '.login-season-front']) {
        await expect(page.locator(selector)).toHaveAttribute('aria-hidden', 'true');
        await expect(page.locator(selector)).toHaveCSS('pointer-events', 'none');
      }
      await page.getByText('Chọn đăng nhập bằng phương thức khác').click();
      await page.getByLabel('Tài khoản', { exact: true }).fill('season@example.test');
      expect(await page.evaluate('document.documentElement.scrollWidth <= window.innerWidth')).toBe(
        true,
      );
      expect(problems).toEqual([]);
    });
  }
}
