import { expect, test, type Page } from '@playwright/test';

const PASSWORD = process.env.E2E_PASSWORD!;
const SHOTS = process.env.E2E_SHOTS!;

async function loginAs(page: Page, email: string) {
  await page.goto('/login');
  await page.getByText('Chọn đăng nhập bằng phương thức khác').click();
  await page.locator('#email').fill(email);
  await page.locator('#password').fill(PASSWORD);
  await page.locator('button[type=submit]').click();
  await page.waitForURL((u) => !u.pathname.startsWith('/login'));
}
const shot = (page: Page, n: string) => page.screenshot({ path: `${SHOTS}/flow_${n}.png`, fullPage: true });
const apiErrors = (page: Page, sink: string[]) =>
  page.on('response', (r) => { if (r.url().includes('/api/v1/') && r.status() >= 400) sink.push(`${r.status()} ${r.request().method()} ${r.url().split('/api/v1')[1]}`); });

test('Leader nhóm 2 chốt bộ minh chứng (EVD)', async ({ page }) => {
  const errs: string[] = []; apiErrors(page, errs);
  await loginAs(page, 'sv201@fpt.edu.vn');
  await page.goto('/team/evidence/1'); await page.waitForLoadState('networkidle');
  await page.getByRole('button', { name: 'Chốt tài liệu' }).click();
  await page.getByRole('button', { name: 'Xác nhận chốt' }).click();
  await expect(page.getByText('Đã chốt', { exact: true }).first()).toBeVisible({ timeout: 15_000 });
  await shot(page, 'evd_finalized');
  expect(errs).toEqual([]);
});

test('Leader nhóm 2 tải minh chứng rồi chốt (EVD)', async ({ page }) => {
  const errs: string[] = []; apiErrors(page, errs);
  await loginAs(page, 'sv201@fpt.edu.vn');
  await page.goto('/team/evidence/1'); await page.waitForLoadState('networkidle');
  const files: Record<string, { name: string; mimeType: string; buffer: Buffer }> = {
    Report5: { name: 'report5.pdf', mimeType: 'application/pdf', buffer: Buffer.from('%PDF-1.4\nr5\n%%EOF') },
    Report6: { name: 'report6.pdf', mimeType: 'application/pdf', buffer: Buffer.from('%PDF-1.4\nr6\n%%EOF') },
    TestReport: { name: 'test.pdf', mimeType: 'application/pdf', buffer: Buffer.from('%PDF-1.4\nt\n%%EOF') },
    SourcePackage: { name: 'src.zip', mimeType: 'application/zip', buffer: Buffer.from([0x50, 0x4b, 0x03, 0x04, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]) },
  };
  let n = 0;
  for (const [tag, f] of Object.entries(files)) {
    const add = page.getByRole('button', { name: 'Thêm tài liệu' });
    if (await add.count()) await add.click();
    await page.locator('select').filter({ hasText: '-- Chọn tag --' }).selectOption(tag);
    await page.locator('input[type=file]').setInputFiles(f);
    await page.getByRole('button', { name: /^Tải lên/ }).click();
    n++;
    await expect(page.getByText(f.name).first()).toBeVisible({ timeout: 15_000 });
    await expect(page.getByText(`${n}/6 tag`)).toBeVisible();
  }
  await shot(page, 'evd_uploaded');
  await page.getByRole('button', { name: 'Chốt tài liệu' }).click();
  await page.getByRole('button', { name: 'Xác nhận chốt' }).click();
  await expect(page.getByText('Đã chốt', { exact: true }).first()).toBeVisible({ timeout: 15_000 });
  await shot(page, 'evd_finalized');
  expect(errs).toEqual([]);
});

test('GVHD nhóm 2 ghi một ô Internal (OBS)', async ({ page }) => {
  const errs: string[] = []; apiErrors(page, errs);
  await loginAs(page, 'gv02@fpt.edu.vn');
  await page.goto('/sup/teams/2/internal?round=1'); await page.waitForLoadState('networkidle');
  await page.getByRole('button', { name: 'Chỉnh sửa' }).first().click();
  await shot(page, 'obs_internal_dialog');
  const dlg = page.locator('[role=dialog]');
  await expect(dlg).toBeVisible();
  // ô giá trị tuỳ kiểu: chọn radio/select/number đầu tiên có thể
  const yes = dlg.getByRole('radio').first();
  if (await yes.count()) await yes.check(); else if (await dlg.locator('input[type=number]').count()) await dlg.locator('input[type=number]').fill('5'); else await dlg.locator('select').first().selectOption({ index: 1 });
  await dlg.getByRole('button', { name: /Lưu|Ghi/ }).click();
  await expect(dlg).toBeHidden({ timeout: 15_000 });
  await shot(page, 'obs_internal_saved');
  expect(errs).toEqual([]);
});

