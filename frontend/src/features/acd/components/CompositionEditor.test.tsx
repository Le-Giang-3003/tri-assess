import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { CompositionEditor } from './CompositionEditor';

const rows = [
  { userId: '1', flag: true, label: 'An' },
  { userId: '2', flag: false, label: 'Bình' },
];
const editor = (fixedFlag: boolean) => (
  <CompositionEditor
    kind="Student"
    legend="Thành viên"
    flagLabel="Leader"
    rows={rows}
    onChange={() => {}}
    fixedFlag={fixedFlag}
  />
);

describe('CompositionEditor', () => {
  it('fixedFlag: chỉ hiện leader, không chuyển và không bỏ được leader', () => {
    render(editor(true));
    expect(screen.queryByRole('radio')).toBeNull();
    expect(screen.getByText('Leader')).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Bỏ dòng 1' })).toBeNull();
    expect(screen.getByRole('button', { name: 'Bỏ dòng 2' })).toBeTruthy();
  });

  it('mặc định vẫn chọn được người được đánh dấu', () => {
    render(editor(false));
    expect(screen.getAllByRole('radio')).toHaveLength(2);
  });
});
