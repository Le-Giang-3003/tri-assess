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

  // Lưới 12 cột nay được kiểm theo KHU (`panel-grid.test.ts`), không theo thứ tự khai ở file này:
  // thứ tự hiển thị do `ZONES` quyết định, nên hàng mà registry xếp không còn là hàng người dùng thấy.

  it.each(DASHBOARD_ORDER)('%s: mọi panel nêu mã FR nó hiện', (role) => {
    const def = DASHBOARDS[role];
    for (const p of [...def.panels, ...def.planned]) {
      expect(p.functions.length, p.id).toBeGreaterThan(0);
      for (const fr of p.functions) expect(fr).toMatch(/^FR-[A-Z]+-\d{2}$/);
    }
  });
});
