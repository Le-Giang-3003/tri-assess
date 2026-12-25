import { describe, expect, it } from 'vitest';

import { formatDate } from './format';
import { fillWeeks, weekEnd, weekSpan } from './weeks';

const week = (weekStart: string, commitCount: number) => ({ isoWeek: 1, weekStart, commitCount });

describe('fillWeeks', () => {
  it('tuần không có commit ở giữa hiện ra với số 0, kể cả khi bắc qua năm mới', () => {
    const filled = fillWeeks([week('2026-12-21', 5), week('2027-01-11', 7)]);
    expect(filled.map((w) => [w.weekStart, w.commitCount])).toEqual([
      ['2026-12-21', 5],
      ['2026-12-28', 0],
      ['2027-01-04', 0],
      ['2027-01-11', 7],
    ]);
  });

  it('commit ghi sai ngày từ nhiều năm trước không sinh ra hàng nghìn tuần trống', () => {
    const weeks = [week('2001-01-01', 1), week('2026-12-21', 5)];
    expect(fillWeeks(weeks)).toEqual(weeks);
    expect(weekSpan(weeks)).toBe(1356);
  });

  it('backend cũ không trả ngày, hoặc chưa có commit nào, thì giữ nguyên', () => {
    const old = [{ isoWeek: 23, commitCount: 25 }];
    expect(fillWeeks(old)).toEqual(old);
    expect(fillWeeks([])).toEqual([]);
  });
});

it('weekEnd là Chủ nhật cùng tuần', () => {
  expect(formatDate(weekEnd('2025-07-28'))).toBe('03/08/2025');
});
