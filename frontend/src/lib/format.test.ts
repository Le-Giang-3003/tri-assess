import { describe, expect, it } from 'vitest';

import { fromVnInput, toVnInput } from './format';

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
