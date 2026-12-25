import { expect, test } from '@playwright/test';

const rounds = [11, 12].map((id, i) => ({
  id,
  termId: 1,
  name: `Review ${i + 1} — Đánh giá thiết kế phần mềm`,
  sequence: i + 1,
  status: 'SlotRegistration',
  milestoneType: 'DesignReview',
}));
const slots = [1, 2, 3].map((id) => ({
  id,
  timeSlotId: id,
  slotNumber: id,
  startAt: `2026-12-01T0${id}:00:00Z`,
  endAt: `2026-12-01T0${id + 1}:00:00Z`,
  isAvailable: false,
}));
const members = [
  { lecturerId: 20, lecturerCode: 'DEMOLECT', fullName: 'Nguyễn Minh Anh', councilRole: 'Chair' },
];
const council = {
  id: 30,
  roundId: 11,
  code: 'HD-01',
  scheduleRunId: null,
  members,
  slots: [
    {
      ...slots[0],
      roomId: 1,
      roomCode: 'AL-201',
      building: 'Alpha',
      meetingUrl: null,
      sessions: [
        {
          id: 40,
          roundId: 11,
          teamId: 5,
          projectCode: 'FA26SE001',
          councilSlotId: 1,
          position: 1,
          startAt: slots[0].startAt,
          endAt: slots[0].endAt,
          status: 'Scheduled',
          judgmentLockedAt: null,
          cancellationReason: null,
        },
      ],
    },
  ],
};

test.beforeEach(async ({ page }) => {
  // Multi-role fixture exercises the layouts; server authorization is outside this suite.
  const user = {
    id: 7,
    email: 'sch.layout@example.test',
    fullName: 'Demo SCH',
    roles: ['Admin', 'ProgramManager', 'Lecturer', 'Student'],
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
        student: { studentCode: 'DEMO01' },
        lecturer: { lecturerCode: 'DEMOLECT' },
        assignments: {
          teams: [{ teamId: 5, termId: 1, projectCode: 'FA26SE001', isLeader: true }],
          supervisedTeams: [],
          councilMemberships: [],
        },
      };
    else if (path === '/terms')
      data = [{ id: 1, code: 'FA26', name: 'Fall 2026', status: 'Active' }];
    else if (path === '/terms/1/rounds') data = rounds;
    else if (path.endsWith('/time-slots')) data = slots;
    else if (path.endsWith('/my-availability') || path.endsWith('/availability'))
      data = {
        roundId: 11,
        roundName: rounds[0].name,
        roundStatus: 'SlotRegistration',
        deadline: '2099-12-01T00:00:00Z',
        isOpen: true,
        selectedCount: 0,
        teamId: 5,
        projectCode: 'FA26SE001',
        requiredSlotCount: 2,
        registeredByStudentId: null,
        registeredAt: null,
        slots,
      };
    else if (path === '/rooms')
      data = [{ id: 1, code: 'AL-201', building: 'Alpha', isActive: true }];
    else if (path === '/slot-templates')
      data = [{ slotNumber: 1, startTime: '08:00', endTime: '10:00', isActive: true }];
    else if (path.endsWith('/councils')) data = [council];
    else if (path === '/artifact-types')
      data = [{ code: 'REPORT', name: 'Báo cáo đồ án và tài liệu đối chiếu', isActive: true }];
    else if (path === '/me/schedule')
      data = [
        {
          ...council.slots[0].sessions[0],
          reviewSessionId: 40,
          roundName: rounds[0].name,
          milestoneType: 'DesignReview',
          role: 'Chair',
          councilId: 30,
          councilCode: 'HD-01',
          roomCode: 'AL-201',
          building: 'Alpha',
          meetingUrl: null,
          councilMembers: members,
        },
      ];
    return route.fulfill({
      contentType: 'application/json',
      body: JSON.stringify({
        success: true,
        data,
        meta: {
          pagination: {
            page: 1,
            pageSize: 200,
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
    test(`SCH pages: ${width}px ${colorScheme}`, async ({ page }) => {
      await page.emulateMedia({ colorScheme });
      await page.setViewportSize({ width, height: 900 });
      const errors: string[] = [];
      page.on('pageerror', (e) => errors.push(e.message));
      for (const [name, path] of Object.entries({
        catalogs: '/admin/catalogs',
        rooms: '/pm/rooms',
        runs: '/pm/schedule/11',
        board: '/pm/schedule/11/board',
        lecturer: '/me/availability/11',
        team: '/team/availability/11',
        personal: '/me/schedule',
      })) {
        await page.goto(path);
        await expect(page.locator('.sch-workspace h1')).toBeVisible();
        await expect(page.locator('.sch-workspace [aria-busy="true"]')).toHaveCount(0);
        expect(
          await page.evaluate('document.documentElement.scrollWidth <= window.innerWidth'),
        ).toBe(true);
        // Lưới lịch rảnh phải vừa khung: không cuộn ngang ở bề rộng nào.
        if (name === 'lecturer' || name === 'team')
          expect(
            await page.evaluate(
              `(() => { const t = document.querySelector('.sch-workspace table'); return t.scrollWidth <= t.parentElement.clientWidth; })()`,
            ),
          ).toBe(true);
        expect(errors).toEqual([]);
        await page.screenshot({
          path: `test-results/sch-${name}-${width}-${colorScheme}.png`,
          fullPage: true,
        });
      }
    });
  }
}

test('changing round clears pending review dates', async ({ page }) => {
  await page.goto('/pm/schedule/11');
  // Ô nhập ngày nằm trong ngăn kéo của bước đầu tiên.
  const slotStep = page.getByRole('list', { name: 'Các bước xếp lịch' }).getByRole('button').first();
  await slotStep.click();
  await page.getByLabel('Từ ngày', { exact: true }).fill('2026-12-01');
  await page.getByRole('button', { name: 'Thêm vào danh sách' }).click();
  await expect(page.getByRole('button', { name: 'Sinh slot cho 1 ngày' })).toBeVisible();
  await page.keyboard.press('Escape');
  await page.getByLabel('Mốc', { exact: true }).selectOption('12');
  await expect(page).toHaveURL(/\/pm\/schedule\/12$/);
  await slotStep.click();
  await expect(page.getByRole('button', { name: 'Sinh slot cho 1 ngày' })).toHaveCount(0);
  await expect(page.getByLabel('Từ ngày', { exact: true })).toHaveValue('');
});

test('team must select exactly the required number of slots', async ({ page }) => {
  await page.goto('/team/availability/11');
  const save = page.getByRole('button', { name: 'Lưu lịch rảnh nhóm', exact: true });
  await expect(save).toBeDisabled();
  const choices = page.getByRole('button', { name: /^Slot / });
  await choices.nth(0).click();
  await expect(save).toBeDisabled();
  await choices.nth(1).click();
  await expect(save).toBeEnabled();
  await choices.nth(2).click();
  await expect(save).toBeDisabled();
});
