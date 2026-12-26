import { expect, test } from '@playwright/test';

const identity = {
  id: 7,
  email: 'demo.admin.with.long.email@example.test',
  fullName: 'Nguyễn Minh Anh — tài khoản quản trị kiểm tra',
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
const assignments = { teams: [], supervisedTeams: [], councilMemberships: [] };
const record = {
  ...identity,
  isActive: true,
  lastLoginAt: null,
  studentCode: null,
  lecturerCode: null,
  gitHubUsername: null,
};

test.beforeEach(async ({ page }) => {
  const session = {
    accessToken: 'layout-test',
    refreshToken: 'layout-test',
    tokenType: 'Bearer',
    expiresIn: 900,
    accessTokenExpiresAt: '2099-01-01T00:00:00Z',
    refreshTokenExpiresAt: '2099-01-02T00:00:00Z',
    user: identity,
    privacyNotice,
  };
  await page.addInitScript(
    `localStorage.setItem('triassess.session', ${JSON.stringify(JSON.stringify({ state: { session }, version: 0 }))});`,
  );
  await page.route('https://fonts.googleapis.com/**', (route) =>
    route.fulfill({ contentType: 'text/css', body: '' }),
  );
  await page.route('**/api/v1/**', (route) => {
    const path = new URL(route.request().url()).pathname;
    const data = path.endsWith('/auth/me')
      ? {
          user: { ...record, hasPassword: true, googleLinked: false },
          roles: ['Admin'],
          student: null,
          lecturer: null,
          assignments,
          privacyNotice,
        }
      : path.endsWith('/users/7')
        ? {
            ...record,
            roles: [{ name: 'Admin', assignedAt: '2026-11-01T00:00:00Z', managedBy: 'Admin' }],
            hasPassword: true,
            googleLinked: false,
            failedLoginCount: 0,
            lockoutEndAt: null,
            createdAt: '2026-11-01T00:00:00Z',
            student: null,
            lecturer: null,
            assignments,
            privacyNotice,
          }
        : path.endsWith('/users')
          ? [record]
          : path.endsWith('/reports/permission')
            ? [
                {
                  id: 1,
                  status: 'Succeeded',
                  format: 'Xlsx',
                  termId: null,
                  roundId: null,
                  teamId: null,
                  role: null,
                  generatedByEmail: identity.email,
                  createdAt: '2026-11-17T00:00:00Z',
                  fileName: 'demo.xlsx',
                  errorMessage: null,
                },
              ]
            : path.endsWith('/privacy-notice/versions')
              ? [
                  {
                    version: 1,
                    status: 'Current',
                    effectiveAt: '2026-11-01T00:00:00Z',
                    publishedAt: '2026-11-01T00:00:00Z',
                    publishedBy: null,
                    acknowledgedCount: 1,
                  },
                ]
              : path.endsWith('/privacy-notice/acknowledgements')
                ? { version: 1, acknowledgedCount: 1, notAcknowledgedCount: 0, items: [] }
                : [];
    return route.fulfill({
      contentType: 'application/json',
      body: JSON.stringify({
        success: true,
        data,
        meta: {
          pagination: {
            page: 1,
            pageSize: 25,
            totalItems: path.endsWith('/privacy-notice/acknowledgements')
              ? 0
              : Array.isArray(data)
                ? data.length
                : 1,
            totalPages: path.endsWith('/privacy-notice/acknowledgements') ? 0 : 1,
          },
        },
      }),
    });
  });
});

for (const colorScheme of ['light', 'dark'] as const) {
  for (const width of [360, 768, 1440]) {
    test(`USR layouts: ${width}px, ${colorScheme}`, async ({ page }) => {
      await page.emulateMedia({ colorScheme });
      await page.setViewportSize({ width, height: 900 });
      for (const path of [
        '/admin/users',
        '/admin/users/7',
        '/admin/permission-report',
        '/account',
        '/admin/settings',
      ]) {
        await page.goto(path);
        await expect(page.locator('.usr-workspace h1')).toBeVisible();
        await expect(page.locator('.usr-workspace [aria-busy="true"]')).toHaveCount(0);
        if (path === '/account') {
          await page.goto('/account#password');
          await expect(page.getByLabel('Mật khẩu hiện tại', { exact: true })).toBeFocused();
          await page.evaluate('window.scrollTo(0, 0)');
        }
        if (path === '/admin/settings') {
          const filter = page.getByRole('search', { name: 'Lọc người xác nhận' });
          const selected = filter.getByLabel('Đã xác nhận?');
          const box = await selected.boundingBox();
          expect(box?.width).toBeGreaterThan(180);
          await expect(filter.getByRole('button', { name: 'Lọc' })).toBeVisible();
        }
        expect(
          await page.evaluate('document.documentElement.scrollWidth <= window.innerWidth'),
        ).toBe(true);
        await page.screenshot({
          path: `test-results/usr-${path.split('/').pop()}-${width}-${colorScheme}.png`,
          fullPage: true,
        });
      }
    });
  }
}

test('advanced lookup submits its value and survives reload', async ({ page }) => {
  await page.goto('/admin/users');
  await expect(page.getByLabel('Ai đang giữ GitHub username')).not.toBeVisible();
  await page.getByText('Tra cứu GitHub username', { exact: true }).click();
  await page.getByLabel('Ai đang giữ GitHub username').fill('demo-github');
  await page.getByRole('button', { name: 'Lọc', exact: true }).click();
  await expect(page).toHaveURL(/gitHubUsername=demo-github/);
  await page.reload();
  await expect(page.getByLabel('Ai đang giữ GitHub username')).toBeVisible();
  await expect(page.getByLabel('Ai đang giữ GitHub username')).toHaveValue('demo-github');
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`filter button hover uses opaque color: ${colorScheme}`, async ({ page }) => {
    await page.emulateMedia({ colorScheme });
    await page.goto('/admin/users');
    const filter = page
      .getByRole('search', { name: 'Lọc người dùng' })
      .getByRole('button', { name: 'Lọc', exact: true });
    await filter.hover();
    await expect(filter).toHaveCSS(
      'background-color',
      colorScheme === 'light' ? 'rgb(223, 226, 232)' : 'rgb(66, 74, 88)',
    );
  });
}

test('long scroll list does not stretch the page', async ({ page }) => {
  await page.route('**/api/v1/audit-logs**', (route) =>
    route.fulfill({
      json: {
        success: true,
        data: Array.from({ length: 50 }, (_, i) => ({
          id: i + 1,
          createdAt: '2026-11-17T00:00:00Z',
          action: 'Create',
          entityType: 'Team',
          entityId: String(i + 1),
          user: { id: 7, email: identity.email, fullName: identity.fullName },
          ipAddress: null,
          oldValues: null,
          newValues: { nameEn: 'Demo team', status: 'Active' },
        })),
        meta: { pagination: { page: 1, pageSize: 50, totalItems: 50, totalPages: 1 } },
      },
    }),
  );
  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto('/admin/audit');
  await expect(page.locator('ol.record-scroll > li')).toHaveCount(50);
  const blank = `document.documentElement.scrollHeight -
    document.querySelector('.app-shell').getBoundingClientRect().height`;
  expect(await page.evaluate(blank)).toBeLessThanOrEqual(1);
});
