import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';

import { ActionSuccess } from './ActionFeedback';

describe('ActionSuccess', () => {
  it('tự đóng khi thanh chạy hết', () => {
    const onClose = vi.fn();
    const { container } = render(<ActionSuccess onClose={onClose}>Đã lưu.</ActionSuccess>);
    expect(screen.getByRole('status')).toHaveTextContent('Đã lưu.');

    // jsdom không có `animation` nên React nghe tên sự kiện có tiền tố.
    fireEvent(
      container.querySelector('.feedback-bar')!,
      new Event('webkitAnimationEnd', { bubbles: true }),
    );
    expect(screen.queryByText('Đã lưu.')).toBeNull();
    expect(onClose).toHaveBeenCalledOnce();
  });

  it('đóng ngay khi bấm nút đóng', () => {
    render(<ActionSuccess>Đã lưu.</ActionSuccess>);
    fireEvent.click(screen.getByRole('button', { name: 'Đóng thông báo' }));
    expect(screen.queryByText('Đã lưu.')).toBeNull();
  });
});
