import { expect, type Page, test } from '@playwright/test';

/**
 * ⚠ DEV-ONLY — KHÔNG thuộc đặc tả. Phủ nút đóng / mở hạn niêm phong của `src/dev/DevSealButton.tsx`.
 * Gỡ file này cùng bộ công cụ: `docs/dev-only-crud-endpoints.md` (checklist §1).
 *
 * API giả lập hoàn toàn, không chạm backend. Điều kiện chạy của spec này là nút CÓ hiện —
 * `playwright.config.ts` dựng `npm run dev`, nên `import.meta.env.DEV` là `true`.
 */

const ok = (data: unknown) => ({
  contentType: 'application/json',
  body: JSON.stringify({
    success: true,
    data,
    meta: { traceId: 't', timestamp: '2026-12-17T00:00:00Z', pagination: null },
  }),
});
const problem = (status: number, code: string) => ({
  status,
  contentType: 'application/problem+json',
  body: JSON.stringify({ type: 'about:blank', title: code, status, code, detail: code }),
});

const privacyNotice = {
  currentVersion: 1,
  acknowledgedVersion: 1,
  acknowledgementRequired: false,
  researchConsent: false,
  upcoming: null,
};
const user = {
  id: 1,
  email: 'sv@fpt.edu.vn',
  fullName: 'SV Test',
  roles: ['Student'],
  isFirstSignIn: false,
};
const assignments = {
  teams: [{ teamId: 9, projectCode: 'FA26SE121', termId: 6, isLeader: true }],
  supervisedTeams: [],
  councilMemberships: [],
};

function submission(status: 'Draft' | 'Finalized' | 'Sealed') {
  return {
    id: 35,
    teamId: 9,
    projectCode: 'FA26SE121',
    roundId: 5,
    roundName: 'Review 2',
    milestoneType: 'Review',
    status,
    lockAt: status === 'Sealed' ? '2026-12-01T00:00:00Z' : '2999-01-01T00:00:00Z',
    canUpload: status === 'Draft',
    finalizedAt: status === 'Draft' ? null : '2026-11-19T00:00:00Z',
    finalizedByStudentId: null,
    sealedAt: status === 'Sealed' ? '2026-12-01T00:00:00Z' : null,
    isAutoFinalized: false,
    isIncomplete: false,
    commitSha: null,
    requiredTags: [],
    missingRequiredTags: [],
    artifacts: [],
  };
}

/**
 * `devEnabled: false` giả lập chưa bật `DevTools:Enabled` ở backend — endpoint trả 404.
 * Trạng thái của bộ minh chứng ĐỔI sau khi gọi `lock-at`, nên test đi hết vòng
 * bấm → gọi API → nạp lại trang → trạng thái mới, đúng như lúc demo.
 */
async function setup(
  page: Page,
  opts: { status: 'Draft' | 'Finalized' | 'Sealed'; devEnabled?: boolean },
) {
  let status = opts.status;

  await page.addInitScript(
    ([session]) =>
      localStorage.setItem('triassess.session', JSON.stringify({ state: { session }, version: 0 })),
    [
      {
        accessToken: 'a',
        tokenType: 'Bearer',
        expiresIn: 3600,
        accessTokenExpiresAt: '2099-01-01T00:00:00Z',
        refreshToken: 'r',
        refreshTokenExpiresAt: '2099-01-01T00:00:00Z',
        user,
        privacyNotice,
      },
    ],
  );
  await page.route('https://fonts.googleapis.com/**', (r) =>
    r.fulfill({ contentType: 'text/css', body: '' }),
  );
  await page.route('**/api/v1/**', (route) => {
    const url = new URL(route.request().url());
    const path = url.pathname.replace('/api/v1', '');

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
          roles: ['Student'],
          student: { studentCode: 'S1', githubUsername: null },
          lecturer: null,
          assignments,
          privacyNotice,
        }),
      );
    if (path === '/terms/6/rounds')
      return route.fulfill(ok([{ id: 5, name: 'Review 2', sequence: 2, status: 'Submission' }]));
    if (path === '/rounds/5/teams/9/submission') return route.fulfill(ok(submission(status)));
    if (path === '/artifact-types') return route.fulfill(ok([]));

    if (path === '/dev/submissions/35/lock-at') {
      if (opts.devEnabled === false) return route.fulfill(problem(404, 'NOT_FOUND'));
      // Dấu của `minutes` quyết định hướng — đúng hợp đồng của DevSealingController.
      status = Number(url.searchParams.get('minutes')) <= 0 ? 'Sealed' : 'Draft';
      return route.fulfill(ok({ submissionId: 35, after: { status } }));
    }

    return route.fulfill(problem(404, 'NOT_FOUND'));
  });
}

test('đóng: bấm Niêm phong ngay thì gọi lock-at với minutes âm và bộ thành Sealed', async ({
  page,
}) => {
  await setup(page, { status: 'Finalized' });
  await page.goto('/team/evidence/5');
  await expect(page.getByText('Đã chốt')).toBeVisible();

  const call = page.waitForRequest(
    (r) => r.url().includes('/dev/submissions/35/lock-at') && r.method() === 'POST',
  );
  await page.getByRole('button', { name: 'Niêm phong ngay' }).click();
  expect(new URL((await call).url()).searchParams.get('minutes')).toBe('-1');

  // Nút tự nạp lại trang, nên trạng thái mới phải hiện mà không cần thao tác gì thêm.
  // `exact` vì ghi chú "Đã niêm phong lúc …" cũng khớp nếu để lỏng.
  await expect(page.getByText('Đã niêm phong', { exact: true })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Niêm phong ngay' })).toBeDisabled();
});

test('mở: bộ đã niêm phong vẫn bấm được Mở lại 2 giờ và quay về Nháp', async ({ page }) => {
  await setup(page, { status: 'Sealed' });
  await page.goto('/team/evidence/5');
  await expect(page.getByRole('button', { name: 'Niêm phong ngay' })).toBeDisabled();

  const call = page.waitForRequest(
    (r) => r.url().includes('/dev/submissions/35/lock-at') && r.method() === 'POST',
  );
  await page.getByRole('button', { name: 'Mở lại 2 giờ' }).click();
  expect(new URL((await call).url()).searchParams.get('minutes')).toBe('120');

  await expect(page.getByText('Nháp')).toBeVisible();
});

test('chưa bật DevTools: endpoint 404 thì nút báo lỗi chứ không im lặng', async ({ page }) => {
  await setup(page, { status: 'Finalized', devEnabled: false });
  await page.goto('/team/evidence/5');

  await page.getByRole('button', { name: 'Niêm phong ngay' }).click();
  // Trang này chỉ có đúng một alert: cái của nút. `toContainText` đọc cả nhãn sr-only.
  await expect(page.getByRole('alert')).toContainText('NOT_FOUND');
  // Vẫn ở nguyên trang cũ: không reload khi gọi hỏng.
  await expect(page.getByText('Đã chốt')).toBeVisible();
});