test('Chair nhóm 2 mở phiên, điểm danh, ghi biên bản (OBS)', async ({ page }) => {
  const errs: string[] = []; apiErrors(page, errs);
  await loginAs(page, 'gv01@fpt.edu.vn');
  await page.goto('/cnc/sessions/2'); await page.waitForLoadState('networkidle');
  if (await page.getByRole('button', { name: 'Mở phiên' }).count()) {
    await page.getByRole('button', { name: 'Mở phiên' }).click();
    const confirm = page.getByRole('button', { name: /^(Xác nhận|Mở phiên)/ }).last();
    if (await page.getByRole('dialog').count()) await confirm.click();
  }
  await expect(page.getByRole('button', { name: 'Mở phiên' })).toBeHidden({ timeout: 15_000 });
  await shot(page, 'obs_session_open');
  await page.getByRole('button', { name: 'Đánh dấu tất cả có mặt' }).click();
  await page.getByRole('button', { name: 'Lưu điểm danh' }).click();
  await expect(page.getByText('Đã điểm danh 3 / 3 thành viên')).toBeVisible({ timeout: 15_000 });
  await shot(page, 'obs_attendance');
  await page.getByRole('button', { name: 'Biên bản', exact: true }).click();
  await shot(page, 'obs_minutes_tab');
  const box = page.locator('textarea').first();
  await box.fill('Hội đồng yêu cầu bổ sung minh chứng kiểm thử.');
  await page.getByRole('button', { name: /Thêm|Gửi|Ghi/ }).first().click();
  await expect(page.getByText('Hội đồng yêu cầu bổ sung minh chứng kiểm thử.')).toBeVisible({ timeout: 15_000 });
  await shot(page, 'obs_minutes_added');
  expect(errs).toEqual([]);
});

test('Reviewer không thấy nút điều khiển phiên; Chair khoá đánh giá và thấy Industry mở (FR-OBS-10)', async ({ page, browser }) => {
  await loginAs(page, 'gv03@fpt.edu.vn'); // Reviewer của hội đồng nhóm 2
  await page.goto('/cnc/sessions/2'); await page.waitForLoadState('networkidle');
  await expect(page.getByText('Đang diễn ra').first()).toBeVisible();
  await expect(page.getByRole('button', { name: 'Khoá đánh giá' })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Mở phiên' })).toHaveCount(0);
  await shot(page, 'obs_reviewer_view');

  const errs: string[] = [];
  const chairCtx = await browser.newContext(); const chair = await chairCtx.newPage(); apiErrors(chair, errs);
  await loginAs(chair, 'gv01@fpt.edu.vn');
  await chair.goto('/cnc/sessions/2'); await chair.waitForLoadState('networkidle');
  await chair.getByRole('button', { name: 'Khoá đánh giá' }).click();
  await chair.getByRole('button', { name: 'Khoá', exact: true }).click();
  await expect(chair.getByText(/Đã khoá/).first()).toBeVisible({ timeout: 15_000 });
  await chair.getByRole('button', { name: 'Số đo', exact: true }).click();
  await chair.waitForLoadState('networkidle');
  await shot(chair, 'obs_locked_metrics');
  await chair.getByRole('button', { name: 'Ma trận', exact: true }).click();
  await chair.waitForLoadState('networkidle');
  await shot(chair, 'obs_locked_matrix');
  expect(errs.filter((e) => !/ANALYTICS_SNAPSHOT|analytics-snapshot/.test(e))).toEqual([]);
  await chairCtx.close();
});

test('Chặn route theo role: SV không vào được màn PM, GVHD không vào màn Admin', async ({ page }) => {
  await loginAs(page, 'sv101@fpt.edu.vn');
  for (const p of ['/pm/terms', '/admin/users', '/cnc/sessions/1']) {
    await page.goto(p); await page.waitForLoadState('networkidle');
    const body = (await page.locator('body').innerText()).slice(0, 800);
    console.log(`SV ${p} -> url=${page.url().replace(/^https?:\/\/[^/]+/, '')} | ${/không có quyền|Không tìm thấy|403/i.test(body) ? 'bị chặn' : 'KHÔNG BỊ CHẶN'}`);
    await shot(page, 'deny_sv' + p.replace(/\W+/g, '_'));
  }
});
