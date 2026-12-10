import { expect, type Page, test } from '@playwright/test';

const feature = {
  id: 10,
  code: 'FR-01',
  title: 'Đăng ký và đối chiếu phạm vi đề tài theo từng phiên bản',
  actorName: 'Sinh viên',
  priority: 'Must',
  isOutOfScope: false,
};
const version = {
  id: 12,
  teamId: 5,
  versionLabel: '1.1',
  sequence: 2,
  status: 'Draft',
  fileName: null,
  sha256: null,
  submittedAt: null,
  approvedByLecturerId: null,
  approvedAt: null,
  returnComment: null,
  baselineAt: null,
  featureCount: 1,
  changeCount: 0,
  isEditable: true,
  createdAt: '2026-11-01T08:00:00Z',
};
const uc = {
  id: 20,
  teamId: 5,
  code: 'UC-01',
  name: 'Đăng ký đề tài và theo dõi phản hồi từ giảng viên hướng dẫn',
  featureId: 10,
  featureCode: 'FR-01',
  registeredInReport3: true,
  transactionCount: 4,
  teamStatus: 'Completed',
  changeNote: null,
  supervisorConfirmedAt: null,
  demoResult: 'NotDemoed',
  demoTransactionsVerified: null,
  aiCodeEvidence: 'Unknown',
  isCompleted: false,
  isClaimedButNotVerified: true,
  isContradictedByDemo: false,
  workflowCount: 1,
};
const workflow = {
  id: 30,
  teamId: 5,
  code: 'WF-01',
  title: 'Đăng ký đề tài với phản hồi và điều chỉnh phạm vi',
  actors: 'Sinh viên, GVHD',
  preconditions: 'Đã đăng nhập',
  expectedResult: 'Phiếu được lưu và hiển thị đúng phiên bản',
  hasExceptionBranch: true,
  durationMinutes: 5,
  presenterStudentId: 100,
  sortOrder: 1,
  frozenAt: null,
  demoResult: 'NotDemoed',
  demoNote: null,
  useCases: [{ id: 20, code: uc.code, name: uc.name }],
};
const matrix = {
  teamId: 5,
  projectCode: 'FA26SE001',
  baselineVersionLabel: null,
  sourceVersionLabel: '1.1',
  generatedAt: '2026-11-01T08:00:00Z',
  features: [
    {
      ...feature,
      featureId: 10,
      hasCompletedUseCase: false,
      useCases: [{ ...uc, useCaseId: 20, workflows: [{ ...workflow, workflowId: 30 }] }],
    },
  ],
  unlinkedUseCases: [],
  summary: {
    featureCount: 1,
    inScopeFeatureCount: 1,
    featuresWithoutUseCase: 0,
    featuresWithoutCompletedUseCase: 1,
    useCaseCount: 1,
    completedUseCaseCount: 0,
    claimedButNotVerifiedCount: 1,
    workflowCount: 1,
    frozenWorkflowCount: 0,
  },
};

async function setup(page: Page, role: 'leader' | 'member' | 'supervisor' = 'leader') {
  const user = {
    id: 7,
    email: 'reg.layout@example.test',
    fullName: 'Demo REG',
    roles: [role === 'supervisor' ? 'Lecturer' : 'Student'],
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
        privacyNotice,
        student: role === 'supervisor' ? null : { studentCode: 'DEMO01' },
        lecturer: role === 'supervisor' ? { lecturerCode: 'DEMOLECT' } : null,
        assignments: {
          teams:
            role === 'supervisor'
              ? []
              : [{ teamId: 5, termId: 1, projectCode: 'FA26SE001', isLeader: role === 'leader' }],
          supervisedTeams:
            role === 'supervisor'
              ? [{ teamId: 5, termId: 1, projectCode: 'FA26SE001', isPrimary: true }]
              : [],
          councilMemberships: [],
        },
      };
    else if (path === '/teams/5')
      data = {
        id: 5,
        termId: 1,
        projectCode: 'FA26SE001',
        description: 'Đề tài quản lý và đối chiếu bằng chứng đánh giá đồ án.',
        members: [
          { studentId: 100, studentCode: 'DEMO01', fullName: 'Nguyễn Minh Anh', isLeader: true },
        ],
        supervisors: [],
      };
    else if (path === '/terms')
      data = [{ id: 1, code: 'FA26', baselineDeadline: '2099-12-01T00:00:00Z' }];
    else if (path.endsWith('/registration-versions')) data = [version];
    else if (path === '/registration-versions/12')
      data = { version, features: [feature], changes: [] };
    else if (path.endsWith('/use-cases')) data = [uc];
    else if (path.endsWith('/demo-workflows'))
      data = {
        teamId: 5,
        workflows: [workflow],
        frozenAt: null,
        minWorkflows: 3,
        maxWorkflows: 5,
        freezeBlockers: ['Cần ít nhất 3 workflow.'],
        uncoveredActors: [],
      };
    else if (path.endsWith('/traceability-matrix')) data = matrix;
    return route.fulfill({
      contentType: 'application/json',
      body: JSON.stringify({ success: true, data }),
    });
  });
}

