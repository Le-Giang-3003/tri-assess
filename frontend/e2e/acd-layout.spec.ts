import { expect, test } from '@playwright/test';

const term = {
  id: 1,
  code: 'FA26',
  name: 'Fall 2026',
  startDate: '2026-09-01',
  endDate: '2026-12-31',
  baselineDeadline: '2026-12-01T00:00:00Z',
  aiEnabled: false,
  status: 'Active',
  teamCount: 1,
  roundCount: 1,
  createdAt: '2026-09-01T00:00:00Z',
};
const terms = [term, { ...term, id: 2, code: 'SP27', name: 'Spring 2027', status: 'Upcoming' }];
const group = {
  id: 5,
  termId: 1,
  projectCode: 'FA26SE001',
  nameEn: 'An assessment platform with a long project title for layout verification',
  nameVi: 'Nền tảng đối chiếu bằng chứng đánh giá đồ án',
  description: 'Dữ liệu giả lập để kiểm tra giao diện.',
  status: 'Active',
  memberCount: 1,
  supervisorCount: 1,
  leaderStudentCode: 'DEMO01',
  importBatchId: null,
  members: [
    {
      studentId: 10,
      studentCode: 'DEMO01',
      fullName: 'Nguyễn Minh Anh',
      email: 'student.layout@example.test',
      major: 'SE',
      cohort: 'K18',
      isLeader: true,
    },
  ],
  supervisors: [
    {
      lecturerId: 20,
      lecturerCode: 'DEMOLECT01',
      fullName: 'Trần Anh Minh',
      email: 'lecturer.layout@example.test',
      isPrimary: true,
    },
  ],
  createdAt: term.createdAt,
};
const round = {
  id: 11,
  termId: 1,
  milestoneType: 'DesignReview',
  outcomeMode: 'ClaimCeiling',
  name: 'Review 2 — Thiết kế phần mềm',
  sequence: 2,
  framework: null,
  sourceRoundId: null,
  slotRegistrationDeadline: null,
  finalizeCutoffHours: 24,
  requiredTeamSlots: 3,
  teamsPerCouncilSlot: 1,
  maxSessionsPerLecturer: null,
  reviewerPolicy: 'Free',
  decisionPublishHours: 48,
  status: 'Draft',
  councilRoles: [
    { councilRole: 'Chair', memberCount: 1 },
    { councilRole: 'Reviewer', memberCount: 1 },
    { councilRole: 'Secretary', memberCount: 1 },
  ],
  requiredArtifactTypes: [],
  isConfigurable: true,
  createdAt: term.createdAt,
};

test.beforeEach(async ({ page }) => {
  const user = {
    id: 3,
    email: 'pm.layout@example.test',
    fullName: 'Demo Program Manager',
    roles: ['ProgramManager'],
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
    user,
    privacyNotice,
    accessToken: 'layout-only',
    refreshToken: 'layout-only',
    accessTokenExpiresAt: '2099-01-01T00:00:00Z',
    refreshTokenExpiresAt: '2099-01-02T00:00:00Z',
    tokenType: 'Bearer',
    expiresIn: 900,
  };
  await page.addInitScript(
    `localStorage.setItem('triassess.session', ${JSON.stringify(JSON.stringify({ state: { session }, version: 0 }))});`,
  );
  await page.route('https://fonts.googleapis.com/**', (route) =>
    route.fulfill({ contentType: 'text/css', body: '' }),
  );
  await page.route('**/api/v1/**', (route) => {
    const path = new URL(route.request().url()).pathname.replace('/api/v1', '');
    // Presentation tests never write to a live database.
    if (route.request().method() !== 'GET') return route.abort();
    let data: unknown = [];
    if (path === '/auth/me')
      data = {
        user: {
          ...user,
          isActive: true,
          hasPassword: true,
          googleLinked: false,
          lastLoginAt: null,
        },
        roles: user.roles,
        student: null,
        lecturer: { lecturerCode: 'DEMOLECT', department: 'SE' },
        assignments: { teams: [], supervisedTeams: [], councilMemberships: [] },
        privacyNotice,
      };
    else if (path === '/terms') data = terms;
    else if (/^\/terms\/\d+$/.test(path))
      data = terms.find((t) => t.id === Number(path.split('/').pop()));
    else if (path.endsWith('/oga-components'))
      data = {
        termId: 1,
        isLocked: false,
        ogaScoreCount: 0,
        totalWeightPercent: 100,
        components: [10, 10, 10, 10, 10, 20, 30].map((weightPercent, i) => ({
          id: i + 1,
          reportNo: i + 1,
          name: `Report ${i + 1}`,
          weightPercent,
          minPartScore: 4,
        })),
      };
    else if (path.endsWith('/teams')) data = [group];
    else if (path === '/teams/5') data = group;
    else if (/^\/terms\/\d+\/rounds$/.test(path)) data = [round];
    else if (path === '/rounds/11') data = round;
    else if (path.endsWith('/transitions/preflight'))
      data = { roundId: 11, currentStatus: 'Draft', isReadOnly: false, targets: [] };
    else if (path.endsWith('/required-artifact-types'))
      data = { roundId: 11, required: [], available: [], isConfigurable: true };
    return route.fulfill({
      contentType: 'application/json',
      body: JSON.stringify({
        success: true,
        data,
        meta: {
          pagination: {
            page: 1,
            pageSize: 30,
            totalItems: Array.isArray(data) ? data.length : 1,
            totalPages: 1,
          },
        },
      }),
    });
  });
});

