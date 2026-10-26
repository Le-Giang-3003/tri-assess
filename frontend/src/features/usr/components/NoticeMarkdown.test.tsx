import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { NoticeMarkdown } from './NoticeMarkdown';

describe('NoticeMarkdown', () => {
  it('hiện tiêu đề, danh sách và chữ đậm theo khuôn ComposeMarkdown', () => {
    render(
      <NoticeMarkdown
        source={'## Dữ liệu được lưu\n\n- Họ tên\n- **Email** trường\n\n## Liên hệ\n\nPhòng SE'}
      />,
    );
    expect(screen.getByRole('heading', { name: 'Dữ liệu được lưu' })).toBeInTheDocument();
    expect(screen.getAllByRole('listitem')).toHaveLength(2);
    expect(screen.getByText('Email').tagName).toBe('STRONG');
    expect(screen.getByText('Phòng SE')).toBeInTheDocument();
  });

  it('không render HTML do Admin nhập', () => {
    const { container } = render(<NoticeMarkdown source={'<img src=x onerror="alert(1)">'} />);
    expect(container.querySelector('img')).toBeNull();
    expect(screen.getByText('<img src=x onerror="alert(1)">')).toBeInTheDocument();
  });
});
