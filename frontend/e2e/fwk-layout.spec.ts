import { expect, test } from '@playwright/test';

const claim = {
  id: 11,
  code: 'A1',
  category: 'Criterion',
  title: 'Mỗi sinh viên làm đúng phần mình khai',
  description: null,
  guidanceForTeams: null,
  valueType: 'Level',
  scope: 'Individual',
  comparator: null,
  threshold: null,
  tolerance: 0,
  isCritical: true,
  consequenceScope: 'Team',
  ceilingOnNotMet: null,
  ceilingOnNeedsRevision: 'PassWithRevisions',
  ceilingOnFail: 'Redo',
  sortOrder: 1,
  sources: [
    {
      source: 'Internal',
      isRequired: true,
      origin: 'Manual',
      checkKey: null,
      passThreshold: null,
      failThreshold: null,
      inputHint: null,
    },
  ],
  standardRefs: [{ id: 1, standard: 'ISO/IEC 25010:2023', reference: '5.1', note: null }],
};
const draft = {
  id: 4,
  code: 'SE-COMMITTEE-1.1',
  version: 2,
  milestoneType: 'EligibilityCommittee',
  name: 'Hội đồng xét điều kiện bảo vệ và đối chiếu bằng chứng của từng sinh viên',
  sourceDocument: 'Syllabus SEP490',
  supersedesFrameworkId: 3,
  passScoreThreshold: null,
  status: 'Draft',
  publishedAt: null,
  publishedByUserId: null,
  publishedByName: null,
  createdByUserId: 7,
  createdAt: '2026-10-26T08:15:00Z',
  isEditable: true,
  allowsClaimCeilings: true,
  allowsScoreComponents: false,
  claims: [claim],
  scoreComponents: [],
  usedByRoundCount: 0,
};
const published = {
  ...draft,
  id: 3,
  version: 1,
  status: 'Published',
  isEditable: false,
  supersedesFrameworkId: null,
  publishedAt: '2026-10-20T08:00:00Z',
  publishedByName: 'Điều phối',
  usedByRoundCount: 1,
};
const defense = {
  ...draft,
  id: 9,
  code: 'SE-DEFENSE-1.2',
  milestoneType: 'DefenseCommittee',
  allowsClaimCeilings: false,
  allowsScoreComponents: true,
  passScoreThreshold: 5,
};
const frameworks = [draft, published, defense];

test.beforeEach(async ({ page }) => {
  const user = {
    id: 7,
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
    if (route.request().method() !== 'GET') return route.abort();
    const path = new URL(route.request().url()).pathname.replace('/api/v1', '');
    let data: unknown = [];
    if (path === '/auth/me')
      data = {
        user: { ...user, isActive: true, hasPassword: true, googleLinked: false },
        roles: user.roles,
        student: null,
        lecturer: null,
        assignments: { teams: [], supervisedTeams: [], councilMemberships: [] },
        privacyNotice,
      };
    else if (path === '/frameworks')
      data = frameworks.map((f) => ({
        ...f,
        claimCount: 1,
        scoreComponentCount: f.id === 9 ? 1 : 0,
      }));
    else if (/^\/frameworks\/\d+$/.test(path))
      data = frameworks.find((f) => f.id === Number(path.split('/').pop()));
    else if (path.endsWith('/claims')) data = [claim];
    else if (path.endsWith('/publish/preflight'))
      data = {
        frameworkId: 4,
        canPublish: false,
        blockers: [
          {
            key: 'CLAIM_MISSING_THRESHOLD',
            claimCode: 'A1',
            message: 'Cần hoàn thiện ngưỡng trước khi publish.',
          },
        ],
      };
    else if (path.endsWith('/score-components'))
      data = {
        frameworkId: 9,
        isEditable: true,
        totalWeightPercent: 100,
        passScoreThreshold: 5,
        components: [
          {
            id: 1,
            code: 'PRESENT',
            name: 'Trình bày và trả lời câu hỏi',
            description: null,
            maxScore: 10,
            weightPercent: 100,
            scoreScope: 'Team',
            passFloor: null,
            displayOrder: 1,
          },
        ],
      };
    else if (path.endsWith('/history'))
      data = {
        code: draft.code,
        versions: [published, draft].map((f) => ({ ...f, claimCount: 1 })),
      };
    else if (path.endsWith('/diff'))
      data = {
        code: draft.code,
        from: published,
        to: draft,
        addedClaims: [],
        removedClaims: [],
        changedClaims: [
          {
            code: 'A1',
            title: claim.title,
            changes: [{ field: 'title', from: 'Nội dung cũ', to: claim.title }],
          },
        ],
        frameworkChanges: [],
      };
    else if (path.endsWith('/usages'))
      data = { frameworkId: 4, rounds: [], decisions: [], decisionsNotAvailableYet: true };
    return route.fulfill({
      contentType: 'application/json',
      body: JSON.stringify({
        success: true,
        data,
        meta: { pagination: { page: 1, pageSize: 25, totalItems: 3, totalPages: 1 } },
      }),
    });
  });
});

