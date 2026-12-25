import { expect, type Page, test } from '@playwright/test';

// API được giả lập hoàn toàn: kiểm FE theo hợp đồng `docs/api/obs.md`, không chạm backend hay database.

const ok = (data: unknown) => ({
  contentType: 'application/json',
  body: JSON.stringify({
    success: true,
    data,
    meta: { traceId: 't', timestamp: '2026-11-19T00:00:00Z', pagination: null },
  }),
});
const problem = (status: number, code: string) => ({
  status,
  contentType: 'application/problem+json',
  body: JSON.stringify({ type: 'about:blank', title: code, status, code, detail: code }),
});

const privacy = {
  currentVersion: 1,
  acknowledgedVersion: 1,
  acknowledgementRequired: false,
  researchConsent: false,
  upcoming: null,
};
const user = {
  id: 1,
  email: 'gv@fpt.edu.vn',
  fullName: 'GV Test',
  roles: ['Lecturer'],
  isFirstSignIn: false,
};

async function setup(page: Page, opts: { locked: boolean }) {
  await page.addInitScript(
    ([s]) =>
      localStorage.setItem(
        'triassess.session',
        JSON.stringify({ state: { session: s }, version: 0 }),
      ),
    [
      {
        accessToken: 'a',
        tokenType: 'Bearer',
        expiresIn: 3600,
        accessTokenExpiresAt: '2099-01-01T00:00:00Z',
        refreshToken: 'r',
        refreshTokenExpiresAt: '2099-01-01T00:00:00Z',
        user,
        privacyNotice: privacy,
      },
    ],
  );
  await page.route('https://fonts.googleapis.com/**', (r) =>
    r.fulfill({ contentType: 'text/css', body: '' }),
  );
  await page.route('**/api/v1/**', (route) => {
    const url = new URL(route.request().url());
    const path = url.pathname.replace('/api/v1', '');
    const method = route.request().method();
    if (path === '/auth/me')
      return route.fulfill(
        ok({
          user: {
            ...user,
            isActive: true,
            lastLoginAt: null,
            hasPassword: true,
            googleLinked: true,
          },
          roles: ['Lecturer'],
          student: null,
          lecturer: { lecturerCode: 'L1', department: null },
          assignments: { teams: [], supervisedTeams: [], councilMemberships: [] },
          privacyNotice: privacy,
        }),
      );
    if (path === '/review-sessions/5/external-judgments')
      return route.fulfill(
        ok({
          reviewSessionId: 5,
          roundId: 2,
          teamId: 7,
          sessionStatus: 'InProgress',
          judgmentLockedAt: opts.locked ? '2026-11-19T01:00:00Z' : null,
          isIndustryVisible: opts.locked,
          claims: [],
          industryEvidence: opts.locked ? [] : null,
        }),
      );
    // Nút Khoá/Đóng phiên chỉ hiện khi biết mốc có khai vai Chair hay không (FR-OBS-10).
    if (path === '/rounds/2') return route.fulfill(ok({ id: 2, councilRoles: [] }));
    if (path === '/rounds/2/teams/7/submission') return route.fulfill(ok({ id: 19 }));
    if (path === '/review-sessions/5/attendance')
      return route.fulfill(
        ok({
          reviewSessionId: 5,
          teamId: 7,
          isComplete: false,
          rows: [
            {
              studentId: 1,
              studentName: 'Lê Giang',
              studentCode: 'S1',
              isPresent: null,
              absenceReason: null,
              recordedAt: null,
            },
          ],
        }),
      );
    if (path === '/review-sessions/5/minutes' && method === 'GET')
      return route.fulfill(
        ok({ reviewSessionId: 5, isReadOnly: false, myCouncilRole: 'Chair', entries: [] }),
      );
    if (path === '/review-sessions/5/lock-judgments')
      return route.fulfill(problem(403, 'FORBIDDEN_ASSIGNMENT'));
    if (path === '/submissions/19/analytics-snapshot')
      return route.fulfill(problem(403, 'FORBIDDEN_BEFORE_JUDGMENT_LOCK'));
    if (path === '/metric-definitions') return route.fulfill(ok([]));
    return route.fulfill(problem(404, 'NOT_FOUND'));
  });
}

