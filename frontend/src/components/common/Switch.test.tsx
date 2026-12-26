import { fireEvent, render, screen } from '@testing-library/react';
import { expect, it, vi } from 'vitest';

import { Switch } from './Switch';

it('asks for the opposite state and waits for the caller before showing it', () => {
  const onChange = vi.fn();
  const { rerender } = render(<Switch label="Cho dùng" checked={false} onChange={onChange} />);
  const control = screen.getByRole('switch', { name: 'Cho dùng' });

  fireEvent.click(screen.getByText('Cho dùng'));
  expect(onChange).toHaveBeenCalledExactlyOnceWith(true);
  expect(control).not.toBeChecked();

  rerender(<Switch label="Cho dùng" checked={false} pending onChange={onChange} />);
  fireEvent.click(control);
  expect(onChange).toHaveBeenCalledTimes(1);

  rerender(<Switch label="Cho dùng" checked onChange={onChange} />);
  expect(control).toBeChecked();
});