for (const colorScheme of ['light', 'dark'] as const) {
  for (const width of [360, 768, 1440]) {
    test(`ACD pages: ${width}px ${colorScheme}`, async ({ page }) => {
      await page.emulateMedia({ colorScheme });
      await page.setViewportSize({ width, height: 900 });
      const errors: string[] = [];
      page.on('pageerror', (error) => errors.push(error.message));
      for (const path of [
        '/pm/terms',
        '/pm/terms/1',
        '/pm/teams?term=1',
        '/pm/teams/5',
        '/pm/milestones?term=1',
        '/pm/milestones/11',
        '/pm/imports?term=1',
      ]) {
        await page.goto(path);
        await expect(page.locator('.acd-workspace h1')).toBeVisible();
        await expect(page.locator('.acd-workspace [aria-busy="true"]')).toHaveCount(0);
        expect(
          await page.evaluate('document.documentElement.scrollWidth <= window.innerWidth'),
        ).toBe(true);
        expect(errors).toEqual([]);
        await page.screenshot({
          path: `test-results/acd-${path.split('/').pop()?.split('?')[0]}-${width}-${colorScheme}.png`,
          fullPage: true,
        });
      }
    });
  }
}

test('team lookup retains context and clears filters without changing term', async ({ page }) => {
  await page.goto('/pm/teams?term=1&q=platform&page=2');
  await page.getByRole('link', { name: 'FA26SE001', exact: true }).click();
  await page.locator('.acd-workspace').getByRole('link', { name: 'Nhóm', exact: true }).click();
  await expect(page).toHaveURL(/term=1&q=platform&page=2/);
  await page.getByRole('button', { name: 'Xóa bộ lọc' }).click();
  await expect(page).toHaveURL(/\/pm\/teams\?term=1$/);
});

test('switching term resets the team creation draft', async ({ page }) => {
  await page.goto('/pm/teams?term=1');
  await page.getByRole('button', { name: 'Tạo nhóm', exact: true }).click();
  await page.getByLabel('Mã đề tài', { exact: true }).fill('OLD-DRAFT');
  await page.getByLabel('Kỳ', { exact: true }).selectOption('2');
  await expect(page.getByLabel('Mã đề tài', { exact: true })).toHaveValue('');
});

test('term-load failure shows retry instead of indefinite loading', async ({ page }) => {
  await page.route('**/api/v1/terms?**', (route) =>
    route.fulfill({
      status: 500,
      contentType: 'application/problem+json',
      body: JSON.stringify({ status: 500, code: 'UNEXPECTED_ERROR', title: 'Test failure' }),
    }),
  );
  await page.goto('/pm/teams');
  await expect(page.getByRole('alert')).toBeVisible({ timeout: 15000 });
  await expect(page.getByRole('button', { name: /Thử lại/ })).toBeVisible();
});

test('PM selects a student by name and submits its ID without typing an ID', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await page.route('**/api/v1/people-lookup?**', (route) =>
    route.fulfill({
      contentType: 'application/json',
      body: JSON.stringify({
        success: true,
        data: [{ id: 42, fullName: 'Nguyễn Thảo', email: 'thao@fpt.edu.vn', code: 'SE0042' }],
      }),
    }),
  );
  await page.goto('/pm/teams?term=1');
  await page.getByRole('button', { name: 'Tạo nhóm', exact: true }).click();
  const members = page.getByRole('group', { name: 'Thành viên', exact: true });
  await members.getByRole('button', { name: 'Thêm người' }).click();
  await members.getByRole('searchbox').fill('Thảo');
  await members.getByRole('searchbox').press('Enter');
  await expect(page).toHaveURL(/\/pm\/teams\?term=1$/);
  await expect(members.getByRole('button', { name: /Nguyễn Thảo/ })).toBeVisible();
  await members.screenshot({ path: 'test-results/person-picker-mobile.png' });
  await members.getByRole('button', { name: /Nguyễn Thảo/ }).focus();
  await page.keyboard.press('Enter');
  await expect(members).toContainText('Nguyễn Thảo · SE0042');
  let payload: unknown;
  await page.route('**/api/v1/terms/1/teams', (route) => {
    if (route.request().method() !== 'POST') return route.fallback();
    payload = route.request().postDataJSON();
    return route.fulfill({
      contentType: 'application/json',
      body: JSON.stringify({ success: true, data: group }),
    });
  });
  await page.getByLabel('Mã đề tài', { exact: true }).fill('FA26SE042');
  await page.getByLabel('Tên tiếng Anh', { exact: true }).fill('Assessment platform');
  await page.locator('form').getByRole('button', { name: 'Tạo nhóm', exact: true }).click();
  await expect(page).toHaveURL(/\/pm\/teams\/5$/);
  expect(payload).toMatchObject({ members: [{ studentId: 42, isLeader: true }] });
});

test('mobile action targets are at least 44 pixels high', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  // Đo giữa lúc đang phóng to dần thì ra thiếu vài phần trăm pixel.
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/pm/teams?term=1');
  const box = await page.getByRole('button', { name: 'Tạo nhóm', exact: true }).boundingBox();
  expect(box!.height).toBeGreaterThanOrEqual(44);
});

test('mouse wheel over a short list scrolls the page', async ({ page }) => {
  // Cửa sổ thấp để trang chắc chắn dài hơn màn.
  await page.setViewportSize({ width: 1280, height: 360 });
  await page.goto('/pm/teams?term=1');
  const list = page.locator('.record-scroll').first();
  await list.scrollIntoViewIfNeeded();
  await list.hover();
  const top = await page.evaluate<number>('window.scrollY');
  await page.mouse.wheel(0, top > 0 ? -200 : 200);
  await expect.poll(() => page.evaluate<number>('window.scrollY')).not.toBe(top);
});
