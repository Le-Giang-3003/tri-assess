import { expect, test, type Page } from '@playwright/test';
import fs from 'node:fs';

const PASSWORD = process.env.E2E_PASSWORD!;
const ADMIN = process.env.E2E_ADMIN_EMAIL!;
const SHOTS = process.env.E2E_SHOTS!;

async function loginAs(page: Page, email: string) {
  await page.goto('/login');
  await page.getByText('Chọn đăng nhập bằng phương thức khác').click();
  await page.locator('#email').fill(email);
  await page.locator('#password').fill(PASSWORD);
  await page.locator('button[type=submit]').click();
  await page.waitForURL((u) => !u.pathname.startsWith('/login'), { timeout: 20_000 });
}

const ROLES: Record<string, { email: string; pages: string[] }> = {
  admin: { email: ADMIN, pages: ['/', '/admin/users', '/admin/audit', '/admin/settings', '/admin/catalogs', '/pm/terms', '/pm/teams', '/pm/teams/1', '/pm/milestones', '/pm/milestones/1', '/pm/schedule/1', '/pm/schedule/1/board', '/pm/frameworks', '/pm/frameworks/3', '/pm/progress', '/pm/carry-over', '/pm/research-export', '/pm/rooms', '/pm/imports', '/notifications'] },
  gv01: { email: 'gv01@fpt.edu.vn', pages: ['/', '/sup/teams', '/sup/teams/1/internal?round=1', '/sup/teams/1/analytics', '/sup/teams/1/registration', '/sup/teams/1/declarations', '/sup/teams/1/traceability', '/sup/teams/1/evidence', '/me/schedule', '/cnc/sessions', '/me/availability/1'] },
  gv02: { email: 'gv02@fpt.edu.vn', pages: ['/cnc/sessions', '/cnc/sessions/1', '/cnc/sessions/1?tab=matrix', '/cnc/sessions/1?tab=decision', '/cnc/sessions/1/dossier', '/sup/teams/2/internal?round=1'] },
  gv03: { email: 'gv03@fpt.edu.vn', pages: ['/cnc/sessions', '/cnc/sessions/1', '/cnc/sessions/1?tab=decision'] },
  sv101: { email: 'sv101@fpt.edu.vn', pages: ['/', '/team/results', '/team/registration', '/team/declarations', '/team/traceability', '/team/availability/1', '/team/evidence/1', '/team/repository', '/team/analytics', '/notifications', '/me/schedule'] },
  sv102: { email: 'sv102@fpt.edu.vn', pages: ['/team/results', '/team/evidence/1'] },
};

for (const [role, { email, pages }] of Object.entries(ROLES)) {
  test(`smoke ${role}`, async ({ page }) => {
    await loginAs(page, email);
    const problems: string[] = [];
    let current = '';
    page.on('response', (r) => {
      if (r.url().includes('/api/v1/') && r.status() >= 400) problems.push(`${current} API ${r.status()} ${r.request().method()} ${r.url().split('/api/v1')[1]}`);
    });
    page.on('console', (m) => { if (m.type() === 'error' && !/favicon|fonts\.g/.test(m.text())) problems.push(`${current} console: ${m.text().slice(0, 160)}`); });
    page.on('pageerror', (e) => problems.push(`${current} pageerror: ${e.message.slice(0, 160)}`));
    for (const p of pages) {
      current = p;
      await page.goto(p);
      await page.waitForLoadState('networkidle', { timeout: 15_000 }).catch(() => {});
      await page.waitForTimeout(400);
      const text = await page.locator('body').innerText();
      if (/undefined|\[object Object\]|NaN\b/.test(text)) problems.push(`${p} văn bản lỗi: ${(text.match(/.{0,30}(undefined|\[object Object\]|NaN\b).{0,30}/) || [''])[0].replace(/\n/g, ' ')}`);
      if (/Không tìm thấy|Không có quyền|403/.test(text.slice(0, 600))) problems.push(`${p} trang báo không tìm thấy/không có quyền`);
      await page.screenshot({ path: `${SHOTS}/${role}${p.replace(/[^a-z0-9]+/gi, '_')}.png`, fullPage: false });
    }
    fs.appendFileSync(`${SHOTS}/problems.txt`, `\n## ${role}\n${problems.join('\n') || '(sạch)'}\n`);
    console.log(`[${role}] ${problems.length} vấn đề\n` + problems.join('\n'));
  });
}
