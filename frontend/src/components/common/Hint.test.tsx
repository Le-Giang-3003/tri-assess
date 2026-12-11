import { fireEvent, render, screen } from '@testing-library/react';
import { TriangleAlert } from 'lucide-react';
import { describe, expect, it } from 'vitest';

import { Hint } from './Hint';

describe('Hint', () => {
  it('hiện chi tiết khi bấm biểu tượng cảnh báo', () => {
    render(
      <Hint icon={TriangleAlert} tone="warning" ariaLabel="Xem cảnh báo">
        Mốc trước chưa đóng.
      </Hint>,
    );

    const trigger = screen.getByRole('button', { name: 'Xem cảnh báo' });
    expect(trigger).toHaveAttribute('aria-expanded', 'false');

    fireEvent.click(trigger);

    expect(trigger).toHaveAttribute('aria-expanded', 'true');
    expect(screen.getByRole('tooltip')).toHaveTextContent('Mốc trước chưa đóng.');
  });
});
