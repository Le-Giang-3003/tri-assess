import { describe, expect, it } from 'vitest';

import { MAX_RANGE_DAYS, rangeDays, viDate } from './review-dates';

describe('review-dates', () => {
  it('đổi ISO sang dd/mm/yyyy', () => {
    expect(viDate('2026-11-05')).toBe('05/11/2026');
  });

  it('một ngày khi không có "đến ngày" hoặc "đến ngày" trước "từ ngày"', () => {
    expect(rangeDays('2026-11-05', '')).toEqual(['2026-11-05']);
    expect(rangeDays('2026-11-05', '2026-11-01')).toEqual(['2026-11-05']);
  });

  it('gồm cả hai đầu và qua ranh giới tháng', () => {
    expect(rangeDays('2026-10-30', '2026-11-02')).toEqual([
      '2026-10-30',
      '2026-10-31',
      '2026-11-01',
      '2026-11-02',
    ]);
  });

  it('chặn ở mức trần', () => {
    expect(rangeDays('2026-01-01', '2030-01-01')).toHaveLength(MAX_RANGE_DAYS);
  });
});