test('chưa khoá: có nút Khoá đánh giá, Industry bị che, 403 hiện nguyên văn', async ({ page }) => {
  await setup(page, { locked: false });
  await page.goto('/cnc/sessions/5');
  await expect(page.getByRole('heading', { name: 'Phiên hội đồng' })).toBeVisible();
  await expect(page.getByText('Lê Giang')).toBeVisible();

  await page.getByRole('button', { name: 'Nhận định' }).click();
  await expect(page.getByText('Đang được che đến khi hội đồng khoá đánh giá')).toBeVisible();

  await page.getByRole('button', { name: 'Khoá đánh giá' }).click();
  const confirm = page.getByRole('button', { name: 'Giữ để khoá' });
  let sent = 0;
  page.on('request', (r) => (sent += r.url().endsWith('/lock-judgments') ? 1 : 0));
  await confirm.click(); // bấm nhanh thì chưa gửi gì
  expect(sent).toBe(0);
  await confirm.click({ delay: 1100 });
  await expect(page.getByText(/không|quyền|FORBIDDEN/i).first()).toBeVisible();
  expect(sent).toBe(1);
});

test('chưa khoá: tab Số đo hiện lời chờ, không phải lỗi', async ({ page }) => {
  await setup(page, { locked: false });
  await page.goto('/cnc/sessions/5?tab=metrics');
  await expect(page.getByRole('alert')).toHaveCount(0);
});

test('đã khoá: không còn nút Khoá, có nút Đóng phiên', async ({ page }) => {
  await setup(page, { locked: true });
  await page.goto('/cnc/sessions/5');
  await expect(page.getByRole('button', { name: 'Đóng phiên' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Khoá đánh giá' })).toHaveCount(0);
});

test('ghi chú thu gọn: Tab tới thì hiện, rời đi thì ẩn', async ({ page }) => {
  await setup(page, { locked: false });
  await page.goto('/cnc/sessions/5?tab=minutes');
  const hint = page.getByRole('button', { name: 'Tự nạp lại' });
  await hint.focus();
  await expect(page.getByRole('tooltip')).toContainText('Tự nạp lại mỗi 5 giây');
  await page.screenshot({ path: 'test-results/hint.png' });
  await page.keyboard.press('Escape');
  await expect(page.getByRole('tooltip')).toHaveCount(0);
});

test('nền tab trượt sang tab vừa chọn rồi khớp đúng tab đó', async ({ page }) => {
  await setup(page, { locked: false });
  await page.goto('/cnc/sessions/5');
  await expect(page.getByRole('navigation', { name: 'Các phần của phiên' })).toBeVisible();

  const sliding = await page.evaluate(`(async () => {
    const nav = document.querySelector('.pill-glide');
    [...nav.querySelectorAll('button')].find((b) => b.textContent.startsWith('Biên bản')).click();
    await new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r)));
    return nav
      .getAnimations({ subtree: true })
      .filter((a) => a.effect.pseudoElement === '::before')
      .map((a) => a.transitionProperty);
  })()`);
  expect(sliding).toContain('left');

  await expect
    .poll(() =>
      page.evaluate(`(() => {
        const nav = document.querySelector('.pill-glide');
        const active = nav.querySelector('[aria-current="page"]');
        const pill = getComputedStyle(nav, '::before');
        return Math.max(
          Math.abs(parseFloat(pill.left) - active.offsetLeft),
          Math.abs(parseFloat(pill.width) - active.getBoundingClientRect().width),
        );
      })()`),
    )
    .toBeLessThan(1);
});

test('menu tài khoản bung ra từ phía nút mở', async ({ page }) => {
  await setup(page, { locked: false });
  await page.goto('/cnc/sessions/5');
  await page.getByRole('button', { name: /GV Test/ }).click();
  await expect(page.getByRole('menu')).toBeVisible();
  // Nút nằm ở đáy thanh bên nên menu mở lên trên: gốc phóng to phải ở mép dưới của menu.
  const gap = await page.evaluate(`(() => {
    const menu = document.querySelector('[role="menu"]');
    return menu.offsetHeight - parseFloat(getComputedStyle(menu).transformOrigin.split(' ')[1]);
  })()`);
  expect(gap).toBeLessThanOrEqual(1);
});
