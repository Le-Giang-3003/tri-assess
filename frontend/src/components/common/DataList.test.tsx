import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { Note } from './DataList';

describe('Note', () => {
  it('không có nút đóng khi không khai dismissible — ghi chú trạng thái rỗng phải ở lại', () => {
    render(<Note>Chưa có kỳ nào.</Note>);
    expect(screen.queryByRole('button', { name: 'Đóng thông báo' })).toBeNull();
    expect(screen.getByText('Chưa có kỳ nào.')).toBeInTheDocument();
  });

  it('dismissible: bấm nút đóng thì ghi chú biến mất hẳn', () => {
    render(<Note dismissible>Đã lưu cấu hình mốc.</Note>);
    fireEvent.click(screen.getByRole('button', { name: 'Đóng thông báo' }));
    expect(screen.queryByText('Đã lưu cấu hình mốc.')).toBeNull();
  });
});
