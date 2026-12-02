import { describe, expect, it } from 'vitest';

import { packRows, ZONES, zonesOf } from './panel-grid';
import { DASHBOARD_ORDER, DASHBOARDS } from './registry';

const spansOf = (panels: { span: number }[]) => packRows(panels).map((cell) => cell.span);

describe('packRows', () => {
  it('giữ nguyên khi các hàng đã tròn 12 cột', () => {
    expect(spansOf([{ span: 7 }, { span: 5 }, { span: 12 }])).toEqual([7, 5, 12]);
  });

  it('nới panel cuối khi hàng cuối còn thiếu', () => {
    expect(spansOf([{ span: 12 }, { span: 5 }])).toEqual([12, 12]);
  });

  it('nới panel cuối của hàng dở khi panel sau không lọt nốt', () => {
    // 7 rồi 12: panel 12 phải xuống hàng mới, nên panel 7 nhận nốt 5 cột trống.
    expect(spansOf([{ span: 7 }, { span: 12 }, { span: 7 }, { span: 5 }])).toEqual([12, 12, 7, 5]);
  });

  it('một panel lẻ chiếm trọn hàng', () => {
    expect(spansOf([{ span: 5 }])).toEqual([12]);
  });

  it('không có panel nào thì không hỏng', () => {
    expect(spansOf([])).toEqual([]);
  });

  // `packRows` luôn lấp kín lưới, nên "không còn lỗ" là chuyện hiển nhiên và không đáng kiểm. Thứ
  // đáng kiểm là nó có phải ra tay hay không: mỗi lần nới là một panel nhẹ bị phình ra hết dòng.
  // Khu nào khai span không tròn 12 sẽ lộ ra ở đây.
  it.each(DASHBOARD_ORDER)('%s: không panel nào bị phình trong khu của nó', (role) => {
    for (const { zone, panels } of zonesOf(DASHBOARDS[role])) {
      expect(spansOf(panels), `khu "${zone.id}"`).toEqual(panels.map((p) => p.span));
    }
  });

  it.each(DASHBOARD_ORDER)('%s: mọi panel vào đúng một khu, id khai ra phải có thật', (role) => {
    const def = DASHBOARDS[role];
    const placed = zonesOf(def).flatMap(({ panels }) => panels.map((p) => p.id));
    expect(new Set(placed).size, 'một panel không được nằm ở hai khu').toBe(placed.length);
    expect([...placed].sort(), 'không panel nào bị rơi').toEqual(
      def.panels.map((p) => p.id).sort(),
    );
    const known = new Set(def.panels.map((p) => p.id));
    for (const id of ZONES[role].flatMap((z) => z.panels ?? [])) {
      expect(known, `ZONES.${role} nhắc tới panel không có`).toContain(id);
    }
  });

  it('khu cuối nhận panel chưa khu nào lấy', () => {
    const rest = zonesOf(DASHBOARDS.ProgramManager).at(-1);
    expect(rest?.panels.map((p) => p.id)).toEqual(['carry-over']);
  });
});
