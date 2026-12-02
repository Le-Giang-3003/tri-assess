import { describe, expect, it } from 'vitest';

import { packRows, PRIORITY } from './panel-grid';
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
  // PRIORITY bốc panel ra khỏi hàng mà registry đã ghép, nên đây là chỗ duy nhất phát hiện ra.
  it.each(DASHBOARD_ORDER)('%s: không panel nào bị phình sau khi tách theo ưu tiên', (role) => {
    const def = DASHBOARDS[role];
    const ordered = PRIORITY[role];
    const priority = ordered.flatMap((id) => def.panels.filter((p) => p.id === id));
    const remaining = def.panels.filter((p) => !ordered.includes(p.id));
    expect(ordered.length, 'id trong PRIORITY phải có thật').toBe(priority.length);
    expect(spansOf(priority), 'khu ưu tiên').toEqual(priority.map((p) => p.span));
    expect(spansOf(remaining), 'khu còn lại').toEqual(remaining.map((p) => p.span));
  });
});
