import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { ProblemNotice } from './ProblemNotice';

describe('ProblemNotice', () => {
  it('thu gọn lỗi nhưng vẫn giữ nội dung cho trình đọc màn hình và nút xử lý', () => {
    render(
      <ProblemNotice
        error={new Error('Mất kết nối')}
        action={<button type="button">Thử lại</button>}
      />,
    );

    expect(screen.getByRole('alert')).toHaveTextContent('Đã có lỗi không lường trước');
    expect(screen.getByRole('button', { name: 'Thử lại' })).toBeVisible();

    fireEvent.click(screen.getByRole('button', { name: 'Xem chi tiết lỗi' }));

    expect(screen.getByRole('tooltip')).toHaveTextContent('Đã có lỗi không lường trước');
  });

  it('lỗi của thao tác hiện khung có thanh chạy, hết thanh thì thu về dấu đỏ, lỗi mới thì mở lại', () => {
    const { container, rerender } = render(<ProblemNotice flash error={new Error('A')} />);
    expect(screen.getByRole('alert')).toHaveTextContent('Đã có lỗi không lường trước');
    expect(screen.queryByRole('button', { name: 'Xem chi tiết lỗi' })).toBeNull();

    // jsdom không có `animation` nên React nghe tên sự kiện có tiền tố.
    fireEvent(
      container.querySelector('.feedback-bar')!,
      new Event('webkitAnimationEnd', { bubbles: true }),
    );
    expect(container.querySelector('.feedback')).toBeNull();
    expect(screen.getByRole('button', { name: 'Xem chi tiết lỗi' })).toBeVisible();

    rerender(<ProblemNotice flash error={new Error('B')} />);
    expect(container.querySelector('.feedback')).not.toBeNull();
  });
});