for (const colorScheme of ['light', 'dark'] as const) {
  for (const width of [360, 768, 1440]) {
    test(`REG pages: ${width}px ${colorScheme}`, async ({ page }) => {
      await setup(page);
      await page.emulateMedia({ colorScheme });
      await page.setViewportSize({ width, height: 900 });
      const errors: string[] = [];
      page.on('pageerror', (e) => errors.push(e.message));
      for (const screen of ['registration', 'declarations', 'traceability']) {
        await page.goto(`/team/${screen}`);
        await expect(page.locator('.reg-workspace h1')).toBeVisible();
        await expect(page.locator('.reg-workspace [aria-busy="true"]')).toHaveCount(0);
        if (screen === 'registration')
          await expect(
            page.getByRole('button', { name: 'Lưu bản nháp', exact: true }),
          ).toBeVisible();
        if (screen === 'declarations') {
          await page.getByRole('tab', { name: 'Demo workflow' }).click();
          await page.getByRole('button', { name: 'Thêm workflow', exact: true }).click();
          await expect(page.getByLabel('Tên workflow', { exact: true })).toBeVisible();
        }
        expect(
          await page.evaluate('document.documentElement.scrollWidth <= window.innerWidth'),
        ).toBe(true);
        expect(errors).toEqual([]);
        await page.evaluate('window.scrollTo(0, 0)');
        await page.screenshot({
          path: `test-results/reg-${screen}-${width}-${colorScheme}.png`,
          fullPage: true,
        });
      }
    });
  }
}

test('submit requires saving changed draft first', async ({ page }) => {
  await setup(page);
  await page.goto('/team/registration');
  await page.getByLabel('File phiếu đăng ký', { exact: true }).setInputFiles({
    name: 'registration.pdf',
    mimeType: 'application/pdf',
    buffer: Buffer.from('layout fixture'),
  });
  await expect(page.getByRole('button', { name: 'Gửi GVHD', exact: true })).toBeEnabled();
  await page.getByLabel('Tính năng dòng 1', { exact: true }).fill('Tính năng đã điều chỉnh');
  await expect(page.getByRole('button', { name: 'Gửi GVHD', exact: true })).toBeDisabled();
  await expect(page.getByRole('status')).toContainText('Có thay đổi chưa lưu');
  await page.route('**/api/v1/registration-versions/12', (route) => {
    if (route.request().method() !== 'PATCH') return route.fallback();
    return route.fulfill({
      contentType: 'application/json',
      body: JSON.stringify({
        success: true,
        data: {
          version,
          features: [{ ...feature, title: 'Tính năng đã điều chỉnh' }],
          changes: [],
        },
      }),
    });
  });
  await page.getByRole('button', { name: 'Lưu bản nháp', exact: true }).click();
  await expect(page.getByRole('button', { name: 'Gửi GVHD', exact: true })).toBeEnabled();
});

test('member sees read-only registration', async ({ page }) => {
  await setup(page, 'member');
  await page.goto('/team/registration');
  await expect(page.getByText('Bạn là Member', { exact: false })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Lưu bản nháp', exact: true })).toHaveCount(0);
});

test('supervisor can open their team and switch screens', async ({ page }) => {
  await setup(page, 'supervisor');
  await page.goto('/sup/teams');
  await page.getByRole('link', { name: 'FA26SE001', exact: true }).click();
  await expect(page.locator('.reg-workspace h1')).toContainText('FA26SE001');
  await page
    .getByRole('navigation', { name: 'Màn của nhóm' })
    .getByRole('link', { name: 'Ma trận truy vết', exact: true })
    .click();
  await expect(page).toHaveURL(/\/sup\/teams\/5\/traceability$/);
});
