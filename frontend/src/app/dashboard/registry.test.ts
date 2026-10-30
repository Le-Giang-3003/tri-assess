import { describe, expect, it } from 'vitest';

import { DASHBOARD_ORDER, DASHBOARDS } from './registry';

describe('sổ đăng ký dashboard (SCR-03)', () => {
  it('mỗi role tài khoản có đúng một dashboard trong thứ tự hiển thị', () => {
    expect([...DASHBOARD_ORDER].sort()).toEqual(Object.keys(DASHBOARDS).sort());
  });

  it.each(DASHBOARD_ORDER)('%s: id panel không trùng, kể cả với panel sẽ gắn', (role) => {
    const def = DASHBOARDS[role];
    const ids = [...def.panels, ...def.planned].map((p) => p.id);
    expect(new Set(ids).size).toBe(ids.length);
    expect(ids).not.toContain('planned');
  });

  it.each(DASHBOARD_ORDER)('%s: panel lấp đủ từng hàng 12 cột, không để lỗ trên lưới', (role) => {
    let row = 0;
    for (const p of DASHBOARDS[role].panels) {
      row += p.span;
      expect(row, `panel "${p.id}" tràn hàng`).toBeLessThanOrEqual(12);
      if (row === 12) row = 0;
    }
    expect(row, 'hàng cuối chưa đủ 12 cột').toBe(0);
  });

  it.each(DASHBOARD_ORDER)('%s: mọi panel nêu mã FR nó hiện', (role) => {
    const def = DASHBOARDS[role];
    for (const p of [...def.panels, ...def.planned]) {
      expect(p.functions.length, p.id).toBeGreaterThan(0);
      for (const fr of p.functions) expect(fr).toMatch(/^FR-[A-Z]+-\d{2}$/);
    }
  });
});
