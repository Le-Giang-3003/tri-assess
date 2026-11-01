import { describe, expect, it } from 'vitest';

import {
  formatClock,
  formatDate,
  formatDateTime,
  formatShortDateTime,
  formatTime,
  fromVnInput,
  toVnInput,
} from './format';

describe('toVnInput / fromVnInput', () => {
  it('đổi UTC sang giờ Việt Nam, kể cả khi sang ngày', () => {
    expect(toVnInput('2026-10-26T18:40:00Z')).toBe('2026-10-27T01:40');
  });

  it('đi một vòng không lệch', () => {
    expect(fromVnInput(toVnInput('2026-10-26T18:40:00.000Z'))).toBe('2026-10-26T18:40:00.000Z');
  });

  it('rỗng giữ rỗng', () => {
    expect(toVnInput(null)).toBe('');
    expect(fromVnInput('')).toBeUndefined();
  });
});

describe('định dạng ngày giờ (UTC → UTC+7)', () => {
  // 11:40:05Z là 18:40:05 giờ Việt Nam; 17:30Z sang ngày hôm sau.
  it('cùng một kiểu ngày/tháng, giờ sau ngày, không phụ thuộc locale của trình duyệt', () => {
    expect(formatDateTime('2026-10-26T11:40:05Z')).toBe('26/10/2026 18:40');
    expect(formatShortDateTime('2026-10-26T11:40:05Z')).toBe('26/10 18:40');
    expect(formatDate('2026-10-26T17:30:00Z')).toBe('27/10/2026');
    expect(formatTime('2026-10-26T11:40:05Z')).toBe('18:40:05');
    expect(formatClock('2026-10-26T17:05:00Z')).toBe('00:05');
  });
});
