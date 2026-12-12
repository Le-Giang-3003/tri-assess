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
});
