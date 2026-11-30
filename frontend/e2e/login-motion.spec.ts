import { expect, test } from '@playwright/test';

test.beforeEach(async ({ page }) => {
  await page.route('**/api/v1/**', (route) => route.abort());
  await page.route('https://fonts.googleapis.com/**', (route) =>
    route.fulfill({ contentType: 'text/css', body: '' }),
  );
});

test('card remains interactive during entrance and does not replay on form/theme updates', async ({
  page,
}) => {
  await page.emulateMedia({ colorScheme: 'light', reducedMotion: 'no-preference' });
  await page.addInitScript(`
    window.loginEntranceStarts = [];
    document.addEventListener('animationstart', (event) => {
      if (event.animationName.startsWith('login-')) window.loginEntranceStarts.push(event.animationName);
      if (event.animationName === 'login-card-in') {
        const animation = event.target.getAnimations().find(a => a.animationName === 'login-card-in');
        animation.pause(); animation.currentTime = 120;
        window.loginPausedCard = animation;
      }
    });
  `);
  await page.goto('/login');
  await expect.poll(() => page.evaluate('window.loginPausedCard?.playState')).toBe('paused');
  await page.getByText('Chọn đăng nhập bằng phương thức khác').click({ force: true });
  await page.getByLabel('Tài khoản', { exact: true }).click({ force: true });
  await expect(page.locator('#email')).toBeFocused();
  await page.locator('#email').fill('motion-check@example.test');
  await page.locator('#password').fill('presentation-only');
  await page.getByRole('button', { name: 'Hiện mật khẩu' }).click({ force: true });
  await expect(page.locator('#password')).toHaveAttribute('type', 'text');
  await page.evaluate('window.loginPausedCard.play()');
  await page.evaluate('window.loginPausedCard.finished.then(() => true)');
  await page.evaluate(
    "Promise.all(document.querySelector('.login-shell').getAnimations({subtree:true}).map(a => a.finished.catch(() => null))).then(() => true)",
  );
  await expect(page.locator('.login-panel')).toHaveCSS('opacity', '1');
  await expect(page.locator('.login-panel')).toHaveCSS('transform', 'none');
  await expect(page.locator('.login-illustration')).toHaveCSS('animation-iteration-count', '1');
  expect(
    await page.evaluate(
      "window.loginEntranceStarts.filter(name => name === 'login-card-in').length",
    ),
  ).toBe(1);
  expect(
    await page.evaluate(
      "window.loginEntranceStarts.filter(name => name === 'login-triangle-in').length",
    ),
  ).toBe(1);
  await page.emulateMedia({ colorScheme: 'dark' });
  await page.getByRole('button', { name: 'Ẩn mật khẩu' }).click();
  await expect(page.locator('#password')).toHaveValue('presentation-only');
  expect(
    await page.evaluate(
      "window.loginEntranceStarts.filter(name => name === 'login-card-in').length",
    ),
  ).toBe(1);
  expect(
    await page.evaluate(
      "document.querySelector('.login-panel').getAnimations().filter(a => a.animationName === 'login-card-in').length",
    ),
  ).toBe(0);
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`reduced motion keeps all content visible: ${colorScheme}`, async ({ page }) => {
    await page.emulateMedia({ colorScheme, reducedMotion: 'reduce' });
    await page.goto('/login');
    for (const selector of [
      '.login-headline',
      '.login-discipline',
      '.login-intro-copy > p:last-child',
      '.login-illustration',
      '.login-panel',
    ]) {
      await expect(page.locator(selector)).toHaveCSS('animation-name', 'none');
      await expect(page.locator(selector)).toHaveCSS('opacity', '1');
      await expect(page.locator(selector)).toHaveCSS('transform', 'none');
    }
    await page.getByText('Chọn đăng nhập bằng phương thức khác').click();
    await page.getByLabel('Tài khoản', { exact: true }).fill('motion-check@example.test');
    await expect(page.locator('#email')).toHaveValue('motion-check@example.test');
  });
}

test('disabling CSS animation leaves the complete login visible', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'no-preference' });
  await page.goto('/login');
  await page.addStyleTag({ content: '.login-shell * { animation: none !important; }' });
  await expect(page.locator('.login-panel')).toHaveCSS('opacity', '1');
  await expect(page.locator('.login-illustration')).toHaveCSS('opacity', '1');
  await expect(
    page.getByRole('button', { name: 'Đăng nhập bằng Google', exact: true }),
  ).toBeEnabled();
});