for (const colorScheme of ['light', 'dark'] as const) {
  for (const width of [360, 768, 1440]) {
    test(`FWK pages: ${width}px ${colorScheme}`, async ({ page }) => {
      await page.emulateMedia({ colorScheme });
      await page.setViewportSize({ width, height: 900 });
      const errors: string[] = [];
      page.on('pageerror', (e) => errors.push(e.message));
      for (const [name, path] of Object.entries({
        list: '/pm/frameworks',
        draft: '/pm/frameworks/4?claim=A1',
        published: '/pm/frameworks/3',
        scores: '/pm/frameworks/9',
        history: '/frameworks/4/history',
      })) {
        await page.goto(path);
        await expect(page.locator('.fwk-workspace h1')).toBeVisible();
        await expect(page.locator('.fwk-workspace [aria-busy="true"]')).toHaveCount(0);
        expect(
          await page.evaluate('document.documentElement.scrollWidth <= window.innerWidth'),
        ).toBe(true);
        expect(errors).toEqual([]);
        if (name === 'scores') {
          const fields = page.locator('.fwk-score-fields');
          await expect(fields).toBeVisible();
          expect(
            await page.evaluate(`(() => {
            const el = document.querySelector('.fwk-score-fields');
            return el.scrollWidth <= el.clientWidth;
          })()`),
          ).toBe(true);
        }
        await page.screenshot({
          path: `test-results/fwk-${name}-${width}-${colorScheme}.png`,
          fullPage: true,
        });
      }
    });
  }
}

test('back retains filters and clear resets them', async ({ page }) => {
  await page.goto('/pm/frameworks?q=SE&status=Draft');
  await page
    .getByRole('link', { name: 'SE-COMMITTEE-1.1 v2', exact: true })
    .filter({ visible: true })
    .click();
  await page
    .locator('.fwk-workspace')
    .getByRole('link', { name: 'Khung đánh giá', exact: true })
    .click();
  await expect(page.getByLabel('Tìm', { exact: true })).toHaveValue('SE');
  await expect(page.getByLabel('Trạng thái', { exact: true })).toHaveValue('Draft');
  await page.getByRole('button', { name: 'Xoá bộ lọc' }).click();
  await expect(page).toHaveURL(/\/pm\/frameworks$/);
});

test('invalid comparison parameters fall back to versions in this framework', async ({ page }) => {
  const calls: string[] = [];
  page.on('request', (request) => {
    if (request.url().includes('/diff?')) calls.push(request.url());
  });
  await page.goto('/frameworks/4/history?from=-1&to=999');
  await expect(page.getByLabel('So từ', { exact: true })).toHaveValue('3');
  await expect(page.getByLabel('Đến', { exact: true })).toHaveValue('4');
  expect(calls.every((url) => url.includes('/frameworks/4/diff?against=3'))).toBe(true);
});
