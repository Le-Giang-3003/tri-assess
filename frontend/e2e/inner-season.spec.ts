import { expect, test } from '@playwright/test';

const identity = {
  id: 7,
  email: 'demo.admin@example.test',
  fullName: 'Quản trị kiểm tra',
  roles: ['Admin'],
  isFirstSignIn: false,
};
const privacyNotice = {
  currentVersion: 1,
  acknowledgedVersion: 1,
  acknowledgementRequired: false,
  researchConsent: false,
  upcoming: null,
};
const session = {
  accessToken: 'season-test',
  refreshToken: 'season-test',
  tokenType: 'Bearer',
  expiresIn: 900,
  accessTokenExpiresAt: '2099-01-01T00:00:00Z',
  refreshTokenExpiresAt: '2099-01-02T00:00:00Z',
  user: identity,
  privacyNotice,
};
/** Mỗi mùa chỉ chạy ba tháng trong năm, nên phải giả tháng để lỗi của mùa khác lộ ra ngay. */
const SEASONS = [
  { season: 'spring', month: 2 },
  { season: 'summer', month: 5 },
  { season: 'autumn', month: 8 },
  { season: 'winter', month: 11 },
];

/** Đếm điểm đã vẽ trên cả canvas và điểm rơi vào tiêu đề của trang. */
const COUNT_PIXELS = `(() => {
  const canvas = document.querySelector('.app-shell > [data-season] canvas');
  const { data, width, height } = canvas
    .getContext('2d')
    .getImageData(0, 0, canvas.width, canvas.height);
  const scale = width / innerWidth;
  const title = document.querySelector('h1').getBoundingClientRect();
  let drawn = 0;
  let onTitle = 0;
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      if (data[(y * width + x) * 4 + 3] <= 8) continue;
      drawn++;
      const px = x / scale;
      const py = y / scale;
      if (px > title.left && px < title.right && py > title.top && py < title.bottom) onTitle++;
    }
  }
  return { drawn, onTitle };
})()`;

for (const { season, month } of SEASONS) {
  for (const colorScheme of ['light', 'dark'] as const) {
    test(`inner seasonal effect stays behind content: ${season}, ${colorScheme}`, async ({
      page,
    }) => {
      const problems: string[] = [];
      page.on('pageerror', (error) => problems.push(error.message));
      page.on('console', (message) => {
        if (message.text().includes('hiệu ứng theo mùa')) problems.push(message.text());
      });
      await page.addInitScript(
        `localStorage.setItem('triassess.session', ${JSON.stringify(JSON.stringify({ state: { session }, version: 0 }))});`,
      );
      await page.route('**/api/v1/**', (route) => {
        const isMe = new URL(route.request().url()).pathname.endsWith('/auth/me');
        return route.fulfill({
          status: isMe ? 200 : 404,
          json: isMe
            ? {
                success: true,
                data: {
                  user: { ...identity, isActive: true, hasPassword: true, googleLinked: false },
                  roles: identity.roles,
                  student: null,
                  lecturer: null,
                  assignments: { teams: [], supervisedTeams: [], councilMemberships: [] },
                  privacyNotice,
                },
                meta: {},
              }
            : { status: 404, code: 'RESOURCE_NOT_FOUND', errors: null },
        });
      });
      await page.emulateMedia({ colorScheme, reducedMotion: 'no-preference' });
      await page.clock.setFixedTime(new Date(2026, month - 1, 10, 9));
      await page.goto('/');

      const effect = page.locator('.app-shell > [data-season]');
      await expect(effect).toHaveAttribute('data-season', season);
      await expect(effect).toHaveAttribute('aria-hidden', 'true');
      await expect(effect).toHaveCSS('pointer-events', 'none');
      await expect(page.locator('h1')).toBeVisible();
      await expect
        .poll(async () => (await page.evaluate<{ drawn: number }>(COUNT_PIXELS)).drawn)
        .toBeGreaterThan(500);
      expect((await page.evaluate<{ onTitle: number }>(COUNT_PIXELS)).onTitle).toBe(0);
      expect(await page.evaluate('document.documentElement.scrollWidth <= window.innerWidth')).toBe(
        true,
      );
      expect(problems).toEqual([]);
    });
  }
}
