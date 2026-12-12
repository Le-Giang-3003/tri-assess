import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { InlineConfirm } from './InlineConfirm';

describe('InlineConfirm', () => {
  it.each(['create', 'destructive'] as const)('keeps the %s color on the confirmation action', (variant) => {
    render(
      <InlineConfirm
        variant={variant}
        label="Mở thao tác"
        confirmLabel="Xác nhận"
        consequence="Kiểm tra trước khi tiếp tục"
        onConfirm={() => undefined}
      />,
    );

    const trigger = screen.getByRole('button', { name: 'Mở thao tác' });
    expect(trigger).toHaveAttribute('data-variant', variant);
    fireEvent.click(trigger);
    expect(screen.getByRole('button', { name: 'Xác nhận' })).toHaveAttribute('data-variant', variant);
  });
});
