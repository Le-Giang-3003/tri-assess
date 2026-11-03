import { describe, expect, it } from 'vitest';

import {
  canSaveComponents,
  type ComponentDraft,
  duplicateCodes,
  rowProblems,
  weightSum,
} from './score-components';

const row = (overrides: Partial<ComponentDraft> = {}): ComponentDraft => ({
  key: overrides.code ?? 'k',
  code: 'PRESENT',
  name: 'Trình bày',
  description: '',
  maxScore: '10',
  weightPercent: '100',
  scoreScope: 'Team',
  passFloor: '',
  ...overrides,
});

describe('weightSum', () => {
  it('cộng số thập phân không lệch dấu phẩy động', () => {
    const rows = [
      row({ weightPercent: '33.33' }),
      row({ weightPercent: '33.33' }),
      row({ weightPercent: '33.34' }),
    ];
    expect(weightSum(rows)).toBe(100);
  });
});

describe('rowProblems', () => {
  it('điểm sàn lớn hơn điểm tối đa bị báo', () => {
    expect(rowProblems(row({ passFloor: '11' }))).toContain('điểm sàn phải trong [0, điểm tối đa]');
    expect(rowProblems(row({ passFloor: '5' }))).toEqual([]);
  });

  it('điểm tối đa và trọng số phải dương', () => {
    expect(rowProblems(row({ maxScore: '0', weightPercent: '' }))).toEqual([
      'điểm tối đa phải > 0',
      'trọng số phải trong (0, 100]',
    ]);
  });
});

describe('canSaveComponents', () => {
  it('bộ rỗng lưu được (xoá hết để khai lại)', () => {
    expect(canSaveComponents([])).toBe(true);
  });

  it('tổng khác 100 hoặc mã trùng thì không lưu được', () => {
    expect(canSaveComponents([row({ weightPercent: '90' })])).toBe(false);
    const dup = [row({ code: 'a', weightPercent: '50' }), row({ code: 'A', weightPercent: '50' })];
    expect(duplicateCodes(dup)).toEqual(['A']);
    expect(canSaveComponents(dup)).toBe(false);
    expect(
      canSaveComponents([
        row({ code: 'A', weightPercent: '60' }),
        row({ code: 'B', weightPercent: '40' }),
      ]),
    ).toBe(true);
  });
});
